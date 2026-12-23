// Hareket durumunu Animator'a aktarır (tüm karakterler için ortak).
// Animator parametreleri: Hiz (float, m/s), Yerde (bool), Zipla (trigger). Animator model çocuğunda; bu bileşen kökte.
using UnityEngine;

namespace Oyun.Karakter
{
    [RequireComponent(typeof(KarakterHareket))]
    public class KarakterAnimasyon : MonoBehaviour
    {
        [Tooltip("Boşsa çocuklardaki ilk Animator.")]
        public Animator Animator;
        [Tooltip("Hız parametresi yumuşatma süresi (sn).")]
        public float HizYumusatma = 0.12f;   // yön değişiminde yumuşak geçiş
        [Tooltip("Bu süreden kısa havada kalmalar (rampa/basamak inişi) 'havada' sayılmaz (sn).")]
        public float HavaToleransi = 0.15f;

        // yön karışımı için karaktere göre yerel hız + koşu klibi oynatma çarpanı
        // Silahsız karışımdaki kliplerin kendi hızları (m/s; kliplerden ölçüldü).
        // Animasyon hızı = karakter hızı / o yöndeki klip hızı (elips ara değer) → ayak kaymaz, telaş olmaz.
        public const float KlipHiziIleri = 5.335f, KlipHiziGeri = 2.95f, KlipHiziYan = 2.4f;

        // Klip hızları karaktere özel. Varsayılan = insan seti (ninja).
        [Tooltip("Animatördeki ileri koşu klibinin kendi hızı (m/s).")] public float KlipIleri = KlipHiziIleri;
        [Tooltip("Geri koşu klibinin hızı (m/s).")] public float KlipGeri = KlipHiziGeri;
        [Tooltip("Yan koşu klibinin hızı (m/s).")] public float KlipYan = KlipHiziYan;

        /// Karaktere göre yöndeki klip hızı (x sağ, z ileri): ileri/geri ile yan arasında elips (insan seti).
        public static float YondekiKlipHizi(Vector2 yerel) => YondekiKlipHizi(yerel, KlipHiziIleri, KlipHiziGeri, KlipHiziYan);

        public static float YondekiKlipHizi(Vector2 yerel, float ileri, float geri, float yan)
        {
            if (yerel.sqrMagnitude < 1e-6f) return ileri;
            var d = yerel.normalized;
            float on = d.y >= 0 ? ileri : geri;
            return 1f / Mathf.Sqrt((d.x / yan) * (d.x / yan) + (d.y / on) * (d.y / on));
        }

        static readonly int HizId = Animator.StringToHash("Hiz");
        static readonly int HizXId = Animator.StringToHash("HizX");
        static readonly int HizZId = Animator.StringToHash("HizZ");
        static readonly int AnimHizId = Animator.StringToHash("AnimHiz");
        static readonly int YerdeId = Animator.StringToHash("Yerde");
        static readonly int ZiplaId = Animator.StringToHash("Zipla");
        // eğilme / kayma (taban katmanı) + takla (en üst "Takla" katmanı). Yalnız denetleyicide varsa yazılır (kurtta yok).
        static readonly int EgikId = Animator.StringToHash("Egik");
        static readonly int KaymaId = Animator.StringToHash("Kayma");
        static readonly int EgikIleriId = Animator.StringToHash("EgikIleri");
        static readonly int EgikAnimHizId = Animator.StringToHash("EgikAnimHiz");
        [Tooltip("Takla katmanı açılma / kapanma süresi (sn).")] public float TaklaGecis = 0.1f;

        KarakterHareket kh;
        float havadaSure;
        bool hr3Var; int taklaKatman = -1; float taklaAgirlik; bool oncekiTakla;

        void Awake()
        {
            kh = GetComponent<KarakterHareket>();
            if (Animator == null) Animator = GetComponentInChildren<Animator>();
            if (Animator != null)
            {
                foreach (var p in Animator.parameters) if (p.nameHash == EgikId) hr3Var = true;
                taklaKatman = Animator.GetLayerIndex("Takla");
            }
        }

