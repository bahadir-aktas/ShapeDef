// 3. şahıs kamera hesabı (saf, sahne gerekmez).
using NUnit.Framework;
using UnityEngine;
using Oyun.Kamera;

namespace Oyun.Testler
{
    public class KameraHesapTestleri
    {
        [Test]
        public void Yaw0_Pitch0_TamArkada()
        {
            var p = KameraHesap.IstenenKonum(new Vector3(0, 1.6f, 0), 0f, 0f, 4f, 0f);
            Assert.AreEqual(0f, p.x, 1e-4f); Assert.AreEqual(1.6f, p.y, 1e-4f); Assert.AreEqual(-4f, p.z, 1e-4f);
        }

        [Test]
        public void Yaw90_SoldaDegilArkada()   // kamera +X'e bakıyorsa karakterin −X tarafında durur
        {
            var p = KameraHesap.IstenenKonum(Vector3.zero, 90f, 0f, 4f, 0f);
            Assert.AreEqual(-4f, p.x, 1e-4f); Assert.AreEqual(0f, p.z, 1e-4f);
        }

        [Test]
        public void PitchPozitif_YukaridanBakar()
        {
            var p = KameraHesap.IstenenKonum(Vector3.zero, 0f, 30f, 4f, 0f);
            Assert.Greater(p.y, 1.9f, "30° aşağı bakan kamera pivotun üstünde");
            Assert.AreEqual(4f, p.magnitude, 1e-4f, "Mesafe korunur");
        }

        [Test]
        public void Omuz_SagaKaydirir()
        {
            var p = KameraHesap.IstenenKonum(Vector3.zero, 0f, 0f, 4f, 0.5f);
            Assert.AreEqual(0.5f, p.x, 1e-4f);
        }

        [Test]
        public void Fare_SagaCekinceYawArtar_YukariCekincePitchAzalir()
        {
            var (yaw, pitch) = KameraHesap.Dondur(0f, 10f, new Vector2(100, 50), 0.1f, -30f, 70f);
            Assert.AreEqual(10f, yaw, 1e-4f);
            Assert.AreEqual(5f, pitch, 1e-4f, "Fare yukarı → kamera yukarı bakar (pitch azalır)");
        }

        [Test]
        public void Pitch_Sinirlarda()
        {
            var (_, p1) = KameraHesap.Dondur(0f, 0f, new Vector2(0, -10000), 0.1f, -30f, 70f);
            var (_, p2) = KameraHesap.Dondur(0f, 0f, new Vector2(0, 10000), 0.1f, -30f, 70f);
            Assert.AreEqual(70f, p1, 1e-4f); Assert.AreEqual(-30f, p2, 1e-4f);
        }

        [Test]
        public void Yaw_0_360_Arasinda()
        {
            var (y, _) = KameraHesap.Dondur(350f, 0f, new Vector2(300, 0), 0.1f, -30f, 70f);
            Assert.AreEqual(20f, y, 1e-3f);
        }
    }
}
