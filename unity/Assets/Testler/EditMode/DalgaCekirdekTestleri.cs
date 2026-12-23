// Dalga çekirdeği (saf C#): hazırlık 20 sn + erken başlat, doğma aralığı, sahada en çok 12 (yedek havuz),
// kurt/tavuk karışık sıra, dalga sonu (doğacak yok + sahada yok), son dalgada kazanma.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Oyun.Dalga;

namespace Oyun.Testler
{
    public class DalgaCekirdekTestleri
    {
        static DalgaAyari A() => new DalgaAyari();
        static List<DusmanTuru> Sur(DalgaCekirdek c, float sure, float dt = 0.05f)
        {
            var l = new List<DusmanTuru>();
            for (float t = 0; t < sure - 1e-4f; t += dt) l.AddRange(c.Guncelle(dt));
            return l;
        }

        [Test] public void Varsayilan_KTablosu()
        {
            var a = A();
            Assert.AreEqual(5, a.Dalgalar.Count);
            int[] k = { 5, 7, 10, 6, 14 }, t = { 2, 4, 5, 3, 7 };
            for (int i = 0; i < 5; i++) { Assert.AreEqual(k[i], a.Dalgalar[i].Kurt, "kurt " + (i + 1)); Assert.AreEqual(t[i], a.Dalgalar[i].Tavuk, "tavuk " + (i + 1)); }
            Assert.AreEqual(12, a.SahadaEnCok); Assert.AreEqual(20f, a.HazirlikSuresi); Assert.AreEqual(0.6f, a.DogmaAraligi, 1e-4f);
            CollectionAssert.IsEmpty(a.Dogrula());
            var b = A(); b.SahadaEnCok = 0; b.Dalgalar.Clear();
            Assert.AreEqual(2, b.Dogrula().Count);
        }

        [Test] public void Hazirlikta_DogmaYok_SonraDalga1()
        {
            var c = new DalgaCekirdek(A());
            Assert.AreEqual(DalgaEvresi.Hazirlik, c.Evre); Assert.AreEqual(1, c.DalgaNo);
            Assert.IsEmpty(Sur(c, 19.9f));
            Assert.AreEqual(DalgaEvresi.Hazirlik, c.Evre);
            Assert.AreEqual(0.1f, c.HazirlikKalan, 0.06f);
            var d = Sur(c, 0.2f);
            Assert.AreEqual(DalgaEvresi.Dalga, c.Evre);
            Assert.AreEqual(1, d.Count, "ilk düşman hemen");
            Assert.AreEqual(7, c.DalgaToplam);
        }

        [Test] public void ErkenBaslat()
        {
            var c = new DalgaCekirdek(A());
            Sur(c, 3f); c.ErkenBaslat();
            Sur(c, 0.05f);
            Assert.AreEqual(DalgaEvresi.Dalga, c.Evre);
        }

        [Test] public void DogmaAraligi_Uygulanir()
        {
            var c = new DalgaCekirdek(A()); c.ErkenBaslat();
            var d = Sur(c, 1.0f);   // 0, 0,6 → 2 düşman
            Assert.AreEqual(2, d.Count);
            d.AddRange(Sur(c, 3.2f));   // toplam 4,2 sn → 7 (hepsi)
            Assert.AreEqual(7, d.Count);
            Assert.AreEqual(5, d.Count(x => x == DusmanTuru.Kurt)); Assert.AreEqual(2, d.Count(x => x == DusmanTuru.Tavuk));
            Assert.AreEqual(0, c.DogacakKalan); Assert.AreEqual(7, c.Sahada);
        }

        [Test] public void Sira_KarisikTavuklarSondaYigilmaz()
        {
            var s = DalgaCekirdek.Sira(new DalgaSatiri { Kurt = 14, Tavuk = 7 });
            Assert.AreEqual(21, s.Count);
            var ti = s.Select((x, i) => (x, i)).Where(p => p.x == DusmanTuru.Tavuk).Select(p => p.i).ToList();
            Assert.Less(ti.First(), 4, "ilk tavuk erken"); Assert.Greater(ti.Last(), 15, "son tavuk geç");
            for (int i = 1; i < ti.Count; i++) Assert.LessOrEqual(ti[i] - ti[i - 1], 4, "aralar dengeli");
        }

        [Test] public void SahadaEnCok12_OlunceYenisi()
        {
            var a = A(); for (int i = 0; i < 4; i++) a.Dalgalar.RemoveAt(0);   // yalnız 14+7
            var c = new DalgaCekirdek(a); c.ErkenBaslat();
            var d = Sur(c, 30f);
            Assert.AreEqual(12, d.Count, "sahada en çok 12"); Assert.AreEqual(12, c.Sahada); Assert.AreEqual(9, c.DogacakKalan);
            c.Oldu(); c.Oldu();
            d = Sur(c, 2f);
            Assert.AreEqual(2, d.Count, "ölen yerine yedekten"); Assert.AreEqual(12, c.Sahada);
        }

        [Test] public void DalgaSonu_SonrakiHazirlik_SonDalgadaKazanma()
        {
            var a = A(); a.Dalgalar = new List<DalgaSatiri> { new DalgaSatiri { Kurt = 2, Tavuk = 1 }, new DalgaSatiri { Kurt = 1, Tavuk = 0 } };
            var c = new DalgaCekirdek(a); int biten = 0, kazan = 0; c.DalgaBitti += n => biten = n; c.Kazanildi += () => kazan++;
            c.ErkenBaslat(); var d = Sur(c, 3f);
            Assert.AreEqual(3, d.Count);
            for (int i = 0; i < 2; i++) c.Oldu();
            Sur(c, 1f); Assert.AreEqual(DalgaEvresi.Dalga, c.Evre, "biri hâlâ sahada");
            c.Oldu(); Sur(c, 0.1f);
            Assert.AreEqual(1, biten); Assert.AreEqual(DalgaEvresi.Hazirlik, c.Evre); Assert.AreEqual(2, c.DalgaNo);
            Assert.AreEqual(a.HazirlikSuresi, c.HazirlikKalan, 0.1f);
            c.ErkenBaslat(); Sur(c, 1f); c.Oldu(); Sur(c, 0.1f);
            Assert.AreEqual(DalgaEvresi.Kazanildi, c.Evre); Assert.AreEqual(1, kazan);
            Assert.IsEmpty(Sur(c, 30f), "kazandıktan sonra doğma yok");
        }
    }
}
