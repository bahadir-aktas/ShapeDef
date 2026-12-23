// Katana vuruş serisi çekirdeği (saf C#): A → B → C → ağır vuruş;
// hasar 55/55/65/85; tampon 0,25 sn (iptal anından önceki son 0,25 sn'deki tık saklanır), seri biter + 0,6 sn tık yoksa baştan, 4. vuruştan sonra baştan.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class KatanaSeriTestleri
    {
        static KatanaSeri S() => new KatanaSeri(KatanaSeriAyari.Ayakta());
        static List<SeriOlayi> Sur(KatanaSeri s, float sure, float dt = 1f / 60f)
        {
            var l = new List<SeriOlayi>();
            for (float t = 0; t < sure - 1e-4f; t += dt) l.AddRange(s.Guncelle(dt));
            return l;
        }

        [Test] public void Ayar_VurusDegerleri()
        {
            var a = KatanaSeriAyari.Ayakta();
            CollectionAssert.AreEqual(new[] { "Sword_Regular_A", "Sword_Regular_B", "Sword_Regular_C", "Sword_Heavy_Combo" }, a.Vuruslar.Select(v => v.Klip).ToArray());
            CollectionAssert.AreEqual(new[] { 55f, 55f, 65f, 85f }, a.Vuruslar.Select(v => v.Hasar).ToArray(), "tek hedefte ≈ tabanca");
            CollectionAssert.AreEqual(new[] { 0.23f, 0.27f, 0.67f, 0.40f }, a.Vuruslar.Select(v => v.DegmeAni).ToArray());
            Assert.IsTrue(a.Vuruslar[1].GovdeTelafisi, "B: gövde dönüşü telafisi");
            Assert.IsFalse(a.Vuruslar[0].GovdeTelafisi);
            Assert.AreEqual(0.25f, a.Tampon, 1e-4f); Assert.AreEqual(0.6f, a.Sifirlama, 1e-4f);
            CollectionAssert.IsEmpty(a.Dogrula());
            foreach (var v in a.Vuruslar) Assert.That(v.DegmeAni, Is.LessThan(v.IptalAni).And.LessThanOrEqualTo(v.Sure), v.Klip);
        }

        [Test] public void Bosken_Tik_Vurus1Baslar_DegmeAnindaVurusOlayi()
        {
            var s = S();
            Assert.IsFalse(s.Vuruyor);
            s.Tikla();
            var l = Sur(s, 0.01f);
            Assert.IsTrue(s.Vuruyor); Assert.AreEqual(0, s.Sira);
            Assert.IsTrue(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 0));
            Assert.IsFalse(l.Any(o => o.Tur == SeriOlayTuru.Degdi), "değme anından önce vuruş yok");
            l = Sur(s, 0.25f);
            Assert.AreEqual(1, l.Count(o => o.Tur == SeriOlayTuru.Degdi && o.Sira == 0), "0,23 sn'de bir kez değer");
        }

        [Test] public void ErkenTik_Yok_SayilirTampondaki_Saklanir()
        {
            var s = S(); s.Tikla(); Sur(s, 0.05f);
            s.Tikla();   // çok erken (iptal anı 0,38; tampon 0,13'ten sonra)
            var l = Sur(s, 0.6f);
            Assert.IsFalse(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 1), "erken tık seriyi sürdürmez");

            s = S(); s.Tikla(); Sur(s, 0.2f);
            s.Tikla();   // tampon içinde (0,38 − 0,25 = 0,13'ten sonra)
            l = Sur(s, 0.25f);
            Assert.IsTrue(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 1), "tampondaki tık iptal anında 2. vuruşu başlatır");
        }

        [Test] public void DortVurus_SonraBastan()
        {
            var s = S(); var sira = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                s.Tikla();
                foreach (var o in Sur(s, 0.05f)) if (o.Tur == SeriOlayTuru.Basladi) sira.Add(o.Sira);
                var v = s.Ayar.Vuruslar[s.Sira];
                foreach (var o in Sur(s, v.IptalAni - 0.06f)) if (o.Tur == SeriOlayTuru.Basladi) sira.Add(o.Sira);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0 }, sira, "4. vuruştan sonra baştan");
        }

        [Test] public void SeriBitti_KisaSuredeTik_Surer_Gec_Bastan()
        {
            var s = S(); s.Tikla(); Sur(s, s.Ayar.Vuruslar[0].Sure + 0.05f);
            Assert.IsFalse(s.Vuruyor, "klip bitti");
            s.Tikla(); var l = Sur(s, 0.02f);
            Assert.IsTrue(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 1), "0,6 sn içinde → seri sürer");

            s = S(); s.Tikla(); Sur(s, s.Ayar.Vuruslar[0].Sure + 0.7f);
            s.Tikla(); l = Sur(s, 0.02f);
            Assert.IsTrue(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 0), "0,6 sn geçti → baştan");
        }

        [Test] public void Kes_SeriyiDurdurur()
        {
            var s = S(); s.Tikla(); Sur(s, 0.1f);
            s.Kes();
            Assert.IsFalse(s.Vuruyor);
            var l = Sur(s, 0.5f);
            Assert.IsFalse(l.Any(o => o.Tur == SeriOlayTuru.Degdi), "kesilen vuruş değmez (silah değişti / öldü)");
            s.Tikla(); l = Sur(s, 0.02f);
            Assert.IsTrue(l.Any(o => o.Tur == SeriOlayTuru.Basladi && o.Sira == 0), "kesildikten sonra baştan");
        }

        [Test] public void Hasar_KafaCarpani()
        {
            var a = KatanaSeriAyari.Ayakta();
            Assert.AreEqual(55f, a.HasarHesapla(0, false), 1e-4f);
            Assert.AreEqual(127.5f, a.HasarHesapla(3, true), 1e-4f, "85 × 1,5");
        }

        // Geçişler (0,06 sn karışmada kalça tek karede 127° dönüyor): her vuruşun kendi giriş süresi;
        // pozu çok farklı olan geçiş (B → C: çömelik → ayakta) daha uzun. Giriş, değme anından kısa olmalı (vuruş gecikmesin).
        [Test] public void Gecis_HerVurusunGirisSuresi_DegmedenKisa()
        {
            var a = KatanaSeriAyari.Ayakta();
            foreach (var v in a.Vuruslar)
            {
                Assert.GreaterOrEqual(v.GirisGecisi, 0.08f, v.Klip + ": giriş en az 0,08 sn");
                Assert.Less(v.GirisGecisi, v.DegmeAni, v.Klip + ": giriş değme anından kısa");
            }
            Assert.Greater(a.Vuruslar[2].GirisGecisi, a.Vuruslar[1].GirisGecisi, "B → C (en farklı poz) B'ye girişten uzun");
            Assert.IsEmpty(a.Dogrula());
            a.Vuruslar[0].GirisGecisi = 0.5f;
            Assert.IsNotEmpty(a.Dogrula(), "değmeden uzun giriş hatalı sayılır");
        }
    }
}
