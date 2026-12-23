// Tabanca animasyonları: tabancalı hareket klipleri Unity'de
// Humanoid + döngülü; Quaternius UAL1 (CC0) tabanca klipleri (nişan, ateş, doldurma) mevcut.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Oyun.Testler
{
    public class TabancaAnimasyonTestleri
    {
        const string Klasor = "Assets/Animasyonlar/Mixamo/Tabanca/";
        static readonly string[] Hareket = { "120_tabanca_durma", "121_tabanca_yuru_ileri", "122_tabanca_kosu_ileri", "123_tabanca_yuru_geri",
                                             "124_tabanca_kosu_geri", "125_tabanca_yan_sol", "126_tabanca_yan_sag" };

        [Test]
        public void Mixamo_TabancaHareket_HumanoidDongulu()
        {
            foreach (var ad in Hareket)
            {
                var yol = Klasor + ad + ".fbx";
                var imp = (ModelImporter)AssetImporter.GetAtPath(yol);
                Assert.IsNotNull(imp, "yok: " + yol);
                Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType, ad);
                var klip = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                Assert.IsNotNull(klip, "klip yok: " + ad);
                Assert.AreEqual(ad, klip.name, "klip adı = dosya adı");
                Assert.IsTrue(klip.isLooping, "döngülü olmalı: " + ad);
            }
        }

        [Test]
        public void Quaternius_TabancaKlipleri_Var()
        {
            var adlar = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx").OfType<AnimationClip>().Select(c => c.name).ToList();
            foreach (var k in new[] { "Pistol_Idle_Loop", "Pistol_Aim_Neutral", "Pistol_Aim_Up", "Pistol_Aim_Down", "Pistol_Shoot", "Pistol_Reload" })
                Assert.Contains(k, adlar, "Quaternius klibi yok: " + k);
        }
    }
}
