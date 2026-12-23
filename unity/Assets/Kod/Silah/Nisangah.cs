// Ekran ortası nişangâh (3. şahısta nişan = 2B nişangâh)
// + basit cephane göstergesi (şarjör / yedek, doldurma çubuğu). Nişan dışında küçük nokta.
using UnityEngine;

namespace Oyun.Silah
{
    [RequireComponent(typeof(SilahKullanimi))]
    public class Nisangah : MonoBehaviour
    {
        public Texture2D Doku;
        [Tooltip("Nişan alınca nişangâh boyu (ekran yüksekliğinin oranı)")] public float NisanBoyu = 0.09f;
        [Tooltip("Nişan dışında nokta boyu (piksel)")] public float Nokta = 4f;

        SilahKullanimi s; GUIStyle yazi;

        void Awake() { s = GetComponent<SilahKullanimi>(); }

        void OnGUI()
        {
            if (s == null || s.Cekirdek == null) return;
            float cx = Screen.width / 2f, cy = Screen.height / 2f;
            if (s.Nisanda && Doku != null)
            {
                float b = Screen.height * NisanBoyu;
                GUI.DrawTexture(new Rect(cx - b / 2f, cy - b / 2f, b, b), Doku);
            }
            else if (!s.Kosuyor)
            {
                var eski = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.85f);
                GUI.DrawTexture(new Rect(cx - Nokta / 2f, cy - Nokta / 2f, Nokta, Nokta), Texture2D.whiteTexture);
                GUI.color = eski;
            }
            var c = s.Cekirdek;
            string metin = c.Dolduruyor ? $"doldur… {Mathf.RoundToInt(c.DoldurmaIlerleme * 100)}%" : $"{c.Sarjordaki} / {c.Yedekte}";
            if (Event.current.type == EventType.Repaint) { if (s.enabled) Oyun.Arayuz.Hud.Cephane(metin); else Oyun.Arayuz.Hud.SilahAdi("KATANA", "[2] tabanca"); }   // katana elindeyken cephane yok
        }
    }
}
