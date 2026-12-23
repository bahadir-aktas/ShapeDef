// Arayüz temaları: A koyu cam + kırmızı (Oxanium), B sıcak çizgi film
// (Baloo 2), C sade askerî (Rajdhani). F7 ile sırayla değişir, seçim saklanır; yazı tipleri Türkçe harfleri içerir.
using NUnit.Framework;
using UnityEngine;
using Oyun.Arayuz;

namespace Oyun.Testler
{
    public class ArayuzTemasiTestleri
    {
        [TearDown] public void Temizle() { PlayerPrefs.DeleteKey(Hud.AnahtarTema); Hud.Sec(TemaTuru.A); }

        [Test] public void UcTema_YaziTipleriTurkce()
        {
            foreach (TemaTuru t in System.Enum.GetValues(typeof(TemaTuru)))
            {
                var m = Hud.Tema(t);
                Assert.IsNotNull(m.Yazi, t + " yazı tipi yüklenmedi");
                Assert.IsNotEmpty(m.Ad);
                Assert.Greater(m.Metin.a, 0.9f);
            }
            Assert.AreEqual("Oxanium", Hud.Tema(TemaTuru.A).Yazi.name);
            Assert.AreEqual("Baloo2", Hud.Tema(TemaTuru.B).Yazi.name);
            Assert.AreEqual("Rajdhani", Hud.Tema(TemaTuru.C).Yazi.name);
            Assert.IsTrue(Hud.Tema(TemaTuru.B).Cerceveli, "B kalın konturlu kutular");
            Assert.IsFalse(Hud.Tema(TemaTuru.C).ZeminVar, "C zeminsiz");
        }

        [Test] public void Sonraki_SiraylaVeSaklanir()
        {
            Hud.Sec(TemaTuru.A);
            Hud.Sonraki(); Assert.AreEqual(TemaTuru.B, Hud.Secili);
            Hud.Sonraki(); Assert.AreEqual(TemaTuru.C, Hud.Secili);
            Hud.Sonraki(); Assert.AreEqual(TemaTuru.A, Hud.Secili);
            Hud.Sec(TemaTuru.C);
            Assert.AreEqual((int)TemaTuru.C, PlayerPrefs.GetInt(Hud.AnahtarTema, -1), "seçim saklandı");
        }
    }
}
