// HareketMotoru'nu Unity'deki karaktere bağlar (CharacterController ile).
// Girdi: IGirdiKaynagi (oyuncu / yapay zekâ / ağ / test). Değerler: HareketAyari (karakter tipi başına) — yoksa varsayılan.
// Kök (transform) = ayak tabanı; kapsül ayardan kurulur.
// Eğik / kayma / takla → kapsül 1,2 m (KapsulAyarla); alçak tavan altında kalkılmaz (TavanAlcak).
using UnityEngine;

namespace Oyun.Karakter
{
    [RequireComponent(typeof(CharacterController))]
    public class KarakterHareket : MonoBehaviour
    {
        [Tooltip("Karakter tipinin hareket ayarı (boşsa varsayılan değerler).")]
        public HareketAyari Ayar;
        [Tooltip("Girdi veren bileşen (IGirdiKaynagi uygulayan; ör. OyuncuGirdisi). Kodla Girdi de atanabilir.")]
        public MonoBehaviour GirdiBileseni;

        public IGirdiKaynagi Girdi { get; set; }
        /// Zıplama başladığı karede bir kez (animasyon, ses, ağ dinler).
        public event System.Action Zipladi;
        public HareketDegerleri Degerler => motor != null ? motor.Degerler : (Ayar != null ? Ayar.Degerler : new HareketDegerleri());
        public HareketDurumu Durum => durum;
        public bool Yerde { get; private set; }
        /// Girdi yönü bu çarpanla kısılır (katana savuruşu sürerken).
        public float HizCarpani { get; set; } = 1f;
        /// Yürüme hızları çarpanı (silah verir; katana 3,2 / YuruHiz). Koşu değişmez.
        public float YurumeCarpani { get; set; } = 1f;
        /// Yatay hız büyüklüğü (m/s) — animasyon buna bakar.
        public float YatayHiz => new Vector2(durum.Hiz.x, durum.Hiz.z).magnitude;

        HareketMotoru motor;
        HareketDurumu durum;
        CharacterController cc;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            motor = new HareketMotoru(Ayar != null ? Ayar.Degerler : new HareketDegerleri());
            var D = motor.Degerler;
            cc.height = D.KapsulYukseklik;
            cc.radius = D.KapsulYaricap;
            cc.center = new Vector3(0, D.KapsulYukseklik / 2f, 0);
            cc.slopeLimit = D.EgimSiniri;
            cc.stepOffset = Mathf.Min(D.BasamakYuksekligi, D.KapsulYukseklik - 2 * D.KapsulYaricap);
            cc.skinWidth = Mathf.Max(0.02f, D.KapsulYaricap * 0.1f);
            cc.minMoveDistance = 0f;
            durum.Yaw = transform.eulerAngles.y;
            if (Girdi == null) Girdi = GirdiBileseni as IGirdiKaynagi;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var g = Girdi != null ? Girdi.Oku() : default;
            g.Yon *= HizCarpani;
            if (g.YurumeCarpani <= 0f) g.YurumeCarpani = YurumeCarpani;   // katana elindeyken 3,2 m/s; savuruş sürerken ayrıca kısılır (hız girdi uzunluğuyla doğrusal)
            var D = motor.Degerler;
            // kapsül alçakken (eğik / kayma / takla) kalkmak istenirse önce tavana bakılır; alçaksa eğik kalınır
            if (cc.height < D.KapsulYukseklik - 1e-3f && !g.Egil && !durum.KaymaAktif && !durum.TaklaAktif && TavanAlcak())
                g.Egil = true;
            float oncekiBekleme = durum.ZiplamaBekleme;
            durum = motor.Adim(durum, g, Yerde, dt);
            KapsulAyarla(durum.Egik || durum.KaymaAktif || durum.TaklaAktif ? D.EgikKapsulYukseklik : D.KapsulYukseklik);
            if (durum.ZiplamaBekleme > oncekiBekleme) Zipladi?.Invoke();   // bekleme yeniden kuruldu = zıplama başladı
            var bayrak = cc.Move(durum.Hiz * dt);
            Yerde = (bayrak & CollisionFlags.Below) != 0 || cc.isGrounded;
            // engele dayanınca motorun yatay hızı gerçekte gidilene indirilir (yoksa duvar dibinde 5 m/s sanıp
            // bırakınca kayar; animasyon da yerinde koşar). Yalnız yanlara çarpınca: rampada hız korunur.
            if ((bayrak & CollisionFlags.Sides) != 0)
            {
                var gercek = cc.velocity;
                durum.Hiz = new Vector3(gercek.x, durum.Hiz.y, gercek.z);
            }
            if ((bayrak & CollisionFlags.Above) != 0 && durum.Hiz.y > 0f)
                durum.Hiz = new Vector3(durum.Hiz.x, 0f, durum.Hiz.z);   // tavana çarpınca yükselme biter
            transform.rotation = Quaternion.Euler(0f, durum.Yaw, 0f);
        }

        /// Dirilmede yarım kalan kayma / takla / eğilme / hız sıfırlanır, kapsül tam boy.
        public void Sifirla()
        {
            durum = new HareketDurumu { Yaw = transform.eulerAngles.y };
            if (cc != null && motor != null) KapsulAyarla(motor.Degerler.KapsulYukseklik);
        }

        /// Kapsül yüksekliği (kök = ayak tabanı → merkez yarı yükseklikte, ayak yerde kalır).
        void KapsulAyarla(float h)
        {
            if (Mathf.Abs(cc.height - h) < 1e-4f) return;
            cc.height = h;
            cc.center = new Vector3(0, h / 2f, 0);
            cc.stepOffset = Mathf.Min(motor.Degerler.BasamakYuksekligi, h - 2 * cc.radius);
        }

        /// Alçak kapsülün tepesinden tam boya kadar yer var mı (kendi isabet kutuları / tetikleyiciler sayılmaz).
        public bool TavanAlcak()
        {
            var D = motor.Degerler;
            float r = cc.radius * 0.95f, bosluk = D.KapsulYukseklik - cc.height;
            if (bosluk <= 0f) return false;
            var bas = transform.position + Vector3.up * (cc.height - cc.radius);
            foreach (var h in Physics.SphereCastAll(bas, r, Vector3.up, bosluk, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider != cc && !h.collider.transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
