using UnityEngine;
using WhiStudio.Crew;
using System.Collections.Generic;

namespace WhiStudio.Ship
{
    public enum ShipSide { Friendly, Enemy }

    [DisallowMultipleComponent]
    public sealed class ShipController : MonoBehaviour
    {
        [SerializeField] private ShipSide side;
        [SerializeField] private ShipStats stats = new ShipStats();
        [SerializeField] private BoxCollider deck;
        [SerializeField, Range(0, 1)] private float damageChance = .4f;
        [SerializeField, Range(0, 1)] private float fireChance = .25f;
        [SerializeField] private InteractableStation deckFirePrefab;
        private readonly List<InteractableStation> deckFires = new();
        [SerializeField, Min(1)] private int facilityDamage = 45;
        [Header("Crew injuries")]
        [SerializeField, Min(0)] private int crewBlastDamage = 30;
        [SerializeField, Min(0)] private float fireRadius = 1.5f;
        [SerializeField, Min(0)] private float fireDamagePerSecond = 5f;
        private readonly List<CrewMember> crew = new();
        private readonly List<InteractableStation> stations = new();

        public ShipSide Side => side;
        public ShipStats Stats => stats;
        public bool IsAlive => stats.CurrentHealth > 0;
        public float LastHitTime { get; private set; } = float.NegativeInfinity;
        public bool ContainsImpact(Vector3 point, float radius) =>
            deck && (deck.ClosestPoint(point) - point).sqrMagnitude <= radius * radius;

        public bool TryGetDeckPoint(Ray ray, out Vector3 point)
        {
            point = default;
            if (!deck || !deck.Raycast(ray, out var hit, Mathf.Infinity)) return false;
            point = hit.point;
            return true;
        }

        public void Impact(Vector3 point, float radius, int damage)
        {
            if (!IsAlive || !ContainsImpact(point, radius)) return;
            stats.TakeDamage(damage);
            LastHitTime = Time.time;
            GetComponentsInChildren(false, crew);
            foreach (var member in crew)
            {
                if ((member.transform.position - point).sqrMagnitude <= radius * radius)
                    member.TakeDamage(crewBlastDamage);
            }
            GetComponentsInChildren(false, stations);
            foreach (var station in stations)
            {
                if (deckFires.Contains(station)) continue;
                if ((station.transform.position - point).sqrMagnitude > radius * radius) continue;
                if (Random.value < damageChance) station.TakeDamage(facilityDamage);
            }
            if (fireChance >= 1f || Random.value < fireChance)
                IgniteImpact(deck.ClosestPoint(point), radius);
        }

        private void IgniteImpact(Vector3 point, float radius)
        {
            // One ignition per hit. Reuse a nearby fire instead of stacking colliders.
            InteractableStation nearest = null;
            float best = Mathf.Min(radius * radius, 1.21f);
            foreach (var station in stations)
            {
                if (!station.isActiveAndEnabled || !station.TryGetComponent<Collider>(out var area) || !area.enabled)
                    continue;
                float distance = (station.transform.position - point).sqrMagnitude;
                if (distance > best && !area.bounds.Contains(point)) continue;
                nearest = station;
                best = distance;
            }
            if (nearest)
            {
                nearest.Ignite();
                return;
            }

            if (!deckFirePrefab) return;
            var fire = deckFires.Find(item => item && !item.IsOnFire && !item.AssignedCrew);
            if (!fire)
            {
                fire = Instantiate(deckFirePrefab, transform);
                deckFires.Add(fire);
            }
            fire.transform.position = point;
            // Approach from the inside even when a shot lands at the rail.
            var inward = Vector3.ProjectOnPlane(deck.bounds.center - point, transform.up);
            if (inward.sqrMagnitude < .01f) inward = transform.forward;
            fire.InteractionPoint.position = point + inward.normalized * 1.26f;
            fire.Ignite();
        }

        private void Update()
        {
            if (Time.timeScale == 0f || Time.deltaTime <= 0f) return;
            GetComponentsInChildren(false, stations);
            GetComponentsInChildren(false, crew);
            float damage = fireDamagePerSecond * Time.deltaTime;
            foreach (var member in crew)
            {
                if (!member.CanAct) continue;
                bool exposed = false;
                foreach (var station in stations)
                {
                    if (!station.isActiveAndEnabled || !station.IsOnFire) continue;
                    if ((member.transform.position - station.transform.position).sqrMagnitude > fireRadius * fireRadius)
                        continue;
                    exposed = true;
                    break;
                }
                member.ApplyFireExposure(exposed, damage);
            }
        }

        private void Awake() => stats.Validate();
        private void OnValidate() => stats.Validate();
    }
}
