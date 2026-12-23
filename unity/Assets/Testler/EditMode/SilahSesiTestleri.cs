// Tabanca ateş sesi (Walther PPQ gerçek kaydı, CC0): her atışta çalar, art arda aynı
// varyant gelmez, küçük perde oynaması (makineli tekrar hissi olmasın), atıcıya yakın ses tam düzey.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class SilahSesiTestleri
    {
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";

        [Test] public void Secici_ArtArdaAyniVaryantGelmez()
        {
            var s = new SesSecici(3, 7);
            int onceki = -1;
            for (int i = 0; i < 200; i++)
            {
                int k = s.Sonraki(); Assert.That(k, Is.InRange(0, 2)); Assert.AreNotEqual(onceki, k, "art arda aynı"); onceki = k;
            }
            Assert.AreEqual(0, new SesSecici(1, 1).Sonraki(), "tek varyantta hep 0");
        }

        [Test] public void Secici_PerdeKucukAralikta()
        {
            var s = new SesSecici(3, 5);
            for (int i = 0; i < 100; i++) Assert.That(s.Perde(0.04f), Is.InRange(0.96f, 1.04f));
        }

        [Test] public void Ninja_KuzgunAtesSesi_PPQ()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Ninja);
            var s = p.GetComponent<SilahSesi>();
            Assert.IsNotNull(s, "SilahSesi yok");
            Assert.AreEqual(3, s.AtesSesleri.Length, "yakın 3 varyant");
            foreach (var k in s.AtesSesleri) { Assert.IsNotNull(k); StringAssert.Contains("Sesler/Kuzgun/ates_yakin", AssetDatabase.GetAssetPath(k)); }
            Assert.AreEqual(2, s.OrtaSesler.Length, "orta mesafe (sonra ağda diğer oyuncular)");
            // sürekli ateşte rahatsız etmesin: ateş sesi kısık, şarjör sesi daha kısık
            Assert.AreEqual(0.5f, s.Duzey, 1e-4f, "ateş ~−6 dB");
            Assert.AreEqual(0.3f, s.DoldurmaDuzeyi, 1e-4f, "şarjör: dosya zaten ateşin 9 dB altı, ×0,3 → ateşin ~13,5 dB altı");
            Assert.IsNotNull(s.DoldurmaSesi, "şarjör sesi (zer0_sol, CC0)");
            StringAssert.Contains("Sesler/Kuzgun/sarjor_01", AssetDatabase.GetAssetPath(s.DoldurmaSesi));
            Assert.LessOrEqual(s.DoldurmaSesi.length, 1.667f, "şarjör sesi animasyondan uzun değil");
        }
    }
}
