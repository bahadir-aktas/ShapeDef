// D3_dalga'da: ölen kurttan şırınga düşer ve üstünden geçince alınır; oyuncu dalgada ölünce
// 3 sn sonra dalga başına döner (düşmanlar kalkar, tam can, para −%25, ölüm sayısı → kolaylaşma); sahnede Tab skor tablosu var.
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
    public class D4cdeOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        DalgaYoneticisi y; KarakterHareket oy; OyuncuDurumu durum;
        class Bos : IGirdiKaynagi { public HareketGirdisi Oku() => default; }

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f; KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            oy = Object.FindFirstObjectByType<KarakterHareket>(); oy.Girdi = new Bos(); durum = oy.GetComponent<OyuncuDurumu>();
            Object.FindFirstObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            y = Object.FindFirstObjectByType<DalgaYoneticisi>();
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            foreach (var k in Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None)) Object.Destroy(k.gameObject);
            foreach (var e in Object.FindObjectsByType<YerdekiEsya>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        [UnityTest] public IEnumerator KurttanSiringaDuser_UstundenGecinceAlinir()
        {
            durum.OtomatikYenidenBasla = false;
            foreach (var st in y.Dusme.Satirlar) { st.Siringa = 1f; st.Paket = 0f; }   // test: kesin düşsün
            y.Cekirdek.ErkenBaslat();
            for (int i = 0; i < 30; i++) yield return null;
            var k = Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None).First();
            var yer = k.transform.position;
            k.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 100000f });
            yield return null;
            var e = Object.FindObjectsByType<YerdekiEsya>(FindObjectsSortMode.None);
            Assert.AreEqual(1, e.Length, "şırınga düştü"); Assert.AreEqual(UrunTuru.Siringa, e[0].Tur);
            Assert.Less(KurtBedeni.YatayMesafe(e[0].transform.position, yer), 0.5f);
            var env = oy.GetComponent<OyuncuEnvanter>(); Assert.IsFalse(env.Siringa);
            var cc = oy.GetComponent<CharacterController>(); cc.enabled = false; oy.transform.position = e[0].transform.position + Vector3.right * 0.5f; cc.enabled = true;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(env.Siringa, "alındı");
            Assert.AreEqual(0, Object.FindObjectsByType<YerdekiEsya>(FindObjectsSortMode.None).Length);
        }

        [UnityTest] public IEnumerator DalgadaOlunce_DalgaBasinaDoner_Bedelli()
        {
            durum.OtomatikYenidenBasla = true;
            Assert.IsNotNull(Object.FindFirstObjectByType<Oyun.Arayuz.SkorTablosu>(), "sahnede skor tablosu");
            var skor = oy.GetComponent<OyuncuSkoru>(); skor.Cuzdan.Ekle(400);
            y.Cekirdek.ErkenBaslat();
            for (int i = 0; i < 60 * 2; i++) yield return null;
            Assert.Greater(Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None).Length, 0, "düşmanlar doğdu");
            oy.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 1000f });
            Assert.IsTrue(durum.Olu);
            StringAssert.Contains("dalga 1 baştan", y.TekrarOzeti());
            for (int i = 0; i < 60 * 4; i++) yield return null;
            Assert.IsFalse(durum.Olu, "dirildi"); Assert.AreEqual(100f, oy.GetComponent<Saglik>().Can);
            Assert.AreEqual(300, skor.Cuzdan.Para, "para −%25");
            Assert.AreEqual(0, Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None).Length, "sahadakiler kalktı");
            Assert.AreEqual(DalgaEvresi.Hazirlik, y.Cekirdek.Evre); Assert.AreEqual(1, y.Cekirdek.DalgaNo); Assert.AreEqual(1, y.Cekirdek.OlumBuDalga);
            Assert.Less(Vector3.Distance(oy.transform.position, GameObject.Find("Baslangic").transform.position), 0.6f, "başlangıç noktasında");
            Assert.IsTrue(oy.enabled, "kontrol açık");
            Assert.AreEqual(1, skor.Istatistik.OlumSayisi);
        }
    }
}
