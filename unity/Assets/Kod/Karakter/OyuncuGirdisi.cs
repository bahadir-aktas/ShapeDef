// Klavye/fare → HareketGirdisi (IGirdiKaynagi'nin oyuncu hâli).
// Tuşlar: Assets/Ayarlar/Girdi/Resources/OyunGirdi.inputactions, harita "Oyuncu" (WASD, Space, Sol Shift, Sol Ctrl, C, fare).
// Ates (sol tık), Nisan (sağ tık), Doldur (R) ile silah girdisini de verir (ISilahGirdisi).
using UnityEngine;
using UnityEngine.InputSystem;

namespace Oyun.Karakter
{
    public class OyuncuGirdisi : MonoBehaviour, IGirdiKaynagi, Oyun.Silah.ISilahGirdisi
    {
        [Tooltip("Tuş eşlemesi (boşsa Resources/OyunGirdi).")]
        public InputActionAsset Eylemler;
        [Tooltip("Yön buna göre hesaplanır (boşsa ana kamera).")]
        public Transform Kamera;

        InputActionMap harita;
        InputAction hareket, zipla, bak, serbest, kos, ates, nisan, doldur, egil, takla;

        /// Serbest bakış: Sol Alt basılıyken kamera karakterden bağımsız döner.
        public bool SerbestBakis => serbest != null && serbest.IsPressed();
        /// Doluysa hareket yönü bu yaw'a göre (kamera serbest dönerken karakter eski yönünde kalır). Kamera kodu yönetir.
        public float? SabitYaw { get; set; }

        /// Fare hareketi (piksel/kare) — kamera kodu okur.
        public Vector2 BakDelta => bak != null ? bak.ReadValue<Vector2>() : Vector2.zero;

        void OnEnable() => Etkinlestir();
        void OnDisable() { if (harita != null) harita.Disable(); }

        public void Etkinlestir()
        {
            if (harita != null) { harita.Enable(); return; }
            var kaynak = Eylemler != null ? Eylemler : Resources.Load<InputActionAsset>("OyunGirdi");
            if (kaynak == null) { Debug.LogError("OyunGirdi tuş eşlemesi bulunamadı"); return; }
            var kopya = Instantiate(kaynak);   // her oyuncunun kendi kopyası (2–4 kişi aynı makinede/ağda karışmasın)
            harita = kopya.FindActionMap("Oyuncu", true);
            hareket = harita.FindAction("Hareket", true);
            zipla = harita.FindAction("Zipla", true);
            bak = harita.FindAction("Bak", true);
            serbest = harita.FindAction("SerbestBakis", false);
            kos = harita.FindAction("Kos", false); ates = harita.FindAction("Ates", false);
            nisan = harita.FindAction("Nisan", false); doldur = harita.FindAction("Doldur", false);
            egil = harita.FindAction("Egil", false); takla = harita.FindAction("Takla", false);   // sol Ctrl, C
            harita.Enable();
        }

        public HareketGirdisi Oku()
        {
            var k = Kamera != null ? Kamera : (Camera.main != null ? Camera.main.transform : null);
            return new HareketGirdisi
            {
                Yon = hareket != null ? hareket.ReadValue<Vector2>() : Vector2.zero,
                Zipla = zipla != null && zipla.IsPressed(),
                Kos = kos != null && kos.IsPressed(),
                Egil = egil != null && egil.IsPressed(),
                Takla = takla != null && takla.IsPressed(),   // yeni basışı motor ayırır (basılı tutmak tekrarlamaz)
                KameraYaw = SabitYaw ?? (k != null ? k.eulerAngles.y : 0f),
            };
        }

        Oyun.Silah.SilahGirdisi Oyun.Silah.ISilahGirdisi.Oku() => new Oyun.Silah.SilahGirdisi
        {
            Ates = ates != null && ates.IsPressed(),
            AtesYeni = ates != null && ates.WasPressedThisFrame(),
            Nisan = nisan != null && nisan.IsPressed(),
            DoldurYeni = doldur != null && doldur.WasPressedThisFrame(),
        };
    }
}
