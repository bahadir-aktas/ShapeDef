// Ninja prefabında skor (yer tutucu ad, kafa simgesi), tabanca verisinde öldürme akışı simgesi.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class D4aKurulumTestleri
    {
        [Test] public void Ninja_Skor_SilahSimgesi()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            var s = p.GetComponent<OyuncuSkoru>();
            Assert.IsNotNull(s, "OyuncuSkoru yok");
            Assert.AreEqual("testOyuncu", s.Ad, "yer tutucu oyuncu adı");
            Assert.IsNotNull(s.KafaSimgesi);
            var v = AssetDatabase.LoadAssetAtPath<Oyun.Silah.SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
            Assert.IsNotNull(v.Simge, "Kuzgun simgesi"); Assert.AreEqual("Kuzgun", v.Ad);
            Assert.Greater(v.Simge.width, v.Simge.height, "yatay siluet");
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(v.Simge));
            Assert.IsTrue(ti.alphaIsTransparency); Assert.IsFalse(ti.mipmapEnabled);
            Assert.IsNotNull(p.GetComponent<OyuncuEnvanter>(), "envanter (şırınga / paket)");
        }
    }
}
