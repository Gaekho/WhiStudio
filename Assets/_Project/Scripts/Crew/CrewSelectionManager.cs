using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WhiStudio.Ship;
using WhiStudio.Combat;
using WhiStudio.UI;

namespace WhiStudio.Crew
{
    public enum TargetMode { None, Move, Cannon, Repair, Extinguish, Operate }

    [DefaultExecutionOrder(-50)]
    public sealed class CrewSelectionManager : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        public CannonStation AimingCannon { get; private set; }
        [SerializeField] private Material selectionMaterial;
        [SerializeField] private Material routeMaterial;
        public CrewMember SelectedCrew { get; private set; }
        public bool CanCommand => SelectedCrew && SelectedCrew.CanAct;
        public TargetMode Mode { get; private set; }
        public string TargetError { get; private set; }
        private BattleHud hud;

        private LineRenderer ring, path, target;
        private static readonly Vector3 Lift = Vector3.up * 0.035f;

        private void Awake()
        {
            hud = GetComponent<BattleHud>();
            ring = CreateLine("Selection", selectionMaterial, 0.065f, 0.61f);
            path = CreateLine("Route", routeMaterial, 0.045f);
            target = CreateLine("Destination", routeMaterial, 0.055f, 0.23f);
        }

        private LineRenderer CreateLine(string label, Material material, float width, float radius = 0f)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.enabled = false;
            line.useWorldSpace = radius == 0f;
            line.loop = radius > 0f;
            line.positionCount = line.loop ? 48 : 2;
            if (line.loop)
            {
                for (int i = 0; i < line.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2 / line.positionCount;
                    line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
                }
            }
            return line;
        }

        public void SelectCrew(CrewMember crew)
        {
            SelectedCrew = crew;
            BeginTargeting(TargetMode.None);
        }

        public void BeginTargeting(TargetMode mode)
        {
            AimingCannon = null;
            Mode = CanCommand ? mode : TargetMode.None;
            TargetError = null;
        }

        private void Update()
        {
            if (!CanCommand && Mode != TargetMode.None)
                BeginTargeting(TargetMode.None);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                BeginTargeting(TargetMode.None);
            var mouse = Mouse.current;
            if (mouse == null || EventSystem.current?.IsPointerOverGameObject() == true)
                return;
            bool select = mouse.leftButton.wasPressedThisFrame;
            if (!select && !mouse.rightButton.wasPressedThisFrame)
                return;
            if (!select && (Mode != TargetMode.None || AimingCannon))
            {
                BeginTargeting(TargetMode.None);
                return;
            }
            Vector2 pointer = mouse.position.ReadValue();
            if (hud && hud.isActiveAndEnabled && hud.HandlePointer(pointer, select)) return;
            Camera cam = viewCamera ? viewCamera : Camera.main;
            if (!cam) return;

            Ray ray = cam.ScreenPointToRay(pointer);
            bool hitSomething = Physics.Raycast(ray, out var hit, cam.farClipPlane,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var ship = hitSomething ? hit.collider.GetComponentInParent<ShipController>() : null;
            if (ship && ship.Side == ShipSide.Enemy)
            {
                if (select && AimingCannon && ship.TryGetDeckPoint(ray, out var point) &&
                    AimingCannon.TryAim(ship, point))
                    AimingCannon = null;
                else if (Mode != TargetMode.None) TargetError = "Choose an allied target";
                return;
            }
            if (Mode != TargetMode.None)
            {
                if (hitSomething && IssueOrder(hit, Mode)) BeginTargeting(TargetMode.None);
                else TargetError = "Invalid target or station busy";
                return;
            }
            var crew = hitSomething ? hit.collider.GetComponentInParent<CrewMember>() : null;
            var gun = hitSomething ? hit.collider.GetComponentInParent<CannonStation>() : null;
            if (select && gun && ship && ship.Side == ShipSide.Friendly)
                AimingCannon = gun;
            else if (select)
                SelectCrew(crew);
            else if (crew && CanCommand) SelectedCrew.TryTreat(crew);
            else if (hitSomething) IssueOrder(hit, TargetMode.None);
        }

        private bool IssueOrder(RaycastHit hit, TargetMode mode)
        {
            if (!CanCommand) return false;
            var station = hit.collider.GetComponentInParent<InteractableStation>();
            if (station)
            {
                bool valid = mode switch
                {
                    TargetMode.None => true,
                    TargetMode.Cannon => station.RequiredTask == CrewTask.Gunnery,
                    TargetMode.Repair => station.RequiredTask == CrewTask.Repair,
                    TargetMode.Extinguish => station.RequiredTask == CrewTask.Firefighting,
                    TargetMode.Operate => station.RequiredTask is CrewTask.Steer or CrewTask.AdjustSail,
                    _ => false
                };
                return valid && station.TryAssign(SelectedCrew);
            }
            if (mode != TargetMode.None && mode != TargetMode.Move) return false;
            if (hit.collider.gameObject.layer != LayerMask.NameToLayer("Ground")) return false;
            SelectedCrew.MoveTo(hit.point);
            return true;
        }

        private void OnDisable()
        {
            SelectCrew(null);
            ring.enabled = path.enabled = target.enabled = false;
        }

        private void LateUpdate()
        {
            bool visible = SelectedCrew && SelectedCrew.isActiveAndEnabled;
            ring.enabled = visible;
            bool showRoute = visible && SelectedCrew.Order != CrewOrder.None &&
                SelectedCrew.transform.position != SelectedCrew.Destination;
            path.enabled = target.enabled = showRoute;
            if (!visible) return;
            ring.transform.position = SelectedCrew.transform.position + Lift;
            if (!showRoute) return;
            target.transform.position = SelectedCrew.Destination + Lift;
            path.SetPosition(0, ring.transform.position);
            path.SetPosition(1, target.transform.position);
        }
    }
}
