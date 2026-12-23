// Düşman adım + yumruk sesi (ilk kullanıcı: boksör tavuk; sesler sentez).
// Adım: koşu klibinde adım olayı yok → hareket katmanının evresi ölçülen ayak değme evrelerini geçince (AdimSayaci), yalnız koşarken.
// Yumruk: KurtBedeni.Vurdu → yalnız isabette ses, ıskada yok. Ses 3B, kendi mesafe eğrimiz (OlumSesi.Kisilma: yakında tam, uzakta söner).
using UnityEngine;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Dusman
{
    [RequireComponent(typeof(KurtBedeni))]
    public class DusmanSesi : MonoBehaviour
    {
        public AudioClip[] Adimlar = new AudioClip[0];
        public AudioClip Isabet;
        [Tooltip("Koşu klibinde ayakların yere değdiği evreler (0..1; klipten ölçülür)")] public float[] AdimEvreleri = { 0f, 0.5f };
        [Range(0f, 1f), Tooltip("Adım sesi düzeyi")] public float AdimDuzeyi = 0.15f;
        [Range(0f, 1f), Tooltip("Vuruş sesi düzeyi; biraz kısık, dengeli")] public float VurusDuzeyi = 0.3f;
        [Tooltip("Bu hızın altında adım sesi yok (m/s; hareket katmanı Hiz parametresi)")] public float EnAzHiz = 1.5f;
        [Tooltip("Her kaç ayak basışında bir ses (tavuk koşusu 5,7× hızlı: 17 adım/sn → 3'te 1 = 5,7 ses/sn)")] public int HerKacAdimda = 3;
        [Range(0f, 0.15f)] public float PerdeOynama = 0.06f;
        public float AdimYakin = 3f, AdimSessiz = 25f, VurusYakin = 5f, VurusSessiz = 40f;

        /// Ayak basışı (ham) ve çalınan adım sesi sayısı.
        public int AdimSayisi { get; private set; }
        public int AdimSesSayisi { get; private set; }
        public int IsabetSayisi { get; private set; }
        public AudioSource AdimKaynak { get; private set; }
        public AudioSource VurusKaynak { get; private set; }

        KurtBedeni b; Saglik sg; AdimSayaci sayac; SesSecici sec; bool olu; static int tohum;

        AudioSource Kaynak(float yakin, float sessiz)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f; a.rolloffMode = AudioRolloffMode.Custom;
            a.minDistance = yakin; a.maxDistance = sessiz;
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, OlumSesi.Egri(yakin, sessiz));
            return a;
        }

        void Awake()
        {
            b = GetComponent<KurtBedeni>(); sg = GetComponent<Saglik>();
            sayac = new AdimSayaci(AdimEvreleri);
            sec = new SesSecici(Mathf.Max(1, Adimlar.Length), System.Environment.TickCount ^ (++tohum * 7919));
            AdimKaynak = Kaynak(AdimYakin, AdimSessiz); VurusKaynak = Kaynak(VurusYakin, VurusSessiz);
        }

        void OnEnable() { b.Vurdu += Vurdu; if (sg != null) sg.Oldu += Oldu; }
        void OnDisable() { b.Vurdu -= Vurdu; if (sg != null) sg.Oldu -= Oldu; }
        void Oldu() { olu = true; AdimKaynak.Stop(); }

        void Vurdu(BeyinCiktisi c)
        {
            if (olu) return;
            if (!c.VurusIsabet || Isabet == null) return;
            IsabetSayisi++;
            VurusKaynak.pitch = sec.Perde(PerdeOynama * 0.5f); VurusKaynak.PlayOneShot(Isabet, VurusDuzeyi);
        }

        void Update()
        {
            var an = b.Anim;
            if (olu || an == null || !an.isActiveAndEnabled || an.GetFloat("Hiz") < EnAzHiz || an.IsInTransition(0)) { sayac.Sifirla(); return; }
            int n = sayac.Gec(an.GetCurrentAnimatorStateInfo(0).normalizedTime);
            for (int i = 0; i < n; i++) Adim();
        }

        void Adim()
        {
            AdimSayisi++;
            if (Adimlar.Length == 0 || AdimSayisi % Mathf.Max(1, HerKacAdimda) != 0) return;
            var k = Adimlar[sec.Sonraki() % Adimlar.Length]; if (k == null) return;
            AdimKaynak.pitch = sec.Perde(PerdeOynama); AdimKaynak.PlayOneShot(k, AdimDuzeyi); AdimSesSayisi++;
        }
    }
}
