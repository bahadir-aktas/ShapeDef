// Yönlü koşu + 2B yön karışımı (karakter fareye bakar, WASD yöne göre klip).
// Silahsız klip seti + yöne göre hız (ileri 5,0 · geri 3,0 · yan 3,5). Kliplerin kendi hızları:
//   ileri 5,3 m/s · geri 2,95 · yanlar/çaprazlar 2,4 · merkez = durma.
//   Kollar zıplarken "KollarSade" katmanında (maske: yalnız kollar) sade durmadan gelir.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Oyun.Testler
{
    public class YonluKosuTestleri
    {
        const string M = "Assets/Animasyonlar/Mixamo/";
        const string RunN = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/Locomotion--Run_N.anim.fbx";
        static readonly (string yol, Vector2 yon, float hiz)[] Cocuklar =
        {
            (RunN, new Vector2(0, 1), 5.335f),
            (M + "002_kosu_ileri_sag.fbx", new Vector2(1, 1), 2.4f), (M + "003_kosu_ileri_sol.fbx", new Vector2(-1, 1), 2.4f),
            (M + "004_kosu_sag.fbx", new Vector2(1, 0), 2.4f), (M + "005_kosu_sol.fbx", new Vector2(-1, 0), 2.4f),
            (M + "Silahsiz/running_backward.fbx", new Vector2(0, -1), 2.95f),
            (M + "007_kosu_geri_sag.fbx", new Vector2(1, -1), 2.4f), (M + "008_kosu_geri_sol.fbx", new Vector2(-1, -1), 2.4f),
        };

        static AnimationClip Klip(string yol) =>
            AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        static AnimatorController AC() => AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Karakterler/Ortak/insan_hareket.controller");
        static AnimatorState Durum(string ad) => AC().layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == ad);

        [Test]
        public void MixamoKlipleri_Humanoid_Dongu_KokXZPozaGomulmez()
        {
            foreach (var y in Cocuklar.Select(c => c.yol).Where(p => p.StartsWith(M)).Concat(new[] { M + "009_durma_uzun.fbx", M + "010_durma_kisa.fbx" }))
            {
                var imp = AssetImporter.GetAtPath(y) as ModelImporter;
                Assert.IsNotNull(imp, y + " yok");
                Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType, y);
                Assert.IsTrue(Klip(y).isLooping, y + " döngülü olmalı");
                var a = imp.clipAnimations.Length > 0 ? imp.clipAnimations[0] : imp.defaultClipAnimations[0];
                Assert.IsFalse(a.lockRootPositionXZ, y + ": yatay kök poza gömülmemeli");
                Assert.AreEqual(0f, a.cycleOffset, 1e-4f, y + ": faz kaydırma yok (tek katman)");
            }
        }

        [Test]
        public void KosuKlipleri_AdimOlaylari()
        {
            foreach (var (yol, _, _) in Cocuklar)
                Assert.GreaterOrEqual(AnimationUtility.GetAnimationEvents(Klip(yol)).Count(o => o.functionName == "OnFootstep"), 2, yol);
        }

        [Test]
        public void Hareket_SilahsizKarisim()
        {
            var ac = AC();
            foreach (var ad in new[] { "HizX", "HizZ", "AnimHiz", "Hiz" }) Assert.Contains(ad, ac.parameters.Select(x => x.name).ToList());
            var h = Durum("Hareket");
            Assert.IsTrue(h.iKOnFeet, "Foot IK açık");
            Assert.IsTrue(h.speedParameterActive); Assert.AreEqual("AnimHiz", h.speedParameter);
            var bt = (BlendTree)h.motion;
            Assert.AreEqual(BlendTreeType.FreeformDirectional2D, bt.blendType);
            Assert.AreEqual("HizX", bt.blendParameter); Assert.AreEqual("HizZ", bt.blendParameterY);
            Assert.AreEqual(9, bt.children.Length);
            StringAssert.Contains("009_durma_uzun", AssetDatabase.GetAssetPath(bt.children.First(c => c.position == Vector2.zero).motion));
            foreach (var (yol, yon, hiz) in Cocuklar)
            {
                var ch = bt.children.FirstOrDefault(c => AssetDatabase.GetAssetPath(c.motion) == yol);
                Assert.IsNotNull(ch.motion, yol + " karışımda yok");
                Assert.AreEqual(0f, Vector2.Angle(yon, ch.position), 1f, yol + " yön");
                Assert.AreEqual(hiz, ch.position.magnitude, 0.05f, yol + " konum = klip hızı");
            }
        }

        [Test]
        public void Ziplama_StarterSilahsiz_KollarSadeKatmani()
        {
            var ac = AC();
            StringAssert.Contains("Jump--Jump", AssetDatabase.GetAssetPath(Durum("ZiplaBasla").motion));
            StringAssert.Contains("Jump--InAir", AssetDatabase.GetAssetPath(Durum("Havada").motion));
            StringAssert.Contains("Jump--Jump", AssetDatabase.GetAssetPath(Durum("Inis").motion));
            Assert.GreaterOrEqual(ac.layers.Length, 2);   // üstte tabanca katmanı da var
            var k = ac.layers[1];
            Assert.AreEqual("KollarSade", k.name);
            Assert.AreEqual(0, k.syncedLayerIndex);
            var mk = k.avatarMask;
            Assert.IsNotNull(mk);
            foreach (var p in new[] { AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                Assert.IsTrue(mk.GetHumanoidBodyPartActive(p), p.ToString());
            foreach (var p in new[] { AvatarMaskBodyPart.Root, AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftLeg, AvatarMaskBodyPart.RightLeg })
                Assert.IsFalse(mk.GetHumanoidBodyPartActive(p), p.ToString());
            Assert.AreEqual(Durum("Hareket").motion, k.GetOverrideMotion(Durum("Hareket")), "Koşarken kollar değişmez (aynı karışım)");
            foreach (var d in new[] { "ZiplaBasla", "Havada", "Inis" })
                StringAssert.Contains("010_durma_kisa", AssetDatabase.GetAssetPath(k.GetOverrideMotion(Durum(d))), d + ": kollar sade");
        }
    }
}
