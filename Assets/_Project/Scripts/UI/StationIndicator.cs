using UnityEngine;
using WhiStudio.Ship;
using WhiStudio.Crew;
using WhiStudio.Combat;

namespace WhiStudio.UI
{
    [RequireComponent(typeof(InteractableStation))]
    public sealed class StationIndicator : MonoBehaviour
    {
        private InteractableStation station;
        private GUIStyle label;
        private void Awake() => station = GetComponent<InteractableStation>();

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !station.isActiveAndEnabled) return;
            var camera = Camera.main;
            if (!camera) return;
            var point = camera.WorldToScreenPoint(transform.position);
            if (point.z <= 0) return;

            var crew = station.AssignedCrew;
            string title = station.Type switch
            {
                StationType.HullDamage => "Hull",
                StationType.Fire => "Deck",
                StationType.Cannon when station is CannonStation gun => "Cannon  " + gun.ShotsFired,
                _ => station.Type.ToString()
            };
            Color accent = new Color(.2f, .94f, .8f);
            if (station.IsOnFire)
            {
                title += "  FIRE x" + station.FireLevel;
                accent = new Color(1f, .36f, .14f);
            }
            else if (station.IsDamaged)
            {
                title += "  HP " + station.Durability;
                accent = new Color(1f, .76f, .22f);
            }
            else if (!station.HasWork) return;

            float scale = Mathf.Clamp(Screen.height / 1320f, .45f, 1.6f);
            float width = 148 * scale;
            float height = (crew ? 49 : 26) * scale;
            float x = Mathf.Clamp(point.x - width / 2, 0, Screen.width - width);
            float y = Mathf.Clamp(Screen.height - point.y - Screen.height * .055f - height, 0, Screen.height - height);
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.RoundToInt(13 * scale);
            Fill(new Rect(x,y,width,height), new Color(.035f,.08f,.12f,.94f));
            label.normal.textColor = accent;
            GUI.Label(new Rect(x,y,width,23*scale), title, label);
            if (crew)
            {
                label.normal.textColor = Color.white;
                string status = crew.State == CrewState.Working ? station.WorkProgress.ToString("P0") : "Go";
                GUI.Label(new Rect(x,y+21*scale,width,21*scale), crew.CrewName + "  " + status, label);
            }
            Fill(new Rect(x,y+height-4*scale,width*(crew ? station.WorkProgress : 1),4*scale), accent);
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }
    }
}
