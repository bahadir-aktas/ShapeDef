// OyuncuGirdisi: gerçek tuş eşlemesi (OyunGirdi.inputactions) → HareketGirdisi.
// Sahte klavye/fare: Input System test aracı (InputTestFixture).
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
    public class OyuncuGirdisiTestleri : InputTestFixture
    {
        Keyboard klavye;
        Mouse fare;
        OyuncuGirdisi og;
        GameObject kamera, go;

        public override void Setup()
        {
            base.Setup();
            klavye = InputSystem.AddDevice<Keyboard>();
            fare = InputSystem.AddDevice<Mouse>();
            kamera = new GameObject("Kamera");
            go = new GameObject("Oyuncu");
            og = go.AddComponent<OyuncuGirdisi>();
            og.Kamera = kamera.transform;
            og.Etkinlestir();   // varsayılan OyunGirdi eşlemesini yükler
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(go); Object.DestroyImmediate(kamera);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator W_Ileri()
        {
            Press(klavye.wKey); yield return null;
            var g = og.Oku();
            Assert.AreEqual(0f, g.Yon.x, 1e-3f); Assert.AreEqual(1f, g.Yon.y, 1e-3f);
            Release(klavye.wKey);
        }

        [UnityTest]
        public IEnumerator A_Sol_D_Sag_S_Geri()
        {
            // bırakma ile yeni basma arasına bir kare (aynı karede A bırak + D bas → D okunmaz)
            Press(klavye.aKey); yield return null;
            Assert.AreEqual(-1f, og.Oku().Yon.x, 1e-3f); Release(klavye.aKey); yield return null;
            Press(klavye.dKey); yield return null;
            Assert.AreEqual(1f, og.Oku().Yon.x, 1e-3f); Release(klavye.dKey); yield return null;
            Press(klavye.sKey); yield return null;
            Assert.AreEqual(-1f, og.Oku().Yon.y, 1e-3f); Release(klavye.sKey);
        }

        [UnityTest]
        public IEnumerator Space_Zipla()
        {
            Press(klavye.spaceKey); yield return null;
            Assert.IsTrue(og.Oku().Zipla);
            Release(klavye.spaceKey); yield return null;
            Assert.IsFalse(og.Oku().Zipla);
        }

        // Ctrl = eğilme (basılı), C = takla (motor yeni basışı ayırır)
        [UnityTest]
        public IEnumerator HR2_Ctrl_Egil_C_Takla()
        {
            Press(klavye.leftCtrlKey); yield return null;
            Assert.IsTrue(og.Oku().Egil, "sol Ctrl → Egil");
            Release(klavye.leftCtrlKey); yield return null;
            Assert.IsFalse(og.Oku().Egil);
            Press(klavye.cKey); yield return null;
            Assert.IsTrue(og.Oku().Takla, "C → Takla");
            Release(klavye.cKey); yield return null;
            Assert.IsFalse(og.Oku().Takla);
        }

        [UnityTest]
        public IEnumerator Shift_YonVeZiplamayiDegistirmez()
        {
            Press(klavye.leftShiftKey); yield return null;
            var g = og.Oku();
            Assert.AreEqual(Vector2.zero, g.Yon); Assert.IsFalse(g.Zipla);
            Release(klavye.leftShiftKey);
        }

        [UnityTest]
        public IEnumerator KameraYaw_Okunur()
        {
            kamera.transform.rotation = Quaternion.Euler(20f, 135f, 0f);
            yield return null;
            Assert.AreEqual(135f, og.Oku().KameraYaw, 1e-3f, "Yalnız kameranın yatay açısı (eğim değil)");
        }
    }
}
