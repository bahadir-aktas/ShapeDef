// Ortak arayüz teması + çizim yardımcıları. Üç tema: A koyu cam + kırmızı (Oxanium) · B sıcak çizgi film (Baloo 2; Fredoka Türkçe ş/ğ/İ
// içermiyor) · C sade askerî (Rajdhani). Bütün ekran yazıları (can, cephane, para, dalga, üs, öldürme akışı, eşya, market) bunu kullanır.
// F7 = sonraki tema (seçim PlayerPrefs'te). İlkeler: yazı zemin / kontur ile okunur, can ve tehlike en belirgin, kenarlarda gruplu.
using UnityEngine;

namespace Oyun.Arayuz
{
    public enum TemaTuru { A, B, C }

    public class Tema
    {
        public string Ad; public Font Yazi;
        public Color Zemin, Cerceve, Metin, Ikincil, Vurgu, Tehlike, Para, Iyi, Us, BarBos;
        public bool ZeminVar, Cerceveli, Golgeli; public float Kose, CerceveKalin, YaziCarpan = 1f;
    }

    public static class Hud
    {
        public const string AnahtarTema = "arayuz_tema";
        static Tema[] temalar; static Texture2D beyaz; static TemaTuru? secili;

        public static TemaTuru Secili { get { secili ??= (TemaTuru)Mathf.Clamp(PlayerPrefs.GetInt(AnahtarTema, 0), 0, 2); return secili.Value; } }
        public static void Sec(TemaTuru t) { secili = t; PlayerPrefs.SetInt(AnahtarTema, (int)t); }
        public static void Sonraki() => Sec((TemaTuru)(((int)Secili + 1) % 3));
        public static Tema T => Tema(Secili);
        public static float U => Screen.height / 1080f;
        public static Texture2D Beyaz { get { if (beyaz == null) { beyaz = new Texture2D(1, 1); beyaz.SetPixel(0, 0, Color.white); beyaz.Apply(); } return beyaz; } }

        static Color R(string h, float a = 1f) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }

        public static Tema Tema(TemaTuru t)
        {
            if (temalar == null || temalar[0].Yazi == null)
            {
                temalar = new[]
                {
                    new Tema { Ad = "A — koyu cam + kırmızı", Yazi = Resources.Load<Font>("Yazitipleri/Oxanium"),
                        Zemin = R("#0a0a0e", 0.68f), Cerceve = R("#ff3b3b", 0.55f), Metin = Color.white, Ikincil = R("#ff8a8a"), Vurgu = R("#ff3b3b"),
                        Tehlike = R("#ff5c5c"), Para = R("#ffd166"), Iyi = R("#7dff8a"), Us = R("#4cc3ff"), BarBos = R("#000000", 0.6f),
                        ZeminVar = true, Cerceveli = false, Golgeli = true, Kose = 2f, CerceveKalin = 0f },
                    new Tema { Ad = "B — sıcak çizgi film", Yazi = Resources.Load<Font>("Yazitipleri/Baloo2"),
                        Zemin = R("#fff8e7"), Cerceve = R("#3b2a1a"), Metin = R("#3b2a1a"), Ikincil = R("#8a6b4a"), Vurgu = R("#ffd34d"),
                        Tehlike = R("#c0392b"), Para = R("#b9770e"), Iyi = R("#3f9a3d"), Us = R("#5aa9e6"), BarBos = R("#e9d8b8"),
                        ZeminVar = true, Cerceveli = true, Golgeli = false, Kose = 14f, CerceveKalin = 3f, YaziCarpan = 1.05f },
                    new Tema { Ad = "C — sade askerî", Yazi = Resources.Load<Font>("Yazitipleri/Rajdhani"),
                        Zemin = R("#000000", 0.45f), Cerceve = R("#9fe870"), Metin = Color.white, Ikincil = R("#d0d0d0"), Vurgu = R("#9fe870"),
                        Tehlike = R("#ff6b6b"), Para = R("#9fe870"), Iyi = R("#9fe870"), Us = R("#7fc8ff"), BarBos = R("#ffffff", 0.25f),
                        ZeminVar = false, Cerceveli = false, Golgeli = true, Kose = 0f, CerceveKalin = 0f, YaziCarpan = 1.1f },
                };
            }
            return temalar[(int)t];
        }

