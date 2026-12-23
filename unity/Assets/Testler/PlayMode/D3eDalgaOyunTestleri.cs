// D3_dalga sahnesinde dalga yöneticisi: düşmanlar yalnız doğma noktalarında doğar,
// dalga 1 = 5 kurt + 2 tavuk, hepsi ölünce 2. dalganın hazırlığı başlar.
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
    public class D3eDalgaOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        DalgaYoneticisi y;
        class Bos : IGirdiKaynagi { public HareketGirdisi Oku() => default; }

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            var o = Object.FindFirstObjectByType<KarakterHareket>(); o.Girdi = new Bos();
            o.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindFirstObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            y = Object.FindFirstObjectByType<DalgaYoneticisi>();
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            foreach (var k in Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None)) Object.Destroy(k.gameObject);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        [UnityTest] public IEnumerator Dalga1_DogmaNoktalarinda_HepsiOlunce_Dalga2Hazirlik()
        {
            Assert.IsNotNull(y, "sahnede dalga yöneticisi");
            Assert.AreEqual(DalgaEvresi.Hazirlik, y.Cekirdek.Evre);
            Assert.AreEqual(0, Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None).Length, "hazırlıkta düşman yok");
            y.Cekirdek.ErkenBaslat();
            for (int i = 0; i < 60 * 5; i++) yield return null;   // 7 düşman × 0,6 sn
            var l = Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None);
            Assert.AreEqual(7, l.Length, "dalga 1 = 7 düşman");
            Assert.AreEqual(5, l.Count(b => b.UsseGider), "5 kurt"); Assert.AreEqual(2, l.Count(b => !b.UsseGider), "2 tavuk");
            Assert.AreEqual(7, y.Cekirdek.Sahada);
            var noktalar = Object.FindObjectsByType<DogmaNoktasi>(FindObjectsSortMode.None);
            foreach (var b in l)
            {
                // doğduğu yer: kayıt (yönetici tutar) — 5 sn'de koşup uzaklaşırlar
                var p = y.DogduguYer(b.gameObject);
                Assert.IsTrue(noktalar.Any(n => KurtBedeni.YatayMesafe(n.transform.position, p) <= n.Yaricap + 0.6f), b.name + " doğma noktasında doğdu");
            }
            foreach (var b in l) b.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 100000f });
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(DalgaEvresi.Hazirlik, y.Cekirdek.Evre, "dalga bitti → hazırlık");
            Assert.AreEqual(2, y.Cekirdek.DalgaNo);
        }
    }
}
