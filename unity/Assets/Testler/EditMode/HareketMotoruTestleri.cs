// Hareket motoru (saf C#, Unity sahnesi gerekmez).
// Tüm karakterler (ninja, kurtlar…) bu motoru kendi HareketDegerleri ile kullanır. Stamina yok.
using NUnit.Framework;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class HareketMotoruTestleri
    {
        const float DT = 1f / 60f;

        static HareketDegerleri D() => new HareketDegerleri();   // varsayılanlar

        // Düz zeminde (yerde = true) belli süre sürer; konumu dışarıda biriktirir.
        static (Vector3 konum, HareketDurumu d) Sur(HareketMotoru m, HareketDurumu d, HareketGirdisi g, float sure, bool yerde = true)
        {
            var p = Vector3.zero;
            for (float t = 0; t < sure - 1e-6f; t += DT)
            {
                d = m.Adim(d, g, yerde, DT);
                var yatay = new Vector3(d.Hiz.x, 0, d.Hiz.z);
                p += yatay * DT;
            }
            return (p, d);
        }

        [Test]
        public void IleriBirSaniye_HizKadarYol()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var (p, _) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up }, 1f);
            Assert.Greater(p.z, deg.Hiz * 0.85f, "1 sn'de hız × 1 sn'ye yakın yol (hızlanma payı ile)");
            Assert.LessOrEqual(p.z, deg.Hiz + 1e-3f);
            Assert.AreEqual(0f, p.x, 1e-4f);
        }

        [Test]
        public void YonKamerayaGore()
        {
            var m = new HareketMotoru(D());
            var (p, _) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, KameraYaw = 90f }, 1f);
            Assert.Greater(p.x, 1f, "Kamera sağa (90°) bakarken W → +X");
            Assert.AreEqual(0f, p.z, 1e-3f);
        }

        [Test]
        public void Capraz_HizAsilmaz()
        {
            // yöne göre hız → çaprazda (W+D) hız ileri hızını aşmaz (ileri 5 ile yan 3,5 arası)
            var deg = D(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = new Vector2(1, 1) }, 1f);
            float h = new Vector2(d.Hiz.x, d.Hiz.z).magnitude;
            Assert.LessOrEqual(h, deg.Hiz + 1e-3f, "W+D çaprazda ileri hızını aşmamalı");
            Assert.Greater(h, deg.YanHiz, "Çapraz, yan hızdan hızlı (ileri bileşen var)");
        }

        // ---- yöne göre hız — ileri 5,0 · geri 3,0 · yan 3,5 (animasyonlar kendi hızına yakın) ----
        [Test]
        public void YoneGoreHiz_Varsayilanlar()
        {
            var d = D();
            Assert.AreEqual(5.0f, d.Hiz, 1e-3f); Assert.AreEqual(3.0f, d.GeriHiz, 1e-3f); Assert.AreEqual(3.5f, d.YanHiz, 1e-3f);
        }

        [TestCase(0f, 1f, 5.0f)]
        [TestCase(0f, -1f, 3.0f)]
        [TestCase(1f, 0f, 3.5f)]
        [TestCase(-1f, 0f, 3.5f)]
        public void YoneGoreHiz(float x, float y, float beklenen)
        {
            var m = new HareketMotoru(D());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = new Vector2(x, y), KameraYaw = 40f }, 1f);
            Assert.AreEqual(beklenen, new Vector2(d.Hiz.x, d.Hiz.z).magnitude, 1e-3f);
        }

        [Test]
        public void GidisYonuModundaTekHiz()
        {
            var deg = GidisModu(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.down }, 1f);
            Assert.AreEqual(deg.Hiz, new Vector2(d.Hiz.x, d.Hiz.z).magnitude, 1e-3f, "Yapay zekâ modu (yüz gidiş yönüne) hep ileri koşar");
        }

        [Test]
        public void TusBirakinca_Durur()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up }, 1f);
            var (yol, d2) = Sur(m, d, default, 1f);
            Assert.AreEqual(0f, new Vector2(d2.Hiz.x, d2.Hiz.z).magnitude, 1e-4f, "1 sn sonra durmuş olmalı");
            Assert.Less(yol.z, 1.0f, "Durma mesafesi kısa olmalı (kayma yok)");
        }

        // Varsayılan YonModu = Fare. "Gidiş yönüne döner" davranışı
        // YonModu.GidisYonu ile seçilir (yapay zekâ karakterleri için); aşağıdaki iki test o modda çalışır.
        static HareketDegerleri GidisModu() { var d = D(); d.YonModu = YonModu.GidisYonu; return d; }

        [Test]
        public void GidisYonuModu_GidisYonuneDoner()
        {
            var m = new HareketMotoru(GidisModu());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = new Vector2(1, 1) }, 1f);
            Assert.AreEqual(45f, d.Yaw, 0.5f, "W+D → yüz 45°");
            var (_, d2) = Sur(m, d, new HareketGirdisi { Yon = Vector2.down }, 1f);
            Assert.AreEqual(180f, Mathf.Repeat(d2.Yaw, 360f), 0.5f, "S → yüz 180°");
        }

        [Test]
        public void GidisYonuModu_DururkenYonDegismez()
        {
            var m = new HareketMotoru(GidisModu());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.right }, 1f);
            var (_, d2) = Sur(m, d, new HareketGirdisi { KameraYaw = 170f }, 1f);
            Assert.AreEqual(d.Yaw, d2.Yaw, 1e-3f, "Tuşa basılmıyorken kamera dönse de karakter dönmez");
        }

        // ---- yönü fare verir ----
        [Test]
        public void Varsayilan_YonModuFare()
        {
            Assert.AreEqual(YonModu.Fare, D().YonModu);
            Assert.IsFalse(D().HavaKazanci, "bunny hop hız kazancı varsayılanda kapalı");
        }

        [Test]
        public void FareModu_DururkenFareyeBakar()
        {
            var m = new HareketMotoru(D());
            var (_, d) = Sur(m, default, new HareketGirdisi { KameraYaw = 130f }, 0.1f);
            Assert.AreEqual(130f, Mathf.Repeat(d.Yaw, 360f), 0.5f, "Dururken de fareyle döner");
        }

        [Test]
        public void FareModu_YanaKayar_YuzFareyeBakar()
        {
            var m = new HareketMotoru(D());
            var (p, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.left, KameraYaw = 0f }, 1f);
            Assert.Less(p.x, -3f, "A → sola kayar");
            Assert.AreEqual(0f, p.z, 1e-3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, d.Yaw), 0.5f, "Yüz fareye (0°) bakar, sola dönmez");
        }

        [Test]
        public void FareModu_GeriGider_YuzIleride()
        {
            var m = new HareketMotoru(D());
            var (p, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.down, KameraYaw = 90f }, 1f);
            Assert.Less(p.x, -2.5f, "Kamera +X'e bakarken S → −X'e geri gider (geri hız 3,0)");
            Assert.AreEqual(90f, Mathf.Repeat(d.Yaw, 360f), 0.5f, "Yüz kameraya bakar, arkasını dönmez");
        }

        [Test]
        public void Zipla_TepeYuksekligi()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = m.Adim(default, new HareketGirdisi { Zipla = true }, true, DT);
            Assert.Greater(d.Hiz.y, 0f, "Zıplama başlamadı");
            float y = d.Hiz.y * DT, enYuksek = y;
            for (int i = 0; i < 600 && y > 0; i++)
            {
                d = m.Adim(d, default, false, DT);
                y += d.Hiz.y * DT;
                enYuksek = Mathf.Max(enYuksek, y);
            }
            Assert.AreEqual(deg.ZiplamaYuksekligi, enYuksek, deg.ZiplamaYuksekligi * 0.03f, "Tepe ≈ zıplama yüksekliği (%3)");
        }

        // tepe yüksekliği kare hızından bağımsız olmalı (30 / 60 / 144 FPS)
        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        public void Zipla_TepeFPStenBagimsiz(float dt)
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = m.Adim(default, new HareketGirdisi { Zipla = true }, true, dt);
            float y = d.Hiz.y * dt, enYuksek = y;
            for (int i = 0; i < 5000 && y > 0; i++) { d = m.Adim(d, default, false, dt); y += d.Hiz.y * dt; enYuksek = Mathf.Max(enYuksek, y); }
            Assert.AreEqual(deg.ZiplamaYuksekligi, enYuksek, 0.02f, "dt=" + dt);
        }

        [Test]
        public void HavadaIkinciZiplamaYok()
        {
            var m = new HareketMotoru(D());
            var d = m.Adim(default, new HareketGirdisi { Zipla = true }, true, DT);
            for (int i = 0; i < 10; i++) d = m.Adim(d, default, false, DT);
            float once = d.Hiz.y;
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, false, DT);
            Assert.Less(d.Hiz.y, once, "Havada Zipla etkisiz olmalı (yalnız yerçekimi)");
        }

        [Test]
        public void BasiliTutunca_HemenTekrarZiplamaz()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = m.Adim(default, new HareketGirdisi { Zipla = true }, true, DT);
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, true, DT);   // hâlâ yerde sayılsa bile
            Assert.Greater(d.ZiplamaBekleme, 0f, "Bekleme süresi başlamalı");
            var hy = d.Hiz.y;
            d = m.Adim(d, new HareketGirdisi { Zipla = true }, true, DT);
            Assert.LessOrEqual(d.Hiz.y, hy, "Bekleme bitmeden yeniden zıplamamalı");
        }

        [Test]
        public void Yercekimi_DususHizSinirli()
        {
            var deg = D(); var m = new HareketMotoru(deg);
            var d = default(HareketDurumu);
            for (int i = 0; i < 600; i++) d = m.Adim(d, default, false, DT);
            Assert.AreEqual(-deg.EnBuyukDususHizi, d.Hiz.y, 1e-3f);
        }

        [Test]
        public void Yerdeyken_ZemineBastirir()
        {
            var m = new HareketMotoru(D());
            var d = m.Adim(new HareketDurumu { Hiz = new Vector3(0, -20, 0) }, default, true, DT);
            Assert.Less(d.Hiz.y, 0f, "Yerde hafif aşağı bastırma (rampadan inerken zıplamasın)");
            Assert.Greater(d.Hiz.y, -5f, "Yere değince düşüş hızı sıfırlanmalı");
        }

        [Test]
        public void Degerler_KosmaYok()
        {
            foreach (var f in typeof(HareketDegerleri).GetFields())
                StringAssert.DoesNotContain("Kos", f.Name, "ayrı koşma / stamina ayarı olmamalı");
        }

        // Katana elindeyken yürüme hızı çarpanı (koşuyu değiştirmez).
        [Test] public void YurumeCarpani_YurumeyiHizlandirir_KosuyuDegil()
        {
            var D = new HareketDegerleri { YonModu = YonModu.Fare, YurumeVarsayilan = true, YuruHiz = 1.52f, YuruGeriHiz = 0.98f, YuruYanHiz = 1.26f, Hiz = 5f, GeriHiz = 3f, YanHiz = 3.5f, Ivme = 1000f };
            float Yat(HareketDurumu d) => new Vector2(d.Hiz.x, d.Hiz.z).magnitude;
            HareketDurumu Sur(HareketGirdisi g) { var m = new HareketMotoru(D); var d = new HareketDurumu(); for (int i = 0; i < 30; i++) d = m.Adim(d, g, true, 0.02f); return d; }
            Assert.AreEqual(1.52f, Yat(Sur(new HareketGirdisi { Yon = Vector2.up })), 1e-3f, "çarpan yok = 1");
            Assert.AreEqual(3.2f, Yat(Sur(new HareketGirdisi { Yon = Vector2.up, YurumeCarpani = 3.2f / 1.52f })), 1e-2f, "ileri 3,2");
            Assert.AreEqual(0.98f * 3.2f / 1.52f, Yat(Sur(new HareketGirdisi { Yon = Vector2.down, YurumeCarpani = 3.2f / 1.52f })), 1e-2f, "geri de aynı oranda");
            Assert.AreEqual(5f, Yat(Sur(new HareketGirdisi { Yon = Vector2.up, Kos = true, YurumeCarpani = 3.2f / 1.52f })), 1e-3f, "Shift koşu değişmez");
        }
    }
}