        // ---------- temel parçalar
        public static GUIStyle Stil(float boyut, TextAnchor hiza = TextAnchor.MiddleLeft, bool kalin = true)
        {
            var s = new GUIStyle(GUI.skin.label) { font = T.Yazi, fontSize = Mathf.Max(10, Mathf.RoundToInt(boyut * U * T.YaziCarpan)), alignment = hiza, fontStyle = kalin ? FontStyle.Bold : FontStyle.Normal, wordWrap = false, clipping = TextClipping.Overflow };
            s.normal.textColor = Color.white;
            return s;
        }
        public static float Genislik(string m, float boyut) => Stil(boyut).CalcSize(new GUIContent(m)).x;

        public static void Kutu(Rect r, float a = 1f, Color? renk = null, bool zorla = false)
        {
            var t = T; if (!t.ZeminVar && !zorla) return;
            var z = renk ?? t.Zemin; z.a *= a; float k = t.Kose * U;
            if (t.Cerceveli)
            {
                var g = t.Cerceve; g.a *= a;
                GUI.DrawTexture(new Rect(r.x, r.y + 4 * U, r.width, r.height), Beyaz, ScaleMode.StretchToFill, true, 0, g, 0, k);   // alt gölge
                GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, z, 0, k);
                GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, g, t.CerceveKalin * U, k);
            }
            else GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, z, 0, k);
        }

        public static void Cizgi(Rect r, Color c, float a = 1f) { c.a *= a; GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, c, 0, 0); }

        public static void Yazi(Rect r, string m, float boyut, Color c, TextAnchor hiza = TextAnchor.MiddleLeft, float a = 1f, bool kalin = true)
        {
            var s = Stil(boyut, hiza, kalin); var eski = GUI.color;
            if (T.Golgeli)
            {
                GUI.color = new Color(0, 0, 0, 0.75f * a);
                float o = Mathf.Max(1f, 2f * U);
                GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), m, s);
                if (Secili == TemaTuru.C) { GUI.Label(new Rect(r.x - o * 0.5f, r.y + o, r.width, r.height), m, s); GUI.Label(new Rect(r.x + o, r.y - o * 0.5f, r.width, r.height), m, s); }
            }
            c.a *= a; GUI.color = c; GUI.Label(r, m, s); GUI.color = eski;
        }

        public static void Cubuk(Rect r, float oran, Color dolu, float a = 1f)
        {
            var t = T; oran = Mathf.Clamp01(oran); float k = t.Kose * U * 0.6f;
            var b = t.BarBos; b.a *= a; dolu.a *= a;
            if (t.Cerceveli)
            {
                GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, b, 0, r.height / 2f);
                if (oran > 0.01f) GUI.DrawTexture(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * oran), r.height), Beyaz, ScaleMode.StretchToFill, true, 0, dolu, 0, r.height / 2f);
                var g = t.Cerceve; g.a *= a; GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, g, t.CerceveKalin * U * 0.7f, r.height / 2f);
            }
            else
            {
                GUI.DrawTexture(r, Beyaz, ScaleMode.StretchToFill, true, 0, b, 0, k);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * oran, r.height), Beyaz, ScaleMode.StretchToFill, true, 0, dolu, 0, k);
            }
        }

        // ---------- bileşik parçalar (1080 birim)
        public static void Can(float can, float enCok)
        {
            float u = U, h = Screen.height; var t = T; float o = Mathf.Clamp01(can / Mathf.Max(1f, enCok));
            var renk = Color.Lerp(t.Tehlike, Secili == TemaTuru.A ? R("#ff3b3b") : t.Iyi, o);
            string sayi = Mathf.CeilToInt(can).ToString();
            switch (Secili)
            {
                case TemaTuru.A:
                    Yazi(new Rect(40 * u, h - 128 * u, 200 * u, 26 * u), "CAN", 20, t.Ikincil);
                    Yazi(new Rect(40 * u, h - 104 * u, 200 * u, 50 * u), sayi, 46, t.Metin);
                    var ar = new Rect(40 * u, h - 54 * u, 440 * u, 20 * u); Kutu(ar); Cubuk(new Rect(ar.x + 3 * u, ar.y + 3 * u, ar.width - 6 * u, ar.height - 6 * u), o, Color.Lerp(R("#6b0a10"), R("#ff3b3b"), o));
                    break;
                case TemaTuru.B:
                    var br = new Rect(36 * u, h - 112 * u, 440 * u, 76 * u); Kutu(br);
                    Yazi(new Rect(br.x + 16 * u, br.y + 4 * u, 300 * u, 38 * u), "Can " + sayi, 32, t.Metin);
                    Cubuk(new Rect(br.x + 16 * u, br.y + 44 * u, br.width - 32 * u, 20 * u), o, renk);
                    break;
                default:
                    Yazi(new Rect(40 * u, h - 112 * u, 300 * u, 60 * u), "+ " + sayi, 56, renk);
                    Cubuk(new Rect(40 * u, h - 46 * u, 320 * u, 6 * u), o, renk);
                    break;
            }
        }

        public static void Cephane(string metin)
        {
            float u = U, w = Screen.width, h = Screen.height; var t = T;
            int ayr = metin.IndexOf('/');
            string ana = ayr > 0 ? metin.Substring(0, ayr).Trim() : metin, yan = ayr > 0 ? "/ " + metin.Substring(ayr + 1).Trim() : "";
            float wy = Genislik(yan, 28), wa = Genislik(ana, 64);
            var r = new Rect(w - 48 * u - wy - wa - 12 * u, h - 112 * u, wa + wy + 12 * u, 76 * u);
            if (Secili == TemaTuru.B) Kutu(new Rect(r.x - 18 * u, r.y, r.width + 36 * u, r.height));
            Yazi(new Rect(r.x, r.y, wa + 4, r.height), ana, 64, t.Metin, TextAnchor.MiddleLeft);
            Yazi(new Rect(r.x + wa + 12 * u, r.y + 10 * u, wy + 4, r.height), yan, 28, t.Ikincil, TextAnchor.MiddleLeft);
        }

        /// Yakın dövüş silahı elindeyken cephane yerine ad (+ diğer silah ipucu).
        public static void SilahAdi(string ad, string ipucu)
        {
            float u = U, w = Screen.width, h = Screen.height; var t = T;
            Yazi(new Rect(w - 548 * u, h - 104 * u, 500 * u, 50 * u), ad, 44, t.Metin, TextAnchor.MiddleRight);
            Yazi(new Rect(w - 548 * u, h - 58 * u, 500 * u, 26 * u), ipucu, 20, t.Ikincil, TextAnchor.MiddleRight);
        }

        public static void Para(int para, string ucan, float ucanA)
        {
            float u = U, w = Screen.width, h = Screen.height; var t = T;
            string m = (Secili == TemaTuru.C ? "$ " : Secili == TemaTuru.A ? "◆ " : "") + para;
            float pw = Genislik(m, 34) + 36 * u; var r = new Rect(w - 48 * u - pw, h - 182 * u, pw, 54 * u);
            if (Secili == TemaTuru.B) Kutu(r, 1f, R("#ffd34d"));
            Yazi(new Rect(r.x, r.y, r.width - 18 * u, r.height), m, 34, Secili == TemaTuru.B ? t.Metin : t.Para, TextAnchor.MiddleRight);
            if (ucanA > 0f) Yazi(new Rect(r.x - 200 * u, r.y - 34 * u - (1f - ucanA) * 40 * u, r.width + 180 * u, 40 * u), ucan, 30, ucan.StartsWith("+") ? t.Iyi : t.Tehlike, TextAnchor.MiddleRight, ucanA);
        }

        public static void Dalga(string ust, string alt)
        {
            float u = U, w = Screen.width; var t = T;
            float bw = Mathf.Max(Genislik(ust, 34), Genislik(alt, 22)) + 60 * u; var r = new Rect((w - bw) / 2f, 14 * u, bw, 78 * u);
            Kutu(r);
            if (Secili == TemaTuru.A) Cizgi(new Rect(r.x, r.yMax - 3 * u, r.width, 3 * u), t.Vurgu);
            Yazi(new Rect(r.x, r.y + 4 * u, r.width, 40 * u), ust, 34, t.Metin, TextAnchor.MiddleCenter);
            Yazi(new Rect(r.x, r.y + 42 * u, r.width, 30 * u), alt, 22, t.Ikincil, TextAnchor.MiddleCenter);
        }

        public static void Us(float can, float enCok, bool vuruluyor)
        {
            float u = U, w = Screen.width; var t = T;
            var r = new Rect((w - 520 * u) / 2f, 104 * u, 520 * u, Secili == TemaTuru.B ? 22 * u : 12 * u);
            if (Secili == TemaTuru.A) Kutu(new Rect(r.x - 3 * u, r.y - 3 * u, r.width + 6 * u, r.height + 6 * u));
            Cubuk(r, can / Mathf.Max(1f, enCok), vuruluyor ? R("#ffd34d") : t.Us);
            Yazi(new Rect(r.x, r.yMax + 2 * u, r.width, 30 * u), "Üs " + Mathf.CeilToInt(can) + " / " + Mathf.RoundToInt(enCok), 20, t.Ikincil, TextAnchor.MiddleCenter);
        }

        /// Öldürme akışı satırı (sağ üst): öldüren – silah simgesi – [kafa] – ölen. y = satır üstü; satır yüksekliğini döndürür.
        public static float AkisSatiri(float y, string oldiren, Texture2D silah, Texture2D kafa, bool kafadan, string kurban, float a)
        {
            float u = U, w = Screen.width; var t = T; float yuk = 42 * u, sh = 26 * u, bos = 10 * u;
            float wAd = Genislik(oldiren, 24), wK = Genislik(kurban, 24);
            float wS = silah != null ? sh * silah.width / Mathf.Max(1f, silah.height) : 0f, wKf = kafadan && kafa != null ? sh + bos * 0.5f : 0f;
            float top = wAd + bos + wS + wKf + bos + wK + 2 * bos; float x = w - 24 * u - top;
            var r = new Rect(x, y, top, yuk - 6 * u);
            if (Secili == TemaTuru.C) { Kutu(r, a, null, true); Cizgi(new Rect(r.x, r.y, 3 * u, r.height), t.Vurgu, a); }
            else Kutu(r, a);
            x += bos;
            Yazi(new Rect(x, y, wAd + 4, r.height), oldiren, 24, t.Metin, TextAnchor.MiddleLeft, a); x += wAd + bos;
            var eski = GUI.color;
            if (silah != null) { GUI.color = Secili == TemaTuru.B ? new Color(0.23f, 0.16f, 0.1f, a) : new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(x, y + (r.height - sh) / 2f, wS, sh), silah, ScaleMode.ScaleToFit); x += wS; }
            if (kafadan && kafa != null) { x += bos * 0.5f; GUI.color = Secili == TemaTuru.B ? new Color(0.85f, 0.45f, 0.1f, a) : new Color(1f, 0.82f, 0.25f, a); GUI.DrawTexture(new Rect(x, y + (r.height - sh) / 2f, sh, sh), kafa, ScaleMode.ScaleToFit); x += sh; }
            GUI.color = eski; x += bos;
            Yazi(new Rect(x, y, wK + 4, r.height), kurban, 24, t.Tehlike, TextAnchor.MiddleLeft, a);
            return yuk;
        }

        /// Şırınga / paket kutuları (canın üstünde) + kısa mesaj.
        public static void Esya(bool siringa, bool paket, int hasarKademe, string mesaj, float mesajA)
        {
            float u = U, h = Screen.height; var t = T;
            float y = h - (Secili == TemaTuru.B ? 214 : 210) * u;
            if (Secili == TemaTuru.C)
            {
                Yazi(new Rect(40 * u, y + 30 * u, 700 * u, 32 * u), "[H] Şırınga " + (siringa ? 1 : 0) + "  ·  [T] Paket " + (paket ? 1 : 0) + (hasarKademe > 0 ? "  ·  Hasar +" + 15 * hasarKademe + "%" : ""), 24, t.Ikincil);
            }
            else
            {
                void Yuva(float x, string tus, string ad, bool var)
                {
                    var r = new Rect(x, y, 84 * u, 70 * u); Kutu(r, var ? 1f : 0.55f);
                    Yazi(new Rect(r.x + 8 * u, r.y + 2 * u, 40 * u, 24 * u), tus, 20, Secili == TemaTuru.A ? t.Ikincil : t.Para, TextAnchor.MiddleLeft, var ? 1f : 0.6f);
                    Yazi(new Rect(r.x, r.y + 34 * u, r.width, 30 * u), ad, 19, t.Metin, TextAnchor.MiddleCenter, var ? 1f : 0.45f);
                }
                Yuva(40 * u, "H", "Şırınga", siringa); Yuva(132 * u, "T", "Paket", paket);
                if (hasarKademe > 0) Yazi(new Rect(228 * u, y + 20 * u, 300 * u, 30 * u), "Hasar +" + 15 * hasarKademe + "%", 22, t.Para);
            }
            if (mesajA > 0f) Yazi(new Rect(40 * u, y - 40 * u, 700 * u, 32 * u), mesaj, 22, t.Iyi, TextAnchor.MiddleLeft, mesajA);
        }

        /// Dalga bitti göstergesi: nişangâhın üstünde büyük yazı, büyükten oturur (olcek),
        /// iki yanında ince çizgi, altında sıradaki dalga. a = saydamlık.
        public static void DalgaBitti(string baslik, string alt, float a, float olcek)
        {
            if (a <= 0f) return;
            float u = U, w = Screen.width, h = Screen.height; var t = T;
            float y = h * 0.30f;
            Cizgi(new Rect(0, y - 70 * u, w, 190 * u), new Color(0, 0, 0, 0.35f), a);   // hafif bant: yazı her zeminde okunur
            Yazi(new Rect(0, y - 60 * u, w, 120 * u), baslik, 84 * olcek, t.Vurgu, TextAnchor.MiddleCenter, a);
            float cw = Genislik(baslik, 84) * 0.5f + 40 * u, cu = 160 * u;   // yazının iki yanında ince çizgi
            Cizgi(new Rect(w / 2f - cw - cu, y, cu, 3 * u), t.Vurgu, a * 0.8f);
            Cizgi(new Rect(w / 2f + cw, y, cu, 3 * u), t.Vurgu, a * 0.8f);
            Yazi(new Rect(0, y + 64 * u, w, 44 * u), alt, 28, t.Metin, TextAnchor.MiddleCenter, a);
        }

        /// Ekran ortasında büyük yazı (Öldün, Üs düştü, Kazandın) — yarı saydam karartmayla.
        public static void BuyukYazi(string m, string alt, Color c, bool karart = true)
        {
            float w = Screen.width, h = Screen.height, u = U;
            if (karart) Cizgi(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.5f));
            Yazi(new Rect(0, h / 2f - 80 * u, w, 100 * u), m, 72, c, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(alt)) Yazi(new Rect(0, h / 2f + 20 * u, w, 50 * u), alt, 30, T.Ikincil, TextAnchor.MiddleCenter);
        }
    }

    /// F7 = sonraki tema; değişince 2 sn ad yazar. Sahne yüklenince kendiliğinden oluşur.
    public class HudSecici : MonoBehaviour
    {
        float sayac;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Olustur() { if (FindFirstObjectByType<HudSecici>() == null) { var g = new GameObject("HudSecici"); DontDestroyOnLoad(g); g.AddComponent<HudSecici>(); } }
        void Update()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f7Key.wasPressedThisFrame) { Hud.Sonraki(); sayac = 2f; }
            if (sayac > 0f) sayac -= Time.deltaTime;
        }
        void OnGUI()
        {
            if (sayac <= 0f || Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height, u = Hud.U;
            string m = "Arayüz: " + Hud.T.Ad + "   [F7]";
            float bw = Hud.Genislik(m, 26) + 40 * u; var r = new Rect((w - bw) / 2f, h * 0.28f, bw, 50 * u);
            Hud.Kutu(r, 1f, null, true); Hud.Yazi(r, m, 26, Hud.T.Metin, TextAnchor.MiddleCenter);
        }
    }
}
