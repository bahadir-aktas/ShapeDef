// Tank kurdu Unity'ye doğru girdi mi, kurulumu doğru mu
// (Humanoid, 2,00 m, yön, malzeme; hızlar; mutant + insan animatörleri; Tank_Oyuncu prefab; deneme sahnesi).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class TankAktarimTestleri
    {
        const string Klasor = "Assets/Karakterler/Tank/";
        const string Fbx = Klasor + "tank.fbx";

        static GameObject Model()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Assert.IsNotNull(go, "FBX yok: " + Fbx);
            return go;
        }

        [Test]
        public void Rig_Humanoid_AvatarGecerli()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            Assert.IsNotNull(imp, "ModelImporter yok");
            Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            Assert.IsNotNull(avatar, "Avatar oluşmamış");
            Assert.IsTrue(avatar.isValid && avatar.isHuman, "Avatar geçersiz / insan değil");
            var eslesen = imp.humanDescription.human.Select(h => h.humanName).ToList();
            foreach (var k in HumanTrait.BoneName.Where((ad, i) => HumanTrait.RequiredBone(i)))
                Assert.Contains(k, eslesen, "Eşleşmeyen zorunlu kemik: " + k);
        }

        [Test]
        public void Boy_200_AyakZeminde_IleriArtiZ()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var m = new Mesh();
                smr.BakeMesh(m, true);
                var b = m.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
                // FBX T-pozda (dik gövde, düz bacak) → boy dinlenmedeki 2,00'dan biraz uzun; asıl boy Blender'da (2,000) ölçülü
                float boy = b.Max(v => v.y) - b.Min(v => v.y);
                Assert.That(boy, Is.InRange(1.98f, 2.25f), "Boy (T-poz)");
                Assert.AreEqual(0f, b.Min(v => v.y), 0.03f, "Ayak zemini");
                Object.DestroyImmediate(m);
                var anim = go.GetComponent<Animator>();
                Assert.Greater(anim.GetBoneTransform(HumanBodyBones.LeftToes).position.z,
                               anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.z, "Karakter +Z'ye bakmıyor");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // Unity Humanoid dosyadaki duruşu T-poz sayar; dosya Tank'ın kambur + çapraz bacaklı + kollar
        // aşağı dinlenme duruşunda olursa o duruş her animasyona eklenip yürüyüşü bozar. FBX T-pozda olmalı.
        [Test]
        public void TPoz_KollarYatay_BacaklarDikVeParalel_GovdeDik()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var a = go.GetComponent<Animator>();
                Vector3 Yon(HumanBodyBones x, HumanBodyBones y) => (a.GetBoneTransform(y).position - a.GetBoneTransform(x).position).normalized;
                // Unity'de karakter +Z'ye bakar → solu −X (Blender'da +X)
                Assert.Less(Yon(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm).x, -0.97f, "sol kol yana yatay değil");
                Assert.Greater(Yon(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm).x, 0.97f, "sağ kol yana yatay değil");
                Assert.Less(Yon(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand).x, -0.97f, "sol ön kol");
                foreach (var (u, d, f) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                                                  (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
                {
                    Assert.Less(Yon(u, d).y, -0.97f, u + " dik değil");
                    Assert.Less(Yon(d, f).y, -0.97f, d + " dik değil");
                }
                float onArka = a.GetBoneTransform(HumanBodyBones.LeftFoot).position.z - a.GetBoneTransform(HumanBodyBones.RightFoot).position.z;
                Assert.AreEqual(0f, onArka, 0.02f, "ayaklar aynı hizada değil (çapraz duruş)");
                Assert.Greater(Yon(HumanBodyBones.Hips, HumanBodyBones.Head).y, 0.97f, "gövde dik değil");
                Assert.Greater(Yon(HumanBodyBones.Neck, HumanBodyBones.Head).y, 0.95f, "boyun dik değil");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Malzeme_UcDokuBagli()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Klasor + "tank_mat.mat");
            Assert.IsNotNull(mat, "tank_mat yok");
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), "renk");
            Assert.IsNotNull(mat.GetTexture("_BumpMap"), "normal");
            Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), "metal-parlaklık");
            var smr = Model().GetComponentInChildren<SkinnedMeshRenderer>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Tank_Oyuncu.prefab");
            Assert.IsNotNull(prefab, "Tank_Oyuncu prefab yok");
            Assert.AreEqual(mat, prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial, "prefab malzemesi");
        }

        [Test]
        public void Hiz_Degerleri()
        {
            var a = AssetDatabase.LoadAssetAtPath<HareketAyari>(Klasor + "tank_hareket.asset");
            Assert.IsNotNull(a, "tank_hareket yok");
            // mutant yürüme doğal hızı (Tank'ta 1,31) — ağır karakter
            Assert.AreEqual(1.3f, a.Degerler.Hiz, 1e-4f);
            Assert.AreEqual(0.8f, a.Degerler.GeriHiz, 1e-4f);
            Assert.AreEqual(0.9f, a.Degerler.YanHiz, 1e-4f);
            // model ×1,15 (2,0 → 2,3 m), kapsül de
            Assert.AreEqual(2.3f, a.Degerler.KapsulYukseklik, 1e-4f, "kapsül = boy × 1,15");
            Assert.AreEqual(0.4f, a.Degerler.KapsulYaricap, 1e-4f, "Tank geniş: kapsül yarıçapı 0,4");
        }

        // klip hızları TANK ÜSTÜNDE ölçüldü (humanScale 1,183; basma evresi): mutant koşu 2,87, insan koşu 4,84
        [TestCase("kurt_mutant", "103_mutant_yuru", 1.31f)]   // ileri = mutant yürüme
        [TestCase("kurt_insan", "running", 4.84f)]
        public void Animator_IleriKlip(string ad, string ileriKlip, float klipHizi)
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Klasor + ad + ".controller");
            Assert.IsNotNull(ac, ad + " yok");
            var bt = ac.layers[0].stateMachine.defaultState.motion as BlendTree;
            Assert.IsNotNull(bt, "Hareket karışımı yok");
            var ileri = bt.children.First(c => Mathf.Abs(c.position.x) < 1e-3f && c.position.y > 0.5f && c.motion.name == ileriKlip);
            Assert.AreEqual(klipHizi, ileri.position.y, 0.01f, "ileri klip konumu = klip hızı");
            Assert.IsTrue(((AnimationClip)ileri.motion).isLooping, "ileri klip döngülü");
        }

        [Test]
        public void Prefab_MutantVarsayilan_KlipHizlari()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Tank_Oyuncu.prefab");
            Assert.IsNotNull(p, "prefab yok");
            Assert.AreEqual("tank_hareket", p.GetComponent<KarakterHareket>().Ayar.name);
            Assert.AreEqual("kurt_mutant", p.GetComponentInChildren<Animator>().runtimeAnimatorController.name);
            var ka = p.GetComponent<KarakterAnimasyon>();
            // model ×1,15 → adım (klip hızı) da ×1,15
            Assert.AreEqual(1.31f * 1.15f, ka.KlipIleri, 0.01f);
            Assert.AreEqual(2.95f * 1.224f * 1.15f, ka.KlipGeri, 0.02f);
            Assert.AreEqual(2.4f * 1.224f * 1.15f, ka.KlipYan, 0.02f);
            Assert.AreEqual(1.15f, p.GetComponentInChildren<Animator>().transform.localScale.x, 1e-4f, "oyun boyutu ×1,15");
        }

        // duruş düzeltmesi YOK: gövdeyi dikleştirmek karakterin formunu bozuyor
        [Test]
        public void Prefab_DurusDuzeltmeYok_FormKorunur()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Tank_Oyuncu.prefab");
            Assert.IsFalse(p.GetComponentsInChildren<MonoBehaviour>().Any(m => m != null && m.GetType().Name == "DurusDuzeltme"),
                           "duruş düzeltmesi kaldırılmalı");
        }

        // Form korunur: kollar yana açılmaz, triceps geride / ön kol önde, bir miktar kambur,
        // uyluk hafif öne yatar (adım sağlam basar). Üst gövde + kollar tasarım duruşundan, bacaklar yürümeden
        [Test]
        public void TasarimDurusu_KlibiVar_TPozKaresiAtlanir()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            var k = imp.clipAnimations.FirstOrDefault(c => c.name == "tasarim_durusu");
            Assert.IsNotNull(k, "tasarim_durusu klibi yok");
            Assert.Greater(k.firstFrame, imp.defaultClipAnimations.First(c => c.takeName.EndsWith("tasarim_durusu")).firstFrame,
                           "T-poz karesi atlanmıyor");
            Assert.IsTrue(k.loopTime);
            // Dururken eller titremesin: klip T-poz karesine komşu olmamalı (eğri yumuşatması
            // T-poza taşır, tek karelik döngü her 1/30 sn'de kolu savurur) → en az 3 kare uzakta ve en az 3 kare uzun
            var d = imp.defaultClipAnimations.First(c => c.takeName.EndsWith("tasarim_durusu"));
            Assert.GreaterOrEqual(k.firstFrame - d.firstFrame, 3f, "T-poz karesine çok yakın");
            Assert.GreaterOrEqual(k.lastFrame - k.firstFrame, 3f, "klip çok kısa");
        }

        [Test]
        public void Mutant_GovdeVeKolKatmanlari()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Klasor + "kurt_mutant.controller");
            var g = ac.layers.FirstOrDefault(l => l.name == "Govde");
            var k = ac.layers.FirstOrDefault(l => l.name == "Kollar");
            Assert.IsNotNull(g.avatarMask, "Govde katmanı yok");
            Assert.IsNotNull(k.avatarMask, "Kollar katmanı yok");
            Assert.IsTrue(g.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body) && g.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head));
            Assert.IsFalse(g.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg), "Govde bacakları ezmemeli");
            Assert.IsTrue(k.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm) && k.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm));
            Assert.IsFalse(k.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body));
            Assert.That(k.defaultWeight, Is.InRange(0.8f, 1f), "kollar çoğunlukla tasarım duruşunda (yana açılmaz)");
            Assert.That(g.defaultWeight, Is.InRange(0.5f, 0.9f), "gövde tasarım kamburu + az yürüme hareketi");
            Assert.AreEqual("tasarim_durusu", ((AnimationClip)k.stateMachine.defaultState.motion).name);
        }

        [Test]
        public void Prefab_AgirYurume_Cokme()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Tank_Oyuncu.prefab");
            var a = p.GetComponentInChildren<AgirYurume>();
            Assert.IsNotNull(a, "AgirYurume yok");
            // çökme 0,06 m → uyluk ~13,6° öne yatar
            Assert.AreEqual(0.06f, a.Cokme, 1e-4f, "çökme 6 cm");
            // Ayaklar içe basıyor görünmesin: ayak arası 0,30 m = kalça eklemleri arası
            Assert.That(a.AyakAcikligi, Is.InRange(0.04f, 0.15f), "ayak dışa açıklığı");
            Assert.That(a.AyakDisaAci, Is.InRange(3f, 15f), "ayak ucu dışa açısı");
        }

        // Unity'nin OnAnimatorIK'sı arka plan çekiminde çalışmıyor → kendi 2 kemik IK'mız
        [Test]
        public void AgirYurume_IkiKemikIK_AyakHedefte_DizOnde()
        {
            var kok = new GameObject("kok");
            try
            {
                var ust = new GameObject("uyluk").transform; ust.SetParent(kok.transform); ust.position = new Vector3(0, 1f, 0);
                var alt = new GameObject("baldir").transform; alt.SetParent(ust); alt.position = new Vector3(0, 0.55f, 0.02f);
                var ayak = new GameObject("ayak").transform; ayak.SetParent(alt); ayak.position = new Vector3(0, 0.1f, 0);
                var ayakRot = ayak.rotation;
                var hedef = new Vector3(0, 0.1f, 0); ust.position += Vector3.down * 0.1f;   // kalça 10 cm iner, ayak yerinde kalmalı
                AgirYurume.Coz(ust, alt, ayak, hedef, Vector3.forward);
                Assert.Less((ayak.position - hedef).magnitude, 0.005f, "ayak hedefte değil");
                Assert.Greater(alt.position.z, 0.05f, "diz öne bükülmedi");
                Assert.AreEqual(0.45f, (alt.position - ust.position).magnitude, 0.001f, "uyluk boyu değişti");
            }
            finally { Object.DestroyImmediate(kok); }
        }

        // Serbest bakış: tuş basılıyken kamera karakterin önüne dönebilir
        [Test]
        public void SerbestBakis_TusVar_SolAlt()
        {
            var a = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Ayarlar/Girdi/Resources/OyunGirdi.inputactions");
            var e = a.FindActionMap("Oyuncu").FindAction("SerbestBakis");
            Assert.IsNotNull(e, "SerbestBakis eylemi yok");
            Assert.IsTrue(e.bindings.Any(b => b.path == "<Keyboard>/leftAlt"), "Sol Alt bağlı değil");
        }

        [Test]
        public void SerbestBakis_BirakincaGeriDoner()
        {
            float y = Oyun.Kamera.KameraHesap.GeriDon(170f, 10f, 720f, 0.1f);   // 160° fark, 720°/sn → 0,1 sn'de 72°
            Assert.AreEqual(98f, y, 0.01f);
            Assert.AreEqual(10f, Oyun.Kamera.KameraHesap.GeriDon(12f, 10f, 720f, 0.1f), 0.01f, "yakınsa tam oturur");
            Assert.AreEqual(-20f + 360f, Mathf.Repeat(Oyun.Kamera.KameraHesap.GeriDon(350f, -20f, 720f, 1f), 360f), 0.01f, "en kısa yoldan");
        }

        [Test]
        public void Sahne_A3_TankVar()
        {
            var s = EditorSceneManager.OpenScene("Assets/Sahneler/A3_deneme.unity", OpenSceneMode.Additive);
            try
            {
                var tank = s.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Tank_Oyuncu"));
                Assert.IsNotNull(tank, "A3_deneme'de Tank_Oyuncu yok");
            }
            finally { EditorSceneManager.CloseScene(s, true); }
        }

        [Test]
        public void KlipHizi_KarakteraOzel()   // ninja değerleri değişmez
        {
            Assert.AreEqual(5.335f, KarakterAnimasyon.YondekiKlipHizi(Vector2.up), 1e-3f);
            Assert.AreEqual(2.34f, KarakterAnimasyon.YondekiKlipHizi(Vector2.up, 2.34f, 2.95f, 2.4f), 1e-3f);
            Assert.AreEqual(2.95f, KarakterAnimasyon.YondekiKlipHizi(Vector2.down, 2.34f, 2.95f, 2.4f), 1e-3f);
        }
    }
}
