// Sabit market platformu: her zaman açık, dalga içinde alışveriş risklidir; üssün yakınında ama dibinde değil.
// Yanına gelip E → menü (fare serbest, oyun durmaz), 1–5 ya da tıkla → al; uzaklaşınca kapanır.
// IMarketHedefi: oyuncu envanteri (şırınga / paket / hasar kademesi) + üs (tamir / zırh).
using UnityEngine;
using UnityEngine.InputSystem;
using Oyun.Savas;

namespace Oyun.Dalga
{
    public class MarketNoktasi : MonoBehaviour, IMarketHedefi
    {
        [Tooltip("Menünün açılabildiği yarıçap (m)")] public float Yaricap = 2.5f;
        public MarketAyari Ayar = new MarketAyari();

        public Market Cekirdek { get; private set; }
        public bool Acik { get; private set; }
        public bool Yakin { get; private set; }
        OyuncuSkoru skor; OyuncuEnvanter env; OyuncuDurumu durum; KorunanNesne us; Oyun.Kamera.KameraTakip kam;
        string mesaj = ""; float mesajSayac; Texture2D beyaz;

        void Awake() { Cekirdek = new Market(Ayar); }
        void Start()
        {
            skor = FindFirstObjectByType<OyuncuSkoru>(); if (skor != null) { env = skor.GetComponent<OyuncuEnvanter>(); durum = skor.GetComponent<OyuncuDurumu>(); }
            us = FindFirstObjectByType<KorunanNesne>();
            var c = Camera.main; if (c != null) kam = c.GetComponent<Oyun.Kamera.KameraTakip>();
        }

        // ---- IMarketHedefi
        public bool SiringaVar => env != null && env.Siringa;
        public bool PaketVar => env != null && env.Paket;
        public void SiringaVer() { if (env != null) env.Siringa = true; }
        public void PaketVer() { if (env != null) env.Paket = true; }
        public float UsCanEksigi => us != null ? us.Can.EnCok - us.Can.Can : 0f;
        public void UsTamir(float m) { if (us != null) us.Can.Iyiles(m); }
        public int HasarKademesi => env != null ? env.HasarKademesi : 0;
        public void HasarKademeArtir() { if (env != null) env.HasarKademeArtir(Oyun.Savas.Market.HasarCarpani(Ayar, env.HasarKademesi + 1)); }
        public bool UsZirhli => us != null && us.Can.AlinanHasarCarpani < 1f;
        public void UsZirhla() { if (us != null) us.Can.AlinanHasarCarpani = Ayar.ZirhCarpani; }

        public AlimSonucu Al(UrunTuru t)
        {
            if (skor == null) return AlimSonucu.ParaYetmez;
            var u = Ayar.Bul(t); var r = Cekirdek.SatinAl(t, skor.Cuzdan, this);
            mesaj = r switch
            {
                AlimSonucu.Alindi => u.Ad + " alındı",
                AlimSonucu.ParaYetmez => "Para yetmiyor",
                AlimSonucu.ZatenVar => t == UrunTuru.UsZirhi ? "Üs zaten zırhlı" : u.Ad + ": zaten 1 tane var",
                AlimSonucu.Gereksiz => "Üs zaten dolu",
                _ => "En üst kademe",
            };
            mesajSayac = 1.8f; return r;
        }

        /// Herhangi bir market açık mı (ürünler 1–5 tuşlarıyla alınır; silah seçimi 1 / 2 / Q bu sırada yok sayılır).
        public static bool AcikVar { get; private set; }

        public void Ac(bool ac)
        {
            if (Acik == ac) return;
            Acik = ac; AcikVar = ac; if (kam != null) kam.MenuAcik = ac;
            if (skor != null)
            {
                var sk = skor.GetComponent<Oyun.Silah.SilahKullanimi>();
                var kk = skor.GetComponent<Oyun.Silah.KatanaKullanimi>();
                if (ac) { if (sk != null) sk.enabled = false; if (kk != null) kk.enabled = false; }   // marketteyken sol tık katanayı sallamasın
                else Oyun.Silah.SilahSecici.AtesiGeriVer(skor.gameObject);   // katana elindeyken tabancayı açmasın
            }
        }

        void Update()
        {
            if (mesajSayac > 0f) mesajSayac -= Time.deltaTime;
            bool olu = durum != null && durum.Olu;
            Yakin = skor != null && !olu && Oyun.Dusman.KurtBedeni.YatayMesafe(skor.transform.position, transform.position) <= Yaricap;
            if (!Yakin) { Ac(false); return; }
            var k = Keyboard.current; if (k == null) return;
            if (k.eKey.wasPressedThisFrame) Ac(!Acik);
            if (Acik && k.escapeKey.wasPressedThisFrame) Ac(false);
            if (!Acik) return;
            var tuslar = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key };
            for (int i = 0; i < tuslar.Length && i < Ayar.Urunler.Count; i++) if (tuslar[i].wasPressedThisFrame) Al(Ayar.Urunler[i].Tur);
        }

        void OnDisable() => Ac(false);

