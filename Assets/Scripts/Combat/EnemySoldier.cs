using UnityEngine;

namespace IronLine
{
    public class EnemySoldier : MonoBehaviour
    {
        public static event System.Action<Vector3, float> Noise;

        public static void Report(Vector3 position, float radius)
        {
            Noise?.Invoke(position, radius);
        }

        enum Mode
        {
            Hold,
            Combat,
            Dead
        }

        Transform quarry;
        Health health;
        CharacterController body;
        bool sniper;
        bool patrol;
        bool hooked;
        bool toPointB;
        Vector3 home;
        Vector3 patrolTo;
        Vector3 lastKnown;
        float baseYaw;
        float phase;
        float vertical;
        float react;
        float cooldown;
        float lost;
        float dodgeTime;
        Vector3 dodge;
        int burst;
        Mode mode;

        public void Configure(Transform target, bool marksman, bool walks, Vector3 pointB)
        {
            quarry = target;
            sniper = marksman;
            patrol = walks && !marksman;
            patrolTo = pointB;
            home = transform.position;
            lastKnown = pointB;
            baseYaw = transform.eulerAngles.y;
            phase = transform.position.x * 0.31f + transform.position.z * 0.17f;
            health = GetComponent<Health>();
            body = GetComponent<CharacterController>();
            if (hooked)
                return;

            hooked = true;
            health.Died += Die;
            health.Damaged += OnHurt;
            Noise += Hear;
        }

        void OnDestroy()
        {
            if (!hooked)
                return;

            if (health != null)
            {
                health.Died -= Die;
                health.Damaged -= OnHurt;
            }
            Noise -= Hear;
        }

        void OnHurt()
        {
            if (sniper || health == null || health.IsDead)
                return;

            float side = Random.value > 0.5f ? 1f : -1f;
            dodge = Vector3.Cross(Vector3.up, transform.forward).normalized * side * 3.6f;
            dodgeTime = 0.65f;
            mode = Mode.Combat;
        }

        void Hear(Vector3 position, float radius)
        {
            if (health == null || health.IsDead)
                return;

            float distance = Vector3.Distance(position, transform.position);
            if (distance < 2.2f || distance > radius)
                return;

            if (mode == Mode.Hold)
            {
                mode = Mode.Combat;
                react = sniper ? 0.48f : 0.24f;
            }

            if (!CanSee())
                lastKnown = position;
        }

        void Update()
        {
            if (mode == Mode.Dead || health == null || health.IsDead || body == null)
                return;

            if (MissionState.Instance != null && MissionState.Instance.Complete)
                return;

            Health player = quarry != null ? quarry.GetComponent<Health>() : null;
            if (player != null && player.IsDead)
            {
                mode = Mode.Hold;
                Idle();
                Gravity(Vector3.zero);
                return;
            }

            bool see = CanSee();
            if (see)
            {
                if (mode == Mode.Hold)
                    react = sniper ? 0.55f : 0.2f;
                mode = Mode.Combat;
                lastKnown = quarry.position;
                lost = 0f;
            }
            else if (mode == Mode.Combat)
            {
                lost += Time.deltaTime;
                if (lost > 7f)
                    mode = Mode.Hold;
            }

            if (react > 0f)
                react -= Time.deltaTime;

            Vector3 planar = Vector3.zero;
            if (mode == Mode.Combat)
                Fight(see);
            else if (patrol)
            {
                planar = Steer();
                if (planar.sqrMagnitude > 0.01f)
                    Face(transform.position + planar);
            }
            else
                Idle();

            if (dodgeTime > 0f)
            {
                dodgeTime -= Time.deltaTime;
                planar = dodge;
            }

            PersonVisual visual = GetComponent<PersonVisual>();
            if (visual != null)
                visual.SetMove(new Vector3(planar.x, 0f, planar.z).magnitude, false, mode == Mode.Combat, false);

            Gravity(planar);
        }

