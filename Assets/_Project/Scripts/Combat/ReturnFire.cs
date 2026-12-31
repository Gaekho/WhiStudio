using UnityEngine;
using WhiStudio.Crew;
using WhiStudio.Ship;

namespace WhiStudio.Combat
{
    public sealed class ReturnFire : MonoBehaviour
    {
        [SerializeField] private CrewMember gunner;
        [SerializeField] private CannonStation cannon;
        [SerializeField] private ShipController opponent;
        [SerializeField] private TargetMarker aim;
        private ShipController ship;
        private InteractableStation[] targets;
        private int lastShot = -1;

        private void Awake()
        {
            ship = GetComponent<ShipController>();
            // Only fixed positions are targets, never temporary impact fires.
            targets = opponent.GetComponentsInChildren<InteractableStation>();
        }

        private void Update()
        {
            if (Time.timeScale == 0 || !gunner.CanAct || !ship.IsAlive || !opponent.IsAlive ||
                float.IsNegativeInfinity(ship.LastHitTime)) return;
            if (!cannon.AssignedCrew) cannon.TryAssign(gunner);
            if (lastShot == cannon.ShotsFired) return;
            lastShot = cannon.ShotsFired;
            if (targets.Length > 0)
                aim.SetTarget(opponent, targets[Random.Range(0, targets.Length)].transform.position);
        }
    }
}
