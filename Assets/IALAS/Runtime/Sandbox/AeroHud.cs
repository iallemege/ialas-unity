using UnityEngine;

namespace IALAS
{
    public class AeroHud : MonoBehaviour
    {
        public FixedWingCraft jet;
        public HelicopterCraft helo;
        private GUIStyle _box;
        private GUIStyle _lab;

        private void OnGUI()
        {
            Ensure();
            string s;
            if (jet != null && jet.isActiveAndEnabled)
            {
                s = "IALAS jet  src=" + jet.LastSrc
                    + "\nV=" + jet.LastVt.ToString("F0")
                    + "  a=" + jet.LastAlpha.ToString("F1")
                    + "  b=" + jet.LastBeta.ToString("F1")
                    + "\nCL=" + jet.LastCL.ToString("F2")
                    + "  CD=" + jet.LastCD.ToString("F3")
                    + "  Nz=" + jet.LastNz.ToString("F1")
                    + "\nthrottle " + (jet.throttle * 100f).ToString("F0")
                    + "%  gear " + (jet.gearDown ? "down" : "up")
                    + (jet.Wow ? "  WOW" : "")
                    + "\nWASD pitch/roll  QE yaw  Shift/Ctrl throttle"
                    + "\nRMB+mouse stick  G gear  B brake  1/2/3 flap  Tab helo";
            }
            else if (helo != null && helo.isActiveAndEnabled)
            {
                s = "IALAS helo  BEMT"
                    + "\nT=" + helo.LastThrust.ToString("F0")
                    + " N  mu=" + helo.LastMu.ToString("F2")
                    + "  VRS=" + helo.LastVrs.ToString("F2")
                    + "\nralt=" + helo.RadarAlt.ToString("F1")
                    + "\nShift/Ctrl collective  WASD cyclic  QE pedal  Tab jet";
            }
            else
                s = "IALAS";
            GUI.Box(new Rect(12f, 12f, 420f, 118f), "", _box);
            GUI.Label(new Rect(20f, 18f, 404f, 108f), s, _lab);
        }

        private void Ensure()
        {
            if (_box != null)
                return;
            _box = new GUIStyle(GUI.skin.box);
            Texture2D t = new Texture2D(1, 1);
            t.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.08f, 0.72f));
            t.Apply();
            _box.normal.background = t;
            _lab = new GUIStyle(GUI.skin.label);
            _lab.fontSize = 13;
            _lab.normal.textColor = new Color(0.85f, 0.95f, 0.90f);
        }
    }
}
