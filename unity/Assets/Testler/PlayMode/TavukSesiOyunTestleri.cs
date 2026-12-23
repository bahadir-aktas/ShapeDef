// D3_dalga sahnesinde boksör tavuk: koşarken adım sesi (adım hızı ölçülenle uyumlu),
// oyuncuya yumruk atınca isabet sesi, ölünce adım sesi kesilir.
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
    public class TavukSesiOyunTestleri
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
            var o = Object.FindAnyObjectByType<KarakterHareket>(); o.Girdi = new Bos();
            o.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            y = Object.FindAnyObjectByType<DalgaYoneticisi>();
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            foreach (var k in Object.FindObjectsByType<KurtBedeni>()) Object.Destroy(k.gameObject);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        DusmanSesi Tavuk() => Object.FindObjectsByType<DusmanSesi>().FirstOrDefault(d => d.name.StartsWith("Tavuk_"));

        [UnityTest] public IEnumerator Kosarken_Adim_Vurunca_Isabet_Olunce_AdimYok()
        {
            y.Cekirdek.ErkenBaslat();
            DusmanSesi t = null;
            for (int i = 0; i < 60 * 6 && t == null; i++) { yield return null; t = Tavuk(); }
            Assert.IsNotNull(t, "dalga 1'de tavuk doğdu ve DusmanSesi taşıyor");
            Assert.Greater(t.Adimlar.Length, 0, "adım sesleri atanmış");
            Assert.IsNotNull(t.Isabet, "isabet sesi atanmış");
            Assert.AreEqual(0.3f, t.VurusDuzeyi, 1e-4f, "vuruş biraz kısık"); Assert.AreEqual(3, t.HerKacAdimda);
            Assert.Greater(t.AdimEvreleri.Length, 0, "ölçülen ayak evreleri");

            for (int i = 0; i < 60; i++) yield return null;   // 1 sn koşu
            int a0 = t.AdimSayisi, s0 = t.AdimSesSayisi;
            for (int i = 0; i < 60; i++) yield return null;   // 1 sn daha
            var an = t.GetComponent<KurtBedeni>().Anim;
            if (an.GetFloat("Hiz") > 4f)
            {
                Assert.That(t.AdimSayisi - a0, Is.InRange(12, 22), "ölçülen koşu ~17 ayak basışı / sn");
                Assert.That(t.AdimSesSayisi - s0, Is.InRange(4, 8), "3'te 1 → ~5,7 ses / sn (yağmur gibi olmasın)");
            }

            for (int i = 0; i < 60 * 15 && t.IsabetSayisi == 0; i++) yield return null;
            Assert.Greater(t.IsabetSayisi, 0, "oyuncuya değen yumrukta isabet sesi");

            t.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 99999f, Nokta = t.transform.position, Yon = Vector3.forward });
            yield return null;
            int a1 = t.AdimSesSayisi;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(a1, t.AdimSesSayisi, "ölünce adım sesi yok");
        }
    }
}
