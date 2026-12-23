// Bulunan hataların testleri: (1) zıplarken Shift hızı artırmasın, (2) imleç kurda gelince kol/silah oynamasın
// (nişan noktası 8 m ↔ 60 m atlıyor → göz–kamera farkıyla namlu açısı sıçrıyor), (3) kola vurunca yalnız kol, gövdeye vurunca
// bütün gövde geri.
using NUnit.Framework;
using UnityEngine;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class D2fDuzeltmeTestleri
    {
        static HareketDegerleri Yuruyen() => new HareketDegerleri
        {
            YonModu = YonModu.Fare, YurumeVarsayilan = true, YuruHiz = 1.52f, YuruGeriHiz = 0.98f, YuruYanHiz = 1.26f,
            Hiz = 5f, GeriHiz = 3f, YanHiz = 3.5f, Ivme = 1000f,
        };
        static float Yatay(HareketDurumu d) => new Vector2(d.Hiz.x, d.Hiz.z).magnitude;

        [Test] public void Havada_ShiftBasinca_HizArtmaz()
        {
            var m = new HareketMotoru(Yuruyen()); var d = new HareketDurumu();
            for (int i = 0; i < 30; i++) d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up }, true, 0.02f);
            Assert.AreEqual(1.52f, Yatay(d), 1e-3f, "yürüyor");
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Zipla = true }, true, 0.02f);
            float enCok = 0f;
            for (int i = 0; i < 30; i++) { d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, false, 0.02f); enCok = Mathf.Max(enCok, Yatay(d)); }
            Assert.LessOrEqual(enCok, 1.52f + 1e-3f, "havada Shift hız artırmaz");
            for (int i = 0; i < 10; i++) d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, true, 0.02f);
            Assert.AreEqual(5f, Yatay(d), 1e-3f, "yere inince Shift koşturur");
        }

        [Test] public void KosarakZiplayinca_HizKorunur()
        {
            var m = new HareketMotoru(Yuruyen()); var d = new HareketDurumu();
            for (int i = 0; i < 30; i++) d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, true, 0.02f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Zipla = true }, true, 0.02f);
            for (int i = 0; i < 20; i++) d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, false, 0.02f);
            Assert.AreEqual(5f, Yatay(d), 1e-2f, "koşarken zıplayan koşu hızını korur");
        }

        [Test] public void NisanUzakligi_AtlamadanYumusar()
        {
            float u = 60f, v = 0f, enAdim = 0f;
            for (int i = 0; i < 120; i++)
            {
                float hedef = i % 2 == 0 ? 8f : 60f;   // imleç kurdun kenarında: her kare kurt ↔ arka plan
                float y = SilahKullanimi.UzaklikYumusat(u, hedef, ref v, 1f / 60f);
                enAdim = Mathf.Max(enAdim, Mathf.Abs(y - u)); u = y;
            }
            Assert.Less(enAdim, 1.5f, "kare başına uzaklık sıçraması (m) — kol/silah oynamasın");
            float w = 0f; float z = 60f; for (int i = 0; i < 60; i++) z = SilahKullanimi.UzaklikYumusat(z, 8f, ref w, 1f / 60f);
            Assert.AreEqual(8f, z, 0.5f, "kurda sabit bakınca ~1 sn'de oturur");
            Assert.GreaterOrEqual(SilahKullanimi.UzaklikYumusat(1f, 0.5f, ref w, 1f), SilahKullanimi.EnAzNisanUzakligi, "çok yakında sınır");
        }

        [Test] public void Kol_YalnizKolKemikleri_Govde_KokGeriItilir()
        {
            foreach (var b in new[] { TepkiBolgesi.SolKol, TepkiBolgesi.SagKol })
                foreach (var k in SarsilmaHesap.Kemikler(b))
                    StringAssert.Contains(b == TepkiBolgesi.SolKol ? "Left" : "Right", k.kemik.ToString(), "kolda yalnız kol kemikleri");
            Assert.Greater(SarsilmaHesap.KokItme(TepkiBolgesi.Govde), 0.04f, "gövdeye: komple geri (kalça ≥4 cm)");
            Assert.AreEqual(0f, SarsilmaHesap.KokItme(TepkiBolgesi.SagKol));
            Assert.AreEqual(0f, SarsilmaHesap.KokItme(TepkiBolgesi.SolBacak));
        }
    }
}
