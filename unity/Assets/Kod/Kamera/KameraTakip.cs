// 3. şahıs takip kamerası (Kamera nesnesine eklenir).
// Fare ile döner (OyuncuGirdisi.BakDelta), duvar araya girince öne yaklaşır, duvar kalkınca yumuşakça geri döner.
// Oyunda imleç kilitlenir; Esc bırakır, tıklayınca yeniden kilitler.
using UnityEngine;
using UnityEngine.InputSystem;
using Oyun.Karakter;
using Oyun.Silah;

namespace Oyun.Kamera
{
    [RequireComponent(typeof(Camera))]
    public class KameraTakip : MonoBehaviour
    {
        [Header("Hedef")]
        public Transform Hedef;
        [Tooltip("Fare girdisi (boşsa hedefte aranır).")]
        public OyuncuGirdisi Girdi;
        [Tooltip("Dönme merkezinin ayaktan yüksekliği (m).")]
        public float PivotYukseklik = 1.6f;

        [Header("Konum")]
        // yakın omuz üstü
        public float Mesafe = 3.0f;
        [Tooltip("Sağa kaydırma (m) — omuz üstü görünüm.")]
        public float Omuz = 0.6f;
        public float BaslangicPitch = 10f;

        [Header("Fare")]
        [Tooltip("Derece / fare pikseli.")]
        public float Hassasiyet = 0.12f;
        public float PitchMin = -30f, PitchMax = 70f;
        public bool ImleciKilitle = true;

        [Header("Çarpışma")]
        public float Yaricap = 0.25f;
        [Tooltip("Duvar kalkınca geri uzama hızı (m/s).")]
        public float GeriDonusHizi = 6f;
        public LayerMask Katmanlar = ~0;

        [Header("Dikey yumuşatma: zıplamada kamera geçişi akıcı olsun")]
        [Tooltip("Karakter havadayken dikey takip gecikmesi (sn) — zıplarken kamera sert inip kalkmasın.")]
        public float HavadaYumusatma = 0.3f;
        [Tooltip("Yerdeyken dikey takip gecikmesi (sn) — merdiven/rampada geride kalmasın.")]
        public float YerdeYumusatma = 0.08f;
        [Tooltip("Havadayken son zemin yüksekliğinin ÜSTÜNDEKİ hareketin ne kadarı izlenir (0,5 = zıplamanın yarısı). " +
                 "Yalnız gecikme yetmez (kamera zıplamanın %79'unu izler). Zeminin altına düşüş tam izlenir.")]
        [Range(0, 1)] public float HavadaTakipOrani = 0.5f;

        [Header("Serbest bakış (Sol Alt basılıyken fare kamerayı serbest döndürür, karakter yönünü korur)")]
        [Tooltip("Tuş bırakılınca kameranın karakterin arkasına dönüş hızı (derece/sn).")]
        public float SerbestGeriDonusHizi = 540f;

        [Header("Nişan (sağ tıkta kamera omuza yaklaşır, görüş daralır) + geri tepme")]
        public float NisanMesafe = 1.5f;
        public float NisanOmuz = 0.7f;
        public float NisanPivotEk = 0.05f;
        public float NormalFov = 60f, NisanFov = 48f;
        [Tooltip("Nişana giriş / çıkış hızı (1/sn).")] public float NisanGecisHizi = 7f;

        public float Yaw { get; set; }
        float nisanT; SilahKullanimi silah; Camera kam;
        float? serbestYaw;   // tuşa basıldığı andaki yaw (karakterin bakış yönü); geri dönüş bitene kadar dolu
        public float Pitch { get; set; }
        float simdikiMesafe;
        readonly RaycastHit[] vuruslar = new RaycastHit[16];
        float pivotY, pivotYHiz, sonZeminY;
        bool pivotHazir;
        KarakterHareket hedefHareket;

        void Start()
        {
            if (Girdi == null && Hedef != null) Girdi = Hedef.GetComponent<OyuncuGirdisi>();
            Yaw = Hedef != null ? Hedef.eulerAngles.y : 0f;
            Pitch = BaslangicPitch;
            simdikiMesafe = Mesafe;
            if (ImleciKilitle && Application.isPlaying) Kilitle(true);
            Yerles(0f);
        }

        bool menu;
        /// Market menüsü açıkken fare serbest, kamera dönmez, sol tık imleci kilitlemez.
        public bool MenuAcik { get => menu; set { menu = value; if (Application.isPlaying) Kilitle(!value && ImleciKilitle); } }

        void Kilitle(bool k)
        {
            Cursor.lockState = k ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !k;
        }

