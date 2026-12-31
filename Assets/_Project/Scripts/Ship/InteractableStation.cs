using UnityEngine;
using WhiStudio.Crew;

namespace WhiStudio.Ship
{
    public enum StationType { Cannon, Sail, Helm, HullDamage, Fire }
    public enum WorkMode { OneOff, Continuous }

    [DisallowMultipleComponent]
    public class InteractableStation : MonoBehaviour
    {
        [SerializeField] private StationType type;
        [SerializeField] private Transform interactionPoint;
        [SerializeField, Range(0, 100)] private int durability = 100;
        [SerializeField, Min(0)] private int fireLevel;
        [SerializeField, Min(0.1f)] private float operationSeconds = 3f;
        [SerializeField, Min(0.1f)] private float repairSeconds = 4f;
        [SerializeField, Min(0.1f)] private float extinguishSeconds = 1.5f;
        [SerializeField] private GameObject flames;
        [SerializeField] private GameObject damageMarker;

        public StationType Type => type;
        public Transform InteractionPoint => interactionPoint ? interactionPoint : transform;
        public CrewMember AssignedCrew { get; private set; }
        public int Durability => durability;
        public int FireLevel => fireLevel;
        public bool IsDamaged => durability < 100;
        public bool IsOnFire => fireLevel > 0;
        public float WorkProgress => AssignedCrew ? AssignedCrew.WorkProgress : 0f;
        public bool HasWork => IsOnFire || IsDamaged ||
            type is StationType.Cannon or StationType.Helm or StationType.Sail;

        public CrewTask RequiredTask => IsOnFire ? CrewTask.Firefighting :
            IsDamaged ? CrewTask.Repair : type switch
            {
                StationType.Cannon => CrewTask.Gunnery,
                StationType.Sail => CrewTask.AdjustSail,
                StationType.Helm => CrewTask.Steer,
                StationType.Fire => CrewTask.Firefighting,
                _ => CrewTask.Repair
            };
        public WorkMode Mode => RequiredTask == CrewTask.Gunnery ? WorkMode.Continuous : WorkMode.OneOff;
        public float CycleSeconds => RequiredTask switch
        {
            CrewTask.Firefighting => extinguishSeconds,
            CrewTask.Repair => repairSeconds,
            _ => operationSeconds
        };

        public bool TryAssign(CrewMember crew)
        {
            if (!isActiveAndEnabled || !crew || !crew.CanAct || !HasWork)
                return false;
            if (AssignedCrew) return AssignedCrew == crew;
            crew.CancelOrder();
            AssignedCrew = crew;
            crew.BindStation(this);
            return true;
        }

        internal void Release(CrewMember crew)
        {
            if (AssignedCrew == crew) AssignedCrew = null;
        }

        public void TakeDamage(int amount)
        {
            durability = Mathf.Max(0, durability - Mathf.Max(0, amount));
            RefreshCondition();
        }

        public void Ignite(int level = 3)
        {
            fireLevel = Mathf.Max(fireLevel, level);
            RefreshCondition();
        }

        private void RefreshCondition()
        {
            RefreshMarkers();
            if (AssignedCrew && AssignedCrew.Task != RequiredTask)
                AssignedCrew.CancelOrder();
        }

        private void RefreshMarkers()
        {
            if (flames) flames.SetActive(IsOnFire);
            if (damageMarker) damageMarker.SetActive(IsDamaged);
            // Cleared hazards expose the deck to movement raycasts.
            if (type is StationType.HullDamage or StationType.Fire)
            {
                if (TryGetComponent<Collider>(out var area)) area.enabled = HasWork;
            }
        }

        internal bool ShouldRepeat(CrewTask task) =>
            task == CrewTask.Gunnery || (task == CrewTask.Firefighting && IsOnFire);

        internal virtual bool TryCompleteCycle(CrewTask task)
        {
            switch (task)
            {
                case CrewTask.Firefighting:
                    fireLevel = Mathf.Max(0, fireLevel - 1);
                    break;
                case CrewTask.Repair:
                    durability = 100;
                    break;
                case CrewTask.Gunnery:
                    return false;
            }
            if (task is CrewTask.Firefighting or CrewTask.Repair) RefreshMarkers();
            return true;
        }

        protected virtual void OnEnable()
        {
            RefreshCondition();
        }

        protected virtual void OnDisable()
        {
            if (AssignedCrew) AssignedCrew.CancelOrder();
        }
    }
}
