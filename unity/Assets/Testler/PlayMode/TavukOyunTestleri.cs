// Boksör tavuk D3_dalga'da: oyuncuyu koşarak (5,5 m/s) kovalar, yetişip yumruklar; üsse gitmez.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class TavukOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        GameObject kalip, kok; KarakterHareket oyuncu; Saglik can;
        class Bos : IGirdiKaynagi { public HareketGirdisi Oku() => default; }

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            kalip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/BoksorTavuk/Tavuk_Dusman.prefab");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            foreach (var y in Object.FindObjectsByType<HedefYenileyici>(FindObjectsSortMode.None)) Object.DestroyImmediate(y.gameObject);
            foreach (var dy in Object.FindObjectsByType<Oyun.Dalga.DalgaYoneticisi>(FindObjectsSortMode.None)) Object.DestroyImmediate(dy.gameObject);
            foreach (var k in Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None)) Object.DestroyImmediate(k.gameObject);
            KurtBedeni.SiralariSifirla();
            for (int i = 0; i < 10; i++) yield return null;
            oyuncu = Object.FindFirstObjectByType<KarakterHareket>(); can = oyuncu.GetComponent<Saglik>();
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false; oyuncu.Girdi = new Bos();
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            kok = new GameObject("TestTavuklari");
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Object.Destroy(kok); Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        [UnityTest] public IEnumerator OyuncuyuKosarakKovalar_Yumruklar()
        {
            var p = new Vector3(-20f, 0f, -12f);   // oyuncu (0,0,-5); arada engel yok
            var t = Object.Instantiate(kalip, p, Quaternion.LookRotation(oyuncu.transform.position - p), kok.transform);
            t.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var b = t.GetComponent<KurtBedeni>();
            float enHiz = 0f; int kare = 0;
            for (; kare < 60 * 8 && can.Can >= 100f; kare++)
            {
                yield return null;
                if (b.Ajan != null) enHiz = Mathf.Max(enHiz, b.Ajan.velocity.magnitude);
            }
            Assert.AreEqual(KurtHedefi.Oyuncu, b.HedefTuru, "üsse değil oyuncuya");
            Assert.AreEqual(5.5f, enHiz, 0.25f, "koşu 5,5 m/s");
            Assert.Less(can.Can, 100f, "yetişip vurdu");
            Assert.AreEqual(100f - b.Veri.Degerler.Hasar, can.Can, 0.01f);
            Assert.Less(kare / 60f, 6f, "~20 m'yi hızlı kapattı");
        }
    }
}