        void Fight(bool see)
        {
            Vector3 focus = see ? quarry.position : lastKnown;
            Face(focus);
            if (!see || react > 0f)
            {
                burst = 0;
                return;
            }

            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
                return;

            Shoot();
            burst++;
            int burstSize = sniper ? 1 : 4;
            if (burst >= burstSize)
            {
                burst = 0;
                cooldown = sniper ? 1.35f : 0.85f;
            }
            else
                cooldown = sniper ? 1.35f : 0.15f;
        }

        void Shoot()
        {
            Vector3 muzzle = transform.position + Vector3.up * 1.42f + transform.forward * 0.65f;
            Vector3 aim = quarry.position + Vector3.up * 1.15f;
            float distance = Vector3.Distance(muzzle, aim);
            float miss = sniper ? 0.42f : Mathf.Lerp(0.9f, 3.1f, Mathf.Clamp01(distance / 34f));
            FirstPersonController motor = quarry.GetComponent<FirstPersonController>();
            if (motor != null && motor.PlanarSpeed > 3.2f)
                miss += 0.9f;

            Vector3 direction = aim - muzzle;
            Vector3 right = Vector3.Cross(Vector3.up, direction.normalized);
            if (right.sqrMagnitude < 0.001f)
                right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(direction.normalized, right);
            Vector2 disk = Random.insideUnitCircle * Mathf.Tan(miss * Mathf.Deg2Rad);
            direction = (direction.normalized + right * disk.x + up * disk.y).normalized;

            float damage = (sniper ? 32f : 10f) * Mathf.Lerp(1f, 0.62f, distance / 55f);
            Health.Shot(muzzle, direction, sniper ? 90f : 48f, health, damage, out Vector3 end);
            Tracer.Spawn(muzzle, end, sniper ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.72f, 0.35f));
            GunAudio.PlayAt(muzzle, sniper ? 0.82f : 0.94f, 0.7f);
            Report(muzzle, 28f);
        }

        Vector3 Steer()
        {
            Vector3 destination = toPointB ? patrolTo : home;
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.45f)
            {
                toPointB = !toPointB;
                return Vector3.zero;
            }

            return delta.normalized * 1.65f;
        }

        void Idle()
        {
            float sweep = Mathf.Sin(Time.time * 0.42f + phase) * 32f;
            transform.rotation = Quaternion.Euler(0f, baseYaw + sweep, 0f);
        }

        void Face(Vector3 worldPoint)
        {
            Vector3 flat = worldPoint - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f)
                return;

            Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 320f * Time.deltaTime);
        }

        void Gravity(Vector3 planar)
        {
            vertical += -26f * Time.deltaTime;
            if (body.isGrounded && vertical < 0f)
                vertical = -2f;

            planar.y = vertical;
            body.Move(planar * Time.deltaTime);
        }

        bool CanSee()
        {
            if (quarry == null)
                return false;

            Health target = quarry.GetComponent<Health>();
            if (target == null || target.IsDead)
                return false;

            Vector3 eye = transform.position + Vector3.up * 1.5f;
            Vector3 aim = quarry.position + Vector3.up * (quarry.GetComponent<FirstPersonController>() is FirstPersonController motor && motor.Crouching ? 0.85f : 1.2f);
            Vector3 to = aim - eye;
            float distance = to.magnitude;
            float max = sniper ? 78f : 36f;
            if (distance > max || distance < 0.4f)
                return distance < 0.4f;

            Vector3 flat = to;
            flat.y = 0f;
            float limit = mode == Mode.Combat ? 155f : sniper ? 78f : 68f;
            if (Vector3.Angle(transform.forward, flat) > limit)
                return false;

            Vector3 direction = to / distance;
            if (Physics.Raycast(eye + direction * 0.5f, direction, out RaycastHit hit, distance - 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Health struck = hit.collider.GetComponentInParent<Health>();
                return struck == target;
            }

            return true;
        }

        void Die()
        {
            mode = Mode.Dead;
            PersonVisual visual = GetComponent<PersonVisual>();
            if (visual != null)
                visual.SetMove(0f, false, false, true);
            if (body != null)
                body.enabled = false;
            transform.Rotate(78f, Random.Range(-8f, 8f), 0f, Space.Self);
            enabled = false;
        }
    }
}
