// Oyunda animasyon: eğilme / kayma durumları, takla katmanı, yön bükme (kalça döner,
// omuzlar nişanda kalır), eğikken kafa yukarı. Kurulum HR2BaglamaOyunTestleri ile aynı.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Kamera;
using Oyun.Karakter;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class HR3AnimasyonOyunTestleri
    {
        class HGirdi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        GameObject kok, ninja;
        HGirdi hg; KarakterHareket kh; Animator an; HareketPozu poz;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube); z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(80, 0.1f, 80);
            Physics.SyncTransforms();
#if UNITY_EDITOR
            var np = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
#else
            GameObject np = null;
#endif
            ninja = Object.Instantiate(np, Vector3.zero, Quaternion.identity, kok.transform);
            kh = ninja.GetComponent<KarakterHareket>(); hg = new HGirdi(); kh.Girdi = hg;
            ninja.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca);
            var sk = ninja.GetComponent<SilahKullanimi>(); sk.HareketGirdisi = hg;
            an = ninja.GetComponentInChildren<Animator>();
            poz = ninja.GetComponent<HareketPozu>();
            var kg = new GameObject("Kamera", typeof(Camera)); kg.transform.SetParent(kok.transform); kg.tag = "MainCamera";
            var kt = kg.AddComponent<KameraTakip>(); kt.Hedef = ninja.transform; kt.ImleciKilitle = false;
            sk.Kamera = kg.GetComponent<Camera>();
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        static IEnumerator Bekle(int kare) { for (int i = 0; i < kare; i++) yield return null; }

        /// İki kemik arası çizginin karakterin sağ eksenine göre yatay açısı (°).
        float CizgiAcisi(HumanBodyBones sol, HumanBodyBones sag)
        {
            var d = an.GetBoneTransform(sag).position - an.GetBoneTransform(sol).position; d.y = 0f;
            return Vector3.SignedAngle(ninja.transform.right, d, Vector3.up);
        }

        [UnityTest] public IEnumerator Egil_AnimatorEgikDurumunda()
        {
            Assert.IsNotNull(poz, "HareketPozu prefabda");
            hg.G.Egil = true; yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(an.GetCurrentAnimatorStateInfo(0).IsName("Egik"), "taban katmanı Egik");
            hg.G.Egil = false; yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(an.GetCurrentAnimatorStateInfo(0).IsName("Egik"));
        }

        [UnityTest] public IEnumerator Takla_UstKatmanTamAgirlik_SonraSoner()
        {
            int k = an.GetLayerIndex("Takla");
            Assert.GreaterOrEqual(k, 0);
            hg.G.Takla = true; yield return null; hg.G.Takla = false;
            yield return new WaitForSeconds(0.15f);
            Assert.Greater(an.GetLayerWeight(k), 0.9f, "takla katmanı açık");
            Assert.IsTrue(an.GetCurrentAnimatorStateInfo(k).IsName("Yuvarlan"));
            yield return new WaitForSeconds(1.2f);
            Assert.Less(an.GetLayerWeight(k), 0.05f, "bitince söner");
        }

        [UnityTest] public IEnumerator Kayma_SlideDurumlari()
        {
            hg.G.Yon = Vector2.up; hg.G.Kos = true; yield return new WaitForSeconds(1f);
            hg.G.Egil = true; yield return new WaitForSeconds(0.2f);
            var s = an.GetCurrentAnimatorStateInfo(0);
            Assert.IsTrue(s.IsName("KaymaBasla") || s.IsName("KaymaDongu") || an.GetNextAnimatorStateInfo(0).IsName("KaymaBasla"), "kayma animasyonu");
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(an.GetCurrentAnimatorStateInfo(0).IsName("Egik"), "Ctrl basılı → kayma sonrası eğik");
        }

        [UnityTest] public IEnumerator EgikYanaYuru_KalcaDoner_OmuzlarNisanda()
        {
            hg.G.Egil = true; hg.G.Yon = Vector2.right; yield return new WaitForSeconds(0.8f);
            Assert.Greater(Mathf.Abs(poz.SonBukme), 60f, "sağa eğik yürüyüşte kalça ~75° döner");
            float kalca = CizgiAcisi(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
            float omuz = CizgiAcisi(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            Assert.Greater(Mathf.Abs(kalca), 40f, "kalça çizgisi gidiş yönüne döndü");
            Assert.Less(Mathf.Abs(omuz), 30f, "omuzlar (nişan) karakterin önünde kaldı");
        }

        [UnityTest] public IEnumerator Egik_KafaYukari_AyaktaYok()
        {
            yield return Bekle(5);
            Assert.AreEqual(0f, poz.SonKafaAcisi, 0.5f, "ayakta kafa düzeltmesi yok");
            hg.G.Egil = true; yield return new WaitForSeconds(0.6f);
            Assert.Greater(poz.SonKafaAcisi, 20f, "eğikken kafa yukarı");
        }
    }
}
