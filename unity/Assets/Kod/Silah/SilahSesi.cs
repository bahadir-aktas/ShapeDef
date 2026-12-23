// Silah ateş sesi (Walther PPQ gerçek kaydı, CC0).
// Her atışta yakın varyantlardan biri (art arda aynısı değil) + küçük perde oynaması. Orta mesafe sesleri ağ/diğer oyuncular için hazır.
// Kuru silah sesi; yankı yok.
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Silah
{
    public class SesSecici
    {
        readonly int n; readonly System.Random r; int onceki = -1;
        public SesSecici(int adet, int tohum = 0) { n = Mathf.Max(1, adet); r = new System.Random(tohum); }
        public int Sonraki()
        {
            if (n == 1) return 0;
            int k = r.Next(n - 1); if (k >= onceki && onceki >= 0) k++;
            onceki = k; return k;
        }
        public float Perde(float oynama) => 1f + ((float)r.NextDouble() * 2f - 1f) * oynama;
    }

    [RequireComponent(typeof(SilahKullanimi))]
    public class SilahSesi : MonoBehaviour
    {
        public AudioClip[] AtesSesleri = new AudioClip[0];
        public AudioClip[] OrtaSesler = new AudioClip[0];
        [Tooltip("Şarjör değiştirme (animasyona eşlenmiş; yüksekliği ateşin 9 dB altı)")] public AudioClip DoldurmaSesi;
        [Range(0f, 1f), Tooltip("Ateş sesi düzeyi (sürekli ateşte baş ağrıtmasın)")] public float Duzey = 0.5f;
        [Range(0f, 1f), Tooltip("Şarjör sesi düzeyi (dosya ateşin 9 dB altında)")] public float DoldurmaDuzeyi = 0.3f;
        [Range(0f, 0.1f), Tooltip("Perde oynaması (±)")] public float PerdeOynama = 0.03f;

        SilahKullanimi s; AudioSource kaynak, doldurKaynak; SesSecici secici;   // ayrı kaynak: ateşin perde oynaması şarjör sesini bozmasın

        void Awake()
        {
            s = GetComponent<SilahKullanimi>();
            kaynak = gameObject.AddComponent<AudioSource>(); kaynak.playOnAwake = false; kaynak.spatialBlend = 0f;   // atıcının kulağında
            doldurKaynak = gameObject.AddComponent<AudioSource>(); doldurKaynak.playOnAwake = false; doldurKaynak.spatialBlend = 0f;
            secici = new SesSecici(AtesSesleri.Length, System.Environment.TickCount);
        }
        void OnEnable() { if (s != null) { s.AtesEdildi += Atildi; s.DoldurmaBasladi += Dolduruldu; } }
        void OnDisable() { if (s != null) { s.AtesEdildi -= Atildi; s.DoldurmaBasladi -= Dolduruldu; } }

        void Dolduruldu() { if (DoldurmaSesi != null && doldurKaynak != null) doldurKaynak.PlayOneShot(DoldurmaSesi, DoldurmaDuzeyi); }

        void Atildi(IsabetSonucu r, Vector3 o, Vector3 yon)
        {
            if (AtesSesleri.Length == 0 || kaynak == null) return;
            var k = AtesSesleri[secici.Sonraki()]; if (k == null) return;
            kaynak.pitch = secici.Perde(PerdeOynama);
            kaynak.PlayOneShot(k, Duzey);
        }
    }
}
