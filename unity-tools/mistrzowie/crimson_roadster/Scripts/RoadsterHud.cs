using UnityEngine;

namespace Crimson
{
    /// <summary>Small read-out for the demo scene. F1 shows and hides the key list.</summary>
    public class RoadsterHud : MonoBehaviour
    {
        public RoadsterController car; public bool help = true; GUIStyle big, small, box;
        const string Keys = "W / S  gaz / hamulec i wsteczny\nA / D  skręt      Spacja  ręczny\nE / Q  bieg w górę / w dół\nG  automat / manual\nI  silnik start / stop\nH  maska      1 / 2  drzwi\nL  światła      Z / X / J  kierunki / awaryjne\nB  klakson      C  kamera\nPrawy przycisk myszy  rozglądanie\nR  postaw auto na koła\nF1  ukryj pomoc";

        void Update() { if (car && car.input && car.input.ToggleHelp) help = !help; }

        void OnGUI()
        {
            if (!car) return; float s = Mathf.Max(0.6f, Screen.height / 1080f); GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); float w = Screen.width / s, h = Screen.height / s;
            if (big == null) { big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight }; small = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.LowerRight }; box = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.UpperLeft, padding = new RectOffset(18, 18, 14, 14) }; }
            string g = car.Gear < 0 ? "R" : car.Gear == 0 ? "N" : car.Gear.ToString();
            GUI.Label(new Rect(w - 460, h - 190, 420, 90), Mathf.RoundToInt(car.SpeedKmh) + " km/h", big);
            GUI.Label(new Rect(w - 460, h - 105, 420, 40), "Bieg " + g + (car.automatic ? "  automat" : "  manual") + "     " + Mathf.RoundToInt(car.Rpm / 50f) * 50 + " obr/min", small);
            var r = new Rect(w - 460, h - 58, 420, 12); var c = GUI.color; GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(r, Texture2D.whiteTexture); r.width *= Mathf.Clamp01(car.Rpm / 8000f); GUI.color = car.Rpm > car.redlineRpm - 300 ? new Color(0.9f, 0.1f, 0.05f) : new Color(0.95f, 0.9f, 0.8f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = c;
            if (help) GUI.Box(new Rect(28, 28, 470, 320), Keys, box);
        }
    }
}
