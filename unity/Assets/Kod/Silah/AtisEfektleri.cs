// Atış efektleri üç yerde: namlu (alev + ışık + az duman), yol (mermi izi), hedef
// (kurtta koyu kırmızı kan + arkadaki yüzeye kan lekesi; duvar/zeminde kıvılcım-toz + mermi deliği izi).
// İzler sınırlı sayıda (halka), eskisi silinir.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Oyun.Savas;

namespace Oyun.Silah
{
    public enum EfektTuru { Yok, Kan, Kivilcim }

    /// Saf hesap (EditMode testli).
    public static class EfektHesap
    {
        public static EfektTuru Tur(IsabetSonucu r) => r.Isabet ? EfektTuru.Kan : r.Carpti ? EfektTuru.Kivilcim : EfektTuru.Yok;
        /// Mermi izinin bittiği yer: çarptıysa çarpma noktası, çarpmadıysa menzil ucu.
        public static Vector3 IzSonu(IsabetSonucu r, Vector3 kaynak, Vector3 yon, float menzil) => r.Carpti ? r.Nokta : kaynak + yon.normalized * menzil;
        public static float Sonum(float gecen, float sure) => sure <= 0f ? 0f : Mathf.Clamp01(1f - gecen / sure);
    }

    /// Sabit boyutlu halka: dolunca en eskisini geri verir (silinsin diye).
    public class Halka<T> where T : class
    {
        readonly Queue<T> q = new(); public readonly int Boyut;
        public Halka(int boyut) { Boyut = Mathf.Max(1, boyut); }
        public int Sayi => q.Count;
        public T Ekle(T x) { q.Enqueue(x); return q.Count > Boyut ? q.Dequeue() : null; }
        public IEnumerable<T> Hepsi => q;
    }

    [RequireComponent(typeof(SilahKullanimi))]
    public class AtisEfektleri : MonoBehaviour
    {
        [Header("Malzemeler")]
        public Material ParcacikEkle, ParcacikKarisim, IzMalzeme, DelikMalzeme, KanLekeMalzeme;
        [Header("Namlu")]
        public Color AlevRengi = new(1f, 0.72f, 0.35f);
        [Tooltip("Namlu ışığının süresi (sn)")] public float AlevSuresi = 0.05f;
        public float AlevIsik = 6f, AlevMenzil = 4f;
        [Header("Mermi izi")]
        public bool IzAcik = true;
        [Tooltip("İzin görünme süresi (sn) — tabancada kısa ve ince")] public float IzSuresi = 0.06f;
        public float IzKalinlik = 0.012f;
        [Header("Hedef")]
        public Color KanRengi = new(0.36f, 0.02f, 0.02f);   // koyu kırmızı
        [Tooltip("Aynı anda en çok kaç iz (delik + leke)")] public int EnCokIz = 30;
        [Tooltip("İz kaybolma süresi (sn)")] public float IzOmru = 20f;
        public float DelikBoyu = 0.07f, LekeBoyu = 0.45f;
        [Tooltip("Kurdun arkasında kan lekesi arama uzaklığı (m)")] public float LekeUzaklik = 3f;

        public Transform NamluUcu;
        public ParticleSystem AlevPS { get; private set; }
        public ParticleSystem DumanPS { get; private set; }
        public ParticleSystem KanPS { get; private set; }
        public ParticleSystem KanSisPS { get; private set; }
        public ParticleSystem KivilcimPS { get; private set; }
        public Light AlevIsigi { get; private set; }
        public LineRenderer Iz { get; private set; }
        public int DelikSayisi { get; private set; }
        public int LekeSayisi { get; private set; }
        public int IzSayisi => izler.Sayi;
        public EfektTuru SonTur { get; private set; }

        SilahKullanimi s; float alevGecen = 99f, izGecen = 99f; Halka<DecalProjector> izler;
        readonly Dictionary<DecalProjector, float> izYas = new();

        void Awake()
        {
            s = GetComponent<SilahKullanimi>();
            izler = new Halka<DecalProjector>(EnCokIz);
            Hazirla();
        }
        void OnEnable() { if (s == null) s = GetComponent<SilahKullanimi>(); s.AtesEdildi += Goster; }
        void OnDisable() { if (s != null) s.AtesEdildi -= Goster; }

