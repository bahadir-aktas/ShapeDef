// D3_dalga sahnesinde dalga bitince gösterge açılır + ses bir kez çalar.
// Düşman kalıpları boşaltılır (yönetici doğamayan düşmanı hemen ölmüş sayar) → dalga 1 birkaç saniyede biter.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dalga;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class DalgaBitisOyunTestleri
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
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        [UnityTest] public IEnumerator DalgaBitince_GostergeVeSes()
        {
            var b = y.GetComponent<DalgaBitisi>();
            Assert.IsNotNull(b, "dalga yöneticisinde DalgaBitisi");
            Assert.IsNotNull(b.Ses, "ses atanmış (borazan)");
            Assert.AreEqual(0.3f, b.Duzey, 1e-4f, "ses baskın olmasın");
            Assert.IsFalse(b.Gosterge.Etkin, "başta kapalı");
            Assert.AreEqual(0, b.CalinanSayisi);
            y.KurtKalip = null; y.TavukKalip = null;
            y.Cekirdek.ErkenBaslat();
            for (int i = 0; i < 60 * 6 && y.Cekirdek.DalgaNo == 1; i++) yield return null;   // 7 düşman × 0,6 sn
            Assert.AreEqual(2, y.Cekirdek.DalgaNo, "dalga 1 bitti");
            yield return null;
            Assert.IsTrue(b.Gosterge.Etkin, "gösterge açık");
            Assert.AreEqual("DALGA 1 BİTTİ", b.Gosterge.Baslik);
            Assert.AreEqual(1, b.CalinanSayisi, "ses bir kez");
            Assert.IsNotNull(b.Kaynak.clip);
            for (int i = 0; i < 60 * 4; i++) yield return null;
            Assert.IsFalse(b.Gosterge.Etkin, "~3,5 sn sonra kapanır");
            Assert.AreEqual(1, b.CalinanSayisi, "tekrar çalmaz");
        }
    }
}
