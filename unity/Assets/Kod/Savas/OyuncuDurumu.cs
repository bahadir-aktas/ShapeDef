// Oyuncunun canı (Saglik) için: can çubuğu, ekran kenarı kırmızı yanıp sönme,
// hasar yönü oku (nişangâhın çevresinde vuranı gösteren kırmızı ok), ölüm → kontrol kapanır, birkaç sn sonra dalga ya da sahne yeniden başlar.
// Kendiliğinden can yenilenmesi yok.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Oyun.Savas
{
    [RequireComponent(typeof(Saglik))]
    public class OyuncuDurumu : MonoBehaviour
    {
        [Tooltip("Ölünce sahne kendiliğinden yeniden başlar")] public bool OtomatikYenidenBasla = true;
        [Tooltip("Ölümden sonra yeniden başlama (sn)")] public float YenidenBaslaSuresi = 3f;
        [Tooltip("Hasar yönü okunun görünme süresi (sn)")] public float OkSuresi = 1.2f;
        [Tooltip("Kırmızı kenar süresi (sn)")] public float KenarSuresi = 0.35f;

        Saglik s; float okSayac, kenarSayac, olumSayac; Vector3 sonKaynak; Texture2D beyaz;
        public bool Olu { get; private set; }
        public bool HasarYonuGorunur => okSayac > 0f;
        public float SonHasarAcisi { get; private set; }

        /// Vuranın, kameranın baktığı yöne göre açısı (°): 0 önde, +90 sağda, −90 solda, 180 arkada.
        public static float HasarAcisi(Vector3 oyuncu, float kameraYaw, Vector3 kaynak)
        {
            var d = kaynak - oyuncu;
            return Mathf.DeltaAngle(kameraYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        }

        void Awake() { s = GetComponent<Saglik>(); s.Vuruldu += Vuruldu; s.Oldu += Oldu; }
        void OnDestroy() { if (s != null) { s.Vuruldu -= Vuruldu; s.Oldu -= Oldu; } }

        float KameraYaw() { var k = Camera.main; return k != null ? k.transform.eulerAngles.y : transform.eulerAngles.y; }

        void Vuruldu(HasarBilgisi b)
        {
            sonKaynak = b.Nokta; okSayac = OkSuresi; kenarSayac = KenarSuresi;
            SonHasarAcisi = HasarAcisi(transform.position, KameraYaw(), sonKaynak);
        }

        void Oldu()
        {
            Olu = true; olumSayac = YenidenBaslaSuresi;
            foreach (var m in new MonoBehaviour[] { GetComponent<Oyun.Karakter.KarakterHareket>(), GetComponent<Oyun.Silah.SilahKullanimi>() })
                if (m != null) m.enabled = false;
        }

        /// Tam canla, verilen noktada, kontroller açık.
        public void Dirilt(Vector3 konum)
        {
            s.Dirilt(); Olu = false; okSayac = 0f; kenarSayac = 0f;
            var cc = GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            transform.position = konum; if (cc != null) cc.enabled = true;
            var kh = GetComponent<Oyun.Karakter.KarakterHareket>(); if (kh != null) { kh.Sifirla(); kh.enabled = true; }   // yarım kayma / takla taşınmasın
            Oyun.Silah.SilahSecici.AtesiGeriVer(gameObject);   // katana elindeyken tabancayı açmasın
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (okSayac > 0f) { okSayac -= dt; SonHasarAcisi = HasarAcisi(transform.position, KameraYaw(), sonKaynak); }   // dönünce ok da döner
            if (kenarSayac > 0f) kenarSayac -= dt;
            if (Olu && OtomatikYenidenBasla)
            {
                olumSayac -= dt;
                if (olumSayac <= 0f)
                {
                    var y = FindFirstObjectByType<Oyun.Dalga.DalgaYoneticisi>();   // bedelli tekrar; dalga yoksa (deneme sahnesi) sahne baştan
                    if (y != null) y.OyuncuOlduTekrarla(this); else SceneManager.LoadScene(gameObject.scene.name);
                }
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (beyaz == null) { beyaz = new Texture2D(1, 1); beyaz.SetPixel(0, 0, Color.white); beyaz.Apply(); }
            float w = Screen.width, h = Screen.height, u = h / 1080f; var eski = GUI.color;
            Oyun.Arayuz.Hud.Can(s.Can, s.EnCok);
            // kırmızı kenar
            if (kenarSayac > 0f)
            {
                GUI.color = new Color(0.8f, 0, 0, 0.45f * kenarSayac / KenarSuresi); float k = 28 * u;
                GUI.DrawTexture(new Rect(0, 0, w, k), beyaz); GUI.DrawTexture(new Rect(0, h - k, w, k), beyaz);
                GUI.DrawTexture(new Rect(0, 0, k, h), beyaz); GUI.DrawTexture(new Rect(w - k, 0, k, h), beyaz);
            }
            // hasar yönü oku: nişangâh çevresinde, vurana doğru
            if (okSayac > 0f)
            {
                var m = GUI.matrix; var orta = new Vector2(w / 2f, h / 2f);
                GUIUtility.RotateAroundPivot(SonHasarAcisi, orta);
                // ince ok kurdun koyu gövdesinde kayboluyor → büyük, koyu gölgeli üçgen
                float a = Mathf.Clamp01(okSayac / OkSuresi);
                float y = orta.y - 150 * u;
                for (int g = 0; g < 2; g++)
                {
                    float pay = g == 0 ? 4 * u : 0f;
                    GUI.color = g == 0 ? new Color(0, 0, 0, 0.6f * a) : new Color(1f, 0.12f, 0.08f, 0.95f * a);
                    for (int i = 0; i < 12; i++) { float gen = (16 + i * 7) * u + pay * 2; GUI.DrawTexture(new Rect(orta.x - gen / 2f, y + i * 4 * u - pay, gen, 4 * u + pay), beyaz); }
                }
                GUI.matrix = m;
            }
            if (Olu)
            {
                var y = FindFirstObjectByType<Oyun.Dalga.DalgaYoneticisi>();
                Oyun.Arayuz.Hud.BuyukYazi("Öldün", !OtomatikYenidenBasla ? "" : y != null ? y.TekrarOzeti() : "yeniden başlıyor...", Oyun.Arayuz.Hud.T.Tehlike);
            }
            GUI.color = eski;
        }
    }
}
