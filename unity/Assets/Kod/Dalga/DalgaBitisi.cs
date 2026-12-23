// Dalga bitince gösterge + ses (DalgaCekirdek.DalgaBitti olayına bağlanır).
// Yazı ortada, büyükten oturur; ses kısa bir borazan ("tu-tuuu"), baskın olmasın diye düzeyi düşük.
// Ses 2B (her yerden aynı duyulur). Son dalgada da ses çalar, yazı yerine "Kazandın!" çıkar.
using UnityEngine;
using Oyun.Arayuz;

namespace Oyun.Dalga
{
    [RequireComponent(typeof(DalgaYoneticisi))]
    public class DalgaBitisi : MonoBehaviour
    {
        public AudioClip Ses;
        [Range(0f, 1f), Tooltip("Ses düzeyi; baskın olmasın")] public float Duzey = 0.3f;

        public DalgaBitisGostergesi Gosterge { get; } = new DalgaBitisGostergesi();
        public AudioSource Kaynak { get; private set; }
        public int CalinanSayisi { get; private set; }
        DalgaYoneticisi y;

        void Awake()
        {
            y = GetComponent<DalgaYoneticisi>();
            Kaynak = gameObject.AddComponent<AudioSource>();
            Kaynak.playOnAwake = false; Kaynak.spatialBlend = 0f; Kaynak.dopplerLevel = 0f;
        }

        void Start() { if (y.Cekirdek != null) y.Cekirdek.DalgaBitti += Bitti; }
        void OnDestroy() { if (y != null && y.Cekirdek != null) y.Cekirdek.DalgaBitti -= Bitti; }

        void Bitti(int no) { Gosterge.Baslat(no, y.Cekirdek.DalgaSayisi); Cal(); }

        void Cal()
        {
            if (Ses == null) return;
            Kaynak.Stop(); Kaynak.clip = Ses; Kaynak.volume = Duzey; Kaynak.Play(); CalinanSayisi++;
        }

        void Update() => Gosterge.Guncelle(Time.deltaTime);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Hud.DalgaBitti(Gosterge.Baslik, Gosterge.Alt, Gosterge.Saydamlik, Gosterge.Olcek);
        }
    }
}
