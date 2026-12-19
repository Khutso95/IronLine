using UnityEngine;
using UnityEngine.Rendering;

namespace IronLine
{
    public class HitscanWeapon : MonoBehaviour
    {
        public int Mag = 30;
        public int MagSize = 30;
        public int Reserve = 60;
        public bool Reloading { get; private set; }
        public float PickupTime = -99f;
        public int Marker;
        public float MarkerUntil;

        const float Interval = 0.092f;
        const float ReloadTime = 2.05f;
        const float Damage = 28f;
        const float Range = 160f;

        static readonly Vector3 Hip = new Vector3(0.22f, -0.2f, 0.28f);
        static readonly Vector3 Aim = new Vector3(0f, -0.058f, 0.2f);

        FirstPersonController owner;
        Transform gun;
        Light flash;
        float nextShot;
        float reloadDone;
        float slide;
        AudioSource speaker;

        public void Bind(FirstPersonController controller, Transform viewModel, Light muzzle)
        {
            owner = controller;
            gun = viewModel;
            flash = muzzle;
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.spatialBlend = 0.12f;
            speaker.playOnAwake = false;
            speaker.volume = 0.42f;
            if (gun != null)
                gun.localPosition = Hip;
        }

        public void Tick(bool fire, bool reload, bool aiming, float spread, float speed, Vector3 origin, Vector3 direction)
        {
            if (Reloading && Time.time >= reloadDone)
                FinishReload();

            if (reload)
                BeginReload();

            if (fire && !Reloading)
            {
                if (Mag <= 0)
                    BeginReload();
                else if (Time.time >= nextShot)
                    Fire(origin, direction, spread, aiming);
            }

            float blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
            if (gun != null)
            {
                slide = Mathf.Lerp(slide, 0f, blend);
                float bob = speed > 0.4f ? Mathf.Sin(Time.time * (speed > 6f ? 13f : 8.5f)) * 0.012f : 0f;
                Vector3 pose = aiming ? Aim : Hip;
                gun.localPosition = Vector3.Lerp(gun.localPosition, pose + new Vector3(0f, bob, -slide), blend);
                gun.localRotation = Quaternion.Slerp(gun.localRotation, Quaternion.identity, blend);
            }

            if (flash != null)
                flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, 70f * Time.deltaTime);
        }

        public void Refill()
        {
            Mag = MagSize;
            Reserve = 90;
            Reloading = false;
            PickupTime = Time.time;
        }

        void Fire(Vector3 origin, Vector3 direction, float spread, bool aiming)
        {
            Mag--;
            nextShot = Time.time + Interval;
            slide = 0.055f;
            if (flash != null)
                flash.intensity = aiming ? 2.2f : 5f;
            if (owner != null)
                owner.AddViewKick(aiming);

            Vector3 right = Vector3.Cross(Vector3.up, direction);
            if (right.sqrMagnitude < 0.0001f)
                right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(direction, right);
            Vector2 disk = Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
            Vector3 shot = (direction + right * disk.x + up * disk.y).normalized;

            Health body = GetComponent<Health>();
            int hit = Health.Shot(origin, shot, Range, body, Damage, out Vector3 end);
            Vector3 muzzle = flash != null ? flash.transform.position : origin;
            Tracer.Spawn(muzzle, end, new Color(1f, 0.92f, 0.7f, 1f));
            if (hit > 0)
            {
                Marker = hit;
                MarkerUntil = Time.time + 0.08f;
            }

            speaker.pitch = Random.Range(0.97f, 1.03f);
            speaker.PlayOneShot(GunAudio.Clip, 0.55f);
            EnemySoldier.Report(origin, 36f);
        }

        void BeginReload()
        {
            if (Reloading || Mag >= MagSize || Reserve <= 0)
                return;

            Reloading = true;
            reloadDone = Time.time + ReloadTime;
        }

        void FinishReload()
        {
            int need = MagSize - Mag;
            int take = Mathf.Min(need, Reserve);
            Mag += take;
            Reserve -= take;
            Reloading = false;
        }
    }

    public class AmmoCrate : MonoBehaviour
    {
        bool used;

        void OnTriggerEnter(Collider other)
        {
            if (used)
                return;

            HitscanWeapon gun = other.GetComponentInParent<HitscanWeapon>();
            if (gun == null)
                return;

            gun.Refill();
            used = true;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", new Color(0.25f, 0.27f, 0.24f));
                block.SetColor("_Color", new Color(0.25f, 0.27f, 0.24f));
                renderer.SetPropertyBlock(block);
            }

            foreach (Light lamp in GetComponentsInChildren<Light>())
                lamp.enabled = false;
        }
    }

    public static class GunAudio
    {
        static AudioClip clip;

        public static AudioClip Clip => clip != null ? clip : clip = Create();

        public static void PlayAt(Vector3 position, float pitch, float volume)
        {
            var go = new GameObject("Shot");
            go.transform.position = position;
            AudioSource source = go.AddComponent<AudioSource>();
            source.clip = Clip;
            source.pitch = pitch;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.minDistance = 2.5f;
            source.maxDistance = 80f;
            source.Play();
            Object.Destroy(go, 0.45f);
        }

        static AudioClip Create()
        {
            const int rate = 22050;
            int length = Mathf.RoundToInt(rate * 0.16f);
            var data = new float[length];
            var random = new System.Random(4);
            for (int i = 0; i < length; i++)
            {
                float time = i / (float)rate;
                float envelope = Mathf.Exp(-time * 28f);
                float crack = Mathf.Exp(-time * 70f);
                float noise = (float)random.NextDouble() * 2f - 1f;
                float body = Mathf.Sin(2f * Mathf.PI * 78f * time);
                data[i] = (noise * 0.65f + body * 0.35f) * envelope * 0.55f + noise * crack * 0.25f;
            }

            AudioClip created = AudioClip.Create("Rifle", length, 1, rate, false);
            created.SetData(data, 0);
            return created;
        }
    }

    public class Tracer : MonoBehaviour
    {
        static Material shared;
        float life = 0.12f;
        Material owned;

        public static void Spawn(Vector3 from, Vector3 to, Color color)
        {
            var go = new GameObject("Tracer");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = 0.018f;
            line.endWidth = 0.006f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            Material material = new Material(Shared());
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            material.color = color;
            line.material = material;
            line.startColor = color;
            line.endColor = color;
            Tracer tracer = go.AddComponent<Tracer>();
            tracer.owned = material;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
                Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (owned != null)
                Destroy(owned);
        }

        static Material Shared()
        {
            if (shared != null)
                return shared;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            shared = new Material(shader);
            if (shared.HasProperty("_BaseColor"))
                shared.SetColor("_BaseColor", Color.white);
            shared.color = Color.white;
            return shared;
        }
    }
}
