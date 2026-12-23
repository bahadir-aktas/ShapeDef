// Korunan nesne (üs), şimdilik yer tutucu: düşman üsse gider ve vurur → can (Saglik) + üst ortada can çubuğu;
// düşünce "Üs düştü" + birkaç sn sonra sahne yeniden başlar.
using UnityEngine;
using UnityEngine.SceneManagement;
using Oyun.Savas;

namespace Oyun.Dalga
{
    [RequireComponent(typeof(Saglik))]
    public class KorunanNesne : MonoBehaviour
    {
        [Tooltip("Gövde yarıçapı (m)")] public float Yaricap = 1.5f;
        [Tooltip("Düşünce sahne kendiliğinden yeniden başlar")] public bool OtomatikYenidenBasla = true;
        [Tooltip("Düştükten sonra yeniden başlama (sn); sonuç tablosu görünsün")] public float YenidenBaslaSuresi = 7f;

        Saglik s; float sayac, vurulmaSayac; Texture2D beyaz;
        public Saglik Can => s != null ? s : (s = GetComponent<Saglik>());
        public bool Dustu => Can.Olu;

        void Awake() { Can.Vuruldu += _ => vurulmaSayac = 0.3f; Can.Oldu += () => sayac = YenidenBaslaSuresi; }

        void Update()
        {
            if (vurulmaSayac > 0f) vurulmaSayac -= Time.deltaTime;
            if (Dustu && OtomatikYenidenBasla) { sayac -= Time.deltaTime; if (sayac <= 0f) SceneManager.LoadScene(gameObject.scene.name); }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Oyun.Arayuz.Hud.Us(Can.Can, Can.EnCok, vurulmaSayac > 0f);
            if (Dustu) Oyun.Arayuz.Hud.BuyukYazi("Üs düştü", OtomatikYenidenBasla ? "yeniden başlıyor..." : "", Oyun.Arayuz.Hud.T.Tehlike);
        }
    }
}
