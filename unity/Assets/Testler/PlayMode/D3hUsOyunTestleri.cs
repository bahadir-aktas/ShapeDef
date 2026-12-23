// Temel kurt üsse koşar, üsse vurur, üssü çevreden sarar; yakından geçen oyuncuya döner,
// oyuncu uzaklaşınca üsse geri döner; oyuncu ölünce üsse devam eder; üs düşünce "Üs düştü".
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dalga;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class D3hUsOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        GameObject kalip, kok; KarakterHareket oyuncu; Saglik oyuncuCan; KorunanNesne us; Saglik usCan;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            kalip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            foreach (var y in Object.FindObjectsByType<HedefYenileyici>(FindObjectsSortMode.None)) Object.DestroyImmediate(y.gameObject);
            foreach (var dy in Object.FindObjectsByType<Oyun.Dalga.DalgaYoneticisi>(FindObjectsSortMode.None)) Object.DestroyImmediate(dy.gameObject);
            foreach (var k in Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None)) Object.DestroyImmediate(k.gameObject);
            KurtBedeni.SiralariSifirla();
            for (int i = 0; i < 10; i++) yield return null;
            oyuncu = Object.FindFirstObjectByType<KarakterHareket>();
            oyuncuCan = oyuncu.GetComponent<Saglik>();
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            oyuncu.Girdi = new Bos();
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            us = Object.FindFirstObjectByType<KorunanNesne>(); usCan = us.GetComponent<Saglik>();
            us.OtomatikYenidenBasla = false;
            kok = new GameObject("TestKurtlari");
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Object.Destroy(kok); Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        class Bos : IGirdiKaynagi { public HareketGirdisi Oku() => default; }

        void Isinla(Vector3 p)
        {
            var cc = oyuncu.GetComponent<CharacterController>();
            cc.enabled = false; oyuncu.transform.position = p; cc.enabled = true;
        }

        KurtBedeni Kurt(Vector3 p)
        {
            var k = Object.Instantiate(kalip, p, Quaternion.LookRotation(-p), kok.transform);
            k.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return k.GetComponent<KurtBedeni>();
        }
        static float Yatay(Vector3 a, Vector3 b) => KurtBedeni.YatayMesafe(a, b);

        [UnityTest] public IEnumerator Ussekosar_VarincaUsseVurur()
        {
            Isinla(new Vector3(-22f, 0, -22f));   // oyuncu uzakta, yoldan geçmez
            var k = Kurt(new Vector3(28f, 0, 4f));
            float hiz = 0f;
            for (int i = 0; i < 120; i++) { yield return null; if (i > 60) hiz = Mathf.Max(hiz, k.Ajan.velocity.magnitude); }
            Assert.AreEqual(KurtHedefi.Us, k.HedefTuru, "hedef üs");
            Assert.AreEqual(k.Veri.Degerler.YaklasmaHizi, hiz, 0.15f, "koşarak (2,55 m/s, koşu klibi)");
            for (int i = 0; i < 60 * 14 && usCan.Can >= usCan.EnCok; i++) yield return null;
            Assert.AreEqual(usCan.EnCok - k.Veri.Degerler.Hasar, usCan.Can, 0.01f, "üs bir pençe yedi");
            Assert.AreEqual(100f, oyuncuCan.Can, "uzaktaki oyuncuya dokunmadı");
            Assert.That(Yatay(k.transform.position, us.transform.position) - us.Yaricap, Is.InRange(0.5f, 1.6f), "üssün dibinde, yuvasında");
        }

        [UnityTest] public IEnumerator BesKurt_UssuSarar()
        {
            Isinla(new Vector3(-22f, 0, -22f));
            var l = Enumerable.Range(0, 5).Select(i => Kurt(new Vector3(28f, 0, -3f + i * 1.5f))).ToList();   // hepsi aynı yandan (doğu)
            for (int i = 0; i < 60 * 18; i++) yield return null;
            var acilar = l.Select(k => { var d = k.transform.position - us.transform.position; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }).ToList();
            float enKucuk = 999f, enYakin = 99f;
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    enKucuk = Mathf.Min(enKucuk, Mathf.Abs(Mathf.DeltaAngle(acilar[i], acilar[j])));
                    enYakin = Mathf.Min(enYakin, Yatay(l[i].transform.position, l[j].transform.position));
                }
            foreach (var k in l) Assert.Less(Yatay(k.transform.position, us.transform.position) - us.Yaricap, 1.8f, k.name + " üsse vardı");
            Assert.Greater(enKucuk, 15f, "üssün çevresine yayıldılar (yuvalar)");
            Assert.Greater(enYakin, 0.6f, "iç içe girmediler");
            Assert.Less(usCan.Can, usCan.EnCok, "üsse vurdular");
        }

        [UnityTest] public IEnumerator YakindanGecenOyuncuyaDoner_UzaklasincaUsseDoner()
        {
            Isinla(new Vector3(14f, 0, 4f));   // kurdun yolu üstünde
            var k = Kurt(new Vector3(28f, 0, 4f));
            for (int i = 0; i < 60 * 10 && oyuncuCan.Can >= 100f; i++) yield return null;
            Assert.AreEqual(KurtHedefi.Oyuncu, k.HedefTuru);
            Assert.Less(oyuncuCan.Can, 100f, "yoluna çıkan oyuncuya saldırdı");
            Isinla(new Vector3(-22f, 0, -22f));   // uzaklaş (> 10 m)
            for (int i = 0; i < 60 * 3; i++) yield return null;
            Assert.AreEqual(KurtHedefi.Us, k.HedefTuru, "üsse geri döndü");
        }

        [UnityTest] public IEnumerator OyuncuOlunce_UsseDevam()
        {
            oyuncuCan.HasarAl(new HasarBilgisi { Miktar = 1000f });
            var k = Kurt(new Vector3(28f, 0, 4f));
            for (int i = 0; i < 60 * 2; i++) yield return null;
            Assert.AreEqual(KurtHedefi.Us, k.HedefTuru);
            Assert.AreEqual(KurtDurumu.Yaklas, k.Beyin.Durum, "durmadı");
        }

        [UnityTest] public IEnumerator UsDusunce_Dustu_KurtlarDurur()
        {
            Isinla(new Vector3(-22f, 0, -22f));
            var k = Kurt(new Vector3(6f, 0, 0f));
            for (int i = 0; i < 30; i++) yield return null;
            usCan.HasarAl(new HasarBilgisi { Miktar = 100000f });
            Assert.IsTrue(us.Dustu, "üs düştü");
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(KurtDurumu.Bekle, k.Beyin.Durum, "oyun bitti → kurtlar durur");
        }
    }
}