        static Material Yedek(ref Material m, string shader, bool ekle)
        {
            if (m != null) return m;
            var sh = Shader.Find(shader); if (sh == null) return null;
            m = new Material(sh);
            if (ekle && m.HasProperty("_Blend")) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); }
            return m;
        }

        void Hazirla()
        {
            if (AlevPS != null) return;
            Yedek(ref ParcacikEkle, "Universal Render Pipeline/Particles/Unlit", true);
            Yedek(ref ParcacikKarisim, "Universal Render Pipeline/Particles/Unlit", false);
            Yedek(ref IzMalzeme, "Universal Render Pipeline/Particles/Unlit", true);
            var kok = new GameObject("AtisEfektleri").transform; kok.SetParent(transform, false);

            AlevPS = Parcacik(kok, "namlu_alevi", ParcacikEkle, 0.04f, new Vector2(0.10f, 0.18f), new Vector2(0.4f, 1.2f), AlevRengi, 0f, true);
            DumanPS = Parcacik(kok, "namlu_dumani", ParcacikKarisim, 0.6f, new Vector2(0.05f, 0.12f), new Vector2(0.15f, 0.4f), new Color(0.7f, 0.7f, 0.7f, 0.18f), -0.05f, true);
            var dsz = DumanPS.sizeOverLifetime; dsz.enabled = true; dsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 3.5f));
            KanPS = Parcacik(kok, "kan", ParcacikKarisim, 0.4f, new Vector2(0.03f, 0.07f), new Vector2(1.2f, 3.5f), KanRengi, 1f, false);
            // kan isabeti = kısa sis bulutu (uzaktan da okunur) + damlalar
            KanSisPS = Parcacik(KanPS.transform, "kan_sisi", ParcacikKarisim, 0.22f, new Vector2(0.18f, 0.32f), new Vector2(0.2f, 0.8f), new Color(KanRengi.r * 1.3f, KanRengi.g, KanRengi.b, 0.75f), 0.05f, false);
            var ksz = KanSisPS.sizeOverLifetime; ksz.enabled = true; ksz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            KivilcimPS = Parcacik(kok, "kivilcim_toz", ParcacikEkle, 0.18f, new Vector2(0.008f, 0.02f), new Vector2(2f, 5f), new Color(1f, 0.8f, 0.45f), 1f, false);
            var toz = Parcacik(KivilcimPS.transform, "toz", ParcacikKarisim, 0.5f, new Vector2(0.04f, 0.1f), new Vector2(0.2f, 0.7f), new Color(0.55f, 0.5f, 0.45f, 0.35f), 0.1f, false);
            var tsz = toz.sizeOverLifetime; tsz.enabled = true; tsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 2.5f));

            var ig = new GameObject("namlu_isigi"); ig.transform.SetParent(kok, false);
            AlevIsigi = ig.AddComponent<Light>(); AlevIsigi.type = LightType.Point; AlevIsigi.color = AlevRengi;
            AlevIsigi.range = AlevMenzil; AlevIsigi.intensity = 0f; AlevIsigi.shadows = LightShadows.None; AlevIsigi.enabled = false;

            var izGo = new GameObject("mermi_izi"); izGo.transform.SetParent(kok, false);
            Iz = izGo.AddComponent<LineRenderer>(); Iz.useWorldSpace = true; Iz.positionCount = 2; Iz.sharedMaterial = IzMalzeme;
            Iz.widthCurve = new AnimationCurve(new Keyframe(0, IzKalinlik * 0.4f), new Keyframe(1, IzKalinlik));
            Iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Iz.receiveShadows = false; Iz.enabled = false;
        }

        ParticleSystem Parcacik(Transform ust, string ad, Material m, float omur, Vector2 boy, Vector2 hiz, Color renk, float yercekimi, bool konide)
        {
            var go = new GameObject(ad); go.transform.SetParent(ust, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var a = ps.main; a.playOnAwake = false; a.loop = false; a.startLifetime = new ParticleSystem.MinMaxCurve(omur * 0.6f, omur);
            a.startSize = new ParticleSystem.MinMaxCurve(boy.x, boy.y); a.startSpeed = new ParticleSystem.MinMaxCurve(hiz.x, hiz.y);
            a.startColor = renk; a.gravityModifier = yercekimi; a.simulationSpace = ParticleSystemSimulationSpace.World; a.maxParticles = 200;
            var e = ps.emission; e.enabled = false;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = konide ? 12f : 35f; sh.radius = 0.005f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        Transform Namlu()
        {
            if (NamluUcu != null) return NamluUcu;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "namlu_ucu") return NamluUcu = t;
            return null;
        }

        /// Bir atışın bütün efektleri (SilahKullanimi.AtesEdildi).
        public void Goster(IsabetSonucu r, Vector3 kaynak, Vector3 yon)
        {
            Hazirla();
            var n = Namlu();
            var np = n != null ? n.position : kaynak; var nf = n != null ? n.forward : yon;
            // namlu
            Yerlestir(AlevPS.transform, np, nf); AlevPS.Emit(4);
            Yerlestir(DumanPS.transform, np, nf); DumanPS.Emit(3);
            AlevIsigi.transform.position = np + nf * 0.05f; AlevIsigi.enabled = true; alevGecen = 0f;
            // yol
            float menzil = s != null && s.Veri != null ? s.Veri.Degerler.Menzil : 60f;
            if (IzAcik) { Iz.SetPosition(0, np); Iz.SetPosition(1, EfektHesap.IzSonu(r, kaynak, yon, menzil)); Iz.enabled = true; izGecen = 0f; }
            // hedef
            SonTur = EfektHesap.Tur(r);
            if (SonTur == EfektTuru.Kan)
            {
                // mermi geldiği yöne ve biraz çıkışa doğru püskürür
                Yerlestir(KanPS.transform, r.Nokta, (-yon + r.Normal).sqrMagnitude > 1e-4f ? (-yon * 0.6f + r.Normal) : -yon); KanPS.Emit(18); KanSisPS.transform.SetPositionAndRotation(r.Nokta, KanPS.transform.rotation); KanSisPS.Emit(4);
                Yerlestir(KanPS.transform, r.Nokta, yon); KanPS.Emit(12);
                if (Physics.Raycast(r.Nokta + yon * 0.05f, yon, out var h, LekeUzaklik, 1 << 0, QueryTriggerInteraction.Ignore)) { IzBirak(h.point, h.normal, KanLekeMalzeme, LekeBoyu); LekeSayisi++; }
                else if (Physics.Raycast(r.Nokta, Vector3.down, out h, LekeUzaklik, 1 << 0, QueryTriggerInteraction.Ignore)) { IzBirak(h.point, h.normal, KanLekeMalzeme, LekeBoyu * 0.8f); LekeSayisi++; }
            }
            else if (SonTur == EfektTuru.Kivilcim)
            {
                Yerlestir(KivilcimPS.transform, r.Nokta, Vector3.Reflect(yon, r.Normal) * 0.5f + r.Normal);
                KivilcimPS.Emit(10); KivilcimPS.transform.GetChild(0).GetComponent<ParticleSystem>().Emit(6);
                IzBirak(r.Nokta, r.Normal, DelikMalzeme, DelikBoyu); DelikSayisi++;
            }
        }

        static void Yerlestir(Transform t, Vector3 p, Vector3 ileri) { t.position = p; if (ileri.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(ileri.normalized); }

        void IzBirak(Vector3 p, Vector3 normal, Material m, float boy)
        {
            if (m == null) return;
            var go = new GameObject(m == DelikMalzeme ? "mermi_deligi" : "kan_lekesi");
            go.transform.position = p + normal * 0.02f;
            go.transform.rotation = Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            var d = go.AddComponent<DecalProjector>(); d.material = m;
            float b = boy * Random.Range(0.85f, 1.15f); d.size = new Vector3(b, b, 0.1f); d.pivot = Vector3.zero;
            izYas[d] = 0f;
            var eski = izler.Ekle(d);
            if (eski != null) { izYas.Remove(eski); Destroy(eski.gameObject); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (AlevIsigi != null && AlevIsigi.enabled)
            {
                alevGecen += dt; float k = EfektHesap.Sonum(alevGecen, AlevSuresi);
                AlevIsigi.intensity = AlevIsik * k; if (k <= 0f) AlevIsigi.enabled = false;
            }
            if (Iz != null && Iz.enabled)
            {
                izGecen += dt; float k = EfektHesap.Sonum(izGecen, IzSuresi);
                var c = new Color(1f, 0.9f, 0.7f, 0.55f * k); Iz.startColor = c; Iz.endColor = c;
                if (k <= 0f) Iz.enabled = false;
            }
            if (izYas.Count > 0)
            {
                List<DecalProjector> sil = null;
                foreach (var d in izler.Hepsi)
                {
                    if (d == null || !izYas.ContainsKey(d)) continue;
                    float y = izYas[d] += dt;
                    d.fadeFactor = Mathf.Clamp01((IzOmru - y) / 2f);   // son 2 sn'de solar
                    if (y >= IzOmru) (sil ??= new()).Add(d);
                }
                if (sil != null) foreach (var d in sil) { izYas.Remove(d); d.gameObject.SetActive(false); }
            }
        }
    }
}
