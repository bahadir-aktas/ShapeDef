// Ninja oyuncu prefab'ında animasyon durumları hareketle uyumlu mu?
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Karakter;

// Test yalıtımı: TearDown'da DestroyImmediate (Destroy bir sonraki kareye kalır, sonraki testin karakteri eskisinin
// kapsülüne çarpıp havaya itilir).
namespace Oyun.Testler
{
    public class A2cAnimasyonOyunTestleri
    {
        class TestGirdisi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        GameObject kok, ninja;
        TestGirdisi girdi;
        Animator an;
        KarakterHareket kh;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube);
            z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(80, 0.1f, 80);
            Physics.SyncTransforms();   // oyun modunun ilk testinde zemin fiziğe birkaç kare geç kaydoluyor
#if UNITY_EDITOR
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
#else
            GameObject p = null;
#endif
            Assert.IsNotNull(p, "Ninja_Oyuncu prefab yok");
            ninja = Object.Instantiate(p, Vector3.zero, Quaternion.identity, kok.transform);
            kh = ninja.GetComponent<KarakterHareket>();
            girdi = new TestGirdisi();
            girdi.G.Kos = true;   // bu testler koşuyu sınar (varsayılan yürüme, Shift koşu)
            kh.Girdi = girdi;   // OyuncuGirdisi yerine test girdisi
            an = ninja.GetComponentInChildren<Animator>();
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Kare(20);
        }

        [TearDown]
        public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        static IEnumerator Kare(int n) { for (int i = 0; i < n; i++) yield return null; }
        bool Durum(string ad) => an.GetCurrentAnimatorStateInfo(0).IsName(ad);
        string Simdi() => an.GetCurrentAnimatorClipInfo(0).Length > 0 ? an.GetCurrentAnimatorClipInfo(0)[0].clip.name : "?";

        [UnityTest]
        public IEnumerator Dururken_Hiz0_Idle()
        {
            // Takımın İLK testinde oyun modu yeni açılırken karakter ilk karelerde kendini
            // havada sanıp "Havada"ya geçebilir (y 0,03, Yerde true ama klip InAir).
            // Test karakterin oturmasını en çok 1 sn bekler; "dururken" = oturduktan sonra.
            for (int i = 0; i < 60 && !Durum("Hareket"); i++) yield return null;
            Assert.IsTrue(Durum("Hareket"), $"Hareket durumunda olmalı (şu an klip {Simdi()}, Yerde param {an.GetBool("Yerde")}, kh.Yerde {kh.Yerde}, y {kh.transform.position.y:F3})");
            Assert.AreEqual(0f, an.GetFloat("Hiz"), 0.05f);
            Assert.IsTrue(an.GetBool("Yerde"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ilerlerken_HizParametresi_HareketHizinda()
        {
            girdi.G.Yon = Vector2.up;
            yield return Kare(60);
            Assert.IsTrue(Durum("Hareket"));
            Assert.AreEqual(kh.Degerler.Hiz, an.GetFloat("Hiz"), 0.3f, "Animasyon hızı hareket hızını izlemeli");
        }

        [UnityTest]
        public IEnumerator Zipla_Havada_SonraHareket()
        {
            girdi.G.Zipla = true; yield return Kare(2); girdi.G.Zipla = false;
            bool havadaGoruldu = false;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                if (Durum("ZiplaBasla") || Durum("Havada")) havadaGoruldu = true;
            }
            Assert.IsTrue(havadaGoruldu, "Zıplayınca ZiplaBasla/Havada oynamalı (şu an " + Simdi() + ")");
            Assert.IsFalse(an.GetBool("Yerde"));
            yield return Kare(90);
            Assert.IsTrue(an.GetBool("Yerde"), "Yere inmeli");
            Assert.IsTrue(Durum("Hareket") || Durum("Inis"), "İnince Hareket'e dönmeli");
        }

        [UnityTest]
        public IEnumerator Yururken_AdimOlaylari_HatasizSayilir()
        {
            girdi.G.Yon = Vector2.up;
            yield return Kare(120);
            var ao = an.GetComponent<AdimOlaylari>();
            Assert.Greater(ao.AdimSayisi, 2, "2 sn'de birkaç adım olayı");
        }
    }
}
