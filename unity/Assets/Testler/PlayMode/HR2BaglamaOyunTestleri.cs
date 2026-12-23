// Eğilme / takla / kayma oyunda: kapsül, alçak tavan, dokunulmazlık, silah kilidi, sapma.
// Kurulum SilahOyunTestleri ile aynı (ninja prefabı, tabanca elde, sahte girdi).
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Kamera;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class HR2BaglamaOyunTestleri
    {
        class HGirdi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }
        class SGirdi : ISilahGirdisi { public SilahGirdisi G; public SilahGirdisi Oku() => G; }

        GameObject kok, ninja;
        HGirdi hg; SGirdi sg;
        SilahKullanimi silah; KarakterHareket kh; CharacterController cc; Saglik saglik;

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
            cc = ninja.GetComponent<CharacterController>();
            saglik = ninja.GetComponent<Saglik>();
            ninja.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca);
            silah = ninja.GetComponent<SilahKullanimi>(); sg = new SGirdi(); silah.Girdi = sg; silah.HareketGirdisi = hg;
            var kg = new GameObject("Kamera", typeof(Camera)); kg.transform.SetParent(kok.transform);
            var kt = kg.AddComponent<KameraTakip>(); kt.Hedef = ninja.transform; kt.ImleciKilitle = false;
            silah.Kamera = kg.GetComponent<Camera>();
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        static IEnumerator Bekle(int kare) { for (int i = 0; i < kare; i++) yield return null; }
        IEnumerator Tikla() { sg.G.Ates = true; sg.G.AtesYeni = true; yield return null; sg.G.AtesYeni = false; sg.G.Ates = false; yield return null; }
        IEnumerator TaklaBas() { hg.G.Takla = true; yield return null; hg.G.Takla = false; }

        [UnityTest] public IEnumerator Egil_KapsulAlcalir_BirakincaKalkar()
        {
            Assert.AreEqual(1.8f, cc.height, 1e-3f);
            hg.G.Egil = true; yield return Bekle(3);
            Assert.AreEqual(1.2f, cc.height, 1e-3f, "eğik kapsül 1,2 m");
            Assert.AreEqual(0.6f, cc.center.y, 1e-3f, "ayak tabanı yerde kalır");
            hg.G.Egil = false; yield return Bekle(3);
            Assert.AreEqual(1.8f, cc.height, 1e-3f);
        }

        [UnityTest] public IEnumerator AlcakTavan_AltindaKalkamaz()
        {
            hg.G.Egil = true; yield return Bekle(3);
            var tavan = GameObject.CreatePrimitive(PrimitiveType.Cube); tavan.transform.SetParent(kok.transform);
            tavan.transform.position = new Vector3(0, 1.55f, 0); tavan.transform.localScale = new Vector3(3, 0.2f, 3);   // alt yüzü 1,45 m
            Physics.SyncTransforms(); yield return null;
            hg.G.Egil = false; yield return Bekle(10);
            Assert.AreEqual(1.2f, cc.height, 1e-3f, "tavan alçak → kalkmaz");
            Assert.IsTrue(kh.Durum.Egik, "eğik devam (yavaş)");
            Object.DestroyImmediate(tavan); Physics.SyncTransforms(); yield return Bekle(3);
            Assert.AreEqual(1.8f, cc.height, 1e-3f, "tavan kalkınca ayağa");
        }

        [UnityTest] public IEnumerator Takla_OyundaYaklasik4m_KapsulAlcak()
        {
            var bas = ninja.transform.position;
            yield return TaklaBas();
            Assert.AreEqual(1.2f, cc.height, 1e-3f, "takla sırasında alçak");
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(kh.Durum.TaklaAktif);
            var yol = ninja.transform.position - bas; yol.y = 0f;
            Assert.AreEqual(4f, yol.magnitude, 0.25f, "~4 m");
        }

        [UnityTest] public IEnumerator Takla_Dokunulmaz_SonraHasarAlir()
        {
            float can = saglik.Can;
            yield return TaklaBas();
            yield return Bekle(5);
            Assert.AreEqual(0f, saglik.HasarAl(new HasarBilgisi { Miktar = 30f }), 1e-4f, "ilk 0,35 sn dokunulmaz");
            Assert.AreEqual(can, saglik.Can, 1e-4f);
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(saglik.HasarAl(new HasarBilgisi { Miktar = 30f }), 0f, "pencere bitti");
        }

        [UnityTest] public IEnumerator Takla_SirasindaAtesVeNisanYok()
        {
            int m = silah.Cekirdek.Sarjordaki;
            yield return TaklaBas();
            sg.G.Nisan = true; yield return Tikla();
            Assert.AreEqual(m, silah.Cekirdek.Sarjordaki, "takla sırasında ateş yok");
            Assert.IsFalse(silah.Nisanda, "takla sırasında nişan yok");
            sg.G.Nisan = false;
            yield return new WaitForSeconds(1.1f);
            yield return Tikla();
            Assert.AreEqual(m - 1, silah.Cekirdek.Sarjordaki, "bitince ateş");
        }

        [UnityTest] public IEnumerator Kayma_KosarkenCtrl_AtesSerbest_KapsulAlcak()
        {
            hg.G.Yon = Vector2.up; hg.G.Kos = true; yield return new WaitForSeconds(1f);
            hg.G.Egil = true; yield return Bekle(2);
            Assert.IsTrue(kh.Durum.KaymaAktif, "koşarken Ctrl → kayma");
            Assert.AreEqual(1.2f, cc.height, 1e-3f);
            int m = silah.Cekirdek.Sarjordaki;
            yield return Tikla();
            Assert.AreEqual(m - 1, silah.Cekirdek.Sarjordaki, "kayarken ateş serbest");
        }

        [UnityTest] public IEnumerator Egik_SapmaYuzde30Az()
        {
            yield return Bekle(2);
            Assert.AreEqual(1f, silah.Cekirdek.SapmaCarpani, 1e-4f);
            hg.G.Egil = true; yield return Bekle(2);
            Assert.AreEqual(0.7f, silah.Cekirdek.SapmaCarpani, 1e-4f, "eğik −%30");
            hg.G.Egil = false; yield return Bekle(2);
            Assert.AreEqual(1f, silah.Cekirdek.SapmaCarpani, 1e-4f);
        }

        // Ölüp dirilince yarım kalan kayma / takla / hız taşınmamalı, kapsül tam boy.
        IEnumerator OlDiril()
        {
            saglik.HasarAl(new HasarBilgisi { Miktar = 10000f, Nokta = ninja.transform.position + Vector3.forward, Yon = Vector3.back });
            yield return Bekle(2);
            Assert.IsTrue(ninja.GetComponent<OyuncuDurumu>().Olu, "öldü");
            ninja.GetComponent<OyuncuDurumu>().Dirilt(new Vector3(5f, 0f, 5f));
            yield return Bekle(3);
        }

        [UnityTest] public IEnumerator Kayarken_Olup_Dirilince_Kayma_Ve_Hiz_Tasinmaz()
        {
            hg.G.Yon = Vector2.up; hg.G.Kos = true; yield return Bekle(60);
            hg.G.Egil = true; yield return Bekle(3);
            Assert.IsTrue(kh.Durum.KaymaAktif, "önce kayıyor olmalı");
            hg.G = default;
            yield return OlDiril();
            Assert.IsFalse(kh.Durum.KaymaAktif, "dirilince kayma sürmemeli");
            Assert.Less(kh.YatayHiz, 0.1f, "dirilince eski hız taşınmamalı");
            Assert.AreEqual(1.8f, cc.height, 1e-3f, "kapsül tam boy");
        }

        [UnityTest] public IEnumerator TaklaAtarken_Olup_Dirilince_Takla_Tasinmaz()
        {
            hg.G.Yon = Vector2.up; yield return Bekle(10);
            yield return TaklaBas(); yield return Bekle(26);   // ~0,45 sn: dokunulmazlık (0,35) geçti, takla sürüyor
            Assert.IsTrue(kh.Durum.TaklaAktif, "önce takla sürüyor olmalı");
            hg.G = default;
            yield return OlDiril();
            Assert.IsFalse(kh.Durum.TaklaAktif, "dirilince takla sürmemeli");
            Assert.IsFalse(kh.Durum.Dokunulmaz);
            Assert.Less(kh.YatayHiz, 0.1f);
            Assert.AreEqual(1.8f, cc.height, 1e-3f);
        }
    }
}
