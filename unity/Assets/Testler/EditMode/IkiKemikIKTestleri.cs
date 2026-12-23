// İki kemikli IK (omuz → dirsek → el): sırttan çekmede el, hazır animasyonun gittiği yer yerine
// kabzanın gerçek yerine yönlendirilir (klipte el kabzaya en çok 30 cm yaklaşıyor).
using NUnit.Framework;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class IkiKemikIKTestleri
    {
        Transform a, b, c; GameObject kok;

        [SetUp] public void Kur()
        {
            kok = new GameObject("kol");
            a = new GameObject("omuz").transform; a.SetParent(kok.transform, false);
            b = new GameObject("dirsek").transform; b.SetParent(a, false); b.localPosition = new Vector3(0.3f, 0, 0);
            c = new GameObject("el").transform; c.SetParent(b, false); c.localPosition = new Vector3(0.25f, 0, 0);
            b.localRotation = Quaternion.Euler(0, 0, 20f);   // hafif bükük: dirsek +y yönünde (kutup)
            c.rotation = Quaternion.Euler(10, 20, 30);
        }
        [TearDown] public void Kapat() { Object.DestroyImmediate(kok); }

        [Test] public void Ulasilir_HedefeVarir_DirsekKutupTarafinda_ElDonusuKorunur()
        {
            var elDonus = c.rotation; var hedef = new Vector3(0.2f, -0.25f, 0.2f);
            IkiKemikIK.Uygula(a, b, c, hedef, 1f);
            Assert.Less(Vector3.Distance(c.position, hedef), 0.001f, "el hedefte");
            Assert.AreEqual(0.3f, Vector3.Distance(a.position, b.position), 1e-4f, "kemik boyları korunur");
            Assert.AreEqual(0.25f, Vector3.Distance(b.position, c.position), 1e-4f);
            Assert.Less(Quaternion.Angle(c.rotation, elDonus), 0.01f, "el dönüşü korunur");
        }

        [Test] public void Ulasilamaz_HedefeDogruUzanir()
        {
            var hedef = new Vector3(0, 2f, 0);
            IkiKemikIK.Uygula(a, b, c, hedef, 1f);
            var yon = (c.position - a.position).normalized;
            Assert.Greater(Vector3.Dot(yon, Vector3.up), 0.999f, "hedef yönünde");
            Assert.AreEqual(0.55f, Vector3.Distance(a.position, c.position), 0.003f, "kol neredeyse düz");
        }

        [Test] public void Agirlik_Sifir_Degistirmez_Yarim_ArayaDuser()
        {
            var p0 = c.position; var hedef = new Vector3(0.2f, -0.25f, 0.2f);
            IkiKemikIK.Uygula(a, b, c, hedef, 0f);
            Assert.Less(Vector3.Distance(c.position, p0), 1e-6f);
            IkiKemikIK.Uygula(a, b, c, hedef, 0.5f);
            Assert.Less(Vector3.Distance(c.position, Vector3.Lerp(p0, hedef, 0.5f)), 0.001f, "ağırlık yarıda: yolun yarısı");
        }

        [Test] public void Agirlik_Egri_TutmadaBir_OncesiVeSonrasiYumusak()
        {
            Assert.AreEqual(0f, IkiKemikIK.Agirlik(0.0f, 0.5f, 0.25f, 0.2f), 1e-4f, "erken: 0");
            Assert.AreEqual(1f, IkiKemikIK.Agirlik(0.5f, 0.5f, 0.25f, 0.2f), 1e-4f, "tutma anında 1");
            Assert.AreEqual(0f, IkiKemikIK.Agirlik(0.75f, 0.5f, 0.25f, 0.2f), 1e-4f, "sonra söner");
            float y1 = IkiKemikIK.Agirlik(0.375f, 0.5f, 0.25f, 0.2f);
            Assert.That(y1, Is.GreaterThan(0.2f).And.LessThan(0.8f), "arada yumuşak");
        }
    }
}
