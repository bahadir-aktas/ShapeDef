// Silah seçimi: 1 = katana (varsayılan, ninjanın asıl silahı), 2 = tabanca,
// Q = son silah. Katana: elde (Katana_El), tabanca belde (Tabanca_Bel), ateş + nişan IK kapalı, KatanaUst katmanı açık.
// Tabanca: katana sırtta (Katana_Sirt), tabanca elde (Silah_Soketi). Katman ağırlığı yumuşak geçer.
// KatanaCekme varsa Sec() sırttan çekme / kına koyma oynatır — çekmede katana kavramaya kadar sırtta; kına koymada katana
// kına girene kadar elde, tabanca sonda ele gelir. Yarıda yeni seçim, Yenile (market / diriliş) ve SecAnlik anında geçer.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Oyun.Silah
{
    public enum SilahTuru { Katana, Tabanca }

    public class SilahSecici : MonoBehaviour
    {
        public SilahTuru Baslangic = SilahTuru.Katana;
        public Transform Katana, Tabanca, KatanaEl, KatanaSirt, TabancaEl, TabancaBel;
        [Tooltip("Katman geçiş hızı (1/sn)")] public float GecisHizi = 6f;
        public SilahTuru Etkin { get; private set; }
        public event System.Action<SilahTuru> Degisti;
        static readonly int KosId = Animator.StringToHash("Kos");
        SilahTuru son; KatanaCekme cek; SilahKullanimi sk; NisanIK ik; SilahTutus tutus; Animator an; Oyun.Karakter.KarakterHareket kh; int katKatana = -1, katTabanca = -1, katSol = -1; float agirlik;

        void Awake()
        {
            sk = GetComponent<SilahKullanimi>(); ik = GetComponentInChildren<NisanIK>(); tutus = GetComponentInChildren<SilahTutus>(); an = GetComponentInChildren<Animator>();
            kh = GetComponent<Oyun.Karakter.KarakterHareket>();
            if (an != null) { katKatana = an.GetLayerIndex("KatanaUst"); katTabanca = an.GetLayerIndex("TabancaUst"); katSol = an.GetLayerIndex("KatanaSolKol"); }
            son = Baslangic == SilahTuru.Katana ? SilahTuru.Tabanca : SilahTuru.Katana;
            cek = GetComponent<KatanaCekme>();
            if (cek != null) { cek.Kavradi += Kavradi; cek.KinaGirdi += KinaGirdi; cek.Bitti += CekmeBitti; }
            Uygula(Baslangic, true);
        }

        public void Sec(SilahTuru t)
        {
            if (cek != null && cek.Suruyor) { cek.Kes(); Uygula(t, false); return; }   // yarıda yeni seçim: anında (takılma yok)
            if (t == Etkin) return;
            if (cek != null && cek.Hazir && t == SilahTuru.Katana && Katana != null && Katana.parent == KatanaSirt) { Gecikmeli(t, +1); return; }
            if (cek != null && cek.Hazir && t == SilahTuru.Tabanca && Katana != null && Katana.parent == KatanaEl) { Gecikmeli(t, -1); return; }
            Uygula(t, false);
        }
        /// Animasyonsuz anında geçiş (testler).
        public void SecAnlik(SilahTuru t) { if (cek != null && cek.Suruyor) cek.Kes(); if (t != Etkin) Uygula(t, false); }

        /// Çekme (+1) / kına koyma (−1). Etkin hemen değişir (mantık + ses olayları); katananın / tabancanın yeri olay anlarında.
        void Gecikmeli(SilahTuru t, int yon)
        {
            son = Etkin; Etkin = t;
            if (sk != null) sk.enabled = false;   // tabanca çekme bitene kadar kapalı
            var kk = GetComponent<KatanaKullanimi>(); if (kk != null) kk.enabled = yon > 0 && !Oyun.Dalga.MarketNoktasi.AcikVar;   // vuruşu KatanaKullanimi çekme bitene kadar engeller
            if (yon > 0) { Tak(Tabanca, TabancaBel); if (ik != null) ik.enabled = false; if (tutus != null) tutus.enabled = false; }
            cek.Basla(yon);
            Degisti?.Invoke(t);
        }
        void Kavradi() { if (Etkin == SilahTuru.Katana) Tak(Katana, KatanaEl); }
        void KinaGirdi() { Tak(Katana, KatanaSirt); }
        void CekmeBitti()
        {
            if (cek.Yon < 0 && Etkin == SilahTuru.Tabanca) Uygula(SilahTuru.Tabanca, false, false);   // kına koyma bitti: tabanca ele, ateş açık
        }
        public void SonSilah() => Sec(son);
        /// Market kapanınca / dirilince başka kod tabancayı açabilir → etkin silaha göre yeniden uygula.
        public void Yenile() { var s = son; if (cek != null && cek.Suruyor) cek.Kes(); Uygula(Etkin, false); son = s; }
        /// Silah bileşenini açmak isteyen kod için: seçici varsa ona sorar.
        public static void AtesiGeriVer(GameObject oyuncu)
        {
            var d = oyuncu.GetComponent<Oyun.Savas.OyuncuDurumu>(); if (d != null && d.Olu) return;   // ölüyken (market açıkken öldü) açma
            var sec = oyuncu.GetComponent<SilahSecici>();
            if (sec != null) sec.Yenile();
            else { var sk = oyuncu.GetComponent<SilahKullanimi>(); if (sk != null) sk.enabled = true; }
        }

        static void Tak(Transform nesne, Transform yuva)
        {
            if (nesne == null || yuva == null) return;
            nesne.SetParent(yuva, false); nesne.localPosition = Vector3.zero; nesne.localRotation = Quaternion.identity;
        }

        void Uygula(SilahTuru t, bool ilk, bool sonYaz = true)
        {
            if (!ilk && sonYaz) son = Etkin;
            Etkin = t;
            bool k = t == SilahTuru.Katana;
            Tak(Katana, k ? KatanaEl : KatanaSirt);
            Tak(Tabanca, k ? TabancaBel : TabancaEl);
            if (sk != null) sk.enabled = !k && !Oyun.Dalga.MarketNoktasi.AcikVar;   // marketteyken tabanca da kapalı kalır
            var kk = GetComponent<KatanaKullanimi>(); if (kk != null) kk.enabled = k && !Oyun.Dalga.MarketNoktasi.AcikVar;   // market kapanınca / dirilince katana da etkin silaha göre
            if (ik != null) ik.enabled = !k;
            if (tutus != null) tutus.enabled = !k;   // tabancanın sol el IK'sı (hedef sağ elde) kapanır, yoksa sol kol katanayı tutar
            if (ilk) agirlik = k ? 1f : 0f;
            if (sonYaz) Degisti?.Invoke(t);   // kına koyma bitişindeki uygulama yeni seçim değil (ses / olay iki kez olmasın)
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && !Oyun.Dalga.MarketNoktasi.AcikVar)   // marketteyken 1–5 ürün alır, silah değiştirmez
            {
                if (kb.digit1Key.wasPressedThisFrame) Sec(SilahTuru.Katana);
                if (kb.digit2Key.wasPressedThisFrame) Sec(SilahTuru.Tabanca);
                if (kb.qKey.wasPressedThisFrame) SonSilah();
            }
            agirlik = Mathf.MoveTowards(agirlik, Etkin == SilahTuru.Katana ? 1f : 0f, GecisHizi * Time.deltaTime);
            if (an == null) return;
            if (katKatana >= 0) an.SetLayerWeight(katKatana, agirlik);
            if (katSol >= 0) an.SetLayerWeight(katSol, agirlik);
            // "Kos"u tabanca kodu yazar; katanayla o kapalı → burada yazılmazsa alt gövde tabancalı yürüyüşte kalır.
            // Hep açık olursa yürürken bacaklar durur (koşu karışımı yürüme hızında ~duruş)
            // → tabanca gibi: Shift basılı = koşu karışımı, değilse yürüme karışımı (bacaklar yürür, kollar katanadan).
            if (Etkin == SilahTuru.Katana) { var g = kh != null && kh.Girdi != null ? kh.Girdi.Oku() : default; an.SetBool(KosId, g.Kos); }
            // SilahKullanimi kapalıyken TabancaUst ağırlığını kimse yazmaz → katana elindeyken burada söndürülür
            if (katTabanca >= 0 && Etkin == SilahTuru.Katana) an.SetLayerWeight(katTabanca, 1f - agirlik);
        }
    }
}
