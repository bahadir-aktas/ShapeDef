// Kuzgun (tabanca) Unity'ye doğru girdi mi, kurulum doğru mu
// (FBX: 5.170 üçgen, 30,3 cm, namlu +Z, soketler; URP malzemeler; doku ayarları; Kuzgun prefab; ninjanın sağ elinde).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Oyun.Testler
{
    public class KuzgunAktarimTestleri
    {
        const string Klasor = "Assets/Silahlar/Kuzgun/";
        const string Fbx = Klasor + "kuzgun.fbx";
        const string Prefab = Klasor + "Kuzgun.prefab";
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";

        static GameObject Model()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Assert.IsNotNull(go, "FBX yok: " + Fbx);
            return go;
        }

        [Test]
        public void Fbx_UcgenBoyYon()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var mf = go.GetComponentInChildren<MeshFilter>();
                Assert.IsNotNull(mf, "MeshFilter yok");
                // Blender'da 5.170 üçgen; Unity aktarırken sıfır alanlı üçgeni atar (5.169) → ±5
                Assert.AreEqual(5170, mf.sharedMesh.triangles.Length / 3, 5, "üçgen (Blender: 5.170)");
                Assert.AreEqual(2, mf.sharedMesh.subMeshCount, "2 malzeme: gövde + mercek");
                var b = go.GetComponentInChildren<MeshRenderer>().bounds;   // dünya ekseninde (kök döndürülmemiş)
                Assert.That(b.size.z, Is.InRange(0.298f, 0.306f), "boy (namlu yönü +Z)");
                Assert.That(b.size.y, Is.InRange(0.150f, 0.160f), "yükseklik");
                Assert.That(b.size.x, Is.LessThan(0.045f), "genişlik");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Soketler_KabzaKokte_NamluOnde_NisanUstte()
        {
            var t = Model().transform;
            var kabza = t.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "kabza_tutma");
            var namlu = t.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "namlu_ucu");
            var nisan = t.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "nisan_noktasi");
            Assert.IsNotNull(kabza, "kabza_tutma yok"); Assert.IsNotNull(namlu, "namlu_ucu yok"); Assert.IsNotNull(nisan, "nisan_noktasi yok");
            Vector3 Yerel(Transform x) => t.InverseTransformPoint(x.position);
            Assert.Less(Yerel(kabza).magnitude, 0.002f, "köken = kabza");
            Assert.AreEqual(0.264f, Yerel(namlu).z, 0.004f, "namlu ucu kabzanın 26,4 cm önünde");
            Assert.AreEqual(0.045f, Yerel(namlu).y, 0.003f, "namlu ekseni kabzanın 4,5 cm üstünde");
            Assert.AreEqual(0f, Yerel(namlu).x, 0.002f);
            Assert.Greater(Yerel(nisan).y, Yerel(namlu).y, "nişan noktası namlunun üstünde");
            // ileri yön prefab'da düzeltilir (FBX boş nesne eksenleri Blender'dan farklı gelir) → oyunda kullanılan prefab sınanır
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).transform;
            var pn = p.GetComponentsInChildren<Transform>().First(x => x.name == "namlu_ucu");
            Assert.Greater(Vector3.Dot(pn.forward, p.forward), 0.99f, "namlu soketinin ileri yönü = silahın ileri yönü (mermi yönü)");
        }

        [Test]
        public void Dokular_NormalHaritasi_MetalDogrusal_2K()
        {
            var n = (TextureImporter)AssetImporter.GetAtPath(Klasor + "kuzgun_normal.png");
            Assert.AreEqual(TextureImporterType.NormalMap, n.textureType);
            var m = (TextureImporter)AssetImporter.GetAtPath(Klasor + "kuzgun_metal_parlaklik.png");
            Assert.IsFalse(m.sRGBTexture, "metal-parlaklık doğrusal olmalı");
            foreach (var d in new[] { "kuzgun_renk.png", "kuzgun_normal.png", "kuzgun_metal_parlaklik.png", "kuzgun_isima.png" })
                Assert.AreEqual(2048, ((TextureImporter)AssetImporter.GetAtPath(Klasor + d)).maxTextureSize, d);
        }

        [Test]
        public void Malzemeler_URP_GovdeIsimali_MercekSaydam()
        {
            var g = AssetDatabase.LoadAssetAtPath<Material>(Klasor + "kuzgun_mat.mat");
            var c = AssetDatabase.LoadAssetAtPath<Material>(Klasor + "kuzgun_mercek.mat");
            Assert.IsNotNull(g); Assert.IsNotNull(c);
            Assert.AreEqual("Universal Render Pipeline/Lit", g.shader.name);
            Assert.IsNotNull(g.GetTexture("_BaseMap")); Assert.IsNotNull(g.GetTexture("_BumpMap"));
            Assert.IsNotNull(g.GetTexture("_MetallicGlossMap")); Assert.IsNotNull(g.GetTexture("_EmissionMap"));
            Assert.IsTrue(g.IsKeywordEnabled("_EMISSION") && g.IsKeywordEnabled("_NORMALMAP") && g.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            Assert.Greater(g.GetColor("_EmissionColor").maxColorComponent, 1f, "ışıma HDR (kırmızı nokta, şeritler, pencereler)");
            Assert.AreEqual(1f, c.GetFloat("_Surface"), "mercek saydam (Transparent)");
            Assert.Less(c.GetColor("_BaseColor").a, 0.5f);
        }

        [Test]
        public void Prefab_IkiMalzemeSirali()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            Assert.IsNotNull(p, "prefab yok");
            var r = p.GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual(new[] { "kuzgun_mat", "kuzgun_mercek" }, r.sharedMaterials.Select(x => x.name).ToArray());
            Assert.IsFalse(p.GetComponentsInChildren<Collider>().Any(), "elde taşınan silahta çarpıştırıcı olmaz (karakteri itmesin)");
        }

        [Test]
        public void Ninja_SagElinde_NisandaNamluIleriUstuYukari()
        {
            // Ölçüt: Quaternius düz nişan duruşunda
            // namlu karakterin ilerisine, silahın üstü yukarıya bakar; kabza yumrukta (bilekten 3–12 cm).
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ninja));
            var ac = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath("Assets/_test_tutus.controller");
            try
            {
                var an = go.GetComponentInChildren<Animator>();
                var el = an.GetBoneTransform(HumanBodyBones.RightHand);
                var soket = el.Find("Silah_Soketi");
                Assert.IsNotNull(soket, "sağ elde Silah_Soketi yok");
                var kabza = soket.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "kabza_tutma");
                Assert.IsNotNull(kabza, "sokette Kuzgun yok");
                var c = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx").OfType<AnimationClip>()
                    .First(x => x.name == "Pistol_Aim_Neutral");
                ac.layers[0].stateMachine.AddState("k").motion = c;
                an.runtimeAnimatorController = ac;
                an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                an.Rebind(); an.Update(0f); an.Update(c.length);
                var namlu = soket.GetComponentsInChildren<Transform>().First(x => x.name == "namlu_ucu");
                var silah = soket.GetChild(0);
                Assert.Greater(Vector3.Dot(silah.forward, go.transform.forward), 0.95f, "nişanda namlu ileri");
                Assert.Greater(Vector3.Dot(silah.up, Vector3.up), 0.95f, "nişanda silahın üstü yukarı");
                Assert.Greater(Vector3.Dot((namlu.position - kabza.position).normalized, go.transform.forward), 0.9f);
                Assert.That(Vector3.Distance(kabza.position, el.position), Is.InRange(0.03f, 0.12f), "kabza yumrukta");
            }
            finally { Object.DestroyImmediate(go); AssetDatabase.DeleteAsset("Assets/_test_tutus.controller"); }
        }
    }
}