        void OnGUI()
        {
            // tema (Hud): A koyu cam / B çizgi film / C sade
            var H = Oyun.Arayuz.Hud.T; float w = Screen.width, h = Screen.height, u = Oyun.Arayuz.Hud.U;
            bool ciz = Event.current.type == EventType.Repaint;
            var c = Camera.main;
            if (c != null && ciz)
            {
                var p = c.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);
                if (p.z > 0f && p.z < 40f) Oyun.Arayuz.Hud.Yazi(new Rect(p.x - 200 * u, h - p.y - 20 * u, 400 * u, 40 * u), "KÖSTEBEK MARKET", 24, H.Iyi, TextAnchor.MiddleCenter);
            }
            if (Yakin && !Acik && ciz)
            {
                string m = "[E] Market"; float bw = Oyun.Arayuz.Hud.Genislik(m, 28) + 40 * u; var r = new Rect((w - bw) / 2f, h * 0.62f, bw, 50 * u);
                Oyun.Arayuz.Hud.Kutu(r, 1f, null, true); Oyun.Arayuz.Hud.Yazi(r, m, 28, H.Metin, TextAnchor.MiddleCenter);
            }
            if (Acik && skor != null)
            {
                float pw = 780 * u, ph = (128 + 78 * Ayar.Urunler.Count) * u, px = (w - pw) / 2f, py = (h - ph) / 2f;
                if (ciz)
                {
                    Oyun.Arayuz.Hud.Kutu(new Rect(px, py, pw, ph), 1f, Oyun.Arayuz.Hud.Secili == Oyun.Arayuz.TemaTuru.C ? new Color(0, 0, 0, 0.78f) : Oyun.Arayuz.Hud.Secili == Oyun.Arayuz.TemaTuru.A ? new Color(0.04f, 0.04f, 0.06f, 0.92f) : (Color?)null, true);   // koyu zemin: A temasında arka plan karışmasın
                    if (Oyun.Arayuz.Hud.Secili != Oyun.Arayuz.TemaTuru.B) Oyun.Arayuz.Hud.Cizgi(new Rect(px, py, pw, 3 * u), H.Vurgu);
                    Oyun.Arayuz.Hud.Yazi(new Rect(px + 24 * u, py + 12 * u, pw * 0.6f, 46 * u), "KÖSTEBEK MARKET", 32, Oyun.Arayuz.Hud.Secili == Oyun.Arayuz.TemaTuru.B ? H.Metin : H.Vurgu);
                    Oyun.Arayuz.Hud.Yazi(new Rect(px, py + 12 * u, pw - 24 * u, 46 * u), "Para " + skor.Cuzdan.Para, 30, H.Para, TextAnchor.MiddleRight);
                }
                for (int i = 0; i < Ayar.Urunler.Count; i++)
                {
                    var ur = Ayar.Urunler[i]; int f = Cekirdek.GuncelFiyat(ur.Tur, this);
                    var d = Cekirdek.Durum(ur.Tur, skor.Cuzdan, this);
                    var r = new Rect(px + 20 * u, py + (70 + 78 * i) * u, pw - 40 * u, 70 * u);
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { Al(ur.Tur); Event.current.Use(); continue; }
                    if (!ciz) continue;
                    float a = d == AlimSonucu.Alindi ? 1f : 0.5f;
                    var sz = Oyun.Arayuz.Hud.Secili == Oyun.Arayuz.TemaTuru.B ? new Color(0.95f, 0.89f, 0.76f, 1f) : new Color(1f, 1f, 1f, d == AlimSonucu.Alindi ? 0.10f : 0.04f);
                    GUI.DrawTexture(r, Oyun.Arayuz.Hud.Beyaz, ScaleMode.StretchToFill, true, 0, sz, 0, H.Kose * u * 0.6f);
                    string ad = (i + 1) + "   " + ur.Ad + (ur.Tur == UrunTuru.Hasar ? " " + new[] { "I", "II", "III", "" }[Mathf.Min(3, HasarKademesi)] : "");
                    Oyun.Arayuz.Hud.Yazi(new Rect(r.x + 14 * u, r.y + 4 * u, r.width * 0.7f, 36 * u), ad, 26, H.Metin, TextAnchor.MiddleLeft, a);
                    Oyun.Arayuz.Hud.Yazi(new Rect(r.x + 48 * u, r.y + 38 * u, r.width * 0.75f, 28 * u), ur.Aciklama, 18, H.Ikincil, TextAnchor.MiddleLeft, a, false);
                    string sag = d switch { AlimSonucu.ZatenVar => "var", AlimSonucu.Gereksiz => "dolu", AlimSonucu.EnUstte => "en üst", _ => f.ToString() };
                    Oyun.Arayuz.Hud.Yazi(new Rect(r.x, r.y, r.width - 16 * u, r.height), sag, 30, d == AlimSonucu.ParaYetmez ? H.Tehlike : H.Para, TextAnchor.MiddleRight, d == AlimSonucu.ParaYetmez ? 1f : a);
                }
                if (ciz) Oyun.Arayuz.Hud.Yazi(new Rect(px, py + ph - 46 * u, pw, 36 * u), "1–5 ya da tıkla: al  ·  E / Esc: kapat  ·  oyun durmuyor!", 18, H.Ikincil, TextAnchor.MiddleCenter, 0.9f, false);
            }
            if (mesajSayac > 0f && ciz) Oyun.Arayuz.Hud.Yazi(new Rect(0, h * 0.80f, w, 40 * u), mesaj, 28, H.Para, TextAnchor.MiddleCenter, Mathf.Clamp01(mesajSayac));
        }
    }
}
