// İsabet çarpısı (hitmarker) + hasar sayıları + isabet sesleri.
// Çarpı: gövde/kol-bacak beyaz, kafa sarı + büyük, öldürme kırmızı + en büyük (öncelik öldürme). Iska: işaret yok.
// Hasar sayıları varsayılan AÇIK, kapatılabilir; kafa sarı; ~0,8 sn yukarı süzülüp söner. Ses hafif.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class VurusGeriBildirimiTestleri
    {
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";
        static IsabetSonucu S(bool isabet, Bolge b = Bolge.Govde, bool oldu = false, float hasar = 80f) =>
            new IsabetSonucu { Isabet = isabet, Carpti = true, Bolge = b, Oldurdu = oldu, Hasar = hasar };

        [Test] public void Tur_BolgeVeOlumdenGelir()
        {
            Assert.AreEqual(IsaretTuru.Yok, IsabetIsareti.TurBul(S(false)), "ıska → işaret yok");
            Assert.AreEqual(IsaretTuru.Normal, IsabetIsareti.TurBul(S(true, Bolge.Govde)));
            Assert.AreEqual(IsaretTuru.Normal, IsabetIsareti.TurBul(S(true, Bolge.KolBacak)));
            Assert.AreEqual(IsaretTuru.Kafa, IsabetIsareti.TurBul(S(true, Bolge.Kafa)));
            Assert.AreEqual(IsaretTuru.Oldurme, IsabetIsareti.TurBul(S(true, Bolge.Kafa, oldu: true)), "öldürme önce gelir");
            Assert.AreEqual(IsaretTuru.Oldurme, IsabetIsareti.TurBul(S(true, Bolge.Govde, oldu: true)));
        }

        [Test] public void Isaret_GorunurSonraSoner_YeniIsabetBastanBaslatir()
        {
            var i = new IsabetIsareti();
            Assert.IsFalse(i.Gorunur);
            i.Bildir(S(false)); Assert.IsFalse(i.Gorunur, "ıskada görünmez");
            i.Bildir(S(true)); Assert.IsTrue(i.Gorunur); Assert.AreEqual(1f, i.Saydamlik, 1e-4f);
            i.Guncelle(0.1f); Assert.IsTrue(i.Gorunur);
            i.Guncelle(0.2f); Assert.IsFalse(i.Gorunur, "normal ~0,24 sn");
            i.Bildir(S(true)); i.Guncelle(0.2f); i.Bildir(S(true, Bolge.Kafa));
            Assert.AreEqual(IsaretTuru.Kafa, i.Tur); Assert.AreEqual(1f, i.Saydamlik, 1e-4f, "yeni isabet baştan");
        }

        [Test] public void Isaret_RenkVeBoy_KafaBuyuk_OldurmeEnBuyukVeUzun()
        {
            Assert.AreEqual(Color.white, IsabetIsareti.Renk(IsaretTuru.Normal));
            var kafa = IsabetIsareti.Renk(IsaretTuru.Kafa); Assert.Greater(kafa.r, 0.9f); Assert.Greater(kafa.g, 0.7f); Assert.Less(kafa.b, 0.4f, "sarı");
            var ol = IsabetIsareti.Renk(IsaretTuru.Oldurme); Assert.Greater(ol.r, 0.9f); Assert.Less(ol.g, 0.35f, "kırmızı");
            Assert.Greater(IsabetIsareti.Boy(IsaretTuru.Kafa), IsabetIsareti.Boy(IsaretTuru.Normal), "kafa renkle birlikte boyla da ayrılır (erişilebilirlik)");
            Assert.Greater(IsabetIsareti.Boy(IsaretTuru.Oldurme), IsabetIsareti.Boy(IsaretTuru.Kafa));
            Assert.Greater(IsabetIsareti.Sure(IsaretTuru.Oldurme), IsabetIsareti.Sure(IsaretTuru.Normal));
            var i = new IsabetIsareti(); i.Bildir(S(true)); Assert.Greater(i.Olcek, 1f, "ilk anda büyük başlar, oturur");
            i.Guncelle(0.1f); Assert.AreEqual(1f, i.Olcek, 1e-3f);
        }

        [Test] public void HasarSayilari_VarsayilanAcik_SuzulupSoner_Kapatilabilir()
        {
            var h = new HasarSayilari();
            Assert.IsTrue(h.Acik, "varsayılan açık");
            h.Ekle(S(true, Bolge.Kafa, hasar: 200f), Vector3.zero);
            h.Ekle(S(false), Vector3.zero);
            Assert.AreEqual(1, h.Liste.Count, "ıskada sayı yok");
            var s = h.Liste[0]; Assert.AreEqual(200, s.Deger); Assert.IsTrue(s.Kafa);
            h.Guncelle(0.4f); Assert.Greater(h.Liste[0].Yukselme, 0f, "yukarı süzülür"); Assert.Greater(h.Liste[0].Saydamlik, 0f);
            h.Guncelle(0.5f); Assert.AreEqual(0, h.Liste.Count, "~0,8 sn sonra silinir");
            h.Acik = false; h.Ekle(S(true), Vector3.zero); Assert.AreEqual(0, h.Liste.Count, "kapalıyken eklenmez");
        }

        [Test] public void Ninja_GeriBildirimBileseni_UcSesHafif()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Ninja);
            var g = p.GetComponent<VurusGeriBildirimi>();
            Assert.IsNotNull(g, "VurusGeriBildirimi yok");
            Assert.IsNotNull(g.IsabetSesi); Assert.IsNotNull(g.KafaSesi); Assert.IsNotNull(g.OldurmeSesi);
            Assert.LessOrEqual(g.SesDuzeyi, 0.5f, "isabet sesi hafif, ağırlık silah sesinde");
            Assert.IsTrue(g.SayilarAcik);
            Assert.IsFalse(g.SesAcik, "isabet sesi varsayılan kapalı (silahı bastırıyor)");
        }
    }
}
