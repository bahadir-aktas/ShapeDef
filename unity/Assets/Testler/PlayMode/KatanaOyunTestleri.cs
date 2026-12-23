// D3_dalga sahnesinde ninja katanayla:
// hasar 55/55/65/85; isabet kılıcın gerçek yolu + pay, yoldaki herkes; vururken hareket yavaşlar + üst gövde katmanı;
// takla vuruşu keser; dururken hedefe ≤1 m kaydırma; tabanca seçiliyken katana vurmaz.
using System.Collections;
using System.Collections.Generic;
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
    public class KatanaOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        class HareketGir : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }
        class SilahGir : ISilahGirdisi { public bool Tik; public SilahGirdisi Oku() { var g = new SilahGirdisi { AtesYeni = Tik, Ates = Tik }; Tik = false; return g; } }

        KarakterHareket oyuncu; KatanaKullanimi kk; SilahGir sg; HareketGir hg; DalgaYoneticisi y;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            oyuncu = Object.FindAnyObjectByType<KarakterHareket>(); hg = new HareketGir(); oyuncu.Girdi = hg;
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            y = Object.FindAnyObjectByType<DalgaYoneticisi>();
            kk = oyuncu.GetComponent<KatanaKullanimi>(); sg = new SilahGir();
            if (kk != null) kk.Girdi = sg;
            hg.G = new HareketGirdisi { KameraYaw = oyuncu.transform.eulerAngles.y };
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

        /// Oyuncuya göre (ileri, sağ) konuma donuk bir kurt (beyin kapalı: saldırmaz, kaçmaz), yüzü oyuncuya.
        Saglik Kurt(float ileri, float yan = 0f)
        {
            var t = oyuncu.transform; var p = t.position + t.forward * ileri + t.right * yan;
            var bak = t.position - p; bak.y = 0f;
            var g = Object.Instantiate(y.KurtKalip, p, Quaternion.LookRotation(bak));
            var b = g.GetComponent<KurtBedeni>(); b.enabled = false;
            var a = g.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (a != null) a.enabled = false;
            Physics.SyncTransforms();
            return g.GetComponent<Saglik>();
        }

        IEnumerator Bekle(float sn) { for (int i = 0; i < Mathf.RoundToInt(sn * 60f); i++) yield return null; }
        static bool Normal(float hasar, float taban) => Mathf.Abs(hasar - taban) < 0.01f || Mathf.Abs(hasar - taban * 1.5f) < 0.01f;

        [UnityTest] public IEnumerator Kurulum_KatanaKullanimiVeKatmanlar()
        {
            Assert.IsNotNull(kk, "ninjada KatanaKullanimi");
            var an = oyuncu.GetComponentInChildren<Animator>();
            Assert.GreaterOrEqual(an.GetLayerIndex("KatanaVurus"), 0, "dururken tam vücut katmanı");
            Assert.GreaterOrEqual(an.GetLayerIndex("KatanaVurusUst"), 0, "hareketliyken üst gövde katmanı");
            Assert.AreEqual(SilahTuru.Katana, oyuncu.GetComponent<SilahSecici>().Etkin);
            Assert.IsNotNull(oyuncu.GetComponent<Oyun.Savas.OyuncuSkoru>().KatanaSimgesi, "öldürme akışında katana simgesi");
            yield return null;
        }

        [UnityTest] public IEnumerator TekTik_OndekiKurda55()
        {
            var k = Kurt(1.4f); yield return Bekle(0.1f);
            float c0 = k.Can; sg.Tik = true;
            yield return Bekle(0.6f);
            Assert.IsTrue(Normal(c0 - k.Can, 55f), $"hasar {c0 - k.Can} (55 ya da kafaya 82,5)");
            Assert.AreEqual(1, kk.VurusSayisi);
        }

        [UnityTest] public IEnumerator DortTik_Seri_55_55_65_85()
        {
            var k = Kurt(1.4f); yield return Bekle(0.1f);
            var hasarlar = new List<float>(); k.Vuruldu += b => hasarlar.Add(b.Miktar);
            for (int i = 0; i < 4; i++)
            {
                sg.Tik = true;
                yield return Bekle((i == 2 ? 0.75f : i == 3 ? 1.0f : 0.35f) + kk.Duraksama);   // her tık tampona düşsün (isabette kılıç takılır, seri o kadar uzar)
            }
            yield return Bekle(0.5f);
            Assert.AreEqual(4, hasarlar.Count, "dört vuruş değdi (her savuruşta bir kez): " + string.Join(", ", hasarlar));
            float[] t = { 55f, 55f, 65f, 85f };
            for (int i = 0; i < 4; i++) Assert.IsTrue(Normal(hasarlar[i], t[i]), $"{i + 1}. vuruş {hasarlar[i]}");
        }

        [UnityTest] public IEnumerator Alan_KilicinYolundakiIkiKurt_BirSavurusta()
        {
            var on = Kurt(1.4f); var sag = Kurt(0.2f, 1.3f); yield return Bekle(0.1f);
            float c1 = on.Can, c2 = sag.Can; sg.Tik = true;   // A: önden sağa süpürür (−59° … +142°)
            yield return Bekle(0.6f);
            Assert.Less(on.Can, c1, "öndeki vuruldu"); Assert.Less(sag.Can, c2, "sağdaki de (kılıç oradan geçti)");
        }

        [UnityTest] public IEnumerator KilicinErismedigi_HasarAlmaz()
        {
            var uzak = Kurt(0.2f, 3.2f); var arka = Kurt(-2.6f); yield return Bekle(0.1f);
            float c1 = uzak.Can, c2 = arka.Can; sg.Tik = true;
            yield return Bekle(0.6f);
            Assert.AreEqual(c1, uzak.Can, 1e-3f, "yanda 3,2 m: kılıç yetişmez");
            Assert.AreEqual(c2, arka.Can, 1e-3f, "arkada 2,6 m");
        }

        [UnityTest] public IEnumerator Vururken_Yurur_Yuzde80_UstGovdeKatmani()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); int ust = an.GetLayerIndex("KatanaVurusUst"), tam = an.GetLayerIndex("KatanaVurus");
            // üssün tersine (başlangıç noktası üssün önünde; ileri yürüyünce 1,8 m'de üsse dayanır)
            hg.G = new HareketGirdisi { Yon = Vector2.down, KameraYaw = oyuncu.transform.eulerAngles.y };
            yield return Bekle(1.0f);
            var p0 = oyuncu.transform.position; yield return Bekle(0.3f);
            float serbest = Vector3.Distance(p0, oyuncu.transform.position);
            sg.Tik = true; yield return Bekle(0.1f);
            var p1 = oyuncu.transform.position; yield return Bekle(0.25f);
            float vururken = Vector3.Distance(p1, oyuncu.transform.position) / 0.25f * 0.3f;
            Assert.That(vururken / serbest, Is.InRange(0.7f, 0.9f), $"vururken hız oranı (×0,8) (serbest {serbest:F2} m / 0,3 sn)");
            Assert.Greater(an.GetLayerWeight(ust), 0.5f, "hareketliyken üst gövde katmanı");
            Assert.Less(an.GetLayerWeight(tam), 0.5f, "tam vücut değil");
            // katılım ayarı 0; tam vücut katmanı katılım oranında
            Assert.AreEqual(kk.HareketliGovdeKatilimi, an.GetLayerWeight(tam), 0.06f, "hareketliyken tam vücut katmanı katılım oranında");
            yield return Bekle(0.6f);
            var p2 = oyuncu.transform.position; yield return Bekle(0.3f);
            Assert.That(Vector3.Distance(p2, oyuncu.transform.position) / serbest, Is.InRange(0.9f, 1.1f), $"vuruş bitince tam hız (konum {p2}, çarpan {oyuncu.HizCarpani}, vuruyor {kk.Cekirdek.Vuruyor}, hız {oyuncu.YatayHiz:F2})");
        }

        // Katana elindeyken yürüme ileri 3,2 m/s (×2,1); tabancada kendi hızı.
        [UnityTest] public IEnumerator KatanaElindeyken_Yurume32()
        {
            Assert.AreEqual(3.2f / oyuncu.Degerler.YuruHiz, oyuncu.YurumeCarpani, 0.01f, "katana: ileri yürüme 3,2 m/s");
            oyuncu.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca); yield return Bekle(0.1f);
            Assert.AreEqual(1f, oyuncu.YurumeCarpani, 1e-4f, "tabanca: eski yürüme");
            oyuncu.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Katana); yield return Bekle(0.1f);
            hg.G = new HareketGirdisi { Yon = Vector2.down, KameraYaw = oyuncu.transform.eulerAngles.y };   // üssün tersine
            yield return Bekle(0.5f);
            var p0 = oyuncu.transform.position; yield return Bekle(0.5f);
            float v = Vector3.Distance(p0, oyuncu.transform.position) / 0.5f;
            Assert.AreEqual(oyuncu.Degerler.YuruGeriHiz * 3.2f / oyuncu.Degerler.YuruHiz, v, 0.15f, "geri yürüme de aynı oranda");
        }

        // 4. (ağır) vuruş değdiği kurdu 0,6 sn sersemletir (beyni açık kurt).
        [UnityTest] public IEnumerator DorduncuVurus_KurduSersemletir()
        {
            var t = oyuncu.transform; var g = Object.Instantiate(y.KurtKalip, t.position + t.forward * 1.5f, Quaternion.LookRotation(-t.forward));
            var b = g.GetComponent<KurtBedeni>(); oyuncu.GetComponent<Saglik>().EnCok = 100000f; oyuncu.GetComponent<Saglik>().Iyiles(100000f);
            yield return Bekle(0.1f);
            bool sersem = false; int sayi = 0; bool yaziHep = true;   // sersemken üstünde yazı
            for (int i = 0; i < 4; i++)
            {
                sg.Tik = true;
                float sure = i == 2 ? 0.75f : i == 3 ? 1.0f : 0.35f;
                for (int f = 0; f < Mathf.RoundToInt(sure * 60f); f++) { yield return null; if (b.Beyin != null && b.Beyin.SersemKalan > 0f) { sersem = true; if (i < 3) sayi++; yaziHep &= b.SersemYazisiAcik; } else yaziHep &= !b.SersemYazisiAcik; }
            }
            Assert.IsTrue(sersem, "4. vuruştan sonra sersem");
            Assert.Greater(sayi, 0, "denge: 2. vuruşta da sendeler (ilk üçte en az bir kez)");
            Assert.IsTrue(yaziHep, "SERSEM yazısı yalnız sersemken açık");
        }

        // ---------- isabette kılıç ve vurulan kurt kısa süre durur; ayak durmaz (vur-kaç bozulmasın)
        KurtBedeni CanliKurt(float ileri, float yan = 0f)
        {
            var t = oyuncu.transform; var g = Object.Instantiate(y.KurtKalip, t.position + t.forward * ileri + t.right * yan, Quaternion.LookRotation(-t.forward));
            oyuncu.GetComponent<Saglik>().EnCok = 100000f; oyuncu.GetComponent<Saglik>().Iyiles(100000f);
            return g.GetComponent<KurtBedeni>();
        }

        [UnityTest] public IEnumerator Duraksama_KilicVeKurtDurur_AyakDurmaz()
        {
            var b = CanliKurt(1.4f); yield return Bekle(0.1f); var s = b.GetComponent<Saglik>();
            hg.G = new HareketGirdisi { Yon = Vector2.right, KameraYaw = oyuncu.transform.eulerAngles.y };   // yana yürürken vur
            bool degdi = false; s.Vuruldu += _ => degdi = true; sg.Tik = true;
            for (int i = 0; i < 60 && !degdi; i++) yield return null;
            Assert.IsTrue(degdi, "yürürken değdi");
            // isabet LateUpdate'te; buraya gelene dek bir kare geçti
            Assert.AreEqual(kk.Duraksama - 1f / 60f, kk.DuraksamaKalan, 1e-3f, "isabetle başladı");
            float z0 = kk.Cekirdek.Zaman; var p0 = oyuncu.transform.position; var kp = b.transform.position; int donuk = 0;
            for (int i = 0; i < 2; i++) { yield return null; if (b.Anim.speed == 0f) donuk++; }
            Assert.AreEqual(z0, kk.Cekirdek.Zaman, 1e-3f, "kılıç durdu");
            Assert.AreEqual(2, donuk, "kurt durdu");
            Assert.Less(Vector3.Distance(kp, b.transform.position), 0.02f, "kurt kaymadı");
            Assert.Greater(Vector3.Distance(p0, oyuncu.transform.position), 0.04f, "ninja yürümeye devam etti");
            yield return Bekle(0.1f);
            Assert.Greater(kk.Cekirdek.Zaman, z0 + 0.05f, "kılıç sürdü"); Assert.AreEqual(1f, b.Anim.speed, "kurt çözüldü");
        }

        [UnityTest] public IEnumerator Duraksama_IskadaYok()
        {
            yield return Bekle(0.1f); sg.Tik = true; float enCok = 0f;
            for (int i = 0; i < 40; i++) { yield return null; enCok = Mathf.Max(enCok, kk.DuraksamaKalan); }
            Assert.AreEqual(1, kk.VurusSayisi); Assert.AreEqual(0f, enCok, "ıskada takılmaz");
        }

        [UnityTest] public IEnumerator Duraksama_CokKurtta_Birikmez()
        {
            Kurt(1.4f); Kurt(0.9f, 0.9f); Kurt(0.2f, 1.3f); yield return Bekle(0.1f);
            sg.Tik = true; yield return null; Assert.IsTrue(kk.Cekirdek.Vuruyor);
            int kare = 1; while (kk.Cekirdek.Vuruyor && kare < 120) { yield return null; kare++; }
            Assert.LessOrEqual(kare / 60f, kk.Seri.Vuruslar[0].Sure + kk.Duraksama + 0.04f, "savuruş başına bir kez takılır");
        }

        [UnityTest] public IEnumerator Duraksama_AgirVurustaUzun_TaklaTemizler()
        {
            Kurt(1.4f); yield return Bekle(0.1f); float enCok = 0f; kk.Seri.Vuruslar[3].Hasar = 1f;
            for (int i = 0; i < 4; i++)
            {
                sg.Tik = true; int n = Mathf.RoundToInt(((i == 2 ? 0.75f : i == 3 ? 1f : 0.35f) + kk.Duraksama) * 60f);
                for (int f = 0; f < n; f++)
                {
                    yield return null; enCok = Mathf.Max(enCok, kk.DuraksamaKalan);
                    if (kk.DuraksamaKalan > kk.Duraksama + 1e-3f) goto agir;
                }
            }
            agir:
            Assert.AreEqual(kk.DuraksamaAgir - 1f / 60f, enCok, 1e-3f, "ağır vuruş daha uzun takılır (bir kare sonra okunur)");
            hg.G = new HareketGirdisi { Takla = true, Yon = Vector2.left, KameraYaw = oyuncu.transform.eulerAngles.y };
            yield return null; yield return null;
            Assert.AreEqual(0f, kk.DuraksamaKalan, "takla beklemeyi keser");
            Assert.AreEqual(1f, oyuncu.GetComponentInChildren<Animator>().GetFloat("VurusHizi"), 1e-4f);
        }

        [UnityTest] public IEnumerator Duraksama_OlenKurt_DonukKalmaz()
        {
            var b = CanliKurt(1.5f); yield return Bekle(0.1f); var s = b.GetComponent<Saglik>();
            b.Dondur(0.5f); yield return null; Assert.AreEqual(0f, b.Anim.speed);
            s.HasarAl(new HasarBilgisi { Miktar = 99999f, Yon = Vector3.forward, Nokta = b.transform.position }); yield return null;
            Assert.IsTrue(s.Olu); Assert.AreEqual(1f, b.Anim.speed, "ölüm animasyonu oynar");
            b.Dondur(0.5f); yield return null; Assert.AreEqual(1f, b.Anim.speed, "ölü donmaz");
        }

        [UnityTest] public IEnumerator Takla_VurusuKeser()
        {
            var k = Kurt(1.4f); yield return Bekle(0.1f);
            float c0 = k.Can; sg.Tik = true; yield return Bekle(0.05f);
            Assert.IsTrue(kk.Cekirdek.Vuruyor);
            hg.G = new HareketGirdisi { Takla = true, Yon = Vector2.left, KameraYaw = oyuncu.transform.eulerAngles.y };
            yield return null; hg.G = new HareketGirdisi { KameraYaw = oyuncu.transform.eulerAngles.y };
            yield return Bekle(0.5f);
            Assert.IsFalse(kk.Cekirdek.Vuruyor, "takla vuruşu kesti");
            Assert.AreEqual(c0, k.Can, 1e-3f, "kesilen vuruş değmez");
        }

        [UnityTest] public IEnumerator Dururken_UzaktakiKurda_YaklasirEnCok1m()
        {
            var k = Kurt(2.3f); yield return Bekle(0.1f);
            var p0 = oyuncu.transform.position; float c0 = k.Can;
            sg.Tik = true; yield return Bekle(0.6f);
            float git = Vector3.Distance(p0, oyuncu.transform.position);
            Assert.That(git, Is.InRange(0.6f, 1.05f), "hedefe kaydı (en çok 1 m)");
            Assert.Less(k.Can, c0, "kayınca kılıç yetişti");
        }

        // market açıkken sol tık katanayı sallatmamalı
        [UnityTest] public IEnumerator MarketAcikken_KatanaVurmaz_KapaninceVurur()
        {
            var m = Object.FindAnyObjectByType<MarketNoktasi>(); Assert.IsNotNull(m, "sahnede market");
            var cc = oyuncu.GetComponent<CharacterController>(); cc.enabled = false; oyuncu.transform.position = m.transform.position + Vector3.right * 1f; cc.enabled = true;
            yield return Bekle(0.2f);
            m.Ac(true); yield return null;
            Assert.IsTrue(m.Acik, "market açık (oyuncu yakında)");
            sg.Tik = true; yield return Bekle(0.5f);
            Assert.AreEqual(0, kk.VurusSayisi, "market açıkken katana sallanmaz");
            Assert.IsTrue(MarketNoktasi.AcikVar);
            var sec = oyuncu.GetComponent<SilahSecici>(); sec.SecAnlik(SilahTuru.Tabanca); sec.SecAnlik(SilahTuru.Katana);   // market 1. ürün = katana tuşu
            Assert.IsFalse(kk.enabled, "marketteyken silah yeniden seçilse de katana kapalı");
            sg.Tik = true; yield return Bekle(0.5f);
            Assert.AreEqual(0, kk.VurusSayisi);
            m.Ac(false); yield return null;
            Assert.IsFalse(MarketNoktasi.AcikVar);
            sg.Tik = true; yield return Bekle(0.5f);
            Assert.AreEqual(1, kk.VurusSayisi, "market kapanınca katana yine çalışır");
        }

        [UnityTest] public IEnumerator TabancaSeciliyken_KatanaVurmaz()
        {
            var k = Kurt(1.4f); yield return Bekle(0.1f);
            oyuncu.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca); yield return Bekle(0.3f);
            float c0 = k.Can; sg.Tik = true; yield return Bekle(0.5f);
            Assert.AreEqual(0, kk.VurusSayisi, "katana vuruşu yok");
            Assert.AreEqual(c0, k.Can, 1e-3f);
        }

        // Seri boyunca (A → B → C → ağır → bekleme) geçiş anlarında kalça köke göre bir karede sıçramaz.
        // Sınır 60 fps karesinde 25°. Yalnız geçişler ölçülür (klip karışması ya da
        // katman ağırlığı 0–1 arası): ağır vuruşun kendisi çömelip dönerek kalkıyor (kasıtlı, ~45°/kare).
        [UnityTest] public IEnumerator Gecis_SeriBoyuncaKalcaSicramaz()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            int kat = an.GetLayerIndex("KatanaVurus"); int olculen = 0;
            int[] tik = { 4, 26, 50, 96 };   // 60 fps
            Quaternion Yerel() => Quaternion.Inverse(oyuncu.transform.rotation) * kalca.rotation;
            var onceki = Yerel(); float enCok = 0f; int enKare = -1;
            for (int f = 0; f < 240; f++)
            {
                if (System.Array.IndexOf(tik, f) >= 0) sg.Tik = true;
                yield return null;
                var q = Yerel(); float a = Quaternion.Angle(onceki, q); onceki = q;
                float w = an.GetLayerWeight(kat);
                if (!(an.IsInTransition(kat) || (w > 0.001f && w < 0.999f))) continue;
                olculen++;
                if (a > enCok) { enCok = a; enKare = f; }
            }
            Assert.AreEqual(4, kk.VurusSayisi, "dört vuruş");
            Assert.Greater(olculen, 30, "geçiş kareleri ölçüldü");
            Assert.Less(enCok, 25f, $"kalça bir karede {enCok:F0}° döndü (kare {enKare})");
        }

        // İlk takla: takla katmanı oyun başından beri 0 ağırlıkla
        // Yuvarlan'ı oynarsa ilk C'de klip bir kare geç baştan başlar, o karede taklanın ORTASI karışır (kalça ~25° sapar).
        [UnityTest] public IEnumerator Takla_IlkKullanimdaKalcaSapmaz()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            for (int i = 0; i < 60; i++) yield return null;   // oyun bir süre aksın (klip saati ilerlesin)
            float Yaw() { var r = oyuncu.transform.InverseTransformDirection(kalca.right); return Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg; }
            float y0 = Yaw(), enCok = 0f;
            var g = hg.G; g.Takla = true; hg.G = g;
            for (int f = 0; f < 12; f++)
            {
                yield return null;
                if (f == 1) { g.Takla = false; hg.G = g; }
                enCok = Mathf.Max(enCok, Mathf.Abs(Mathf.DeltaAngle(y0, Yaw())));
            }
            Assert.IsTrue(oyuncu.Durum.TaklaAktif, "takla başladı");
            Assert.Less(enCok, 8f, $"ilk taklanın başında kalça {enCok:F0}° saptı");
        }

        // Geri C = kaçınma: gövde dönmez,
        // takla katmanı KacinmaGeri oynar, ~2,1 m geri. Sağ C = KacinmaSag. İleri C = takla (Yuvarlan, 4 m).
        // Ninjada YonluKacinma kapalı; test özelliği kendisi açar.
        [UnityTest] public IEnumerator Kacinma_GeriSag_GovdeDonmez_IleriTakla()
        {
            var ayar = oyuncu.Degerler; bool eski = ayar.YonluKacinma; ayar.YonluKacinma = true;
            try { yield return KacinmaSenaryo(); } finally { ayar.YonluKacinma = eski; }
        }

        IEnumerator KacinmaSenaryo()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); int kat = an.GetLayerIndex("Takla");
            foreach (var (yon, durum, govdeDoner) in new[] { (Vector2.down, "KacinmaGeri", false), (Vector2.right, "KacinmaSag", false), (Vector2.up, "Yuvarlan", false) })   // ileri takla zaten yüz yönünde
            {
                float yaw0 = oyuncu.transform.eulerAngles.y; var p0 = oyuncu.transform.position;
                var g = hg.G; g.Yon = yon; g.Takla = true; hg.G = g;
                yield return null; yield return null;
                g.Takla = false; hg.G = g;
                yield return Bekle(0.2f);
                Assert.IsTrue(an.GetCurrentAnimatorStateInfo(kat).IsName(durum), $"{yon}: takla katmanında {durum}");
                Assert.AreEqual(govdeDoner, Mathf.Abs(Mathf.DeltaAngle(yaw0, oyuncu.transform.eulerAngles.y)) > 30f, $"{yon}: gövde dönmesi");
                g.Yon = Vector2.zero; hg.G = g;
                yield return Bekle(1.2f);
                Assert.IsFalse(oyuncu.Durum.TaklaAktif);
                var yol = oyuncu.transform.position - p0; yol.y = 0;
                Debug.Log($"KACINMA_OYUN {durum} yol={yol.magnitude:F2}");
                yield return Bekle(1.6f);   // takla beklemesi 1,5 sn
            }
        }

        // Takla kapsülü 1,8 → 1,2 m kısalınca kamera pivotu (1,6 m)
        // kapsülün dışında kalır; kamera hafif yukarı bakarken engel taraması oyuncunun KENDİ kapsülüne çarpıp kamerayı yaklaştırmamalı.
        [UnityTest] public IEnumerator Kamera_TaklaSirasindaYaklasmaz()
        {
            var kt = Camera.main.GetComponent<Oyun.Kamera.KameraTakip>();
            foreach (float pitch in new[] { 10f, -5f, -20f })
            {
                kt.Pitch = pitch;
                yield return Bekle(0.6f);
                float Uzaklik() { var p = oyuncu.transform.position; return Vector3.Distance(Camera.main.transform.position, new Vector3(p.x, Camera.main.transform.position.y, p.z)); }
                float once = Uzaklik(), enAz = once;
                var g = hg.G; g.Takla = true; hg.G = g;
                yield return null; yield return null;
                g.Takla = false; hg.G = g;
                for (int f = 0; f < 70; f++) { yield return null; enAz = Mathf.Min(enAz, Uzaklik()); }
                Assert.Greater(enAz, once * 0.85f, $"pitch {pitch}: kamera {once:F2} → {enAz:F2} m yaklaştı");
                yield return Bekle(1.6f);
            }
        }

        // Yürürken gövde katılımı açıkken (0,35) klibin gövde dönüşü geri alınır: geri yürüyüp seri vururken kalça
        // köke göre vuruş öncesinden en çok 25° sapar (telafisiz 95°).
        [UnityTest] public IEnumerator Gecis_YururkenKatilim_GovdeDonmez()
        {
            kk.HareketliGovdeKatilimi = 0.35f;
            var an = oyuncu.GetComponentInChildren<Animator>(); var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            float Yaw() { var f = oyuncu.transform.InverseTransformDirection(kalca.forward); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
            hg.G = new HareketGirdisi { Yon = Vector2.down, KameraYaw = oyuncu.transform.eulerAngles.y };
            yield return Bekle(1.0f);
            float taban = 0f; for (int i = 0; i < 30; i++) { yield return null; taban += Yaw() / 30f; }   // yürüyüş salınımının ortası
            int[] tik = { 4, 26, 50, 96 }; float enCok = 0f; int enKare = -1;
            for (int f = 0; f < 200; f++)
            {
                if (System.Array.IndexOf(tik, f) >= 0) sg.Tik = true;
                yield return null;
                float s = Mathf.Abs(Mathf.DeltaAngle(taban, Yaw())); if (s > enCok) { enCok = s; enKare = f; }
            }
            Assert.GreaterOrEqual(kk.VurusSayisi, 4);
            Assert.Less(enCok, 25f, $"yürürken vuruşta kalça {enCok:F0}° döndü (kare {enKare}, taban {taban:F0}°)");
        }

        // Vuruşun GovdeYonu omurgayı döndürür (bacaklar değil):
        // aynı vuruşta GovdeYonu = −40 ile göğüs, yönsüz hale göre ~40° sola; kalça değişmez.
        [UnityTest] public IEnumerator Vurus_GovdeYonu_OmurgayiDondurur()
        {
            var an = oyuncu.GetComponentInChildren<Animator>();
            var gogus = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            float Yaw(Transform t) { var f = oyuncu.transform.InverseTransformDirection(t.forward); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
            var olcum = new float[2, 2];
            for (int k = 0; k < 2; k++)
            {
                kk.Seri.Vuruslar[0].GovdeYonu = k == 0 ? 0f : -40f;
                yield return Bekle(1.2f);
                sg.Tik = true;
                yield return Bekle(kk.Seri.Vuruslar[0].DegmeAni);
                olcum[k, 0] = Yaw(gogus); olcum[k, 1] = Yaw(kalca);
                Assert.AreEqual(k == 0 ? 0f : -40f, kk.UygulananGovdeYonu, 6f, "uygulanan yön");
                yield return Bekle(1.0f);
            }
            kk.Seri.Vuruslar[0].GovdeYonu = 0f;
            Assert.AreEqual(-40f, Mathf.DeltaAngle(olcum[0, 0], olcum[1, 0]), 8f, "göğüs ~40° sola");
            Assert.AreEqual(0f, Mathf.DeltaAngle(olcum[0, 1], olcum[1, 1]), 3f, "kalça aynı");
        }

        // Kenar durumlar: ikinci vuruş (gövde telafili) ortasında takla / tabancaya geçiş → vuruş kesilir,
        // telafi (model dönüşü) sıfıra döner, vuruş katmanları söner; hata yok.
        [UnityTest] public IEnumerator Kenar_BOrtasindaTaklaVeSilahDegisimi_TemizKapanir()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); int kTam = an.GetLayerIndex("KatanaVurus"), kUst = an.GetLayerIndex("KatanaVurusUst");
            var sec = oyuncu.GetComponent<SilahSecici>();
            for (int durum = 0; durum < 2; durum++)
            {
                sec.SecAnlik(SilahTuru.Katana);
                yield return Bekle(1.6f);
                sg.Tik = true; yield return Bekle(0.30f);   // A
                sg.Tik = true; yield return Bekle(0.25f);   // B (telafili) içinde
                Assert.IsTrue(kk.Cekirdek.Vuruyor && kk.Cekirdek.Sira == 1, $"durum {durum}: B sürüyor");
                if (durum == 0) { var g = hg.G; g.Takla = true; hg.G = g; yield return null; yield return null; g.Takla = false; hg.G = g; }
                else sec.SecAnlik(SilahTuru.Tabanca);
                yield return Bekle(1.2f);
                Assert.IsFalse(kk.Cekirdek.Vuruyor, $"durum {durum}: vuruş kesildi");
                Assert.AreEqual(0f, an.GetLayerWeight(kTam), 0.01f, $"durum {durum}: tam vücut katmanı söndü");
                Assert.AreEqual(0f, an.GetLayerWeight(kUst), 0.01f, $"durum {durum}: üst gövde katmanı söndü");
                Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, an.transform.localRotation), 1f, $"durum {durum}: telafi sıfırlandı");
                Assert.AreEqual(0f, kk.UygulananGovdeYonu, 0.01f);
            }
            sec.SecAnlik(SilahTuru.Katana);
        }

        // Kenar: kamera düzeltmesi (oyuncunun kendi kapsülünü yok say) gerçek engelleri yok saymamalı — arkadaki duvar kamerayı yaklaştırır.
        [UnityTest] public IEnumerator Kenar_KameraGercekDuvaraYaklasir()
        {
            var kam = Camera.main.transform; yield return Bekle(0.5f);
            var p = oyuncu.transform.position; float once = Vector3.Distance(kam.position, p);
            var geri = kam.position - p; geri.y = 0; geri.Normalize();
            var duvar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            duvar.transform.position = p + geri * 1.4f + Vector3.up * 1.5f; duvar.transform.localScale = new Vector3(6f, 4f, 0.3f);
            duvar.transform.rotation = Quaternion.LookRotation(geri);
            Physics.SyncTransforms();
            yield return Bekle(0.3f);
            float sonra = Vector3.Distance(kam.position, oyuncu.transform.position);
            Object.Destroy(duvar);
            Assert.Less(sonra, once - 0.8f, $"duvar varken kamera yaklaşmalı ({once:F2} → {sonra:F2} m)");
        }

        // Seri bitince vuruş katmanları kılıç duruşuna (Dinlen = Sword_Idle) karışarak döner, klibin geri kalanı oynamaz;
        // ağırlık çıkış süresinde 0'a iner.
        [UnityTest] public IEnumerator Gecis_SeriBitinceDinlenDurusunaDoner()
        {
            var an = oyuncu.GetComponentInChildren<Animator>(); int kat = an.GetLayerIndex("KatanaVurus");
            Assert.IsTrue(an.HasState(kat, Animator.StringToHash("Dinlen")), "KatanaVurus katmanında Dinlen durumu");
            Assert.IsTrue(an.HasState(an.GetLayerIndex("KatanaVurusUst"), Animator.StringToHash("Dinlen")), "KatanaVurusUst katmanında Dinlen durumu");
            sg.Tik = true;
            bool dinlendi = false;
            for (int f = 0; f < 60; f++)
            {
                yield return null;
                if (!kk.Cekirdek.Vuruyor && f > 5)
                {
                    var s = an.IsInTransition(kat) ? an.GetNextAnimatorStateInfo(kat) : an.GetCurrentAnimatorStateInfo(kat);
                    if (s.IsName("Dinlen")) { dinlendi = true; break; }
                }
            }
            Assert.IsTrue(dinlendi, "A bitince Dinlen'e geçer");
            yield return Bekle(kk.CikisGecisi + 0.1f);
            Assert.AreEqual(0f, an.GetLayerWeight(kat), 1e-3f, "çıkış süresinden sonra katman ağırlığı 0");
        }
    }
}
