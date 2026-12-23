// Katana sesleri: çekme, savuruş (üç kayıt), isabet, ağır isabet kalın (perde 0,75), kına koyma.
// Savuruş değme anından hemen önce (ıskada da), isabet savuruş başına bir kez, silah değişince çekme / kına koyma; market yenilemesi (aynı silah) ses çalmaz.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dalga;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class KatanaSesiOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        class SilahGir : ISilahGirdisi { public bool Tik; public SilahGirdisi Oku() { var g = new SilahGirdisi { AtesYeni = Tik, Ates = Tik }; Tik = false; return g; } }
        class HareketGir : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        KarakterHareket oyuncu; KatanaKullanimi kk; KatanaSesi ks; SilahGir sg; DalgaYoneticisi y;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            oyuncu = Object.FindAnyObjectByType<KarakterHareket>();
            oyuncu.Girdi = new HareketGir { G = new HareketGirdisi { KameraYaw = oyuncu.transform.eulerAngles.y } };
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            y = Object.FindAnyObjectByType<DalgaYoneticisi>();
            kk = oyuncu.GetComponent<KatanaKullanimi>(); ks = oyuncu.GetComponent<KatanaSesi>(); sg = new SilahGir(); kk.Girdi = sg;
            for (int i = 0; i < 10; i++) yield return null;
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            foreach (var k in Object.FindObjectsByType<KurtBedeni>()) Object.Destroy(k.gameObject);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        IEnumerator Bekle(float sn) { for (int i = 0; i < Mathf.RoundToInt(sn * 60f); i++) yield return null; }

        [UnityTest] public IEnumerator Kurulum_SeslerBagli()
        {
            Assert.IsNotNull(ks, "ninjada KatanaSesi");
            Assert.AreEqual(3, ks.Savuruslar.Length); foreach (var c in ks.Savuruslar) Assert.IsNotNull(c);
            Assert.IsNotNull(ks.Isabet); Assert.IsNotNull(ks.Cekme); Assert.IsNotNull(ks.KinaKoyma);
            Assert.AreEqual(0.75f, ks.AgirPerde, 1e-4f, "ağır vuruş daha kalın");
            Assert.AreEqual(0, ks.CekmeSayisi, "oyun başında çekme sesi çalmaz");
            yield return null;
        }

        [UnityTest] public IEnumerator Iska_YalnizSavurus()
        {
            sg.Tik = true; yield return Bekle(0.6f);
            Assert.AreEqual(1, kk.VurusSayisi);
            Assert.AreEqual(1, ks.SavurusSayisi, "ıskada savuruş çalar");
            Assert.AreEqual(0, ks.IsabetSayisi, "ıskada isabet yok");
        }

        [UnityTest] public IEnumerator Isabet_SavurusBasinaBirKez_SavurusDegmedenOnce()
        {
            var t = oyuncu.transform;
            for (int i = 0; i < 2; i++)   // iki kurt: tek savuruşta ikisi de vurulsa bile isabet sesi bir kez
            {
                var g = Object.Instantiate(y.KurtKalip, t.position + t.forward * 1.4f + t.right * (i == 0 ? -0.3f : 0.3f), Quaternion.LookRotation(-t.forward));
                g.GetComponent<KurtBedeni>().enabled = false; var a = g.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (a != null) a.enabled = false;
            }
            Physics.SyncTransforms(); yield return Bekle(0.1f);
            float savurusAni = -1f, isabetAni = -1f, sure = 0f; int s0 = 0, i0 = 0;
            sg.Tik = true;
            for (int f = 0; f < 40; f++)
            {
                yield return null; sure += Time.deltaTime;
                if (ks.SavurusSayisi > s0 && savurusAni < 0f) savurusAni = sure;
                if (ks.IsabetSayisi > i0 && isabetAni < 0f) isabetAni = sure;
            }
            Assert.AreEqual(1, ks.IsabetSayisi, "savuruş başına bir isabet sesi");
            Assert.Greater(savurusAni, 0f); Assert.Greater(isabetAni, 0f);
            Assert.LessOrEqual(savurusAni, isabetAni, "savuruş isabetten önce");
            Assert.Greater(savurusAni, 0.1f, "savuruş tıkla değil, değmeye yakın");
        }

        /// Katana sesleri tabancayla yakın düzeyde: tabanca ateşinin ±1–2 dB'i içinde.
        [UnityTest] public IEnumerator Duzeyler_TabancaylaYakin()
        {
            Assert.AreEqual(0.17f, ks.SavurusDuzeyi, 1e-3f); Assert.AreEqual(0.19f, ks.IsabetDuzeyi, 1e-3f);
            Assert.AreEqual(0.15f, ks.CekmeDuzeyi, 1e-3f); Assert.AreEqual(0.15f, ks.KinaDuzeyi, 1e-3f);
            yield return null;
        }

        /// Katananın kestiği doğrultuda, havayı kesse bile beyazımsı hafif bir iz kalır.
        [UnityTest] public IEnumerator KesikIzi_SavurustaCikar_Soner()
        {
            var iz = oyuncu.GetComponent<KatanaIzi>(); Assert.IsNotNull(iz, "ninjada KatanaIzi");
            Assert.AreEqual(0, iz.UcgenSayisi, "vurmadan iz yok");
            sg.Tik = true; int enCok = 0; float enUzak = 0f; int olcum = 0; Vector3 son = iz.SonUc;
            for (int f = 0; f < 30; f++)
            {
                yield return null; enCok = Mathf.Max(enCok, iz.UcgenSayisi);
                if (iz.SonUc != son) { son = iz.SonUc; olcum++; enUzak = Mathf.Max(enUzak, Vector3.Distance(iz.SonUc, kk.BicakNokta(1f))); }   // yalnız nokta eklenen karelerde
            }
            Assert.Greater(olcum, 3, "savuruş penceresinde birkaç nokta");
            Assert.Greater(enCok, 4, "savuruşta iz çizildi");
            Assert.Less(enUzak, 0.05f, "izin ucu bıçağın ucunda");
            yield return Bekle(0.8f);
            Assert.AreEqual(0, iz.UcgenSayisi, "iz söndü");
        }

        [UnityTest] public IEnumerator SilahDegisimi_CekmeVeKinaKoyma_YenilemeSessiz()
        {
            var sec = oyuncu.GetComponent<SilahSecici>();
            Assert.AreEqual(SilahTuru.Katana, sec.Etkin);
            sec.SecAnlik(SilahTuru.Tabanca); yield return null;
            Assert.AreEqual(1, ks.KinaSayisi, "katanadan çıkınca kına koyma");
            sec.SecAnlik(SilahTuru.Katana); yield return null;
            Assert.AreEqual(1, ks.CekmeSayisi, "katanaya geçince çekme");
            sec.Yenile(); yield return null;
            Assert.AreEqual(1, ks.CekmeSayisi, "aynı silah yenilenince ses yok (market kapanışı)");
            Assert.AreEqual(1, ks.KinaSayisi);
        }
    }
}
