using UnityEngine;

namespace IronLine
{
    public enum Team
    {
        Player,
        Hostile,
        Prop
    }

    public class Health : MonoBehaviour
    {
        public float Current = 100f;
        public float Max = 100f;
        public Team Team;
        public Vector3 LastHitFrom;
        public float LastDamageTime = -99f;

        static readonly RaycastHit[] Hits = new RaycastHit[32];

        public bool IsDead => Current <= 0f;

        public event System.Action Died;
        public event System.Action Damaged;

        public void TakeDamage(float amount, Vector3 from)
        {
            if (IsDead || amount <= 0f)
                return;

            Current = Mathf.Max(0f, Current - amount);
            LastHitFrom = from;
            LastDamageTime = Time.time;
            Damaged?.Invoke();
            if (Current <= 0f)
                Died?.Invoke();
        }

        /// <summary>
        /// Hitscan that skips the attacker's own body. Returns 1 for a hit, 2 for a headshot.
        /// </summary>
        public static int Shot(Vector3 origin, Vector3 direction, float range, Health attacker, float damage, out Vector3 endPoint)
        {
            endPoint = origin + direction * range;
            if (direction.sqrMagnitude < 0.0001f)
                return 0;

            direction.Normalize();
            int count = Physics.RaycastNonAlloc(origin, direction, Hits, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int result = 0;
            float nearest = float.MaxValue;
            bool found = false;
            RaycastHit chosen = default;

            for (int i = 0; i < count; i++)
            {
                Transform hitTransform = Hits[i].collider.transform;
                if (attacker != null && (hitTransform == attacker.transform || hitTransform.IsChildOf(attacker.transform)))
                    continue;
                if (Hits[i].distance >= nearest)
                    continue;

                nearest = Hits[i].distance;
                chosen = Hits[i];
                found = true;
            }

            if (!found)
                return 0;

            endPoint = chosen.point;
            Health victim = chosen.collider.GetComponentInParent<Health>();
            if (victim == null || victim.IsDead || (attacker != null && victim.Team == attacker.Team))
                return 0;

            float height = 1.8f;
            CharacterController body = victim.GetComponent<CharacterController>();
            if (body != null)
                height = body.height;

            bool head = chosen.point.y - victim.transform.position.y > height * 0.82f;
            victim.TakeDamage(head ? damage * 2f : damage, origin);
            result = head ? 2 : 1;
            return result;
        }
    }
}
