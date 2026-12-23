// Kontrollü bunny hop.
// Kurallar: zıplama tamponu 0,12 sn · kenar toleransı 0,10 sn · basılı tutarak otomatik zıplama YOK · inişte aynı karede
// zıplayınca hız korunur · havada yan kayma ile hız kazanılır ama TAVAN = 1,2 × Hiz · HavaKazanci kapalıysa tavan = Hiz.
using NUnit.Framework;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class BhopMotorTestleri
    {
        const float DT = 1f / 60f;
        // Hava hız kazancı varsayılanda KAPALI; bu dosyadaki kazanç testleri kazancı açık hâliyle çalışır.
        static HareketDegerleri D() => new HareketDegerleri { HavaKazanci = true };
        static float Yatay(HareketDurumu d) => new Vector2(d.Hiz.x, d.Hiz.z).magnitude;

        [Test]
        public void Varsayilanlar()
        {
            var d = D();
            Assert.AreEqual(5.0f, d.Hiz, 1e-3f, "koşu hızı 5,0 m/s");
            Assert.AreEqual(1.2f, d.HavaHizTavani, 1e-3f);
            Assert.AreEqual(0.12f, d.ZiplamaTamponu, 1e-3f);
            Assert.AreEqual(0.10f, d.KenarToleransi, 1e-3f);
            Assert.IsFalse(new HareketDegerleri().HavaKazanci, "varsayılanda kapalı");
            Assert.That(d.HavaKontrolu, Is.InRange(0.7f, 0.8f), "Havada kontrol oranı");
        }

        [Test]
        public void Tampon_InistenHemenOnceBasilirsa_InisteZiplar()
        {
            var m = new HareketMotoru(D());
            var d = new HareketDurumu { Hiz = new Vector3(0, -3, 0) };
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, false, DT);   // havada bas (0,08 sn önce)
            for (int i = 0; i < 4; i++) d = m.Adim(d, default, false, DT); // bıraktı, hâlâ havada
            d = m.Adim(d, default, true, DT);                                // yere değdi
            Assert.Greater(d.Hiz.y, 1f, "Tampondaki basış inişte zıplatmalı");
        }

        [Test]
        public void Tampon_CokErkenBasilirsa_Ziplamaz()
        {
            var m = new HareketMotoru(D());
            var d = new HareketDurumu { Hiz = new Vector3(0, -3, 0) };
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, false, DT);
            for (int i = 0; i < 18; i++) d = m.Adim(d, default, false, DT);  // 0,3 sn
            d = m.Adim(d, default, true, DT);
            Assert.LessOrEqual(d.Hiz.y, 0f, "0,3 sn önceki basış tampon süresini aşar");
        }

        [Test]
        public void KenarToleransi_DustuktenHemenSonraZiplanir()
        {
            var m = new HareketMotoru(D());
            var d = m.Adim(default, default, true, DT);                      // yerde
            for (int i = 0; i < 3; i++) d = m.Adim(d, default, false, DT);   // 0,05 sn önce kenardan düştü
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, false, DT);
            Assert.Greater(d.Hiz.y, 1f);
        }

        [Test]
        public void KenarToleransi_GecinceZiplanmaz()
        {
            var m = new HareketMotoru(D());
            var d = m.Adim(default, default, true, DT);
            for (int i = 0; i < 12; i++) d = m.Adim(d, default, false, DT);  // 0,2 sn
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, false, DT);
            Assert.LessOrEqual(d.Hiz.y, 0f);
        }

        [Test]
        public void BasiliTutmak_InisteYenidenZiplatmaz()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var tut = new HareketGirdisi { Zipla = true };
            var d = m.Adim(default, tut, true, DT);                          // ilk zıplama
            for (int i = 0; i < 120; i++) d = m.Adim(d, tut, false, DT);     // basılı tut, havada
            d = m.Adim(d, tut, true, DT);                                    // basılıyken yere değdi
            Assert.LessOrEqual(d.Hiz.y, 0f, "Otomatik zıplama yok: yeniden basmak gerekir");
        }

        [Test]
        public void InisteAyniKaredeZiplayinca_HizKorunur()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = new HareketDurumu { Hiz = new Vector3(0, -3, 5.8f) };    // havadan 5,8 m/s ile iniyor
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Zipla = true }, true, DT);
            Assert.Greater(d.Hiz.y, 1f);
            Assert.Greater(Yatay(d), 5.7f, "İnişte zıplayınca yer sürtünmesi uygulanmaz");
        }

        [Test]
        public void ZiplamadanInince_HizNormaleDoner()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = new HareketDurumu { Hiz = new Vector3(0, -3, 5.8f) };
            for (int i = 0; i < 30; i++) d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up }, true, DT);
            Assert.AreEqual(deg.Hiz, Yatay(d), 0.01f);
        }

        // Havada: ileri giderken D basılı + kamera (fare) hız yönünü izleyerek sağa döner → klasik yan kayma.
        static HareketDurumu YanKayma(HareketMotoru m, float sure, out float enYuksekHiz)
        {
            var d = new HareketDurumu { Hiz = new Vector3(0, 0, m.Degerler.Hiz) };
            float yaw = 0; enYuksekHiz = 0;
            for (float t = 0; t < sure; t += DT)
            {
                yaw = Mathf.Atan2(d.Hiz.x, d.Hiz.z) * Mathf.Rad2Deg;   // kamera hız yönünde
                d = m.Adim(d, new HareketGirdisi { Yon = Vector2.right, KameraYaw = yaw }, false, DT);
                d.Hiz.y = 0;                                             // sonsuz hava (yalnız yatay ölçülür)
                enYuksekHiz = Mathf.Max(enYuksekHiz, Yatay(d));
            }
            return d;
        }

        [Test]
        public void YanKayma_HizKazandirir()
        {
            var m = new HareketMotoru(D());
            YanKayma(m, 0.6f, out var enY);
            Assert.Greater(enY, m.Degerler.Hiz + 0.2f, "Havada yan kayma ile hız artmalı");
        }

        [Test]
        public void YanKayma_TavaniAsmaz()
        {
            var m = new HareketMotoru(D());
            YanKayma(m, 10f, out var enY);
            Assert.LessOrEqual(enY, m.Degerler.Hiz * m.Degerler.HavaHizTavani + 1e-3f, "Tavan 1,2 × Hiz (kontrollü)");
        }

        [Test]
        public void HavaKazanciKapali_HizArtmaz()
        {
            var deg = D(); deg.HavaKazanci = false;
            var m = new HareketMotoru(deg);
            YanKayma(m, 3f, out var enY);
            Assert.LessOrEqual(enY, deg.Hiz + 1e-3f);
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 144f)]
        public void YanKayma_TavanFPSBagimsiz(float dt)
        {
            var m = new HareketMotoru(D());
            var d = new HareketDurumu { Hiz = new Vector3(0, 0, 5) }; float enY = 0;
            for (float t = 0; t < 10f; t += dt)
            {
                float yaw = Mathf.Atan2(d.Hiz.x, d.Hiz.z) * Mathf.Rad2Deg;
                d = m.Adim(d, new HareketGirdisi { Yon = Vector2.right, KameraYaw = yaw }, false, dt);
                d.Hiz.y = 0; enY = Mathf.Max(enY, Yatay(d));
            }
            Assert.LessOrEqual(enY, 6.0f + 1e-3f);
        }
    }
}
