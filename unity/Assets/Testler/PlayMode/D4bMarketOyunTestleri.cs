// D3_dalga'da market: yanına gelince açılabilir, uzaklaşınca kapanır; şırınga / paket alınır ve kullanılır,
// üs tamiri canı artırır, hasar geliştirmesi silahın çarpanını, üs zırhı üssün alınan hasarını değiştirir; para düşer.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dalga;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class D4bMarketOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        KarakterHareket oy; OyuncuSkoru skor; OyuncuEnvanter env; MarketNoktasi m; KorunanNesne us;
        class Bos : IGirdiKaynagi { public HareketGirdisi Oku() => default; }

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            foreach (var dy in Object.FindObjectsByType<DalgaYoneticisi>(FindObjectsSortMode.None)) Object.DestroyImmediate(dy.gameObject);
            for (int i = 0; i < 5; i++) yield return null;
            oy = Object.FindFirstObjectByType<KarakterHareket>(); oy.Girdi = new Bos();
            oy.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            skor = oy.GetComponent<OyuncuSkoru>(); env = oy.GetComponent<OyuncuEnvanter>();
            m = Object.FindFirstObjectByType<MarketNoktasi>(); us = Object.FindFirstObjectByType<KorunanNesne>(); us.OtomatikYenidenBasla = false;
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            if (m != null) m.Ac(false);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
        }

        void Isinla(Vector3 p) { var cc = oy.GetComponent<CharacterController>(); cc.enabled = false; oy.transform.position = p; cc.enabled = true; }

        [UnityTest] public IEnumerator Market_Yakinda_AlVeKullan()
        {
            Assert.IsNotNull(m, "sahnede market"); Assert.IsNotNull(env, "ninjada envanter");
            float uzak = KurtBedeni_Mesafe(m.transform.position, us.transform.position);
            Assert.That(uzak, Is.InRange(5f, 14f), "üsse yakın ama dibinde değil");
            Assert.IsFalse(m.Yakin, "başlangıçta uzak");
            Isinla(m.transform.position + new Vector3(1.6f, 0, 0));
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(m.Yakin);
            var kar = m.GetComponentInChildren<MarketKarakteri>();
            for (int i = 0; i < 120; i++) yield return null;
            Assert.Less(kar.OyuncuyaAci, 15f, "köstebek oyuncuya döndü");
            m.Ac(true); Assert.IsTrue(m.Acik);
            Assert.AreEqual(AlimSonucu.ParaYetmez, m.Al(UrunTuru.Siringa));
            skor.Cuzdan.Ekle(5000);
            Assert.AreEqual(AlimSonucu.Alindi, m.Al(UrunTuru.Siringa)); Assert.IsTrue(env.Siringa);
            var can = oy.GetComponent<Saglik>(); can.HasarAl(new HasarBilgisi { Miktar = 60f });
            Assert.IsTrue(env.SiringaKullan()); Assert.AreEqual(100f, can.Can); Assert.IsFalse(env.Siringa);
            Assert.AreEqual(AlimSonucu.Alindi, m.Al(UrunTuru.CephanePaketi)); Assert.IsTrue(env.Paket);
            Assert.IsFalse(env.PaketKullan(), "yedek dolu → kullanılmaz"); Assert.IsTrue(env.Paket);
            us.Can.HasarAl(new HasarBilgisi { Miktar = 700f });
            Assert.AreEqual(AlimSonucu.Alindi, m.Al(UrunTuru.UsTamiri)); Assert.AreEqual(us.Can.EnCok - 200f, us.Can.Can, 0.01f);
            var sk = oy.GetComponent<Oyun.Silah.SilahKullanimi>();
            Assert.AreEqual(AlimSonucu.Alindi, m.Al(UrunTuru.Hasar)); Assert.AreEqual(1.15f, sk.HasarCarpani, 1e-4f); Assert.AreEqual(1, env.HasarKademesi);
            Assert.AreEqual(AlimSonucu.Alindi, m.Al(UrunTuru.UsZirhi)); Assert.AreEqual(0.75f, us.Can.AlinanHasarCarpani, 1e-4f);
            Assert.AreEqual(5000 - 250 - 200 - 300 - 600 - 700, skor.Cuzdan.Para);
            Assert.IsFalse(sk.enabled, "menü açıkken ateş yok");
            Isinla(m.transform.position + new Vector3(6f, 0, 0));
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(m.Acik, "uzaklaşınca kapanır");
            // katana elindeyken market kapanınca tabanca açılmamalı
            Assert.AreEqual(oy.GetComponent<Oyun.Silah.SilahSecici>().Etkin == Oyun.Silah.SilahTuru.Tabanca, sk.enabled, "ateş etkin silaha göre");
        }

        static float KurtBedeni_Mesafe(Vector3 a, Vector3 b) => Oyun.Dusman.KurtBedeni.YatayMesafe(a, b);
    }
}
