using UnityEngine;
using WhiStudio.Ship;

namespace WhiStudio.Combat
{
    public sealed class TargetMarker : MonoBehaviour
    {
        [SerializeField] private GameObject reticle;
        public ShipController Ship { get; private set; }
        public Vector3 Point => transform.position;

        public void SetTarget(ShipController ship, Vector3 worldPoint)
        {
            if (!ship || !ship.IsAlive) return;
            Vector3 local = ship.transform.InverseTransformPoint(worldPoint);
            local.y = 0;
            transform.SetParent(ship.transform, false);
            transform.localPosition = local;
            Ship = ship;
            if (reticle) reticle.SetActive(true);
        }
    }
}