        static readonly int YuvarlanId = Animator.StringToHash("Yuvarlan");
        static readonly int[] KacinmaId = { YuvarlanId, Animator.StringToHash("KacinmaGeri"), Animator.StringToHash("KacinmaSol"), Animator.StringToHash("KacinmaSag") };
        int TaklaDurumu(KacisTuru t)
        {
            int id = KacinmaId[(int)t];
            return id != YuvarlanId && !Animator.HasState(taklaKatman, id) ? YuvarlanId : id;
        }

        void OnEnable() { if (kh != null) kh.Zipladi += ZiplayincaTetikle; }
        void OnDisable() { if (kh != null) kh.Zipladi -= ZiplayincaTetikle; }

        void ZiplayincaTetikle()
        {
            havadaSure = HavaToleransi;   // zıplayınca hemen "havada"
            if (Animator != null) Animator.SetTrigger(ZiplaId);
        }

        void LateUpdate()
        {
            if (Animator == null) return;
            float dt = Time.deltaTime;
            havadaSure = kh.Yerde ? 0f : havadaSure + dt;
            var dunya = new Vector3(kh.Durum.Hiz.x, 0f, kh.Durum.Hiz.z);
            var yerel = Quaternion.Inverse(transform.rotation) * dunya;      // karaktere göre: x sağ, z ileri
            float hiz = kh.YatayHiz;
            // Takla hızı yürüme katmanına yazılırsa taban
            // bir anda "ileri yürüme"ye geçer, takla katmanı açılana dek o poz (gövde ~36° dönük) görünür. Takla sürerken yürüme
            // değerleri taklaya girilen haliyle kalır (takla katmanı zaten tüm gövdeyi ezer).
            if (!kh.Durum.TaklaAktif)
            {
                Animator.SetFloat(HizId, hiz, HizYumusatma, dt);
                Animator.SetFloat(HizXId, yerel.x, HizYumusatma, dt);
                Animator.SetFloat(HizZId, yerel.z, HizYumusatma, dt);
                float klip = YondekiKlipHizi(new Vector2(yerel.x, yerel.z), KlipIleri, KlipGeri, KlipYan);
                Animator.SetFloat(AnimHizId, hiz > 0.1f ? Mathf.Clamp(hiz / klip, 0.8f, 1.6f) : 1f);
            }
            Animator.SetBool(YerdeId, havadaSure < HavaToleransi);

            var d = kh.Durum;
            if (hr3Var)
            {
                Animator.SetBool(EgikId, d.Egik && !d.KaymaAktif && !d.TaklaAktif);
                Animator.SetBool(KaymaId, d.KaymaAktif);
                // eğik karışım: işaretli hız (− = ileri klip ters) ±klip hızında sınırlı; oynatma hızı ayrı (ayak kaymasın)
                float ileri = HareketPozuHesap.YonBuk(new Vector2(yerel.x, yerel.z)).ileri;
                float k = HareketPozuHesap.EgikKlipHizi;
                Animator.SetFloat(EgikIleriId, Mathf.Clamp(ileri, -k, k), HizYumusatma, dt);
                Animator.SetFloat(EgikAnimHizId, HareketPozuHesap.EgikAnimHiz(hiz));
            }
            if (taklaKatman >= 0)
            {
                // takla başlarken klip baştan; katman tam gövdeyi ezer, bitince söner
                // yönlü kaçınma (geri / sol / sağ) kendi klibini oynar; denetleyicide yoksa takla
                if (d.TaklaAktif && !oncekiTakla) Animator.Play(TaklaDurumu(d.TaklaTuru), taklaKatman, 0f);
                oncekiTakla = d.TaklaAktif;
                taklaAgirlik = Mathf.MoveTowards(taklaAgirlik, d.TaklaAktif ? 1f : 0f, dt / Mathf.Max(1e-3f, TaklaGecis));
                Animator.SetLayerWeight(taklaKatman, taklaAgirlik);
            }
        }
    }
}
