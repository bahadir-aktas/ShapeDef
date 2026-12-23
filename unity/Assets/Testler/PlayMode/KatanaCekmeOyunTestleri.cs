// Sırttan katana çekme / kına koyma oyunda: süre 1 sn, katana elde dönmeden yay çizer.
// KatanaCekme katmanı (üst gövde), katana kavramaya kadar sırtta,
// kına koymada katana kına girene kadar elde, tabanca sonda ele gelir; sesler kavrama / kına girme anında; çekerken vuruş yok.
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
    public class KatanaCekmeOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        class SilahGir : ISilahGirdisi { public bool Tik; public SilahGirdisi Oku() { var g = new SilahGirdisi { AtesYeni = Tik, Ates = Tik }; Tik = false; return g; } }
        class HareketGir : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        KarakterHareket oyuncu; SilahSecici sec; KatanaCekme cek; KatanaKullanimi kk; KatanaSesi ks; SilahGir sg; HareketGir hg; Animator an;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            oyuncu = Object.FindAnyObjectByType<KarakterHareket>(); hg = new HareketGir { G = new HareketGirdisi { KameraYaw = oyuncu.transform.eulerAngles.y } }; oyuncu.Girdi = hg;
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            sec = oyuncu.GetComponent<SilahSecici>(); cek = oyuncu.GetComponent<KatanaCekme>(); kk = oyuncu.GetComponent<KatanaKullanimi>();
            ks = oyuncu.GetComponent<KatanaSesi>(); an = oyuncu.GetComponentInChildren<Animator>();
            sg = new SilahGir(); kk.Girdi = sg;
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        IEnumerator Bekle(float sn) { for (int i = 0; i < Mathf.RoundToInt(sn * 60f); i++) yield return null; }
        IEnumerator TabancaylaBasla() { sec.SecAnlik(SilahTuru.Tabanca); yield return Bekle(0.2f); }

        [UnityTest] public IEnumerator Kurulum_BilesenVeKatman()
        {
            Assert.IsNotNull(cek, "ninjada KatanaCekme");
            Assert.GreaterOrEqual(an.GetLayerIndex("KatanaCekme"), 0, "animatörde KatanaCekme katmanı");
            Assert.AreEqual(1.0f, cek.Sure, 0.01f, "çekme 1 sn");
            Assert.That(cek.Tutma, Is.InRange(0.15f, 0.4f), "kavrama anı (204 ölçümü 0,27)");
            Assert.Greater(cek.SonKeskinYerel.sqrMagnitude, 0.5f, "son duruş keskin yönü ölçülmüş");
            Assert.IsFalse(cek.Suruyor);
            yield return null;
        }

        [UnityTest] public IEnumerator Cekme_KavramayaKadarSirtta_SonraElde_ZiplamaYok()
        {
            yield return TabancaylaBasla();
            Assert.AreEqual(sec.KatanaSirt, sec.Katana.parent);
            int c0 = ks.CekmeSayisi;
            sec.Sec(SilahTuru.Katana); yield return null;
            Assert.IsTrue(cek.Suruyor, "çekme başladı");
            Assert.AreEqual(sec.KatanaSirt, sec.Katana.parent, "tuşa basınca katana hâlâ sırtta");
            Assert.AreEqual(c0, ks.CekmeSayisi, "çekme sesi tuşta değil, kavramada");
            Vector3 onceP = sec.Katana.position; Quaternion onceR = sec.Katana.rotation; float t = 0f, kavrama = -1f;
            for (int f = 0; f < 60 && sec.Katana.parent != sec.KatanaEl; f++) { onceP = sec.Katana.position; onceR = sec.Katana.rotation; yield return null; t += Time.deltaTime; }
            kavrama = t;
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent, "kavramada ele geçti");
            Assert.That(kavrama, Is.InRange(0.12f, 0.35f), "kavrama ~0,2 sn");
            Assert.Less(Vector3.Distance(onceP, sec.Katana.position), 0.08f, "ele geçişte konum zıplamaz");
            Assert.Less(Quaternion.Angle(onceR, sec.Katana.rotation), 30f, "ele geçişte dönüş zıplamaz (kavrama açısı ~18°)");
            Assert.AreEqual(c0 + 1, ks.CekmeSayisi, "çekme sesi kavramada");
            yield return Bekle(1.1f);
            Assert.IsFalse(cek.Suruyor, "1 sn'de biter");
            Assert.AreEqual(0f, an.GetLayerWeight(an.GetLayerIndex("KatanaCekme")), 0.01f, "katman söndü");
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent);
            Assert.AreEqual(0f, Quaternion.Angle(sec.Katana.localRotation, Quaternion.identity), 0.01f, "katana elde hep aynı tutuş (yerel sıfır)");
        }

        [UnityTest] public IEnumerator Cekme_KeskinBastanSonaAyni_SicramaYok()
        {
            yield return TabancaylaBasla();
            sec.Sec(SilahTuru.Katana);
            while (sec.Katana.parent != sec.KatanaEl) yield return null;
            Vector3 yon = sec.Katana.forward, kes = sec.Katana.up; float toplam = 0f, enSicrama = 0f;
            while (cek.Suruyor)
            {
                yield return null;
                var d = sec.Katana.forward;
                enSicrama = Mathf.Max(enSicrama, Vector3.Angle(yon, d));
                var kOnce = Vector3.ProjectOnPlane(Quaternion.FromToRotation(yon, d) * kes, d);
                toplam += Vector3.SignedAngle(kOnce, Vector3.ProjectOnPlane(sec.Katana.up, d), d);
                yon = d; kes = sec.Katana.up;
            }
            Debug.Log($"KK3_OYUN toplam_yuvarlanma={toplam:F0} kare_basi_en_cok={enSicrama:F1}");
            Assert.Less(Mathf.Abs(toplam), 100f, "keskin baştan sona aynı yönde (önizleme 63°; ters dönme 159–312°)");
            Assert.Less(enSicrama, 35f, "bıçak kareden kareye sıçramaz (60 fps)");
        }

        [UnityTest] public IEnumerator Cekerken_VurusYok_SonraVurur()
        {
            yield return TabancaylaBasla();
            sec.Sec(SilahTuru.Katana); yield return null;
            int v0 = kk.VurusSayisi;
            for (int i = 0; i < 4; i++) { sg.Tik = true; yield return Bekle(0.15f); }
            Assert.AreEqual(v0, kk.VurusSayisi, "çekerken vuruş başlamaz");
            while (cek.Suruyor) yield return null;
            sg.Tik = true; yield return Bekle(0.6f);
            Assert.AreEqual(v0 + 1, kk.VurusSayisi, "çekme bitince vurur");
        }

        [UnityTest] public IEnumerator KinaKoyma_KatanaKinaGirer_TabancaSondaEle_SesKinaGirmede()
        {
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent, "katanayla başlar");
            int k0 = ks.KinaSayisi;
            sec.Sec(SilahTuru.Tabanca); yield return null;
            Assert.IsTrue(cek.Suruyor, "kına koyma başladı");
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent, "katana hâlâ elde");
            Assert.AreNotEqual(sec.TabancaEl, sec.Tabanca.parent, "tabanca henüz elde değil");
            Assert.AreEqual(k0, ks.KinaSayisi, "kına koyma sesi tuşta değil");
            // Kına koyma sesi hareketin gerisinde kalmasın
            // (ses dosyasında 'tak' 0,61 sn'de) → ses kına girmeden KinaSesiErken (0,25 sn) önce
            float t = 0f, sesAni = -1f;
            while (sec.Katana.parent != sec.KatanaSirt) { yield return null; t += Time.deltaTime; if (sesAni < 0f && ks.KinaSayisi > k0) sesAni = t; }
            Assert.AreEqual(k0 + 1, ks.KinaSayisi, "ses bir kez");
            Assert.Greater(sesAni, 0f, "ses kına girmeden önce");
            Assert.AreEqual(cek.KinaSesiErken, t - sesAni, 0.05f, "ses kına girmeden ~0,25 sn önce");
            while (cek.Suruyor) yield return null;
            yield return null;
            Assert.AreEqual(sec.TabancaEl, sec.Tabanca.parent, "tabanca sonda ele gelir");
            Assert.IsTrue(oyuncu.GetComponent<SilahKullanimi>().enabled, "tabanca ateşe hazır");
            yield return Bekle(0.3f);   // katman 0,25 sn'de söner
            Assert.AreEqual(0f, an.GetLayerWeight(an.GetLayerIndex("KatanaCekme")), 0.01f, "katman söndü");
        }

        [UnityTest] public IEnumerator Yarida_TekrarBasis_TakilmaYok()
        {
            yield return TabancaylaBasla();
            sec.Sec(SilahTuru.Katana); yield return Bekle(0.1f);
            sec.Sec(SilahTuru.Tabanca); yield return null;   // çekme yarıda: anında geçiş
            Assert.IsFalse(cek.Suruyor, "yarıda basış: anında");
            Assert.AreEqual(sec.TabancaEl, sec.Tabanca.parent); Assert.AreEqual(sec.KatanaSirt, sec.Katana.parent);
            yield return Bekle(0.3f);
            Assert.AreEqual(0f, an.GetLayerWeight(an.GetLayerIndex("KatanaCekme")), 0.01f, "katman söndü");
            sec.Sec(SilahTuru.Katana); yield return Bekle(0.1f);
            sec.Yenile(); yield return null;   // market kapanışı / diriliş: anında
            Assert.IsFalse(cek.Suruyor); Assert.AreEqual(sec.KatanaEl, sec.Katana.parent);
        }

        /// Kenar durumu: çekme yarıdayken ölüm → diriliş: takılma yok (diriliş Yenile → anında, katana elde, katman söner).
        [UnityTest] public IEnumerator Cekerken_Olum_Dirilis_Duzgun()
        {
            yield return TabancaylaBasla();
            var d = oyuncu.GetComponent<OyuncuDurumu>();
            sec.Sec(SilahTuru.Katana); yield return Bekle(0.1f);
            Assert.IsTrue(cek.Suruyor);
            oyuncu.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 100000f }); yield return Bekle(0.5f);
            d.Dirilt(Vector3.zero); yield return Bekle(0.4f);
            Assert.IsFalse(cek.Suruyor, "dirilişte çekme bitmiş / kesilmiş");
            Assert.AreEqual(SilahTuru.Katana, sec.Etkin);
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent, "katana elde");
            Assert.AreEqual(0f, an.GetLayerWeight(an.GetLayerIndex("KatanaCekme")), 0.01f, "katman söndü");
            sg.Tik = true; yield return Bekle(0.6f);
            Assert.Greater(kk.VurusSayisi, 0, "dirilince vurabilir");
        }

        [UnityTest] public IEnumerator Yururken_BacaklarYurur_CekmeUstGovde()
        {
            yield return TabancaylaBasla();
            hg.G = new HareketGirdisi { KameraYaw = oyuncu.transform.eulerAngles.y, Yon = Vector2.up };
            yield return Bekle(0.4f);
            var p0 = oyuncu.transform.position;
            sec.Sec(SilahTuru.Katana); yield return Bekle(0.5f);
            Assert.Greater(Vector3.Distance(p0, oyuncu.transform.position), 0.5f, "çekerken yürümeye devam eder");
            Assert.IsTrue(cek.Suruyor || sec.Katana.parent == sec.KatanaEl);
        }
    }
}
