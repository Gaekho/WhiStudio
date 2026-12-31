using UnityEngine;
using WhiStudio.Crew;
using WhiStudio.Ship;

namespace WhiStudio.Combat
{
    public sealed class CannonStation : InteractableStation
    {
        [SerializeField] private TargetMarker target;
        [SerializeField] private Transform barrel;
        [SerializeField] private GameObject muzzleFlash;
        [SerializeField] private Material projectileMaterial;
        [SerializeField, Min(1)] private int shotDamage = 10;
        [SerializeField, Min(.1f)] private float blastRadius = 2.5f;
        [SerializeField, Min(.1f)] private float projectileSpeed = 12;
        [Tooltip("Zero disables the range limit.")]
        [SerializeField, Min(0)] private float maxRange;
        [SerializeField, Range(0, 360)] private float firingArc = 360;
        private ShipController owner;
        private Vector3 restPosition;
        private float recoil;
        public int ShotsFired { get; private set; }
        public bool HasTarget => target && target.Ship;

        public bool TryAim(ShipController ship, Vector3 point)
        {
            if (!target || !owner || !owner.IsAlive || !ship || !ship.IsAlive ||
                owner.Side == ship.Side) return false;
            target.SetTarget(ship, point);
            return true;
        }
        public float LoadProgress => AssignedCrew && AssignedCrew.Task == CrewTask.Gunnery ? WorkProgress : 0;

        private void Awake()
        {
            owner = GetComponentInParent<ShipController>();
            if (barrel) restPosition = barrel.localPosition;
        }

        internal override bool TryCompleteCycle(CrewTask task)
        {
            if (task != CrewTask.Gunnery) return base.TryCompleteCycle(task);
            if (!AssignedCrew || AssignedCrew.State != CrewState.Working || !target ||
                !target.Ship || !target.Ship.IsAlive || !owner || !owner.IsAlive ||
                owner.Side == target.Ship.Side) return false;

            Vector3 offset = target.Point - transform.position;
            if (maxRange > 0 && offset.magnitude > maxRange) return false;
            if (Vector3.Angle(transform.forward, offset) > firingArc * .5f) return false;
            Vector3 origin = muzzleFlash ? muzzleFlash.transform.position : transform.position + Vector3.up;
            Projectile.Launch(origin, target.Point, target.Ship, projectileMaterial,
                projectileSpeed, blastRadius, shotDamage);
            ShotsFired++;
            recoil = .24f;
            if (muzzleFlash) muzzleFlash.SetActive(true);
            return true;
        }

        private void Update()
        {
            if (recoil <= 0) return;
            recoil = Mathf.Max(0, recoil - Time.deltaTime);
            if (barrel) barrel.localPosition = restPosition + Vector3.back * recoil;
            if (muzzleFlash && recoil < .1f) muzzleFlash.SetActive(false);
        }
    }
}
