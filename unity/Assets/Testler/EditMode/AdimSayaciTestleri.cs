// Adım sayacı (saf C#): koşu klibinin evresi (normalizedTime) ayak değme evrelerini
// geçtikçe adım sayar. Klipte adım olayı (OnFootstep) olmadığı için ölçülen evreler kullanılır.
using NUnit.Framework;
using Oyun.Dusman;

namespace Oyun.Testler
{
    public class AdimSayaciTestleri
    {
        static AdimSayaci S() => new AdimSayaci(new[] { 0.1f, 0.6f });

        [Test] public void IlkCagri_Sayilmaz()
        {
            var s = S();
            Assert.AreEqual(0, s.Gec(0.3f), "ilk örnek yalnız başlangıç");
            Assert.AreEqual(0, s.Gec(0.35f));
        }

        [Test] public void EvreGecince_BirAdim()
        {
            var s = S(); s.Gec(0.05f);
            Assert.AreEqual(1, s.Gec(0.15f));
            Assert.AreEqual(0, s.Gec(0.5f));
            Assert.AreEqual(1, s.Gec(0.65f));
        }

        [Test] public void DonguSarmasi_Sayilir()
        {
            var s = S(); s.Gec(0.9f);
            Assert.AreEqual(1, s.Gec(1.12f), "0,9 → 1,12: 1,1'deki değme");
            Assert.AreEqual(1, s.Gec(1.7f));
        }

        [Test] public void IkiEvreBirden_IkiAdim()
        {
            var s = S(); s.Gec(0.05f);
            Assert.AreEqual(2, s.Gec(0.7f));
        }

        [Test] public void BuyukSicrama_EnCokBirTur()
        {
            var s = S(); s.Gec(0.05f);
            Assert.AreEqual(2, s.Gec(5.0f), "kare takılması: ses yağmuru olmasın, en çok bir turdaki adım");
        }

        [Test] public void GeriGidince_Sifirlanir()
        {
            var s = S(); s.Gec(3.4f);
            Assert.AreEqual(0, s.Gec(0.2f), "durum yeniden başladı (saldırıdan dönüş): yeniden başlangıç");
            Assert.AreEqual(1, s.Gec(0.62f));
        }

        [Test] public void Sifirla_VeBosEvre()
        {
            var s = S(); s.Gec(0.05f); s.Sifirla();
            Assert.AreEqual(0, s.Gec(0.15f), "sıfırlandıktan sonra ilk örnek");
            var b = new AdimSayaci(new float[0]); b.Gec(0f);
            Assert.AreEqual(0, b.Gec(0.9f));
            var n = new AdimSayaci(null); n.Gec(0f);
            Assert.AreEqual(0, n.Gec(0.9f));
        }
    }
}
