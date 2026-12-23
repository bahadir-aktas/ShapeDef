// Temel kurt üsse gider, yakından geçen oyuncuya döner (ilgi 6 m, bırakma 10 m),
// üssü çevre yuvalarıyla sarar. Saf C# kısımlar: hedef seçimi, çevre yuvaları, koşarak yaklaşma, hedef değişimi.
using NUnit.Framework;
using Oyun.Dusman;

namespace Oyun.Testler
{
    public class KurtHedefTestleri
    {
        static KurtDavranisDegerleri V() => new KurtDavranisDegerleri();

        [Test] public void Degerler_IlgiVeKosu()
        {
            var v = V();
            Assert.AreEqual(2.549f, v.YaklasmaHizi, 1e-3f, "normal koşar (koşu klibi 2,549 m/s)");
            Assert.AreEqual(6f, v.IlgiMesafesi, 1e-4f);
            Assert.AreEqual(10f, v.IlgiBirakma, 1e-4f);
            Assert.IsEmpty(v.Dogrula());
            v.IlgiBirakma = 5f;
            Assert.IsNotEmpty(v.Dogrula(), "bırakma ilgiden büyük olmalı (gecikme farkı)");
        }

        [Test] public void HedefSec_UsVarsaUs_YakindakiOyuncuyaDoner_GecikmeFarki()
        {
            var v = V();
            Assert.AreEqual(KurtHedefi.Us, KurtBeyni.HedefSec(KurtHedefi.Us, true, 20f, true, v));
            Assert.AreEqual(KurtHedefi.Us, KurtBeyni.HedefSec(KurtHedefi.Us, true, 6.1f, true, v));
            Assert.AreEqual(KurtHedefi.Oyuncu, KurtBeyni.HedefSec(KurtHedefi.Us, true, 5.9f, true, v), "6 m içine giren oyuncuya döner");
            Assert.AreEqual(KurtHedefi.Oyuncu, KurtBeyni.HedefSec(KurtHedefi.Oyuncu, true, 9.9f, true, v), "10 m'ye kadar bırakmaz");
            Assert.AreEqual(KurtHedefi.Us, KurtBeyni.HedefSec(KurtHedefi.Oyuncu, true, 10.1f, true, v), "uzaklaşınca üsse döner");
        }

        [Test] public void HedefSec_OyuncuYoksaUs_UsYoksaOyuncu()
        {
            var v = V();
            Assert.AreEqual(KurtHedefi.Us, KurtBeyni.HedefSec(KurtHedefi.Oyuncu, false, 1f, true, v), "ölü oyuncu → üsse devam");
            Assert.AreEqual(KurtHedefi.Oyuncu, KurtBeyni.HedefSec(KurtHedefi.Us, true, 50f, false, v), "üs yok → oyuncu");
        }

        [Test] public void Yaklasirken_Kosar()
        {
            var v = V(); var b = new KurtBeyni(v, new SaldiriSirasi(99), 1);
            b.Guncelle(0.1f, 20f, true);
            var c = b.Guncelle(0.1f, 20f, true);
            Assert.AreEqual(KurtDurumu.Yaklas, c.Durum); Assert.AreEqual(v.YaklasmaHizi, c.Hiz, 1e-4f);
        }

        [Test] public void HedefDegisti_AtilimdanYaklasmaya_SaldiriBolunmez()
        {
            var v = V(); var s = new SaldiriSirasi(99); var b = new KurtBeyni(v, s, 1);
            b.Guncelle(0.1f, 3f, true); b.Guncelle(0.1f, 3f, true);
            Assert.AreEqual(KurtDurumu.Atilim, b.Durum);
            b.HedefDegisti();
            Assert.AreEqual(KurtDurumu.Yaklas, b.Durum); Assert.AreEqual(0, s.Tutan, "hak bırakıldı");
            b.Guncelle(0.1f, 3f, true); b.Guncelle(0.1f, 1f, true);
            Assert.AreEqual(KurtDurumu.Saldir, b.Durum);
            b.HedefDegisti();
            Assert.AreEqual(KurtDurumu.Saldir, b.Durum, "başlamış saldırı bölünmez");
        }

        [Test] public void Yuvalar_SayiCevredenHesaplanir()
        {
            Assert.AreEqual(15, CevreYuvalari.Sayi(1.5f, 1f, 1f), "2π·2,5 / 1 = 15,7 → 15");
            Assert.GreaterOrEqual(CevreYuvalari.Sayi(0.1f, 0.2f, 1f), 6, "en az 6");
        }

        [Test] public void Yuvalar_EnYakinBos_SonrakiYanina_Birakilir()
        {
            var y = new CevreYuvalari(12);   // 30° aralık
            int a = y.Al(1, 92f);
            Assert.AreEqual(90f, y.Aci(a), 1e-3f, "en yakın yuva");
            int b2 = y.Al(2, 92f);
            Assert.AreNotEqual(a, b2, "aynı yöne gelen ikinci kurt yan yuvaya");
            Assert.AreEqual(30f, UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(y.Aci(a), y.Aci(b2))), 1e-3f);
            Assert.AreEqual(a, y.Al(1, 200f), "aynı kurt yuvasını korur");
            y.Birak(1);
            Assert.AreEqual(a, y.Al(3, 92f), "bırakılan yuva yeniden verilir");
        }

        [Test] public void Yuvalar_DolarsaEnYakiniPaylasir()
        {
            var y = new CevreYuvalari(6);
            for (int i = 1; i <= 6; i++) y.Al(i, i * 60f);
            int k = y.Al(7, 61f);
            Assert.AreEqual(60f, y.Aci(k), 1e-3f, "boş yoksa en yakın yuva (-1 değil)");
            Assert.AreEqual(6, y.Dolu);
        }
    }
}
