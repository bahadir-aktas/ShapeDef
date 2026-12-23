// Yakın dövüş isabeti (saf C#): önde ±60° yay, 2,4 m, birden çok hedef; hedefe kaydırma
// en çok 1 m (kılıç gözle de değsin), hedef zaten yakınsa kaydırma yok.
using NUnit.Framework;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class YakinIsabetTestleri
    {
        static readonly YakinIsabetAyari A = new YakinIsabetAyari();

        [Test] public void Varsayilanlar()
        {
            Assert.AreEqual(60f, A.Yay, 1e-4f); Assert.AreEqual(2.4f, A.Menzil, 1e-4f);
            Assert.AreEqual(1f, A.EnCokKaydirma, 1e-4f);
        }

        [Test] public void Yayda_VeMenzilde_Vurur()
        {
            var o = Vector3.zero; var ileri = Vector3.forward;
            Assert.IsTrue(YakinIsabet.Icinde(o, ileri, new Vector3(0, 0, 2f), A));
            Assert.IsTrue(YakinIsabet.Icinde(o, ileri, Quaternion.Euler(0, 55, 0) * Vector3.forward * 2f, A), "55° yayda");
            Assert.IsFalse(YakinIsabet.Icinde(o, ileri, Quaternion.Euler(0, 70, 0) * Vector3.forward * 2f, A), "70° dışarıda");
            Assert.IsFalse(YakinIsabet.Icinde(o, ileri, new Vector3(0, 0, 2.6f), A), "2,6 m menzil dışı");
            Assert.IsFalse(YakinIsabet.Icinde(o, ileri, new Vector3(0, 0, -1f), A), "arkada");
            Assert.IsTrue(YakinIsabet.Icinde(o, ileri, new Vector3(0, 1.5f, 1.5f), A), "yükseklik yatay hesaba girmez");
            Assert.IsTrue(YakinIsabet.Icinde(o, ileri, new Vector3(0, 0, 0.01f), A), "dibinde");
        }

        [Test] public void HedefYaricapi_Eklenir()
        {
            var o = Vector3.zero;
            Assert.IsTrue(YakinIsabet.Icinde(o, Vector3.forward, new Vector3(0, 0, 2.7f), A, 0.4f), "iri hedef: merkez 2,7 m ama gövde 2,3 m");
        }

        [Test] public void Kaydirma_UzaktaYaklastirir_YakindaYok_EnCok1m()
        {
            var o = Vector3.zero; var f = Vector3.forward;
            Assert.AreEqual(0f, YakinIsabet.Kaydirma(o, f, new Vector3(0, 0, 1.2f), A).magnitude, 1e-4f, "yakın: kaydırma yok");
            var k = YakinIsabet.Kaydirma(o, f, new Vector3(0, 0, 2.2f), A);
            Assert.AreEqual(2.2f - A.DurmaMesafesi, k.z, 1e-3f, "durma mesafesine kadar");
            Assert.AreEqual(1f, YakinIsabet.Kaydirma(o, f, new Vector3(0, 0, 3.3f), A).magnitude, 1e-4f, "en çok 1 m");
            Assert.AreEqual(0f, YakinIsabet.Kaydirma(o, f, new Vector3(0, 0, 4.0f), A).magnitude, 1e-4f, "çok uzak: kaydırma yok (menzil + 1 m dışı)");
            Assert.AreEqual(0f, YakinIsabet.Kaydirma(o, f, new Vector3(3f, 0, 0), A).magnitude, 1e-4f, "yay dışı: kaydırma yok");
        }

        [Test] public void EnIyiHedef_YaydaEnYakin()
        {
            var o = Vector3.zero; var f = Vector3.forward;
            var h = new[] { new Vector3(0, 0, 3f), new Vector3(0.5f, 0, 2f), new Vector3(0, 0, -1f), new Vector3(2.5f, 0, 0.5f) };
            Assert.AreEqual(1, YakinIsabet.KaydirmaHedefi(o, f, h, A));
            Assert.AreEqual(-1, YakinIsabet.KaydirmaHedefi(o, f, new[] { new Vector3(0, 0, -2f) }, A));
        }
    }
}