        void LateUpdate()
        {
            if (!menu && ImleciKilitle && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Kilitle(false);
            if (!menu && ImleciKilitle && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Kilitle(true);
            bool fareAktif = !menu && (!ImleciKilitle || Cursor.lockState == CursorLockMode.Locked);
            if (Girdi != null && fareAktif)
            {
                var (y, p) = KameraHesap.Dondur(Yaw, Pitch, Girdi.BakDelta, Hassasiyet, PitchMin, PitchMax);
                Yaw = y; Pitch = p;
            }
            if (Girdi != null)
            {
                if (Girdi.SerbestBakis)
                {
                    if (serbestYaw == null) serbestYaw = Hedef != null ? Hedef.eulerAngles.y : Yaw;
                }
                else if (serbestYaw != null)
                {
                    Yaw = KameraHesap.GeriDon(Yaw, serbestYaw.Value, SerbestGeriDonusHizi, Time.deltaTime);
                    if (Mathf.Abs(Mathf.DeltaAngle(Yaw, serbestYaw.Value)) < 0.5f) { Yaw = serbestYaw.Value; serbestYaw = null; }
                }
                Girdi.SabitYaw = serbestYaw;
            }
            Yerles(Time.deltaTime);
        }

        void Yerles(float dt)
        {
            if (Hedef == null) return;
            if (hedefHareket == null) hedefHareket = Hedef.GetComponent<KarakterHareket>();
            float y = Hedef.position.y;
            bool havada = hedefHareket != null && !hedefHareket.Yerde;
            if (!havada || !pivotHazir) sonZeminY = y;
            float izlenenY = havada && y > sonZeminY ? sonZeminY + (y - sonZeminY) * HavadaTakipOrani : y;
            float hedefY = izlenenY + PivotYukseklik;
            if (!pivotHazir || dt <= 0f) { pivotY = hedefY; pivotYHiz = 0f; pivotHazir = true; }
            else pivotY = Mathf.SmoothDamp(pivotY, hedefY, ref pivotYHiz, havada ? HavadaYumusatma : YerdeYumusatma, Mathf.Infinity, dt);
            if (silah == null) silah = Hedef.GetComponent<SilahKullanimi>();
            if (kam == null) kam = GetComponent<Camera>();
            bool nisanda = silah != null && silah.enabled && silah.Nisanda;   // tabanca kapalıyken (katana) eski nişan değeri kamerayı yakın tutmasın
            nisanT = dt <= 0f ? (nisanda ? 1f : 0f) : Mathf.MoveTowards(nisanT, nisanda ? 1f : 0f, NisanGecisHizi * dt);
            float e = Mathf.SmoothStep(0f, 1f, nisanT);
            float mesafe = Mathf.Lerp(Mesafe, NisanMesafe, e), omuz = Mathf.Lerp(Omuz, NisanOmuz, e);
            if (kam != null) kam.fieldOfView = Mathf.Lerp(NormalFov, NisanFov, e);
            var pivot = new Vector3(Hedef.position.x, pivotY + NisanPivotEk * e, Hedef.position.z);
            var istenen = KameraHesap.IstenenKonum(pivot, Yaw, Pitch, mesafe, omuz);
            var yon = istenen - pivot;
            float tam = yon.magnitude;
            float izin = tam;
            // Takla / kaymada kapsül 1,2 m'ye kısalınca pivot kapsülün dışında
            // kalır; kamera yukarı bakarken tarama oyuncunun KENDİ kapsülüne çarpıp kamerayı 2,9 → 0,2 m'ye çeker → izlenenin
            // kendi çarpıştırıcıları yok sayılır.
            if (tam > 1e-4f)
            {
                int n = Physics.SphereCastNonAlloc(pivot, Yaricap, yon / tam, vuruslar, tam, Katmanlar, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = vuruslar[i].collider;
                    if (c == null || c.transform == Hedef || c.transform.IsChildOf(Hedef)) continue;
                    if (vuruslar[i].distance <= 0f && vuruslar[i].point == Vector3.zero) continue;   // başlangıçta içinde (SphereCast gibi yok say)
                    izin = Mathf.Min(izin, Mathf.Max(0.2f, vuruslar[i].distance));
                }
            }
            // engel varsa hemen yaklaş; yoksa yumuşakça geri uzan
            simdikiMesafe = izin < simdikiMesafe || dt <= 0f ? izin : Mathf.MoveTowards(simdikiMesafe, izin, GeriDonusHizi * dt);
            transform.position = pivot + yon.normalized * simdikiMesafe * (tam > 1e-4f ? 1f : 0f);
            var geri = silah != null && silah.Cekirdek != null ? silah.Cekirdek.GeriTepme : Vector2.zero;   // x yukarı, y yana (derece)
            transform.rotation = Quaternion.Euler(Pitch - geri.x, Yaw + geri.y, 0f);
        }
    }
}
