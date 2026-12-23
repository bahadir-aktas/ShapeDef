// Düşman ölüm sesi (CC0 kaynaklardan işlendi).
// Ölünce havuzdan bir ses (türün bütün kurtları tek seçici: art arda aynısı gelmez) + küçük perde oynaması.
// Ses ayrı nesnede çalar: ceset kaldırılsa / F6 ile canlandırılsa da kesilmez; bitince silinir. Vurulma sesi yok.
// Uzakta az duyulsun diye kendi mesafe eğrimiz (5 m tam, 40 m sessiz).
// Büyük türlere daha kalın sesler atanır.
using System.Collections.Generic;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Savas
{
    [RequireComponent(typeof(Saglik))]
    public class OlumSesi : MonoBehaviour
    {
        public AudioClip[] Sesler = new AudioClip[0];
        [Range(0f, 1f), Tooltip("Düzey (dosyalar RMS 0,2; ×0,25 yakında ateşin ~3 dB üstü)")] public float Duzey = 0.25f;
        [Range(0f, 1f), Tooltip("1 = tam 3B (uzaktaki kurt kısık, yönü duyulur)")] public float Uzamsal = 1f;
        [Tooltip("Bu mesafeye kadar tam düzey (m)")] public float YakinMesafe = 5f;
        [Tooltip("Bu mesafede (ve ötesinde) hiç duyulmaz (m).")] public float SessizMesafe = 40f;
        [Range(0f, 0.1f)] public float PerdeOynama = 0.03f;
        [Tooltip("Sesin çıktığı yükseklik (ağız hizası, m)")] public float Yukseklik = 1.2f;

        static readonly Dictionary<string, SesSecici> havuzlar = new();
        static int sira;
        public static SesSecici Secici(string tur, int adet)
        {
            string a = tur + "#" + adet;
            if (!havuzlar.TryGetValue(a, out var s)) havuzlar[a] = s = new SesSecici(adet, System.Environment.TickCount ^ a.GetHashCode());
            return s;
        }
        /// Mesafe kısılması (0..1): yakında tam, sonra metre başına ~1 dB düşüş (−36 dB'e), sona doğru yumuşakça 0.
        /// Unity'nin log eğrisi uzakta az düşer (25 m'de −14 dB); bu eğride 25 m −21 dB.
        public static float Kisilma(float d, float yakin, float sessiz)
        {
            if (d <= yakin) return 1f;
            if (d >= sessiz) return 0f;
            float t = (d - yakin) / (sessiz - yakin);
            return Mathf.Pow(10f, -36f * t / 20f) * (1f - t * t * t * t);
        }

        public static AnimationCurve Egri(float yakin, float sessiz)
        {
            int n = Mathf.Max(8, Mathf.CeilToInt(sessiz)); var k = new Keyframe[n + 1];
            for (int i = 0; i <= n; i++) { float x = i / (float)n; k[i] = new Keyframe(x, Kisilma(x * sessiz, yakin, sessiz)); }
            for (int i = 0; i <= n; i++)   // doğrusal teğetler (anahtarlar arası taşma olmasın)
            {
                float sol = i > 0 ? (k[i].value - k[i - 1].value) / (k[i].time - k[i - 1].time) : 0f;
                float sag = i < n ? (k[i + 1].value - k[i].value) / (k[i + 1].time - k[i].time) : 0f;
                k[i].inTangent = i > 0 ? sol : sag; k[i].outTangent = i < n ? sag : sol;
            }
            return new AnimationCurve(k);
        }

        public static void HavuzlariSifirla() { havuzlar.Clear(); sira = 0; }

        Saglik sg;
        void Awake() => sg = GetComponent<Saglik>();
        void OnEnable() { if (sg != null) sg.Oldu += Calar; }
        void OnDisable() { if (sg != null) sg.Oldu -= Calar; }

        void Calar()
        {
            if (Sesler.Length == 0) return;
            var sec = Secici(sg.Tur, Sesler.Length);
            var k = Sesler[sec.Sonraki()]; if (k == null) return;
            var go = new GameObject("olum_sesi");
            go.transform.position = transform.position + Vector3.up * Yukseklik;
            var c = go.AddComponent<OlumSesiCalar>(); c.Sira = sira++;
            var a = c.Kaynak = go.AddComponent<AudioSource>();
            a.playOnAwake = false; a.clip = k; a.volume = Duzey; a.pitch = sec.Perde(PerdeOynama);
            a.spatialBlend = Uzamsal; a.rolloffMode = AudioRolloffMode.Custom;
            a.minDistance = YakinMesafe; a.maxDistance = SessizMesafe; a.dopplerLevel = 0f;
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Egri(YakinMesafe, SessizMesafe));
            a.Play();
            Destroy(go, k.length / Mathf.Max(0.5f, a.pitch) + 0.1f);
        }
    }

    /// Ölüm sesinin ayrı nesnesi (testler ve hata ayıklama için işaret).
    public class OlumSesiCalar : MonoBehaviour { public AudioSource Kaynak; public int Sira; }
}
