using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IronLine
{
    public class FirstPersonController : MonoBehaviour
    {
        public Camera View;
        public HitscanWeapon Weapon;
        public Health Vitality;

        public bool Aiming { get; private set; }
        public float Spread { get; private set; }
        public float PlanarSpeed { get; private set; }

        CharacterController body;
        float yaw;
        float pitch;
        float vertical;
        float recoilPitch;
        float recoilYaw;
        float shake;
        float slideTime;
        Vector3 slideDir;
        bool crouching;
        bool framed;

        public bool Crouching => crouching;

        public void Bind(Camera view, HitscanWeapon weapon, Health vitality)
        {
            View = view;
            Weapon = weapon;
            Vitality = vitality;
            body = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void AddViewKick(bool aiming)
        {
            float kick = aiming ? 0.62f : 2.05f;
            recoilPitch += kick;
            recoilYaw += Random.Range(-kick * 0.28f, kick * 0.28f);
            shake = Mathf.Min(1.1f, shake + (aiming ? 0.18f : 0.48f));
        }

        void Update()
        {
            HandleCursor();
            bool ended = Vitality != null && (Vitality.IsDead || (MissionState.Instance != null && MissionState.Instance.Complete));
            bool reloadPressed = Pressed(Key.R) || GamepadPressed(gamepad => gamepad.buttonWest.wasPressedThisFrame);
            if (ended && reloadPressed)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Aiming = locked && !ended && AimButton();
            Look(locked);

            if (Vitality != null && Vitality.IsDead)
            {
                PlanarSpeed = 0f;
                PersonVisual fallen = GetComponent<PersonVisual>();
                if (fallen != null)
                    fallen.SetMove(0f, false, false, true);
                return;
            }

            Move();
            if (transform.position.y < -8f && Vitality != null)
                Vitality.TakeDamage(1000f, transform.position);

            Regen();

            if (Weapon == null || View == null)
                return;

            bool fire = locked && FireButton();
            Weapon.Tick(fire, !ended && reloadPressed, Aiming, Spread, PlanarSpeed, View.transform.position, View.transform.forward);
        }

        void Look(bool locked)
        {
            float mouse = Aiming ? 0.055f : 0.105f;
            if (locked && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw += delta.x * mouse;
                pitch -= delta.y * mouse;
            }

            if (locked && Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.rightStick.ReadValue();
                float scale = Aiming ? 0.62f : 1f;
                yaw += stick.x * 150f * scale * Time.deltaTime;
                pitch -= stick.y * 100f * scale * Time.deltaTime;
            }

            float settle = 1f - Mathf.Exp(-3.2f * Time.deltaTime);
            recoilPitch = Mathf.Lerp(recoilPitch, 0f, settle);
            recoilYaw = Mathf.Lerp(recoilYaw, 0f, settle);
            pitch = Mathf.Clamp(pitch, -87f, 87f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (View != null)
                View.transform.localRotation = Quaternion.Euler(pitch - recoilPitch, recoilYaw, 0f);
        }

        void Move()
        {
            bool jump = Pressed(Key.Space) || GamepadPressed(pad => pad.buttonSouth.wasPressedThisFrame);
            bool crouchPressed = Pressed(Key.LeftCtrl) || Pressed(Key.C) || Pressed(Key.RightCtrl) || GamepadPressed(pad => pad.buttonEast.wasPressedThisFrame);
            Vector2 move = ReadMove();
            bool sprintHeld = Held(Key.LeftShift) || Held(Key.RightShift) || (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);
            if (crouchPressed && sprintHeld && move.y > 0.5f && body.isGrounded && !Aiming)
            {
                slideTime = 0.72f;
                slideDir = transform.forward;
                crouching = true;
            }
            else if (crouchPressed)
                crouching = !crouching;
            if (jump && crouching && slideTime <= 0f)
                crouching = false;

            if (!crouching && !Headroom())
                crouching = true;

            float targetHeight = crouching ? 1.15f : 1.8f;
            body.height = Mathf.MoveTowards(body.height, targetHeight, 5.5f * Time.deltaTime);
            body.center = new Vector3(0f, body.height * 0.5f, 0f);

            bool sprint = move.y > 0.5f && !crouching && !Aiming && sprintHeld && slideTime <= 0f;
            float speed = crouching ? 2.15f : Aiming ? 3.15f : sprint ? 6.9f : 4.55f;
            Vector3 horizontal = (transform.right * move.x + transform.forward * move.y) * speed;
            if (slideTime > 0f)
            {
                slideTime -= Time.deltaTime;
                crouching = true;
                horizontal = slideDir * 9.4f;
            }
            PlanarSpeed = horizontal.magnitude;

            if (body.isGrounded && vertical < 0f)
                vertical = -2f;
            if (jump && body.isGrounded && !crouching)
                vertical = 6.3f;
            vertical += -24f * Time.deltaTime;

            Vector3 motion = horizontal;
            motion.y = vertical;
            body.Move(motion * Time.deltaTime);

            bool grounded = body.isGrounded;
            Spread = Aiming ? 0.16f : 1.3f;
            if (PlanarSpeed > 0.8f)
                Spread += Aiming ? 0.22f : 1.05f;
            if (!grounded)
                Spread += 2.2f;
            if (crouching && PlanarSpeed < 0.4f)
                Spread *= 0.7f;

            if (View == null)
                return;

            float bob = grounded && PlanarSpeed > 0.4f
                ? Mathf.Sin(Time.time * (sprint ? 12f : 8f)) * (sprint ? 0.028f : 0.012f)
                : 0f;
            float fov = Aiming ? 50f : slideTime > 0f ? 78f : sprint ? 74f : 68f;
            View.fieldOfView = Mathf.Lerp(View.fieldOfView, fov, 1f - Mathf.Exp(-12f * Time.deltaTime));
            shake = Mathf.Lerp(shake, 0f, 1f - Mathf.Exp(-8f * Time.deltaTime));
            Vector3 punch = Random.insideUnitSphere * shake * 0.03f;
            PersonVisual person = GetComponent<PersonVisual>();
            Vector3 rest = person != null
                ? (Aiming ? new Vector3(0.42f, body.height - 0.28f, -1.35f) : new Vector3(0.7f, body.height - 0.22f, -2.7f))
                : new Vector3(0f, body.height - 0.16f, 0.05f);
            Vector3 cam = rest + new Vector3(punch.x, bob + punch.y, 0f);
            if (person != null && !framed)
            {
                View.transform.localPosition = cam;
                framed = true;
            }
            else
                View.transform.localPosition = Vector3.Lerp(View.transform.localPosition, cam, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (person != null)
                person.SetMove(PlanarSpeed, crouching || slideTime > 0f, Aiming, false);
        }

        void Regen()
        {
            if (Vitality == null || Vitality.IsDead)
                return;
            if (Time.time - Vitality.LastDamageTime < 4.2f)
                return;
            Vitality.Current = Mathf.MoveTowards(Vitality.Current, Vitality.Max, 36f * Time.deltaTime);
        }

        bool Headroom()
        {
            float distance = 1.8f - body.height - 0.1f;
            if (distance <= 0.05f)
                return true;

            Vector3 origin = transform.position + Vector3.up * (body.height + 0.08f);
            return !Physics.SphereCast(origin, 0.26f, Vector3.up, out _, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        static Vector2 ReadMove()
        {
            float x = 0f;
            float y = 0f;
            if (Held(Key.D) || Held(Key.RightArrow)) x += 1f;
            if (Held(Key.A) || Held(Key.LeftArrow)) x -= 1f;
            if (Held(Key.W) || Held(Key.UpArrow)) y += 1f;
            if (Held(Key.S) || Held(Key.DownArrow)) y -= 1f;
            Vector2 move = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                    move = Vector2.ClampMagnitude(stick, 1f);
            }

            return move;
        }

        bool AimButton()
        {
            bool mouse = Mouse.current != null && Mouse.current.rightButton.isPressed;
            bool pad = Gamepad.current != null && Gamepad.current.leftTrigger.ReadValue() > 0.4f;
            return mouse || pad;
        }

        bool FireButton()
        {
            bool mouse = Mouse.current != null && Mouse.current.leftButton.isPressed;
            bool pad = Gamepad.current != null && Gamepad.current.rightTrigger.ReadValue() > 0.45f;
            return mouse || pad;
        }

        void HandleCursor()
        {
            if (Pressed(Key.Escape))
            {
                bool lockCursor = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockCursor;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        static bool Held(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].isPressed;
        }

        static bool Pressed(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        }

        static bool GamepadPressed(System.Func<Gamepad, bool> read)
        {
            return Gamepad.current != null && read(Gamepad.current);
        }
    }
}
