// Market çekirdeği (saf C#): ürünler + fiyatlar, satın alma kuralları (para, 1 taşınır yuva,
// üs doluysa tamir yok, hasar 3 kademe, zırh bir kez), can iyileşmesi, alınan hasar çarpanı.
using NUnit.Framework;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class MarketTestleri
    {
        class SahteHedef : IMarketHedefi
        {
            public bool Siringa, Paket, Zirh; public float UsEksik = 600f, Tamir; public int Kademe;
            public bool SiringaVar => Siringa; public bool PaketVar => Paket;
            public void SiringaVer() => Siringa = true; public void PaketVer() => Paket = true;
            public float UsCanEksigi => UsEksik; public void UsTamir(float m) { Tamir += m; UsEksik -= m; }
            public int HasarKademesi => Kademe; public void HasarKademeArtir() => Kademe++;
            public bool UsZirhli => Zirh; public void UsZirhla() => Zirh = true;
        }

        [Test] public void Varsayilan_UrunlerVeFiyatlar()
        {
            var a = new MarketAyari();
            Assert.AreEqual(200, a.Fiyat(UrunTuru.CephanePaketi, 0));
            Assert.AreEqual(250, a.Fiyat(UrunTuru.Siringa, 0));
            Assert.AreEqual(300, a.Fiyat(UrunTuru.UsTamiri, 0));
            Assert.AreEqual(600, a.Fiyat(UrunTuru.Hasar, 0)); Assert.AreEqual(900, a.Fiyat(UrunTuru.Hasar, 1)); Assert.AreEqual(1300, a.Fiyat(UrunTuru.Hasar, 2));
            Assert.AreEqual(-1, a.Fiyat(UrunTuru.Hasar, 3), "en üst kademe");
            Assert.AreEqual(700, a.Fiyat(UrunTuru.UsZirhi, 0));
            Assert.AreEqual(500f, a.TamirMiktari); Assert.AreEqual(0.15f, a.HasarArtisi, 1e-4f); Assert.AreEqual(0.75f, a.ZirhCarpani, 1e-4f);
            Assert.AreEqual(5, a.Urunler.Count);
        }

        [Test] public void SatinAl_ParaVeYuva()
        {
            var m = new Market(new MarketAyari()); var c = new Cuzdan(); var h = new SahteHedef();
            Assert.AreEqual(AlimSonucu.ParaYetmez, m.SatinAl(UrunTuru.Siringa, c, h)); Assert.IsFalse(h.Siringa);
            c.Ekle(500);
            Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.Siringa, c, h)); Assert.IsTrue(h.Siringa); Assert.AreEqual(250, c.Para);
            Assert.AreEqual(AlimSonucu.ZatenVar, m.SatinAl(UrunTuru.Siringa, c, h), "1 taşınır"); Assert.AreEqual(250, c.Para, "para gitmedi");
            Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.CephanePaketi, c, h)); Assert.IsTrue(h.Paket); Assert.AreEqual(50, c.Para);
        }

        [Test] public void Tamir_Kademe_Zirh()
        {
            var m = new Market(new MarketAyari()); var c = new Cuzdan(); var h = new SahteHedef(); c.Ekle(10000);
            Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.UsTamiri, c, h)); Assert.AreEqual(500f, h.Tamir);
            Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.UsTamiri, c, h)); Assert.AreEqual(600f, h.Tamir, 1e-3f, "eksik kadar");
            Assert.AreEqual(AlimSonucu.Gereksiz, m.SatinAl(UrunTuru.UsTamiri, c, h), "üs dolu");
            int once = c.Para;
            for (int i = 0; i < 3; i++) Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.Hasar, c, h));
            Assert.AreEqual(3, h.Kademe); Assert.AreEqual(once - 600 - 900 - 1300, c.Para);
            Assert.AreEqual(AlimSonucu.EnUstte, m.SatinAl(UrunTuru.Hasar, c, h));
            Assert.AreEqual(AlimSonucu.Alindi, m.SatinAl(UrunTuru.UsZirhi, c, h)); Assert.IsTrue(h.Zirh);
            Assert.AreEqual(AlimSonucu.ZatenVar, m.SatinAl(UrunTuru.UsZirhi, c, h));
            Assert.AreEqual(1.45f, Market.HasarCarpani(new MarketAyari(), 3), 1e-4f, "3 × %15");
        }

        [Test] public void Can_IyilesirVeHasarCarpani()
        {
            var c = new CanHesap(100f);
            c.HasarAl(70f); Assert.AreEqual(30f, c.Can);
            Assert.AreEqual(70f, c.Iyiles(1000f), 1e-4f, "eksik kadar"); Assert.AreEqual(100f, c.Can);
            c.HasarAl(1000f); Assert.AreEqual(0f, c.Iyiles(50f), "ölü iyileşmez");
        }
    }
}
