// Para (kurt 60 +40 kafa, tavuk 40 +20 kafa, dalga bonusu 150 + 50 × dalga), cüzdan, istatistik,
// öldürme akışı (sağ üst: en çok 5 satır, 6 sn, son 1 sn solar, yeni üstte).
using NUnit.Framework;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class SkorTestleri
    {
        [Test] public void Ekonomi_OldurmeVeDalgaParasi()
        {
            var e = new EkonomiAyari();
            Assert.AreEqual(60, e.OldurmeParasi("temel_kurt", false));
            Assert.AreEqual(100, e.OldurmeParasi("temel_kurt", true));
            Assert.AreEqual(40, e.OldurmeParasi("tavuk", false));
            Assert.AreEqual(60, e.OldurmeParasi("tavuk", true));
            Assert.AreEqual(30, e.OldurmeParasi("bilinmeyen", false), "tabloda yoksa varsayılan");
            // yakın dövüş (katana) öldürmesi sabit — kafa / gövde yok
            Assert.AreEqual(110, e.OldurmeParasi("temel_kurt", false, true)); Assert.AreEqual(110, e.OldurmeParasi("temel_kurt", true, true), "yakında kafa eki yok");
            Assert.AreEqual(80, e.OldurmeParasi("tavuk", false, true));
            Assert.AreEqual(30, e.OldurmeParasi("bilinmeyen", false, true), "tabloda yoksa varsayılan");
            Assert.AreEqual(60, e.OldurmeParasi("temel_kurt", false, false), "uzaktan öldürmede tablodaki para");
            Assert.AreEqual(200, e.DalgaBonusu(1)); Assert.AreEqual(400, e.DalgaBonusu(5));
            Assert.AreEqual("Temel Kurt", e.DusmanAdi("temel_kurt")); Assert.AreEqual("Boksör Tavuk", e.DusmanAdi("tavuk"));
            Assert.AreEqual("xyz", e.DusmanAdi("xyz"));
        }

        [Test] public void Cuzdan_EkleHarca()
        {
            var c = new Cuzdan(); int son = 0; c.Degisti += d => son = d;
            c.Ekle(60); Assert.AreEqual(60, c.Para); Assert.AreEqual(60, son); Assert.AreEqual(60, c.ToplamKazanc);
            Assert.IsFalse(c.Harca(100), "yetmez"); Assert.AreEqual(60, c.Para);
            Assert.IsTrue(c.Harca(50)); Assert.AreEqual(10, c.Para); Assert.AreEqual(-50, son);
            Assert.AreEqual(60, c.ToplamKazanc, "harcama toplam kazancı düşürmez");
            Assert.AreEqual(2, c.Kaybet(0.25f), "%25 kayıp (bedelli tekrar)"); Assert.AreEqual(8, c.Para);
        }

        [Test] public void Istatistik_Sayar()
        {
            var s = new OyuncuIstatistik();
            s.Atis(); s.Atis(); s.Atis(); s.Atis();
            s.Isabet(50f); s.Isabet(110f);
            s.Oldurme("temel_kurt", true); s.Oldurme("tavuk", false); s.Oldurme("temel_kurt", false);
            s.Olum();
            Assert.AreEqual(4, s.AtisSayisi); Assert.AreEqual(2, s.IsabetSayisi); Assert.AreEqual(50f, s.IsabetYuzdesi, 1e-3f);
            Assert.AreEqual(160f, s.VerilenHasar, 1e-3f);
            Assert.AreEqual(3, s.ToplamOldurme); Assert.AreEqual(2, s.OldurmeSayisi("temel_kurt")); Assert.AreEqual(1, s.OldurmeSayisi("tavuk"));
            Assert.AreEqual(1, s.KafaVurusu); Assert.AreEqual(1, s.OlumSayisi);
            Assert.AreEqual(0f, new OyuncuIstatistik().IsabetYuzdesi, "atış yokken 0");
        }

        [Test] public void OldurmeAkisi_EnCok5_YeniUstte_6snSolar()
        {
            var a = new OldurmeAkisi();
            for (int i = 0; i < 7; i++) a.Ekle("testOyuncu", "kuzgun", "Temel Kurt " + i, i % 2 == 0);
            Assert.AreEqual(5, a.Satirlar.Count, "en çok 5");
            Assert.AreEqual("Temel Kurt 6", a.Satirlar[0].Kurban, "en yeni üstte");
            Assert.IsTrue(a.Satirlar[0].Kafa);
            Assert.AreEqual(1f, a.Satirlar[0].Saydamlik, 1e-4f);
            a.Guncelle(5.5f);
            Assert.AreEqual(0.5f, a.Satirlar[0].Saydamlik, 0.01f, "son 1 sn solar");
            a.Guncelle(0.6f);
            Assert.AreEqual(0, a.Satirlar.Count, "6 sn sonra silinir");
        }
    }
}
