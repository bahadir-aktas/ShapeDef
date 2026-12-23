// Kılıç izi (weapon trail): katananın kestiği doğrultuda, havayı kesse bile kısa süre kalan
// beyazımsı hafif iz. Savuruşun hızlı kısmında bıçağın süpürdüğü yüzey,
// uçta parlak / kabzaya doğru silik şerit. Unity TrailRenderer tek çizgi verir;
// bıçak yüzeyi için iki noktalı (kök + uç) şerit ağ kendimiz kurulur, noktalar arası Catmull-Rom ile yumuşatılır (60 fps'te savuruş köşeli görünmesin).
using System.Collections.Generic;
using UnityEngine;

namespace Oyun.Silah
{
    [RequireComponent(typeof(KatanaKullanimi))]
    public class KatanaIzi : MonoBehaviour
    {
        [Tooltip("Şerit malzemesi (saydam, köşe rengi kullanan; kurulum atar)")] public Material Malzeme;
        [Tooltip("İz rengi (alfa = en belirgin yerdeki saydamlık)")] public Color Renk = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Bir noktanın sönme süresi (sn)")] public float Omur = 0.2f;
        [Tooltip("İz değme anından bu kadar önce başlar / sonra biter (sn)")] public float Once = 0.12f, Sonra = 0.08f;
        [Range(0f, 1f), Tooltip("Şeridin bıçak üstünde başladığı yer (0 = tsuba, 1 = uç)")] public float Kok = 0.35f;
        [Range(1, 8), Tooltip("İki kare arası ara nokta sayısı (yumuşatma)")] public int Ara = 4;

        public int UcgenSayisi { get; private set; }
        public Vector3 SonUc { get; private set; }

        struct Ornek { public Vector3 Kok, Uc; public float Zaman; }
        readonly List<Ornek> ornek = new();
        readonly List<Vector3> ky = new(); readonly List<Color> kr = new(); readonly List<int> uc = new();
        KatanaKullanimi kk; GameObject izNesne; Mesh ag; float zaman;

        void Awake()
        {
            kk = GetComponent<KatanaKullanimi>();
            izNesne = new GameObject("KatanaIzi");   // dünya uzayında (karaktere bağlı değil: iz yerinde kalır)
            ag = new Mesh { name = "KatanaIzi" }; ag.MarkDynamic();
            izNesne.AddComponent<MeshFilter>().sharedMesh = ag;
            var r = izNesne.AddComponent<MeshRenderer>();
            r.sharedMaterial = Malzeme != null ? Malzeme : new Material(Shader.Find("Sprites/Default"));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void OnDestroy() { if (izNesne != null) Destroy(izNesne); if (ag != null) Destroy(ag); }
        void OnDisable() { ornek.Clear(); Ciz(); }

        void LateUpdate()   // animasyon pozundan sonra (bıçağın bu karedeki yeri)
        {
            zaman += Time.deltaTime;
            var c = kk.Cekirdek;
            if (c != null && c.Vuruyor)
            {
                float d = c.Simdiki.DegmeAni;
                if (c.Zaman >= d - Once && c.Zaman <= d + Sonra)
                {
                    var o = new Ornek { Kok = kk.BicakNokta(Kok), Uc = kk.BicakNokta(1f), Zaman = zaman };
                    if (ornek.Count > 0 && zaman - ornek[^1].Zaman > Once + Sonra + 0.05f) ornek.Clear();   // önceki savuruştan kopuk
                    ornek.Add(o); SonUc = o.Uc;
                }
            }
            while (ornek.Count > 0 && zaman - ornek[0].Zaman > Omur) ornek.RemoveAt(0);
            Ciz();
        }

        static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        void Ciz()
        {
            ky.Clear(); kr.Clear(); uc.Clear();
            int n = ornek.Count;
            if (n >= 2)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    var a0 = ornek[Mathf.Max(0, i - 1)]; var a1 = ornek[i]; var a2 = ornek[i + 1]; var a3 = ornek[Mathf.Min(n - 1, i + 2)];
                    int adim = i == n - 2 ? Ara + 1 : Ara;   // son parçada uç noktayı da ekle
                    for (int s = 0; s < adim; s++)
                    {
                        float t = s / (float)Ara;
                        float yas = zaman - Mathf.Lerp(a1.Zaman, a2.Zaman, t);
                        float a = Mathf.Clamp01(1f - yas / Omur); a *= a;   // hızlı sönme
                        ky.Add(CR(a0.Kok, a1.Kok, a2.Kok, a3.Kok, t)); kr.Add(new Color(Renk.r, Renk.g, Renk.b, 0f));            // kökte silik
                        ky.Add(CR(a0.Uc, a1.Uc, a2.Uc, a3.Uc, t)); kr.Add(new Color(Renk.r, Renk.g, Renk.b, Renk.a * a));      // uçta belirgin
                    }
                }
                for (int i = 0; i + 3 < ky.Count; i += 2) { uc.Add(i); uc.Add(i + 1); uc.Add(i + 2); uc.Add(i + 2); uc.Add(i + 1); uc.Add(i + 3); }
            }
            ag.Clear();
            if (uc.Count > 0) { ag.SetVertices(ky); ag.SetColors(kr); ag.SetTriangles(uc, 0); ag.RecalculateBounds(); }
            UcgenSayisi = uc.Count / 3;
        }
    }
}
