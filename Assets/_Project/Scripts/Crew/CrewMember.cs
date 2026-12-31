using UnityEngine;
using WhiStudio.Ship;

namespace WhiStudio.Crew
{
    public enum CrewState { Idle, Moving, Working, Incapacitated }
    public enum CrewOrder { None, Move, Work }
    public enum CrewTask { Gunnery, Repair, Firefighting, AdjustSail, Steer, Treat }

    [DisallowMultipleComponent]
    public sealed class CrewMember : MonoBehaviour
    {
        [SerializeField] private string crewName;
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0)] private int health = 100;
        [SerializeField, Min(0.01f)] private float moveSpeed = 3f;
        [SerializeField, Min(0.01f)] private float gunnerySpeed = 1f;
        [SerializeField, Min(0.01f)] private float repairSpeed = 1f;
        [SerializeField, Min(0.01f)] private float firefightingSpeed = 1f;
        [SerializeField, Min(.1f)] private float treatmentSeconds = 5f;
        private const float TreatmentRange = 1f;

        public string Id { get; } = System.Guid.NewGuid().ToString("N");
        public string CrewName => string.IsNullOrWhiteSpace(crewName) ? name : crewName;
        public int Health => health;
        public int MaxHealth => maxHealth;
        public bool IsIncapacitated => health <= 0;
        public bool CanAct => isActiveAndEnabled && !IsIncapacitated;
        public bool InFire { get; private set; }
        private float pendingFireDamage;
        public float MoveSpeed => moveSpeed;
        public float GunnerySpeed => gunnerySpeed;
        public float RepairSpeed => repairSpeed;
        public float FirefightingSpeed => firefightingSpeed;
        public CrewState State { get; private set; }
        public CrewOrder Order { get; private set; }
        public CrewTask? Task { get; private set; }
        public Vector3 Destination { get; private set; }
        private float routeLength;
        public float MoveProgress => routeLength > 0
            ? Mathf.Clamp01(1 - Vector3.Distance(transform.position, Destination) / routeLength) : 0f;
        public float WorkProgress { get; private set; }
        public InteractableStation Station { get; private set; }
        public CrewMember Patient { get; private set; }
        public CrewMember Medic { get; private set; }
        private float workRate;

        private void Awake()
        {
            health = Mathf.Clamp(health, 0, maxHealth);
            if (IsIncapacitated) CancelOrder();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsIncapacitated) return;
            health = Mathf.Max(0, health - amount);
            if (!IsIncapacitated) return;
            InFire = false;
            CancelOrder();
        }

        internal void ApplyFireExposure(bool exposed, float damage)
        {
            InFire = exposed && CanAct;
            if (!InFire) return;
            // Preserve partial damage across frames and brief exits from the flames.
            pendingFireDamage += damage;
            int whole = Mathf.FloorToInt(pendingFireDamage);
            pendingFireDamage -= whole;
            TakeDamage(whole);
        }

        public void MoveTo(Vector3 point)
        {
            if (!CanAct) return;
            CancelOrder();
            SetDestination(point);
            Order = CrewOrder.Move;
        }

        private void SetDestination(Vector3 point)
        {
            Destination = point;
            routeLength = Vector3.Distance(transform.position, point);
        }

        public void AssignWork(CrewTask task, Vector3 station, float baseSeconds)
        {
            if (!CanAct || task == CrewTask.Treat) return;
            CancelOrder();
            SetDestination(station);
            BeginTask(task, baseSeconds);
        }

        public bool TryTreat(CrewMember patient)
        {
            if (!CanAct || !patient || patient == this || !patient.isActiveAndEnabled ||
                patient.Health >= patient.MaxHealth || patient.Medic && patient.Medic != this ||
                patient.GetComponentInParent<ShipController>() != GetComponentInParent<ShipController>())
                return false;
            if (Patient == patient) return true;

            // Prevent a loop of rescuers following one another.
            for (var next = patient; next; next = next.Patient)
                if (next == this) return false;

            CancelOrder();
            Patient = patient;
            patient.Medic = this;
            SetDestination(ApproachPoint());
            BeginTask(CrewTask.Treat, treatmentSeconds);
            return true;
        }

        private Vector3 ApproachPoint()
        {
            Vector3 position = Patient.transform.position;
            return position + Vector3.ClampMagnitude(transform.position - position, TreatmentRange);
        }

        private void ReleasePatient()
        {
            if (Patient && Patient.Medic == this) Patient.Medic = null;
            Patient = null;
        }

        internal void BindStation(InteractableStation station)
        {
            Station = station;
            SetDestination(station.InteractionPoint.position);
            BeginTask(station.RequiredTask, station.CycleSeconds);
        }

        private void BeginTask(CrewTask task, float baseSeconds)
        {
            WorkProgress = 0f;
            Order = CrewOrder.Work;
            Task = task;
            float speed = task switch
            {
                CrewTask.Gunnery => gunnerySpeed,
                CrewTask.Repair => repairSpeed,
                CrewTask.Firefighting => firefightingSpeed,
                _ => 1f
            };
            workRate = speed / Mathf.Max(0.01f, baseSeconds);
        }

        public void CancelOrder()
        {
            ReleasePatient();
            if (Station) Station.Release(this);
            Station = null;
            State = IsIncapacitated ? CrewState.Incapacitated : CrewState.Idle;
            Order = CrewOrder.None;
            Task = null;
            Destination = transform.position;
            routeLength = 0;
            WorkProgress = 0f;
        }

        private void OnDisable()
        {
            if (Medic) Medic.CancelOrder();
            CancelOrder();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Order == CrewOrder.None || Time.timeScale == 0f || dt <= 0f)
                return;

            if (Task == CrewTask.Treat)
            {
                if (!Patient || Patient.Medic != this || Patient.Health >= Patient.MaxHealth)
                {
                    CancelOrder();
                    return;
                }
                // Follow a mobile patient without advancing treatment outside reach.
                var approach = ApproachPoint();
                if ((approach - Destination).sqrMagnitude > .000001f)
                    SetDestination(approach);
                if ((Destination - transform.position).sqrMagnitude < .000001f)
                    Destination = transform.position;
            }

            Vector3 offset = Destination - transform.position;
            float distance = offset.magnitude;
            if (distance > 0f)
            {
                State = CrewState.Moving;
                Vector3 facing = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (facing.sqrMagnitude > 0.000001f)
                    transform.rotation = Quaternion.LookRotation(facing);
                transform.position = Vector3.MoveTowards(transform.position, Destination, moveSpeed * dt);
                if (moveSpeed * dt < distance)
                    return;

                dt -= distance / moveSpeed;
            }

            if (Order == CrewOrder.Work)
            {
                State = CrewState.Working;
                if (Patient)
                {
                    var facing = Vector3.ProjectOnPlane(Patient.transform.position - transform.position, Vector3.up);
                    if (facing.sqrMagnitude > .000001f) transform.rotation = Quaternion.LookRotation(facing);
                }
                WorkProgress = Mathf.Clamp01(WorkProgress + dt * workRate);
                if (WorkProgress < 1f)
                    return;
                if (Patient)
                {
                    bool revive = Patient.IsIncapacitated;
                    Patient.health = Patient.maxHealth;
                    Patient.pendingFireDamage = 0;
                    if (revive) Patient.State = CrewState.Idle;
                    ReleasePatient();
                }
                if (Station)
                {
                    var station = Station;
                    if (!station.TryCompleteCycle(Task.Value)) return;
                    if (Station != station) return;
                    if (station.ShouldRepeat(Task.Value))
                    {
                        BindStation(station);
                        return;
                    }
                    station.Release(this);
                    Station = null;
                }
            }

            State = CrewState.Idle;
            Order = CrewOrder.None;
            Task = null;
        }
    }
}
