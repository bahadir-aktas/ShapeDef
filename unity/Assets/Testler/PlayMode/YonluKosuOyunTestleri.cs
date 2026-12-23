// Oyunda: fareye bakarken WASD → doğru yön parametreleri ve doğru klip.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Karakter;

// Test yalıtımı: TearDown'da DestroyImmediate (Destroy bir sonraki kareye kalır, sonraki testin karakteri eskisinin
// kapsülüne çarpıp havaya itilir).
namespace Oyun.Testler
{
    public class YonluKosuOyunTestleri
    {
        class TestGirdisi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        GameObject kok, ninja;
        TestGirdisi girdi;
        Animator an;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube); z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(200, 0.1f, 200);
#if UNITY_EDITOR
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
#else
            GameObject p = null;
#endif
            ninja = Object.Instantiate(p, Vector3.zero, Quaternion.identity, kok.transform);
            girdi = new TestGirdisi { G = { KameraYaw = 30f } };
            girdi.G.Kos = true;   // bu testler koşuyu sınar (varsayılan yürüme, Shift koşu)
            ninja.GetComponent<KarakterHareket>().Girdi = girdi;
            an = ninja.GetComponentInChildren<Animator>();
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Kare(20);
        }

        [TearDown]
        public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        static IEnumerator Kare(int n) { for (int i = 0; i < n; i++) yield return null; }

        string BaskinKlip()
        {
            var ks = an.GetCurrentAnimatorClipInfo(0);
            string ad = "?"; float w = -1;
            foreach (var k in ks) if (k.weight > w) { w = k.weight; ad = k.clip.name; }
            return ad;
        }

        IEnumerator Bas(Vector2 yon) { girdi.G.Yon = yon; yield return Kare(45); }

        [UnityTest]
        public IEnumerator A_Sol_YuzFareyeBakar_SolKlibi()
        {
            yield return Bas(Vector2.left);
            Assert.AreEqual(30f, ninja.transform.eulerAngles.y, 0.5f, "Yüz fare yönünde kalır");
            Assert.Less(an.GetFloat("HizX"), -3f); Assert.AreEqual(0f, an.GetFloat("HizZ"), 0.3f);   // yan hız 3,5
            StringAssert.Contains("sol", BaskinKlip().ToLowerInvariant().Replace("left", "sol"));
        }

        // Hazır klipler gövdeyi 180° çevirebilir (karakter kameraya önünü döner):
        // gövde (Animator.bodyRotation) her durumda fare yönüne bakmalı.
        [UnityTest]
        public IEnumerator Govde_FareYonuneBakar_DururkenVeKosarken()
        {
            float GovdeYaw() { var f = an.bodyRotation * Vector3.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
            Assert.AreEqual(0f, Mathf.DeltaAngle(30f, GovdeYaw()), 25f, $"Dururken gövde fareye (30°) bakmalı, şu an {GovdeYaw():F0}°");
            yield return Bas(Vector2.up);
            Assert.AreEqual(0f, Mathf.DeltaAngle(30f, GovdeYaw()), 25f, $"İleri koşarken gövde fareye (30°) bakmalı, şu an {GovdeYaw():F0}°");
            yield return Bas(Vector2.right);
            Assert.AreEqual(0f, Mathf.DeltaAngle(30f, GovdeYaw()), 35f, $"Sağa kayarken gövde fareye (30°) bakmalı, şu an {GovdeYaw():F0}°");
        }

        [UnityTest]
        public IEnumerator S_Geri_GeriKlibi()
        {
            yield return Bas(Vector2.down);
            Assert.Less(an.GetFloat("HizZ"), -2.5f); Assert.AreEqual(0f, an.GetFloat("HizX"), 0.3f);   // geri hız 3,0
        }

        [UnityTest]
        public IEnumerator W_D_Capraz()
        {
            yield return Bas(new Vector2(1, 1));
            Assert.Greater(an.GetFloat("HizX"), 2f); Assert.Greater(an.GetFloat("HizZ"), 3f);   // çapraz (2,5; 3,5)
        }

        [UnityTest]
        public IEnumerator AnimHiz_KosuHizinaGore()
        {
            yield return Bas(Vector2.up);
            // koşu klibinin kendi hızı 5 m/s'ye yakın → oynatma ~1× (düşük hızlı klip ~2× oynayıp telaşlı görünür)
            Assert.That(an.GetFloat("AnimHiz"), Is.InRange(0.85f, 1.15f), "5 m/s ileri koşuda Run_N (5,3) ~kendi hızında oynamalı");
            girdi.G.Yon = Vector2.zero; yield return Kare(60);
            Assert.AreEqual(1f, an.GetFloat("AnimHiz"), 0.05f, "Dururken normal hız");
        }
    }
}
