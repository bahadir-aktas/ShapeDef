// Tab basılı tutulunca skor tablosu; kazanınca / üs düşünce
// aynı tablo "SONUÇ" başlığıyla. Üstte dalga · süre · üs · para; satır: ad · kurt · tavuk · kafa · isabet · hasar · ölüm · para.
// Çok oyunculuda satırlar oyuncu listesinden gelir (şimdi 1 satır). Tema: Hud.
using UnityEngine;
using UnityEngine.InputSystem;
using Oyun.Savas;
using Oyun.Dalga;

namespace Oyun.Arayuz
{
    public class SkorTablosu : MonoBehaviour
    {
        public static readonly string[] Basliklar = { "OYUNCU", "KURT", "TAVUK", "KAFA", "İSABET", "HASAR", "ÖLÜM", "PARA" };
        static readonly float[] Genislik = { 0.26f, 0.09f, 0.09f, 0.09f, 0.11f, 0.12f, 0.09f, 0.15f };

        public static string[] Degerler(string ad, OyuncuIstatistik s, Cuzdan c) => new[]
        {
            ad, s.OldurmeSayisi("temel_kurt").ToString(), s.OldurmeSayisi("tavuk").ToString(), s.KafaVurusu.ToString(),
            "%" + Mathf.RoundToInt(s.IsabetYuzdesi), Mathf.RoundToInt(s.VerilenHasar).ToString(), s.OlumSayisi.ToString(), c.ToplamKazanc.ToString(),
        };
        public static string Sure(float sn) { int t = Mathf.FloorToInt(sn); return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

        OyuncuSkoru skor; DalgaYoneticisi dalga; KorunanNesne us; float baslangic;
        public bool Acik { get; private set; }
        [Tooltip("Görsel kayıt / deneme: Tab basılı gibi")] public bool Zorla;
        public bool SonucMu => (dalga != null && dalga.Cekirdek != null && dalga.Cekirdek.Evre == DalgaEvresi.Kazanildi) || (us != null && us.Dustu);

        void Start() { skor = FindFirstObjectByType<OyuncuSkoru>(); dalga = FindFirstObjectByType<DalgaYoneticisi>(); us = FindFirstObjectByType<KorunanNesne>(); baslangic = Time.time; }
        float bitis = -1f;
        void Update()
        {
            var k = Keyboard.current;
            Acik = Zorla || (k != null && k.tabKey.isPressed) || SonucMu;
            if (SonucMu && bitis < 0f) bitis = Time.time;
        }

        void OnGUI()
        {
            if (!Acik || skor == null || Event.current.type != EventType.Repaint) return;
            var T = Hud.T; float w = Screen.width, h = Screen.height, u = Hud.U;
            float pw = Mathf.Min(w - 80 * u, 1320 * u), ph = 380 * u, px = (w - pw) / 2f, py = h * 0.26f;
            Hud.Kutu(new Rect(px, py, pw, ph), 1f, new Color(0.04f, 0.04f, 0.06f, 0.92f), true);
            Hud.Cizgi(new Rect(px, py, pw, 3 * u), T.Vurgu);
            string baslik = !SonucMu ? "SKOR TABLOSU" : (us != null && us.Dustu ? "SONUÇ — ÜS DÜŞTÜ" : "SONUÇ — KAZANDIN");
            Hud.Yazi(new Rect(px + 28 * u, py + 14 * u, pw * 0.5f, 48 * u), baslik, 36, SonucMu && us != null && us.Dustu ? T.Tehlike : T.Vurgu);
            var c = dalga != null ? dalga.Cekirdek : null;
            string ust = (c != null ? "Dalga " + c.DalgaNo + " / " + c.DalgaSayisi : "") + "    Süre " + Sure((bitis > 0f ? bitis : Time.time) - baslangic)
                         + (us != null ? "    Üs " + Mathf.CeilToInt(us.Can.Can) + " / " + Mathf.RoundToInt(us.Can.EnCok) : "") + "    Para " + skor.Cuzdan.Para;
            Hud.Yazi(new Rect(px, py + 14 * u, pw - 28 * u, 48 * u), ust, 24, T.Ikincil, TextAnchor.MiddleRight);
            float y = py + 92 * u, x0 = px + 28 * u, iw = pw - 56 * u;
            void Satir(string[] d, Color renk, float boyut, bool kalin)
            {
                float x = x0;
                for (int i = 0; i < d.Length; i++)
                {
                    float cw = iw * Genislik[i];
                    Hud.Yazi(new Rect(x, y, cw, 40 * u), d[i], boyut, renk, i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, 1f, kalin);
                    x += cw;
                }
                y += 50 * u;
            }
            Satir(Basliklar, T.Ikincil, 20, true);
            Hud.Cizgi(new Rect(x0, y - 8 * u, iw, 2 * u), T.Vurgu, 0.5f);
            Hud.Cizgi(new Rect(x0 - 8 * u, y - 4 * u, iw + 16 * u, 48 * u), Color.white, 0.06f);
            Satir(Degerler(skor.Ad, skor.Istatistik, skor.Cuzdan), T.Metin, 28, true);
            Hud.Yazi(new Rect(px, py + ph - 52 * u, pw, 36 * u), SonucMu ? "birkaç saniye sonra baştan başlar" : "Tab bırakınca kapanır", 18, T.Ikincil, TextAnchor.MiddleCenter, 0.8f, false);
        }
    }
}
