// Silah verisi: başlangıç değerleri, bölge hasarı, hasar tablosu (silah × bölge × düşman türü),
// "fark eklenebilir" değerler (eklenti/geliştirme farkı), mesafeye göre hasar düşüşü, doğrulama.
using NUnit.Framework;
using UnityEditor;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class SilahVerisiTestleri
    {
        const string Kuzgun = "Assets/Silahlar/Kuzgun/kuzgun_verisi.asset";

        static SilahDegerleri Ornek() => new SilahDegerleri
        {
            GovdeHasar = 80, KafaHasar = 200, KolBacakHasar = 60, Sarjor = 12, Yedek = 48, DoldurmaSuresi = 1.5f,
            TekliAralik = 0.2f, SeriAralik = 0.09f, Menzil = 60f, DususBaslangic = 25f, MenzilSonuOran = 0.6f
        };

        [Test]
        public void Kuzgun_Degerleri()
        {
            var v = AssetDatabase.LoadAssetAtPath<SilahVerisi>(Kuzgun);
            Assert.IsNotNull(v, "veri dosyası yok: " + Kuzgun);
            var d = v.Degerler;
            // Hasar ile kurt canı birlikte ayarlanır: canı artan kurtlarda hasar artışı eşit ilerler
            Assert.AreEqual(50f, d.GovdeHasar); Assert.AreEqual(110f, d.KafaHasar); Assert.AreEqual(35f, d.KolBacakHasar);
            Assert.AreEqual(8, d.OldurmeAtisi(400f, Bolge.Govde)); Assert.AreEqual(4, d.OldurmeAtisi(400f, Bolge.Kafa)); Assert.AreEqual(12, d.OldurmeAtisi(400f, Bolge.KolBacak));
            Assert.AreEqual(15, d.Sarjor, "şarjör"); Assert.AreEqual(150, d.Yedek, "yedek");
            Assert.IsFalse(d.SeriAtisVar, "bu silahta seri atış yok");
            CollectionAssert.IsEmpty(d.Dogrula(), "Kuzgun değerleri geçerli olmalı");
        }

        [Test]
        public void Kurt400Can_KacAtis()
        {
            var d = Ornek();
            Assert.AreEqual(5, d.OldurmeAtisi(400f, Bolge.Govde), "gövde 5 atış");
            Assert.AreEqual(2, d.OldurmeAtisi(400f, Bolge.Kafa), "kafa 2 atış");
            Assert.AreEqual(7, d.OldurmeAtisi(400f, Bolge.KolBacak), "kol-bacak 7 atış");
        }

        [Test]
        public void HasarTablosu_DusmanaOzelDegerOnceGelir()
        {
            var v = UnityEngine.ScriptableObject.CreateInstance<SilahVerisi>();
            v.Degerler = Ornek();
            Assert.AreEqual(80f, v.Hasar(Bolge.Govde, "temel_kurt"), "tabloda yoksa temel değer");
            v.Tablo.Add(new HasarSatiri { Dusman = "tank_kurt", Bolge = Bolge.Govde, Hasar = 50f });
            Assert.AreEqual(50f, v.Hasar(Bolge.Govde, "tank_kurt"), "tablo satırı");
            Assert.AreEqual(200f, v.Hasar(Bolge.Kafa, "tank_kurt"), "aynı düşmanın başka bölgesi temel");
            Assert.AreEqual(80f, v.Hasar(Bolge.Govde, "temel_kurt"));
            UnityEngine.Object.DestroyImmediate(v);
        }

        [Test]
        public void FarkEkle_AsilDegismez()
        {
            var a = Ornek();
            var fark = new SilahDegerleri { GovdeHasar = 10, Sarjor = 6, DoldurmaSuresi = -0.3f };
            var y = a.FarkEkle(fark);
            Assert.AreEqual(90f, y.GovdeHasar); Assert.AreEqual(18, y.Sarjor); Assert.AreEqual(1.2f, y.DoldurmaSuresi, 1e-5f);
            Assert.AreEqual(200f, y.KafaHasar, "farkta olmayan alan aynı");
            Assert.AreEqual(80f, a.GovdeHasar, "asıl değer değişmez");
            Assert.AreEqual(12, a.Sarjor);
        }

        [Test]
        public void MesafeDusus()
        {
            var d = Ornek();
            Assert.AreEqual(1f, d.MesafeOrani(10f), 1e-5f, "düşüş başlamadan tam hasar");
            Assert.AreEqual(1f, d.MesafeOrani(25f), 1e-5f);
            Assert.AreEqual(0.8f, d.MesafeOrani(42.5f), 1e-4f, "doğrusal ara değer");
            Assert.AreEqual(0.6f, d.MesafeOrani(60f), 1e-5f, "menzil sonunda %60");
            Assert.AreEqual(0f, d.MesafeOrani(61f), "menzil dışı: isabet yok");
        }

        [Test]
        public void Dogrula_HataliDegerleriBulur()
        {
            var d = Ornek(); d.Sarjor = 0; d.TekliAralik = -1f; d.MenzilSonuOran = 1.5f;
            var h = d.Dogrula();
            Assert.AreEqual(3, h.Count, string.Join(" | ", h));
        }
    }
}
