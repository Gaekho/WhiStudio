using UnityEngine;
using WhiStudio.Ship;

namespace WhiStudio.Combat
{
    public sealed class Projectile : MonoBehaviour
    {
        private Vector3 start, end;
        private ShipController victim;
        private float duration, elapsed, radius;
        private int damage;
        private bool impacted;

        public static void Launch(Vector3 origin, Vector3 point, ShipController ship,
            Material material, float speed, float blastRadius, int shotDamage)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Cannonball";
            ball.GetComponent<Collider>().enabled = false;
            ball.GetComponent<Renderer>().sharedMaterial = material;
            ball.transform.position = origin;
            ball.transform.localScale = Vector3.one * .32f;
            var p = ball.AddComponent<Projectile>();
            p.start = origin;
            p.end = point;
            p.victim = ship;
            p.radius = blastRadius;
            p.damage = shotDamage;
            p.duration = Mathf.Max(.15f, Vector3.Distance(origin, point) / speed);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (impacted)
            {
                float burst = Mathf.Clamp01(elapsed / .28f);
                transform.localScale = Vector3.one * (1.6f * (1 - burst));
                if (burst >= 1) Destroy(gameObject);
                return;
            }
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (8 * t * (1 - t));
            if (t < 1) return;
            impacted = true;
            elapsed = 0;
            if (victim) victim.Impact(end, radius, damage);
        }
    }
}
