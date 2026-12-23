// Düşme kuralı (kurt şırınga %5 / paket %8, tavuk %3 / %5), bedelli tekrar (dalga başına, ölüm başına
// −%10 en çok −%30, dalga geçilince sıfırlanır), diriltme, skor tablosu değerleri.
using System.Collections.Generic;
using NUnit.Framework;
using Oyun.Dalga;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class D4cdeTestleri
    {
        [Test] public void Dusme_OranlaraGore()
        {
            var d = new DusmeAyari();
            Assert.AreEqual(UrunTuru.Siringa, d.Dus("temel_kurt", 0.00));
            Assert.AreEqual(UrunTuru.Siringa, d.Dus("temel_kurt", 0.049));
            Assert.AreEqual(UrunTuru.CephanePaketi, d.Dus("temel_kurt", 0.05));
            Assert.AreEqual(UrunTuru.CephanePaketi, d.Dus("temel_kurt", 0.129));
            Assert.IsNull(d.Dus("temel_kurt", 0.13));
            Assert.AreEqual(UrunTuru.CephanePaketi, d.Dus("tavuk", 0.07)); Assert.IsNull(d.Dus("tavuk", 0.08));
            Assert.IsNull(d.Dus("bilinmeyen", 0.0));
        }

        static List<DusmanTuru> Sur(DalgaCekirdek c, float sure) { var l = new List<DusmanTuru>(); for (float t = 0; t < sure - 1e-4f; t += 0.05f) l.AddRange(c.Guncelle(0.05f)); return l; }

        [Test] public void Tekrar_DalgaBasi_OlumBasinaKolaylasir_EnCok30()
        {
            var a = new DalgaAyari(); a.Dalgalar = new List<DalgaSatiri> { new DalgaSatiri { Kurt = 14, Tavuk = 7 }, new DalgaSatiri { Kurt = 2, Tavuk = 0 } };
            var c = new DalgaCekirdek(a); c.ErkenBaslat(); Sur(c, 1f);
            Assert.AreEqual(21, c.DalgaToplam);
            c.DalgayiTekrarla(10f);
            Assert.AreEqual(DalgaEvresi.Hazirlik, c.Evre); Assert.AreEqual(1, c.DalgaNo); Assert.AreEqual(10f, c.HazirlikKalan, 1e-4f);
            Assert.AreEqual(0, c.Sahada); Assert.AreEqual(0, c.DogacakKalan);
            Assert.AreEqual(0.9f, c.Kolaylasma, 1e-4f);
            c.ErkenBaslat(); Sur(c, 0.1f);
            Assert.AreEqual(13 + 6, c.DalgaToplam, "14×0,9 → 13, 7×0,9 → 6");
            for (int i = 0; i < 5; i++) c.DalgayiTekrarla(10f);
            Assert.AreEqual(0.7f, c.Kolaylasma, 1e-4f, "en çok −%30");
            // dalga geçilince normale
            c.ErkenBaslat(); var d = Sur(c, 30f); for (int i = 0; i < d.Count; i++) c.Oldu();
            d = Sur(c, 30f); for (int i = 0; i < d.Count; i++) c.Oldu(); Sur(c, 0.2f);
            Assert.AreEqual(2, c.DalgaNo); Assert.AreEqual(1f, c.Kolaylasma, 1e-4f);
        }

        [Test] public void Can_Dirilir()
        {
            var c = new CanHesap(100f); c.HasarAl(500f); Assert.IsTrue(c.Olu);
            c.Dirilt(); Assert.IsFalse(c.Olu); Assert.AreEqual(100f, c.Can);
            int olum = 0; c.Oldu += () => olum++; c.HasarAl(500f); Assert.AreEqual(1, olum, "dirildikten sonra yine ölebilir");
        }

        [Test] public void SkorTablosu_Degerler()
        {
            var s = new OyuncuIstatistik();
            for (int i = 0; i < 10; i++) s.Atis();
            for (int i = 0; i < 7; i++) s.Isabet(50f);
            s.Oldurme("temel_kurt", true); s.Oldurme("temel_kurt", false); s.Oldurme("tavuk", true); s.Olum();
            var c = new Cuzdan(); c.Ekle(380); c.Harca(200);
            var d = Oyun.Arayuz.SkorTablosu.Degerler("testOyuncu", s, c);
            CollectionAssert.AreEqual(new[] { "testOyuncu", "2", "1", "2", "%70", "350", "1", "380" }, d);
            CollectionAssert.AreEqual(new[] { "OYUNCU", "KURT", "TAVUK", "KAFA", "İSABET", "HASAR", "ÖLÜM", "PARA" }, Oyun.Arayuz.SkorTablosu.Basliklar);
            Assert.AreEqual("03:07", Oyun.Arayuz.SkorTablosu.Sure(187.4f));
        }
    }
}
