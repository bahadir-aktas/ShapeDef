// Kurt → oyuncu hasarı (D3_dalga sahnesi): pençe isabetinde can 100 → 88, hasar yönü kurdu gösterir;
// geri yürüyen oyuncu takip eden saldırıdan kaçamaz; yana koşan kaçar (pençe yayı); ölünce kurtlar durur.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class D3dOyuncuHasarOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        class Girdi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }
        GameObject kalip, kok; KarakterHareket oyuncu; Saglik can; OyuncuDurumu durum; Girdi g;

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
            can = oyuncu.GetComponent<Saglik>(); durum = oyuncu.GetComponent<OyuncuDurumu>();
            durum.OtomatikYenidenBasla = false;   // testte sahne yeniden yüklenmesin
            g = new Girdi(); oyuncu.Girdi = g;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            kok = new GameObject("TestKurtlari");
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Object.Destroy(kok); Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        KurtBedeni Kurt(Vector3 p)
        {
            var k = Object.Instantiate(kalip, p, Quaternion.LookRotation(oyuncu.transform.position - p), kok.transform);
            k.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var b = k.GetComponent<KurtBedeni>(); b.UsseGider = false;   // oyuncuya hasar ölçülür (üs davranışı D3hUsOyunTestleri'nde)
            return b;
        }

        [UnityTest] public IEnumerator Pence_Can100den88e_HasarYonuKurdu()
        {
            Assert.AreEqual(100f, can.Can);
            var kp = oyuncu.transform.position + new Vector3(5f, 0, 0);   // oyuncunun doğusunda
            var k = Kurt(kp);
            for (int i = 0; i < 60 * 6 && can.Can >= 100f; i++) yield return null;
            Assert.AreEqual(88f, can.Can, 0.01f, "bir pençe = 12");
            Assert.IsTrue(durum.HasarYonuGorunur, "hasar yönü oku");
            float a = OyuncuDurumu.HasarAcisi(oyuncu.transform.position, Camera.main.transform.eulerAngles.y, k.transform.position);
            Assert.AreEqual(0f, Mathf.DeltaAngle(a, durum.SonHasarAcisi), 15f, "ok kurdu gösterir");
        }

        // Saldırı başladıktan sonra geri YÜRÜMEK kurtarmaz (takip).
        // Katana elindeyken yürüme 3,2 m/s → geri çekilmek kurdun hazırlığından kaçabilir (bilerek).
        // Bu kural tabancanın yürüyüşüyle (0,98 m/s geri) korunur.
        [UnityTest] public IEnumerator SaldiriBasladiktanSonra_GeriYuruyen_YineVurulur()
        {
            var sec = oyuncu.GetComponent<Oyun.Silah.SilahSecici>(); if (sec != null) sec.Sec(Oyun.Silah.SilahTuru.Tabanca);
            var k = Kurt(oyuncu.transform.position + new Vector3(0f, 0, 3f));
            bool basladi = false;
            for (int i = 0; i < 60 * 3 && !basladi; i++) { yield return null; basladi = k.Beyin.Durum == KurtDurumu.Saldir; }
            Assert.IsTrue(basladi, "saldırdı");
            var bas = oyuncu.transform.position;
            g.G = new HareketGirdisi { Yon = new Vector2(0, -1), KameraYaw = 0f };   // kurda bakıp geri geri yürür
            for (int i = 0; i < 60 && can.Can >= 100f; i++) yield return null;
            Assert.Less(can.Can, 100f, "geri yürümek kaçmaya yetmez (takip eden saldırı)");
            Assert.Greater(Vector3.Distance(bas, oyuncu.transform.position), 0.5f, "oyuncu gerçekten geri yürüdü");
        }

        // Saldırı başlar başlamaz yana KOŞAN kaçar (saldırıdan kaçılabilir kalmalı)
        [UnityTest] public IEnumerator SaldiriBaslarBaslamaz_YanaKosan_Kacar()
        {
            var k = Kurt(oyuncu.transform.position + new Vector3(0f, 0, 3f));
            bool basladi = false;
            for (int i = 0; i < 60 * 3 && !basladi; i++) { yield return null; basladi = k.Beyin.Durum == KurtDurumu.Saldir; }
            Assert.IsTrue(basladi, "saldırdı");
            g.G = new HareketGirdisi { Yon = new Vector2(1, 0), KameraYaw = 0f, Kos = true };
            int vurus = 0; string tani = ""; var bas = oyuncu.transform.position;
            k.Vurdu += c => { vurus++; var d = oyuncu.transform.position - k.transform.position; d.y = 0;
                tani = $"mesafe {d.magnitude:0.00} açı {Vector3.Angle(k.transform.forward, d):0} oyuncu yer değiştirme {Vector3.Distance(bas, oyuncu.transform.position):0.00}"; };
            for (int i = 0; i < 60 && vurus == 0; i++) yield return null;
            Assert.AreEqual(1, vurus, "pençe indi");
            Assert.AreEqual(100f, can.Can, 0.01f, "koşarak yana kaçan kurtulur — " + tani);
        }

        [UnityTest] public IEnumerator Olunce_KurtlarDurur_KontrolKapanir()
        {
            can.HasarAl(new HasarBilgisi { Miktar = 95f });
            var k = Kurt(oyuncu.transform.position + new Vector3(4f, 0, 0));
            for (int i = 0; i < 60 * 6 && !can.Olu; i++) yield return null;
            Assert.IsTrue(can.Olu, "öldü");
            Assert.IsTrue(durum.Olu); Assert.IsFalse(oyuncu.enabled, "hareket kapandı");
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(KurtDurumu.Bekle, k.Beyin.Durum, "ölü oyuncuya saldırı yok");
        }
    }
}
