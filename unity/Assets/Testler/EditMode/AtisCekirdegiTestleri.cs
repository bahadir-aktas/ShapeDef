// Atış çekirdeği (saf C#): tetik → atış aralığı → şarjör / doldurma durum makinesi
// (boş tetik, doldururken ve koşarken ateş yok, iptal), sapma (duruşa göre, atışla açılıp toparlanma), geri tepme,
// ışın yönü (koni içinde), cephane paketi (yedek tamamen dolar), fark ekleme. Seri atış yok.
using NUnit.Framework;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class AtisCekirdegiTestleri
    {
        static SilahDegerleri D() => new SilahDegerleri
        {
            GovdeHasar = 80, KafaHasar = 200, KolBacakHasar = 60, Sarjor = 15, Yedek = 150, DoldurmaSuresi = 1.5f,
            TekliAralik = 0.2f, SeriAralik = 0f,
            SapmaDurma = 0.6f, SapmaYurume = 1.8f, SapmaHavada = 5f, NisanCarpani = 0.5f, AtisBasinaSapma = 0.5f, EnBuyukSapma = 6f, SapmaToparlanma = 8f,
            GeriTepmeDikey = 1.0f, GeriTepmeYatay = 0.35f, GeriTepmeToparlanma = 10f, Menzil = 60f, DususBaslangic = 25f, MenzilSonuOran = 0.6f
        };

        static AtisCekirdegi C(SilahDegerleri d = null) => new AtisCekirdegi(d ?? D(), new System.Random(7));

        [Test] public void Baslangic_SarjorVeYedekDolu()
        {
            var c = C();
            Assert.AreEqual(15, c.Sarjordaki); Assert.AreEqual(150, c.Yedekte); Assert.IsFalse(c.Dolduruyor);
        }

        [Test] public void Atis_MermiAzalir()
        {
            var c = C();
            Assert.AreEqual(AtisSonucu.Atildi, c.Tetik(true, Durus.Durma, false));
            Assert.AreEqual(14, c.Sarjordaki);
        }

        [Test] public void AtisAraligi_ErkenBasisBekler()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, false);
            c.Guncelle(0.1f, Durus.Durma, false);
            Assert.AreEqual(AtisSonucu.Bekliyor, c.Tetik(true, Durus.Durma, false), "0,1 sn < 0,2 sn");
            c.Guncelle(0.11f, Durus.Durma, false);
            Assert.AreEqual(AtisSonucu.Atildi, c.Tetik(true, Durus.Durma, false));
        }

        [Test] public void Tekli_BasiliTutmakAtesEtmez()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, false);
            for (int i = 0; i < 10; i++) { c.Guncelle(0.25f, Durus.Durma, false); Assert.AreEqual(AtisSonucu.Yok, c.Tetik(false, Durus.Durma, false)); }
            Assert.AreEqual(14, c.Sarjordaki, "seri atış yok");
        }

        [Test] public void Seri_BasiliTutunca_AralikliAtar_BaskaSilahlarIcin()
        {
            var d = D(); d.SeriAralik = 0.1f;
            var c = C(d);
            Assert.AreEqual(AtisSonucu.Atildi, c.Tetik(true, Durus.Durma, false));
            int atis = 1;
            for (int i = 0; i < 10; i++) { c.Guncelle(0.05f, Durus.Durma, false); if (c.Tetik(false, Durus.Durma, false) == AtisSonucu.Atildi) atis++; }
            Assert.AreEqual(6, atis, "0,5 sn'de 0,1 aralıkla 1 + 5");
        }

        [Test] public void BosTetik_KendiligindenDoldurmaBaslar()
        {
            var d = D(); d.Sarjor = 1;
            var c = C(d);
            c.Tetik(true, Durus.Durma, false); c.Guncelle(0.3f, Durus.Durma, false);
            Assert.AreEqual(AtisSonucu.Bos, c.Tetik(true, Durus.Durma, false));
            Assert.IsTrue(c.Dolduruyor, "yedek varsa boş tetikte doldurma başlar");
        }

        [Test] public void Doldurma_SureSonundaSarjorDolar()
        {
            var c = C();
            for (int i = 0; i < 5; i++) { c.Tetik(true, Durus.Durma, false); c.Guncelle(0.25f, Durus.Durma, false); }
            Assert.IsTrue(c.Doldur());
            c.Guncelle(1.0f, Durus.Durma, false);
            Assert.AreEqual(AtisSonucu.Dolduruyor, c.Tetik(true, Durus.Durma, false), "doldururken ateş yok");
            Assert.AreEqual(10, c.Sarjordaki);
            c.Guncelle(0.6f, Durus.Durma, false);
            Assert.IsFalse(c.Dolduruyor);
            Assert.AreEqual(15, c.Sarjordaki); Assert.AreEqual(145, c.Yedekte);
        }

        [Test] public void Doldurma_YedekAzsaKalaniKoyar()
        {
            var d = D(); d.Yedek = 3;
            var c = C(d);
            for (int i = 0; i < 6; i++) { c.Tetik(true, Durus.Durma, false); c.Guncelle(0.25f, Durus.Durma, false); }
            c.Doldur(); c.Guncelle(2f, Durus.Durma, false);
            Assert.AreEqual(12, c.Sarjordaki); Assert.AreEqual(0, c.Yedekte);
        }

        [Test] public void Doldurma_GerekmiyorsaBaslamaz()
        {
            var c = C();
            Assert.IsFalse(c.Doldur(), "şarjör dolu");
            var d = D(); d.Yedek = 0; var c2 = C(d);
            c2.Tetik(true, Durus.Durma, false);
            Assert.IsFalse(c2.Doldur(), "yedek yok");
        }

        [Test] public void Doldurma_IptalMermiyiDegistirmez()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, false); c.Doldur(); c.Guncelle(1f, Durus.Durma, false);
            c.DoldurmaIptal();
            Assert.IsFalse(c.Dolduruyor); Assert.AreEqual(14, c.Sarjordaki); Assert.AreEqual(150, c.Yedekte);
        }

        [Test] public void Kosarken_AtesYok_DoldurmaVar()
        {
            var c = C();
            Assert.AreEqual(AtisSonucu.Engelli, c.Tetik(true, Durus.Kosu, false), "koşarken ateş edilemez");
            Assert.AreEqual(15, c.Sarjordaki);
            c.Tetik(true, Durus.Durma, false);
            Assert.IsTrue(c.Doldur(), "koşarken doldurma serbest");
        }

        [Test] public void Sapma_DurusaGore()
        {
            var c = C();
            Assert.AreEqual(0.6f, c.Sapma(Durus.Durma, false), 1e-5f);
            Assert.AreEqual(1.8f, c.Sapma(Durus.Yurume, false), 1e-5f);
            Assert.AreEqual(5f, c.Sapma(Durus.Havada, false), 1e-5f);
            Assert.AreEqual(0.3f, c.Sapma(Durus.Durma, true), 1e-5f, "nişanda yarısı");
        }

        [Test] public void Sapma_AtislaAcilir_SinirliKalir()
        {
            var c = C();
            for (int i = 0; i < 3; i++) { c.Tetik(true, Durus.Durma, false); c.Guncelle(0f, Durus.Durma, false); c.AraligiSifirla(); }
            Assert.AreEqual(0.6f + 1.5f, c.Sapma(Durus.Durma, false), 1e-4f);
            for (int i = 0; i < 20; i++) { c.Tetik(true, Durus.Durma, false); c.AraligiSifirla(); }
            Assert.AreEqual(6f, c.Sapma(Durus.Durma, false), 1e-4f, "en büyük sapma");
        }

        [Test] public void Sapma_Toparlanir()
        {
            var c = C();
            for (int i = 0; i < 4; i++) { c.Tetik(true, Durus.Durma, false); c.AraligiSifirla(); }
            c.Guncelle(0.125f, Durus.Durma, false);
            Assert.AreEqual(0.6f + 2f - 1f, c.Sapma(Durus.Durma, false), 1e-4f, "8°/sn × 0,125 sn = 1°");
            c.Guncelle(5f, Durus.Durma, false);
            Assert.AreEqual(0.6f, c.Sapma(Durus.Durma, false), 1e-4f, "tabana döner, altına inmez");
        }

        [Test] public void IlkMermi_TabanSapmayla()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, true);
            Assert.AreEqual(0.3f, c.SonAtisSapmasi, 1e-5f, "ilk mermi: birikim yok, nişanda taban");
        }

        [Test] public void Yon_SapmaSifirsaTamIleri_DegilseKoniIcinde()
        {
            var r = new System.Random(3);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, AtisCekirdegi.SapmaliYon(Vector3.forward, Vector3.up, 0f, r)), 1e-4f);
            Vector3 top = Vector3.zero; float enBuyuk = 0f;
            for (int i = 0; i < 2000; i++)
            {
                var y = AtisCekirdegi.SapmaliYon(Vector3.forward, Vector3.up, 3f, r);
                enBuyuk = Mathf.Max(enBuyuk, Vector3.Angle(Vector3.forward, y)); top += y;
            }
            Assert.LessOrEqual(enBuyuk, 3.0001f, "koni dışına çıkmaz");
            Assert.Greater(enBuyuk, 2.5f, "koniyi kullanır");
            Assert.Less(Vector3.Angle(Vector3.forward, top.normalized), 0.2f, "ortalama ileri (yansız)");
        }

        [Test] public void GeriTepme_AtistaEklenir_Toparlanir()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, false);
            Assert.AreEqual(1.0f, c.GeriTepme.x, 1e-5f, "dikey (yukarı)");
            Assert.LessOrEqual(Mathf.Abs(c.GeriTepme.y), 0.35f + 1e-5f, "yatay ±0,35");
            c.Guncelle(0.05f, Durus.Durma, false);
            Assert.AreEqual(0.5f, c.GeriTepme.x, 1e-4f, "10°/sn × 0,05 sn");
            c.Guncelle(1f, Durus.Durma, false);
            Assert.AreEqual(Vector2.zero, c.GeriTepme);
        }

        [Test] public void CephanePaketi_YedekTamamenDolar()
        {
            var c = C();
            c.Tetik(true, Durus.Durma, false); c.Doldur(); c.Guncelle(2f, Durus.Durma, false);
            Assert.AreEqual(149, c.Yedekte);
            c.CephanePaketi();
            Assert.AreEqual(150, c.Yedekte, "yedek tamamen dolar");
            Assert.AreEqual(15, c.Sarjordaki, "şarjöre dokunmaz");
        }

        [Test] public void Gelistirme_FarkEkliDegerlerleCalisir()
        {
            var c = C(D().FarkEkle(new SilahDegerleri { Sarjor = 5 }));
            Assert.AreEqual(20, c.Sarjordaki);
        }

        [Test] public void Durus_HizdanVeYerdenBelirlenir()
        {
            Assert.AreEqual(Durus.Durma, AtisCekirdegi.DurusBul(0.05f, true, false));
            Assert.AreEqual(Durus.Yurume, AtisCekirdegi.DurusBul(1.5f, true, false));
            Assert.AreEqual(Durus.Kosu, AtisCekirdegi.DurusBul(1.5f, true, true));
            Assert.AreEqual(Durus.Havada, AtisCekirdegi.DurusBul(0f, false, false));
        }

        // eğikken sapma −%30 → SapmaCarpani 0,7 hem tabanı hem ilk mermiyi küçültür
        [Test] public void HR2_SapmaCarpani_EgikteYuzde30Az()
        {
            var c = C();
            float ayakta = c.Sapma(Durus.Yurume, false);
            c.SapmaCarpani = 0.7f;
            Assert.AreEqual(ayakta * 0.7f, c.Sapma(Durus.Yurume, false), 1e-4f);
            Assert.AreEqual(AtisSonucu.Atildi, c.Tetik(true, Durus.Durma, true));
            Assert.AreEqual(0.6f * 0.5f * 0.7f, c.SonAtisSapmasi, 1e-4f, "ilk mermi: taban × nişan × eğik");
        }
    }
}
