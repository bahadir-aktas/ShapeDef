// Deneme aracı: F1/F2/F3 ile hız 2,0 / 3,5 / 5,0 m/s.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Oyun.Karakter;

// Test yalıtımı: TearDown'da DestroyImmediate (Destroy bir sonraki kareye kalır, sonraki testin karakteri eskisinin
// kapsülüne çarpıp havaya itilir).
namespace Oyun.Testler
{
    public class DenemeAraciTestleri : InputTestFixture
    {
        Keyboard klavye;
        GameObject kar;
        KarakterHareket kh;
        DenemeAraci da;

        public override void Setup()
        {
            base.Setup();
            klavye = InputSystem.AddDevice<Keyboard>();
            kar = new GameObject("Kar");
            kar.AddComponent<CharacterController>();
            kh = kar.AddComponent<KarakterHareket>();
            da = kar.AddComponent<DenemeAraci>();
        }

        public override void TearDown() { Object.DestroyImmediate(kar); base.TearDown(); }

        [UnityTest]
        public IEnumerator F1_F2_F3_Hiz()
        {
            Press(klavye.f1Key); yield return null; Release(klavye.f1Key); yield return null;
            Assert.AreEqual(2.0f, kh.Degerler.Hiz, 1e-3f);
            Press(klavye.f2Key); yield return null; Release(klavye.f2Key); yield return null;
            Assert.AreEqual(3.5f, kh.Degerler.Hiz, 1e-3f);
            Press(klavye.f3Key); yield return null; Release(klavye.f3Key); yield return null;
            Assert.AreEqual(5.0f, kh.Degerler.Hiz, 1e-3f);
        }

        // F5 hava hız kazancını aç/kapat (karşılaştırma için)
        [UnityTest]
        public IEnumerator F5_HavaKazanciAcKapa()
        {
            bool once = kh.Degerler.HavaKazanci;
            Press(klavye.f5Key); yield return null; Release(klavye.f5Key); yield return null;
            Assert.AreEqual(!once, kh.Degerler.HavaKazanci);
            Press(klavye.f5Key); yield return null; Release(klavye.f5Key); yield return null;
            Assert.AreEqual(once, kh.Degerler.HavaKazanci);
        }
    }
}
