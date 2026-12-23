// Dalga bitti göstergesi (saf C#): yazı, giriş / kalış / çıkış zamanlaması,
// son dalgada gösterge yok ("Kazandın!" zaten çıkar), yeniden başlatma, iptal.
using NUnit.Framework;
using Oyun.Dalga;

namespace Oyun.Testler
{
    public class DalgaBitisGostergesiTestleri
    {
        static void Sur(DalgaBitisGostergesi g, float sure, float dt = 0.02f) { for (float t = 0; t < sure - 1e-4f; t += dt) g.Guncelle(dt); }

        [Test] public void Baslangicta_Kapali()
        {
            var g = new DalgaBitisGostergesi();
            Assert.IsFalse(g.Etkin); Assert.AreEqual(0f, g.Saydamlik);
            g.Guncelle(1f); Assert.IsFalse(g.Etkin);
        }

        [Test] public void Baslat_YaziVeSiradakiDalga()
        {
            var g = new DalgaBitisGostergesi();
            Assert.IsTrue(g.Baslat(2, 5));
            Assert.IsTrue(g.Etkin);
            Assert.AreEqual("DALGA 2 BİTTİ", g.Baslik);
            StringAssert.Contains("3 / 5", g.Alt);
        }

        [Test] public void Giris_SaydamlikArtar_OlcekKuculur()
        {
            var g = new DalgaBitisGostergesi();
            g.Baslat(1, 5);
            Assert.AreEqual(0f, g.Saydamlik, 1e-4f);
            Assert.Greater(g.Olcek, 1.1f, "başta büyük (vurgulu giriş)");
            Sur(g, g.Giris / 2f);
            Assert.That(g.Saydamlik, Is.InRange(0.3f, 0.95f));
            Sur(g, g.Giris / 2f + 0.05f);
            Assert.AreEqual(1f, g.Saydamlik, 1e-4f); Assert.AreEqual(1f, g.Olcek, 1e-3f);
        }

        [Test] public void Kalis_SonraCikis_SonraKapanir()
        {
            var g = new DalgaBitisGostergesi();
            Assert.AreEqual(3.5f, g.Toplam, 1e-4f, "toplam ~3,5 sn (hazırlık 20 sn'nin başı)");
            g.Baslat(1, 5);
            Sur(g, g.Giris + g.Kalis - 0.05f);
            Assert.AreEqual(1f, g.Saydamlik, 1e-4f, "kalışta tam görünür");
            Sur(g, 0.05f + g.Cikis / 2f);
            Assert.That(g.Saydamlik, Is.InRange(0.2f, 0.8f), "çıkış ortası");
            Sur(g, g.Cikis / 2f + 0.05f);
            Assert.IsFalse(g.Etkin); Assert.AreEqual(0f, g.Saydamlik);
        }

        [Test] public void SonDalga_GostergeYok()
        {
            var g = new DalgaBitisGostergesi();
            Assert.IsFalse(g.Baslat(5, 5));
            Assert.IsFalse(g.Etkin);
        }

        [Test] public void YenidenBaslat_SureBastan_Iptal_Kapatir()
        {
            var g = new DalgaBitisGostergesi();
            g.Baslat(1, 5); Sur(g, 3f);
            g.Baslat(2, 5);
            Assert.AreEqual("DALGA 2 BİTTİ", g.Baslik); Assert.AreEqual(0f, g.Saydamlik, 1e-4f);
            Sur(g, 1f); Assert.IsTrue(g.Etkin);
            g.Iptal(); Assert.IsFalse(g.Etkin); Assert.AreEqual(0f, g.Saydamlik);
        }

        [Test] public void TuhafGirdi_Bozulmaz()
        {
            var g = new DalgaBitisGostergesi();
            Assert.IsFalse(g.Baslat(0, 5), "dalga 0 yok");
            Assert.IsFalse(g.Baslat(1, 0), "dalga sayısı 0");
            g.Baslat(1, 5); g.Guncelle(-1f); g.Guncelle(0f);
            Assert.AreEqual(0f, g.Saydamlik, 1e-4f); Assert.IsTrue(g.Etkin);
            g.Guncelle(100f); Assert.IsFalse(g.Etkin);
        }
    }
}
