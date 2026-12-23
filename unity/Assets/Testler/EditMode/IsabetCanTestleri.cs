// Can hesabı (saf C#), katmanlar, Kurt_Dusman isabet bölgeleri (kemiğe bağlı kutular),
// şarjör süresi = şarjör değiştirme animasyonunun süresi.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class IsabetCanTestleri
    {
        const string Kurt = "Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab";

        [Test] public void Can_HasarAlir_SifirdaOlur_SonraHasarAlmaz()
        {
            var c = new CanHesap(400f);
            int vurulma = 0, olum = 0; c.Vuruldu += _ => vurulma++; c.Oldu += () => olum++;
            Assert.AreEqual(80f, c.HasarAl(80f)); Assert.AreEqual(320f, c.Can);
            c.HasarAl(200f); c.HasarAl(200f);
            Assert.IsTrue(c.Olu); Assert.AreEqual(0f, c.Can, "can eksiye düşmez");
            Assert.AreEqual(0f, c.HasarAl(80f), "ölüye hasar yok");
            Assert.AreEqual(3, vurulma); Assert.AreEqual(1, olum, "ölüm olayı bir kez");
        }

        [Test] public void Can_TamSifirdaDaOlur()
        {
            var c = new CanHesap(400f);
            for (int i = 0; i < 5; i++) c.HasarAl(80f);
            Assert.IsTrue(c.Olu, "5 gövde vuruşu = 400");
        }

        [Test] public void Katman_Ayarlari()
        {
            Assert.AreEqual(Katmanlar.Isabet, LayerMask.NameToLayer("Isabet"));
            Assert.AreEqual(Katmanlar.Oyuncu, LayerMask.NameToLayer("Oyuncu"));
            Assert.AreEqual(Katmanlar.Dusman, LayerMask.NameToLayer("Dusman"));
            Assert.AreNotEqual(0, Katmanlar.MermiMaskesi & (1 << Katmanlar.Isabet));
            Assert.AreEqual(0, Katmanlar.MermiMaskesi & (1 << Katmanlar.Dusman), "mermi kurdun kapsülüne takılmaz");
            Assert.AreEqual(0, Katmanlar.MermiMaskesi & (1 << Katmanlar.Oyuncu), "mermi oyuncuya takılmaz");
        }

        [Test] public void Kurt_SaglikVeTepki()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Kurt);
            var s = p.GetComponent<Saglik>();
            Assert.IsNotNull(s, "Saglik yok"); Assert.AreEqual(400f, s.EnCok, "kurt canı 400"); Assert.AreEqual("temel_kurt", s.Tur);
            Assert.IsNotNull(p.GetComponent<DusmanTepki>(), "DusmanTepki yok (darbe/ölüm/ceset)");
            Assert.AreEqual(Katmanlar.Dusman, p.layer, "kök kapsül Dusman katmanında");
        }

        [Test] public void Kurt_IsabetBolgeleri_KemiklereBagli()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Kurt);
            var b = p.GetComponentsInChildren<IsabetBolgesi>(true);
            var an = p.GetComponentInChildren<Animator>();
            Assert.GreaterOrEqual(b.Count(x => x.Bolge == Bolge.Kafa), 1, "kafa");
            Assert.GreaterOrEqual(b.Count(x => x.Bolge == Bolge.Govde), 4, "gövde: kalça, omurga, göğüs, boyun");
            Assert.GreaterOrEqual(b.Count(x => x.Bolge == Bolge.KolBacak), 12, "kol + bacak");
            foreach (var x in b)
            {
                Assert.AreEqual(Katmanlar.Isabet, x.gameObject.layer, x.name);
                Assert.AreSame(p.GetComponent<Saglik>(), x.Saglik, x.name + " sağlığa bağlı değil");
                Assert.IsNotNull(x.GetComponent<Collider>(), x.name);
            }
            // çene kemiği kafanın altında → hiyerarşide çene kutusu önce gelir; kafa kemiğinde bir kafa kutusu olmalı
            var kafaKemik = an.GetBoneTransform(HumanBodyBones.Head);
            Assert.IsTrue(b.Any(x => x.Bolge == Bolge.Kafa && x.transform.parent == kafaKemik), "kafa kutusu kafa kemiğinde");
        }

        [Test] public void Kuzgun_SarjorSuresi_AnimasyonKadar()
        {
            var v = AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
            var c = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx").OfType<AnimationClip>().First(x => x.name == "Pistol_Reload");
            Assert.AreEqual(c.length, v.Degerler.DoldurmaSuresi, 0.01f, "şarjör süresi = Pistol_Reload klibi");
        }
    }
}
