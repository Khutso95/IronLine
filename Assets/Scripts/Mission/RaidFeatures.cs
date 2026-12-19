using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IronLine
{
    public class FuelDrum : MonoBehaviour
    {
        static readonly List<Health> Struck = new List<Health>();
        bool spent;

        public void Arm()
        {
            Health health = gameObject.AddComponent<Health>();
            health.Team = Team.Prop;
            health.Max = 22f;
            health.Current = 22f;
            health.Died += Blow;
        }

        void Blow()
        {
            if (spent)
                return;

            spent = true;
            Vector3 origin = transform.position;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
            foreach (Collider collider in GetComponents<Collider>())
                collider.enabled = false;

            Struck.Clear();
            Collider[] hits = Physics.OverlapSphere(origin, 5.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Health health = hits[i].GetComponentInParent<Health>();
                if (health == null || health.IsDead || Struck.Contains(health) || health.gameObject == gameObject)
                    continue;

                Struck.Add(health);
                float distance = Vector3.Distance(origin, health.transform.position);
                float damage = Mathf.Lerp(90f, 18f, distance / 5.8f);
                health.TakeDamage(damage, origin);
            }

            EnemySoldier.Report(origin, 42f);
            BlastAudio.Play(origin);

            var flashObject = new GameObject("Blast");
            flashObject.transform.position = origin + Vector3.up * 0.6f;
            Light flash = flashObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.45f, 0.15f);
            flash.range = 16f;
            flash.intensity = 14f;
            flash.shadows = LightShadows.None;
            flashObject.AddComponent<FadeLight>();

            for (int i = 0; i < 7; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "Debris";
                shard.transform.position = origin + Random.insideUnitSphere * 0.4f + Vector3.up * 0.5f;
                shard.transform.localScale = Vector3.one * Random.Range(0.12f, 0.28f);
                shard.transform.rotation = Random.rotation;
                Rigidbody body = shard.AddComponent<Rigidbody>();
                body.linearVelocity = Random.onUnitSphere * Random.Range(4f, 9f) + Vector3.up * 4f;
                Object.Destroy(shard, 3.5f);
            }
        }
    }

    public class FadeLight : MonoBehaviour
    {
        Light lamp;
        float life = 0.35f;

        void Awake()
        {
            lamp = GetComponent<Light>();
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (lamp != null)
                lamp.intensity = Mathf.Max(0f, life * 30f);
            if (life <= 0f)
                Destroy(gameObject);
        }
    }

    public class Searchlight : MonoBehaviour
    {
        Quaternion baseRotation;
        Light beam;
        float nextSpot;
        float nextLine;

        void Awake()
        {
            baseRotation = transform.rotation;
            beam = GetComponent<Light>();
        }

        void Update()
        {
            float sweep = Mathf.Sin(Time.time * 0.38f) * 48f;
            transform.rotation = baseRotation * Quaternion.Euler(0f, sweep, 0f);

            MissionState mission = MissionState.Instance;
            if (mission == null || mission.Player == null || mission.Player.IsDead || beam == null)
                return;

            Vector3 target = mission.Player.transform.position + Vector3.up * 1.1f;
            Vector3 to = target - transform.position;
            float distance = to.magnitude;
            if (distance > beam.range || Vector3.Angle(transform.forward, to) > beam.spotAngle * 0.48f)
                return;

            Vector3 origin = transform.position + transform.forward * 1.2f;
            Vector3 aim = target - origin;
            if (Physics.Raycast(origin, aim.normalized, out RaycastHit hit, aim.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Health>() != mission.Player)
                    return;
            }

            if (Time.time < nextSpot)
                return;

            nextSpot = Time.time + 0.7f;
            EnemySoldier.Report(mission.Player.transform.position, 46f);
            if (Time.time >= nextLine)
            {
                nextLine = Time.time + 5f;
                mission.Say("Searchlight. Break line of sight.", 2.2f);
            }
        }
    }

    public class RadioUplink : MonoBehaviour
    {
        void Update()
        {
            MissionState mission = MissionState.Instance;
            if (mission == null || mission.Player == null)
                return;

            bool inside = mission.Phase == RaidPhase.Uplink
                && Vector3.Distance(transform.position, mission.Player.transform.position) < 2.6f;
            mission.InRadio = inside;
            if (mission.Phase != RaidPhase.Uplink || mission.Complete)
                return;

            if (!inside)
            {
                mission.Uplink = Mathf.MoveTowards(mission.Uplink, 0f, Time.deltaTime * 0.55f);
                return;
            }

            bool holding = (Keyboard.current != null && Keyboard.current.fKey.isPressed)
                || (Gamepad.current != null && Gamepad.current.buttonNorth.isPressed);
            if (holding)
                mission.Uplink += Time.deltaTime / 4.4f;
            else
                mission.Uplink = Mathf.MoveTowards(mission.Uplink, 0f, Time.deltaTime * 0.8f);

            if (mission.Uplink >= 1f)
                mission.FinishUplink();
        }
    }

    public class SignalFlare : MonoBehaviour
    {
        Vector3 origin;
        float age;
        Light lamp;

        void Start()
        {
            origin = transform.position;
            lamp = GetComponent<Light>();
        }

        void Update()
        {
            age += Time.deltaTime;
            float arc = Mathf.Sin(Mathf.Clamp01(age / 14f) * Mathf.PI);
            transform.position = origin + new Vector3(Mathf.Sin(age * 0.8f) * 4f, arc * 22f, Mathf.Cos(age * 0.35f) * 2.5f);
            if (lamp != null)
                lamp.intensity = arc * 10f;
            if (age > 15f)
                Destroy(gameObject);
        }
    }

    public class GunshipPass : MonoBehaviour
    {
        public Vector3 From;
        public Vector3 To;
        public Transform Rotor;
        float clock;

        void Update()
        {
            clock += Time.deltaTime;
            float span = 18f;
            float t = Mathf.Repeat(clock, span + 10f);
            if (t > span)
            {
                transform.position = From + (To - From) * 1.2f;
            }
            else
            {
                float along = t / span;
                transform.position = Vector3.Lerp(From, To, along);
                Vector3 forward = To - From;
                forward.y = 0f;
                if (forward.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            }

            if (Rotor != null)
                Rotor.Rotate(0f, 1400f * Time.deltaTime, 0f, Space.Self);
        }
    }

    public static class BlastAudio
    {
        static AudioClip clip;

        public static void Play(Vector3 position)
        {
            if (clip == null)
                clip = Create();

            var go = new GameObject("BlastAudio");
            go.transform.position = position;
            AudioSource source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1f;
            source.minDistance = 4f;
            source.maxDistance = 70f;
            source.volume = 0.9f;
            source.Play();
            Object.Destroy(go, 1.4f);
        }

        static AudioClip Create()
        {
            const int rate = 22050;
            int length = rate;
            var data = new float[length];
            var random = new System.Random(9);
            for (int i = 0; i < length; i++)
            {
                float time = i / (float)rate;
                float envelope = Mathf.Exp(-time * 3.2f);
                float noise = (float)random.NextDouble() * 2f - 1f;
                float body = Mathf.Sin(2f * Mathf.PI * 48f * time);
                data[i] = (noise * 0.7f + body * 0.3f) * envelope * 0.65f;
            }

            AudioClip created = AudioClip.Create("Blast", length, 1, rate, false);
            created.SetData(data, 0);
            return created;
        }
    }
}
