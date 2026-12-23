// Temel kurt Unity'ye doğru girdi mi, kurulum doğru mu
// (Humanoid + Jaw, T-poz boyu, iki malzeme + ışıma, kurt_dusman animatörü, Kurt_Dusman prefab, çene açı hesabı).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class TemelKurtAktarimTestleri
    {
        const string Klasor = "Assets/Karakterler/TemelKurt/";
        const string Fbx = Klasor + "temel_kurt.fbx";

        static GameObject Model()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Assert.IsNotNull(go, "FBX yok: " + Fbx);
            return go;
        }

        [Test]
        public void Rig_Humanoid_AvatarGecerli_JawEslesmis()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            Assert.IsNotNull(imp, "ModelImporter yok");
            Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            Assert.IsNotNull(avatar, "Avatar oluşmamış");
            Assert.IsTrue(avatar.isValid && avatar.isHuman, "Avatar geçersiz / insan değil");
            var eslesen = imp.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
            foreach (var k in HumanTrait.BoneName.Where((ad, i) => HumanTrait.RequiredBone(i)))
                Assert.IsTrue(eslesen.ContainsKey(k), "Eşleşmeyen zorunlu kemik: " + k);
            Assert.IsTrue(eslesen.TryGetValue("Jaw", out var j) && j == "Jaw", "Jaw kemiği Humanoid'e eşlenmemiş");
        }

        [Test]
        public void Boy_TPoz_AyakZeminde_IleriArtiZ()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var m = new Mesh(); smr.BakeMesh(m, true);
                var b = m.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
                float boy = b.Max(v => v.y) - b.Min(v => v.y);
                Assert.That(boy, Is.InRange(1.98f, 2.15f), "Boy (T-poz; Blender 2,0615)");
                Assert.AreEqual(0f, b.Min(v => v.y), 0.03f, "Ayak zemini");
                Object.DestroyImmediate(m);
                var anim = go.GetComponent<Animator>();
                Assert.Greater(anim.GetBoneTransform(HumanBodyBones.LeftToes).position.z,
                               anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.z, "Karakter +Z'ye bakmıyor");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Malzemeler_GovdeIsimali_GozKirmiziIsikli()
        {
            var govde = AssetDatabase.LoadAssetAtPath<Material>(Klasor + "temel_kurt_mat.mat");
            var goz = AssetDatabase.LoadAssetAtPath<Material>(Klasor + "temel_kurt_goz.mat");
            Assert.IsNotNull(govde, "gövde malzemesi yok"); Assert.IsNotNull(goz, "göz malzemesi yok");
            Assert.IsNotNull(govde.GetTexture("_BaseMap"), "renk");
            Assert.IsNotNull(govde.GetTexture("_BumpMap"), "normal");
            Assert.IsNotNull(govde.GetTexture("_MetallicGlossMap"), "metal-parlaklık");
            Assert.IsNotNull(govde.GetTexture("_EmissionMap"), "ışıma dokusu (damarlar)");
            Assert.IsTrue(govde.IsKeywordEnabled("_EMISSION"), "gövde ışıma kapalı");
            Assert.AreEqual(8f, govde.GetColor("_EmissionColor").r, 0.01f, "damar ışıma gücü 8");
            Assert.IsTrue(goz.IsKeywordEnabled("_EMISSION"), "göz ışıma kapalı");
            var e = goz.GetColor("_EmissionColor");
            Assert.Greater(e.r, 1f); Assert.AreEqual(0f, e.g, 1e-4f); Assert.AreEqual(0f, e.b, 1e-4f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Kurt_Dusman.prefab");
            Assert.IsNotNull(prefab, "Kurt_Dusman prefab yok");
            var mats = prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials;
            CollectionAssert.AreEquivalent(new[] { govde, goz }, mats, "prefab malzemeleri");
        }

        // Koşu = mutant koşu; mutant yürüyüş/koşuda kollar
        // sadeleşir ("KolSade" katmanı); saldırılar ve kükreme bacakları OYNATMAZ — pençe + kükreme yalnız gövde/kafa/
        // kollar ("SaldiriUst"), kılıç yalnız kollar ("SaldiriKol").
        [Test]
        public void Denetleyici_HareketVeSaldiriDurumlari()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Klasor + "kurt_dusman.controller");
            Assert.IsNotNull(ac, "kurt_dusman.controller yok");
            var p = ac.parameters.ToDictionary(x => x.name, x => x.type);
            foreach (var ad in new[] { "Hiz", "AnimHiz" }) Assert.AreEqual(AnimatorControllerParameterType.Float, p[ad], ad);
            foreach (var ad in new[] { "Saldir", "Darbe", "Kukre", "Ol" }) Assert.AreEqual(AnimatorControllerParameterType.Trigger, p[ad], ad);
            Assert.AreEqual(AnimatorControllerParameterType.Int, p["SaldiriNo"]);
            Assert.AreEqual(AnimatorControllerParameterType.Bool, p["Sinsi"]);
            Assert.IsFalse(p.ContainsKey("KosuEgim"), "jog karışımı kaldırıldı");
            var L = ac.layers.ToDictionary(l => l.name);
            var d = ac.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            var bt = d["Hareket"].motion as BlendTree;
            // koşu ayrı durum ("Kosu", ayak IK kapalı); Hareket = durma + yürüme (ayak IK açık)
            CollectionAssert.AreEqual(new[] { "Idle_Loop", "103_mutant_yuru" }, bt.children.Select(c => c.motion.name).ToArray());
            Assert.AreEqual("104_mutant_kosu_dik", d["Kosu"].motion.name);
            Assert.AreEqual("Hit_Chest_dengeli", d["Darbe"].motion.name);
            Assert.AreEqual("Death01", d["Olum"].motion.name); Assert.AreEqual(0.7f, d["Olum"].speed, 1e-4f, "ölüm 0,7");
            CollectionAssert.AreEqual(new[] { "Crouch_Idle_Loop", "Crouch_Fwd_Loop" }, ((BlendTree)d["Sinsi"].motion).children.Select(c => c.motion.name).ToArray());

            bool Aktif(AvatarMask m, AvatarMaskBodyPart b) => m.GetHumanoidBodyPartActive(b);
            var kol = L["KolSade"]; Assert.That(kol.defaultWeight, Is.InRange(0.05f, 0.95f));
            Assert.IsTrue(Aktif(kol.avatarMask, AvatarMaskBodyPart.LeftArm) && Aktif(kol.avatarMask, AvatarMaskBodyPart.RightArm));
            Assert.IsFalse(Aktif(kol.avatarMask, AvatarMaskBodyPart.LeftLeg) || Aktif(kol.avatarMask, AvatarMaskBodyPart.Body));

            var ust = L["SaldiriUst"]; Assert.AreEqual(1f, ust.defaultWeight);
            foreach (var b in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm })
                Assert.IsTrue(Aktif(ust.avatarMask, b), "SaldiriUst " + b);
            foreach (var b in new[] { AvatarMaskBodyPart.LeftLeg, AvatarMaskBodyPart.RightLeg, AvatarMaskBodyPart.Root })
                Assert.IsFalse(Aktif(ust.avatarMask, b), "SaldiriUst bacak/kök oynatmamalı " + b);
            var us = ust.stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            Assert.IsNull(ust.stateMachine.defaultState.motion, "boş varsayılan durum");
            Assert.AreEqual("110_mutant_pence", us["Saldiri1"].motion.name); Assert.AreEqual("Saldiri", us["Saldiri1"].tag);
            Assert.AreEqual("111_mutant_kukreme", us["Kukreme"].motion.name); Assert.AreEqual("Kukreme", us["Kukreme"].tag);

            var ks = L["SaldiriKol"]; Assert.AreEqual(1f, ks.defaultWeight);
            Assert.IsTrue(Aktif(ks.avatarMask, AvatarMaskBodyPart.RightArm) && Aktif(ks.avatarMask, AvatarMaskBodyPart.LeftArm));
            foreach (var b in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftLeg, AvatarMaskBodyPart.RightLeg })
                Assert.IsFalse(Aktif(ks.avatarMask, b), "SaldiriKol yalnız kollar " + b);
            var kss = ks.stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            Assert.AreEqual("Sword_Attack", kss["Saldiri2"].motion.name); Assert.AreEqual("Saldiri", kss["Saldiri2"].tag);
        }

        [Test]
        public void Darbe_KafaGeriGitmesiAzaltilmis()   // darbede kafa çok geriye gitmesin
        {
            var dengeli = AssetDatabase.LoadAssetAtPath<AnimationClip>(Klasor + "Hit_Chest_dengeli.anim");
            Assert.IsNotNull(dengeli, "Hit_Chest_dengeli yok");
            var asil = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx").OfType<AnimationClip>().First(c => c.name == "Hit_Chest");
            float Genlik(AnimationClip c, string ad)
            {
                var b = AnimationUtility.GetCurveBindings(c).First(x => x.propertyName == ad);
                var e = AnimationUtility.GetEditorCurve(c, b);
                float v0 = e.Evaluate(0f), m = 0f;
                for (int i = 0; i <= 40; i++) m = Mathf.Max(m, Mathf.Abs(e.Evaluate(c.length * i / 40f) - v0));
                return m;
            }
            // geriye yatma gövdeden de geliyor → omurga/göğüs öne-arka eğrileri de
            foreach (var ad in new[] { "Spine Front-Back", "Chest Front-Back", "UpperChest Front-Back" })
                Assert.LessOrEqual(Genlik(dengeli, ad), Genlik(asil, ad) * 0.6f + 1e-4f, ad);
            // Kafa klip boyunca sabit yukarı bakıyor (FBX T-pozunda kafa dik hizalı) → baş/boyun
            // öne-arka kasına sabit AŞAĞI eklenir; dengeli klipte ortalama değer asıldan en az 0,2 düşük olmalı (Unity: − = aşağı)
            float Ort(AnimationClip c, string ad)
            {
                var e = AnimationUtility.GetEditorCurve(c, AnimationUtility.GetCurveBindings(c).First(x => x.propertyName == ad));
                float t = 0f; for (int i = 0; i <= 40; i++) t += e.Evaluate(c.length * i / 40f); return t / 41f;
            }
            foreach (var ad in new[] { "Head Nod Down-Up", "Neck Nod Down-Up" })
                Assert.Less(Ort(dengeli, ad), Ort(asil, ad) - 0.2f, ad);
        }

        [Test]
        public void Prefab_DusmanBilesenleri_OyuncuDegil()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Kurt_Dusman.prefab");
            Assert.IsNotNull(prefab, "Kurt_Dusman prefab yok");
            var an = prefab.GetComponentInChildren<Animator>();
            Assert.IsNotNull(an); Assert.AreEqual("kurt_dusman", an.runtimeAnimatorController.name);
            Assert.IsFalse(an.applyRootMotion);
            Assert.IsNotNull(prefab.GetComponentInChildren<KurtCene>(), "çene bileşeni yok");
            Assert.IsNull(prefab.GetComponentInChildren<OyuncuGirdisi>(), "düşmanda oyuncu girdisi olmamalı");
            Assert.IsNotNull(prefab.GetComponent<CapsuleCollider>(), "isabet için kapsül yok");
        }

        [Test]
        public void CeneAcisi_SaldiriOrtasindaAcik_BastaSondaKapali()
        {
            Assert.AreEqual(0f, KurtCene.HedefAci("", 0.5f, 25f, 30f), 1e-4f);
            Assert.AreEqual(0f, KurtCene.HedefAci("Saldiri", 0.05f, 25f, 30f), 1e-4f);
            Assert.AreEqual(25f, KurtCene.HedefAci("Saldiri", 0.45f, 25f, 30f), 1e-4f);
            Assert.AreEqual(0f, KurtCene.HedefAci("Saldiri", 0.9f, 25f, 30f), 1e-4f);
            Assert.AreEqual(30f, KurtCene.HedefAci("Kukreme", 0.45f, 25f, 30f), 1e-4f);
            Assert.Greater(KurtCene.HedefAci("Olum", 0.95f, 25f, 30f), 10f);
        }

        // koşuda üst gövde daha dik, kol ağırlığı 0,5; yürüyüşte 0,8
        [Test]
        public void KurtKatman_HizaGoreKol()
        {
            Assert.AreEqual(0.8f, KurtKatman.KolAgirligi(0f, 1.146f, 2.549f, 0.8f, 0.5f), 1e-4f);
            Assert.AreEqual(0.8f, KurtKatman.KolAgirligi(1.146f, 1.146f, 2.549f, 0.8f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, KurtKatman.KolAgirligi(2.549f, 1.146f, 2.549f, 0.8f, 0.5f), 1e-4f);
        }

        [Test]
        // diklik ayrı katmanda değil (katman eğimi artırıyor: 39,5° → 47,3°), koşu klibinin kök dönüşünde
        public void KosuDik_VePrefabAyarlari()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Klasor + "kurt_dusman.controller");
            Assert.IsFalse(ac.layers.Any(l => l.name == "GovdeDik"), "GovdeDik kaldırılmalı");
            // Ayaklar gövdenin önünde kalmasın: dik koşu klibinde uyluk öne-arka telafisi var (asıldan ≥ 0,1 fazla)
            var dik = AssetDatabase.LoadAssetAtPath<AnimationClip>(Klasor + "104_mutant_kosu_dik.anim");
            var asilK = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyonlar/Mixamo/Mutant/104_mutant_kosu.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            float Ort(AnimationClip c, string ad)
            {
                var e = AnimationUtility.GetEditorCurve(c, AnimationUtility.GetCurveBindings(c).First(x => x.propertyName == ad));
                float t = 0f; for (int i = 0; i <= 20; i++) t += e.Evaluate(c.length * i / 20f); return t / 21f;
            }
            Assert.Greater(Ort(dik, "Left Upper Leg Front-Back"), Ort(asilK, "Left Upper Leg Front-Back") + 0.1f, "uyluk telafisi yok");
            // ayak IK'sı telafiyi bastırıyor → Kosu'da kapalı; yürüyüşte açık (kapalıyken ayaklar öne savrulur)
            var st = ac.layers[0].stateMachine.states.ToDictionary(x => x.state.name, x => x.state);
            Assert.IsFalse(st["Kosu"].iKOnFeet, "Kosu ayak IK kapalı olmalı");
            Assert.IsTrue(st["Hareket"].iKOnFeet, "Hareket (yürüyüş) ayak IK açık olmalı");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Klasor + "Kurt_Dusman.prefab");
            var kk = prefab.GetComponentInChildren<KurtKatman>();
            Assert.IsNotNull(kk, "KurtKatman yok");
            Assert.AreEqual(0.8f, kk.YuruKol, 1e-4f); Assert.AreEqual(0.5f, kk.KosuKol, 1e-4f);
            var bt = (BlendTree)ac.layers[0].stateMachine.states.First(s => s.state.name == "Hareket").state.motion;
            Assert.AreEqual(bt.children[1].threshold, kk.YuruHiz, 1e-4f); Assert.Greater(kk.KosuHiz, kk.YuruHiz);
        }
    }
}
