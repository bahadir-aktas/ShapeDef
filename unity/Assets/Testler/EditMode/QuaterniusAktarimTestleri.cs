// Quaternius Universal Animation Library 1 (CC0) Unity'ye doğru girdi mi:
// tek FBX'te çok klip → klip adları korunur ("Armature|Armature|Sprint_Loop" → "Sprint_Loop"), "_Loop" ile bitenler döngülü,
// Humanoid avatar geçerli (UE mankeni kemik adları: pelvis, thigh_l …).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Oyun.Testler
{
    public class QuaterniusAktarimTestleri
    {
        const string Fbx = "Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx";

        [Test]
        public void Humanoid_AvatarGecerli()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            Assert.IsNotNull(imp, "FBX yok: " + Fbx);
            Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType);
            var av = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            Assert.IsNotNull(av); Assert.IsTrue(av.isValid && av.isHuman, "avatar geçersiz");
        }

        [Test]
        public void KlipAdlariKorunur_DonguAdaGore()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            var k = imp.clipAnimations;
            Assert.Greater(k.Length, 40, "klip sayısı");
            Assert.AreEqual(k.Length, k.Select(c => c.name).Distinct().Count(), "klip adları tekrar ediyor");
            var d = k.ToDictionary(c => c.name);
            foreach (var ad in new[] { "Sprint_Loop", "Crouch_Fwd_Loop", "Walk_Loop", "Idle_Loop" })
                Assert.IsTrue(d.ContainsKey(ad) && d[ad].loopTime, ad + " döngülü değil");
            foreach (var ad in new[] { "Death01", "Roll", "Punch_Cross" })
                Assert.IsTrue(d.ContainsKey(ad) && !d[ad].loopTime, ad + " döngülü olmamalı");
        }
    }
}
