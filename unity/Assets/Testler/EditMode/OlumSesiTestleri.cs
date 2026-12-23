// Kurt ölüm sesi: normal kurdun üç seslik havuzu,
// 3B ses (uzaktaki kurt kısık), silahtan baskın değil; havuz türe göre ortak (farklı kurtlarda da art arda aynısı gelmez).
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class OlumSesiTestleri
    {
        const string Kurt = "Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab";

        [Test] public void Kurt_NormalOlumHavuzu_3Ses()
        {
            var o = AssetDatabase.LoadAssetAtPath<GameObject>(Kurt).GetComponent<OlumSesi>();
            Assert.IsNotNull(o, "Kurt_Dusman'da OlumSesi yok");
            Assert.AreEqual(3, o.Sesler.Length, "üç ses");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsNotNull(o.Sesler[i]);
                StringAssert.EndsWith($"Sesler/Kurt/olum_normal_0{i + 1}.wav", AssetDatabase.GetAssetPath(o.Sesler[i]));
                Assert.That(o.Sesler[i].length, Is.InRange(0.8f, 2.0f), "ölüm sesi kısa (ceset düşüşüyle biter)");
            }
        }

        [Test] public void Kurt_OlumSesi_3B_SilahtanBaskinDegil()
        {
            var o = AssetDatabase.LoadAssetAtPath<GameObject>(Kurt).GetComponent<OlumSesi>();
            Assert.AreEqual(1f, o.Uzamsal, 1e-4f, "3B");
            Assert.AreEqual(5f, o.YakinMesafe, 1e-4f, "5 m'ye kadar tam düzey");
            Assert.AreEqual(40f, o.SessizMesafe, 1e-4f, "uzak olunca az duyulsun → 40 m'de sessiz");
            Assert.AreEqual(0.25f, o.Duzey, 1e-4f, "dosya RMS 0,2 × 0,25 = 0,05 ≈ ateşin (0,07 × 0,5) ~3 dB üstü, yalnız yakında");
            Assert.That(o.PerdeOynama, Is.InRange(0f, 0.05f));
        }

        // Mesafeye göre kısılma: 5 m'ye kadar tam, sonra ~1 dB/m düşüş, 40 m'de 0
        [Test] public void Kisilma_MesafeyleBelirginAzalir()
        {
            float Db(float d) => 20f * Mathf.Log10(OlumSesi.Kisilma(d, 5f, 40f));
            Assert.AreEqual(1f, OlumSesi.Kisilma(0f, 5f, 40f), 1e-4f); Assert.AreEqual(1f, OlumSesi.Kisilma(5f, 5f, 40f), 1e-4f);
            Assert.That(Db(8f), Is.InRange(-4f, -2f), "deneme hedefleri (8 m) hâlâ net");
            Assert.That(Db(15f), Is.InRange(-12f, -8f));
            Assert.That(Db(25f), Is.InRange(-23f, -18f), "uzak: belirgin kısık");
            Assert.AreEqual(0f, OlumSesi.Kisilma(40f, 5f, 40f), 1e-4f, "40 m'de sessiz"); Assert.AreEqual(0f, OlumSesi.Kisilma(60f, 5f, 40f), 1e-4f);
            float onceki = 2f; for (float d = 0; d <= 45f; d += 0.5f) { float k = OlumSesi.Kisilma(d, 5f, 40f); Assert.LessOrEqual(k, onceki); onceki = k; }
        }

        [Test] public void Havuz_TureGoreOrtak_ArtArdaAyniGelmez()
        {
            OlumSesi.HavuzlariSifirla();
            var a = OlumSesi.Secici("temel_kurt", 3); var b = OlumSesi.Secici("temel_kurt", 3);
            Assert.AreSame(a, b, "aynı türün kurtları tek seçici kullanır");
            Assert.AreNotSame(a, OlumSesi.Secici("tank_kurt", 1));
        }
    }
}
