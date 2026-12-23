// Oyuncunun canı (100), hasar yönü oku açısı, pençe yayı (yana kaçan kurtulur).
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Savas;
using Oyun.Dusman;

namespace Oyun.Testler
{
    public class OyuncuCanTestleri
    {
        [Test] public void Ninja_Can100_OyuncuDurumu()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            var s = p.GetComponent<Saglik>(); Assert.IsNotNull(s, "oyuncuda Saglik yok");
            Assert.AreEqual(100f, s.EnCok, "oyuncu canı 100"); Assert.AreEqual("insan", s.Tur);
            var d = p.GetComponent<OyuncuDurumu>(); Assert.IsNotNull(d, "OyuncuDurumu (can çubuğu, hasar yönü, ölüm) yok");
            Assert.IsTrue(d.OtomatikYenidenBasla);
        }

        [TestCase(0f, 0f, 0f, 10f, 0f)]      // önde
        [TestCase(0f, 0f, 10f, 0f, 90f)]     // sağda
        [TestCase(0f, 0f, -10f, 0f, -90f)]   // solda
        [TestCase(0f, 0f, 0f, -10f, 180f)]   // arkada
        [TestCase(90f, 0f, 0f, 10f, -90f)]   // kamera sağa (doğu) bakıyor, kurt kuzeyde → solda
        public void HasarAcisi(float kameraYaw, float ox, float kx, float kz, float beklenen)
        {
            float a = OyuncuDurumu.HasarAcisi(new Vector3(ox, 0, 0), kameraYaw, new Vector3(kx, 0, kz));
            Assert.AreEqual(0f, Mathf.DeltaAngle(beklenen, a), 0.5f);
        }

        [Test] public void PenceYayi_OnundeIsabet_YandaIska()
        {
            Assert.IsTrue(KurtBedeni.YaydaMi(Vector3.forward, new Vector3(0.5f, 0, 2f), 60f), "önünde");
            Assert.IsTrue(KurtBedeni.YaydaMi(Vector3.forward, new Vector3(1.5f, 0, 1f), 60f), "56° → yayın içinde");
            Assert.IsFalse(KurtBedeni.YaydaMi(Vector3.forward, new Vector3(2f, 0, 0.5f), 60f), "76° → yana kaçtı");
            Assert.IsFalse(KurtBedeni.YaydaMi(Vector3.forward, new Vector3(0, 0, -1f), 60f), "arkasında");
        }
    }
}
