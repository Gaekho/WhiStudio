using UnityEngine;
using UnityEngine.InputSystem;
using WhiStudio.Ship;
using WhiStudio.Combat;
using WhiStudio.Core;
using WhiStudio.Crew;

namespace WhiStudio.UI
{
    [RequireComponent(typeof(CrewSelectionManager))]
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] private ShipController friendly, enemy;
        [SerializeField] private CannonStation cannon;
        private CrewSelectionManager selection;
        private CrewMember[] crew;
        private RenderTexture[] portraits;
        private GUIStyle style;
        private static readonly Color Panel = new(.035f,.075f,.105f,.97f);
        private static readonly Color Tile = new(.085f,.145f,.18f);
        private static readonly Color Hover = new(.14f,.25f,.29f);
        private static readonly Color Mint = new(.32f,.91f,.78f);
        private static readonly Color Coral = new(1,.43f,.32f);
        private static readonly Color Gold = new(1,.8f,.39f);
        private static readonly Color Muted = new(.68f,.78f,.81f);
        private static readonly string[] Actions = { "Move", "Man cannon", "Repair", "Extinguish", "Helm / Sail" };
        private static readonly TargetMode[] Modes = { TargetMode.Move, TargetMode.Cannon, TargetMode.Repair,
            TargetMode.Extinguish, TargetMode.Operate };
        private float Scale => Mathf.Min(Screen.width / 1360f, Screen.height / 800f);
        private float Width => Screen.width / Scale;
        private float Height => Screen.height / Scale;
        private Rect Roster => new(16, 94, 246, 42 + crew.Length * 88);
        private Rect Commands => new(16, Height - 230, 246, 214);
        private Rect PauseBadge => new(Width / 2 - 75, 10, 150, 33);
        private Rect Card(int i) => new(24, 129 + i * 88, 230, 82);
        private Rect Button(int i) => new(26 + (i % 2) * 116, Commands.y + 42 + i / 2 * 43,
            i == Modes.Length - 1 ? 226 : 110, 37);
        private Vector2 ToGui(Vector2 p) => new Vector2(p.x, Screen.height - p.y) / Scale;

        private void Awake()
        {
            selection = GetComponent<CrewSelectionManager>();
            crew = friendly.GetComponentsInChildren<CrewMember>();
            portraits = new RenderTexture[crew.Length];
        }

        private void Start()
        {
            // Capture the actual outfits once, before the crew starts moving.
            var camera = new GameObject("Crew headshots").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = .345f;
            var fill = camera.gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 3f;
            fill.intensity = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.farClipPlane = 3f;
            for (int i = 0; i < crew.Length; i++)
            {
                Transform actor = crew[i].transform;
                Vector3 face = actor.position + Vector3.up * 1.68f;
                camera.transform.position = face + actor.forward * 2f + actor.right * .46f + Vector3.up * .11f;
                camera.transform.LookAt(face);
                camera.backgroundColor = Color.Lerp(Tile, new Color(.25f,.43f,.45f), .6f);
                portraits[i] = new RenderTexture(192,192,24);
                camera.targetTexture = portraits[i];
                camera.Render();
            }
            camera.targetTexture = null;
            fill.enabled = false;
            Destroy(camera.gameObject);
        }

        private void OnDestroy()
        {
            if (portraits == null) return;
            foreach (var image in portraits)
                if (image) Destroy(image);
        }

        // The controller queries the same layout before any world raycast.
        public bool HandlePointer(Vector2 screenPoint, bool left)
        {
            Vector2 p = ToGui(screenPoint);
            if (p.y <= 78)
            {
                if (left && PauseBadge.Contains(p)) TacticalPauseManager.Instance.TogglePause();
                return true;
            }
            if (Roster.Contains(p))
            {
                for (int i = 0; i < crew.Length; i++)
                {
                    if (!Card(i).Contains(p)) continue;
                    if (left) selection.SelectCrew(crew[i]);
                    else if (selection.CanCommand) selection.SelectedCrew.TryTreat(crew[i]);
                    break;
                }
                return true;
            }
            if (!Commands.Contains(p)) return false;
            if (left)
                for (int i = 0; i < Modes.Length; i++)
                    if (Button(i).Contains(p))
                        selection.BeginTargeting(selection.Mode == Modes[i] ? TargetMode.None : Modes[i]);
            return true;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !friendly || !enemy) return;
            style ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), clipping = TextClipping.Clip };
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            Vector2 mouse = Mouse.current == null ? Vector2.negativeInfinity : ToGui(Mouse.current.position.ReadValue());
            DrawHeader(mouse);
            Fill(Roster, Panel);
            Label(new Rect(28,99,220,26), "CREW    /    " + crew.Length, 13, Muted);
            for (int i = 0; i < crew.Length; i++) DrawCrew(i, mouse);
            DrawCommands(mouse);
            GUI.matrix = original;
        }

        private void DrawHeader(Vector2 mouse)
        {
            Fill(new Rect(0,0,Width,78),Panel);
            DrawShip(friendly, "YOUR SHIP", 24, Mint);
            DrawShip(enemy, "ENEMY SHIP", Width - 424, Coral);
            bool paused = TacticalPauseManager.Instance && TacticalPauseManager.Instance.IsPaused;
            Fill(PauseBadge, paused ? Gold : PauseBadge.Contains(mouse) ? Hover : Tile);
            Label(PauseBadge, paused ? "II   PAUSED" : "LIVE    /    SPACE", 16, paused ? Panel : Mint, TextAnchor.MiddleCenter);
            string status = !friendly.IsAlive ? "SHIP LOST" : !enemy.IsAlive ? "ENEMY DEFEATED" :
                selection.AimingCannon ? "Click enemy deck to aim   /   Esc to cancel" :
                !cannon.HasTarget ? "Click your cannon to aim" :
                cannon.IsOnFire ? "Cannon on fire" : cannon.IsDamaged ? "Repair cannon" :
                !cannon.AssignedCrew ? "Assign a gunner" : $"Reload   {cannon.LoadProgress:P0}";
            Label(new Rect(Width/2-195,45,390,25), status, 14, selection.AimingCannon ? Gold : Muted, TextAnchor.MiddleCenter);
        }

        private void DrawShip(ShipController ship, string title, float x, Color accent)
        {
            var stats = ship.Stats;
            Label(new Rect(x,6,190,25), title, 16, accent);
            Label(new Rect(x+200,6,200,25), $"{stats.CurrentHealth} / {stats.MaxHealth}", 16, Color.white, TextAnchor.MiddleRight);
            Meter(new Rect(x,34,400,12),stats.HealthRatio,Time.time-ship.LastHitTime < .2f ? Color.white : accent);
            float tick = x + stats.BoardingThresholdRatio * 400;
            Fill(new Rect(tick-1.5f,30,3,21),Gold);
            Label(new Rect(Mathf.Clamp(tick-75,x,x+250),51,150,20),$"BOARDING  {stats.BoardingThresholdRatio:P0}",12,Gold,TextAnchor.MiddleCenter);
        }

        private void DrawCrew(int index, Vector2 mouse)
        {
            CrewMember member = crew[index];
            if (!member) return;
            Rect card = Card(index);
            float x = card.x + 82, y = card.y;
            bool selected = member == selection.SelectedCrew;
            Fill(card, selected || card.Contains(mouse) ? Hover : Tile);
            if (selected) Fill(new Rect(card.x,y,4,82),Mint);
            if (portraits[index]) GUI.DrawTexture(new Rect(card.x+8,y+7,68,68),portraits[index]);
            Label(new Rect(x,y+4,90,22),member.CrewName,16,selected ? Mint : Color.white);
            float ratio = (float)member.Health / member.MaxHealth;
            Color healthColor = member.InFire || ratio <= .3f ? Coral : ratio < 1 ? Gold : Mint;
            Label(new Rect(x+82,y+4,56,22),member.Health + " HP",12,healthColor,TextAnchor.MiddleRight);
            Meter(new Rect(x,y+29,138,6),ratio,healthColor);
            string task = member.Task switch
            {
                CrewTask.Gunnery => member.WorkProgress >= 1 ? "Loaded" : "Reload",
                CrewTask.Firefighting => "Extinguish",
                CrewTask.Repair => "Repair",
                CrewTask.AdjustSail => "Sail",
                CrewTask.Steer => "Helm",
                CrewTask.Treat => "Treat",
                _ => "Move"
            };
            string state = member.Order == CrewOrder.None ? "Idle" :
                member.State == CrewState.Idle ? "Queued / " + task :
                member.State == CrewState.Moving ? (member.Task.HasValue ? "To / " + task : "Moving") :
                $"{task}  {member.WorkProgress:P0}";
            if (member.IsIncapacitated) state = "INCAPACITATED";
            else if (member.Order == CrewOrder.None && ratio < 1) state = "Wounded";
            if (member.InFire || member.IsIncapacitated)
            {
                var badge = new Rect(card.x+8,y+55,68,20);
                Fill(badge,Coral);
                Label(badge,member.InFire ? "FIRE" : "DOWN",12,Panel,TextAnchor.MiddleCenter);
            }
            Label(new Rect(x,y+39,144,24),state,13,member.IsIncapacitated ? Coral :
                member.Order == CrewOrder.None ? Muted : Gold);
            float progress = member.State == CrewState.Moving ? member.MoveProgress :
                member.Order == CrewOrder.Work ? member.WorkProgress : 0;
            if (member.Medic)
            {
                var medic = member.Medic;
                bool treating = medic.State == CrewState.Working;
                string care = treating ? $"Care {medic.WorkProgress:P0}" :
                    medic.State == CrewState.Moving ? "Help coming" : "Help queued";
                var strip = new Rect(card.x+8,y+6,68,18);
                Fill(strip,Panel);
                Label(strip,care,10,Mint,TextAnchor.MiddleCenter);
                Meter(new Rect(card.x+8,y+24,68,4),medic.WorkProgress,Mint);
            }
            Meter(new Rect(x,y+66,138,4),progress,member.Patient ? Mint : Gold);
        }

        private void DrawCommands(Vector2 mouse)
        {
            Rect panel = Commands;
            Fill(panel,Panel);
            var member = selection.SelectedCrew;
            Label(new Rect(28,panel.y+6,222,29),member ? "ORDERS   /   " + member.CrewName : "ORDERS",15,Color.white);
            for (int i = 0; i < Modes.Length; i++)
            {
                Rect r = Button(i);
                bool active = selection.Mode == Modes[i];
                bool enabled = selection.CanCommand;
                Fill(r,active ? Gold : enabled && r.Contains(mouse) ? Hover : Tile);
                Label(r,Actions[i],14,active ? Panel : enabled ? Color.white : Color.gray,TextAnchor.MiddleCenter);
            }
            string hint = selection.Mode == TargetMode.None ? (member ?
                member.IsIncapacitated ? "Crew member down" : "Right-click wounded to treat" : "Select a crew member") :
                selection.TargetError ?? "Click target   /   Esc to cancel";
            Label(new Rect(24,panel.y+172,230,34),hint,13,selection.Mode == TargetMode.None ? Muted : Gold,TextAnchor.MiddleCenter);
        }

        private void Label(Rect rect, string value, int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            style.fontSize = size;
            style.fontStyle = FontStyle.Bold;
            style.alignment = alignment;
            style.normal.textColor = color;
            GUI.Label(rect,value,style);
        }

        private static void Meter(Rect rect, float value, Color color)
        {
            Fill(rect,new Color(.02f,.04f,.06f));
            rect.width *= Mathf.Clamp01(value);
            if (rect.width > 0) Fill(rect,color);
        }

        private static void Fill(Rect rect, Color color) =>
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
    }
}
