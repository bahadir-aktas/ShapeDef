// Yalnız deneme sahnesi için: oynarken hızı canlı değiştirir, ekranda yazar.
// F1 = 2,0 m/s (yürüme) · F2 = 3,5 m/s (ara) · F3 = 5,0 m/s (koşar adım).
using UnityEngine;
using UnityEngine.InputSystem;

namespace Oyun.Karakter
{
    [RequireComponent(typeof(KarakterHareket))]
    public class DenemeAraci : MonoBehaviour
    {
        KarakterHareket kh;
        GUIStyle stil;

        void Awake() => kh = GetComponent<KarakterHareket>();

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) kh.Degerler.Hiz = 2.0f;
            if (k.f2Key.wasPressedThisFrame) kh.Degerler.Hiz = 3.5f;
            if (k.f3Key.wasPressedThisFrame) kh.Degerler.Hiz = 5.0f;
            if (k.f5Key.wasPressedThisFrame) kh.Degerler.HavaKazanci = !kh.Degerler.HavaKazanci;   // hava kazancı aç / kapat (karşılaştırma için)
        }

        void OnGUI()
        {
            // deneme yazısı alt ortada, küçük (üstte dalga / üs / öldürme akışıyla çakışmasın)
            if (Event.current.type != EventType.Repaint) return;
            string metin = $"Hız {kh.Degerler.Hiz:0.0} m/s (şu an {kh.YatayHiz:0.0}) [F1 2 · F2 3,5 · F3 5] · Bhop {(kh.Degerler.HavaKazanci ? "AÇIK" : "KAPALI")} [F5] · Arayüz [F7]";
            float w = Screen.width, h = Screen.height, u = Oyun.Arayuz.Hud.U;
            Oyun.Arayuz.Hud.Yazi(new Rect(0, h - 34 * u, w, 28 * u), metin, 18, new Color(1f, 0.92f, 0.4f, 0.85f), TextAnchor.MiddleCenter);
        }
    }
}
