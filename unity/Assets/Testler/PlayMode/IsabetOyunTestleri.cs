// Sabit kurda tabanca ile ateş: doğru bölge, doğru hasar, kaç atışta ölür (kafa 4,
// gövde 8, kol-bacak 12), mesafe düşüşü, vurulunca Darbe, ölünce Ol + ceset kaldırılır.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class IsabetOyunTestleri
    {
        GameObject kurt;
        Animator an;
        Saglik saglik;
        SilahVerisi veri;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            veri = UnityEditor.AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
#else
            GameObject p = null;
#endif
            Assert.IsNotNull(p, "Kurt_Dusman yok"); Assert.IsNotNull(veri, "kuzgun_verisi yok");
            kurt = Object.Instantiate(p, Vector3.zero, Quaternion.identity);   // kurt +Z'ye bakar
            an = kurt.GetComponentInChildren<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            saglik = kurt.GetComponent<Saglik>();
            for (int i = 0; i < 10; i++) yield return null;
        }

        [TearDown]
        public void Temizle() { if (kurt != null) Object.DestroyImmediate(kurt); Time.captureDeltaTime = 0; }

        // önden (z = +mesafe) hedef kemiğe ateş
        IsabetSonucu Ates(HumanBodyBones kemik, float mesafe = 4f, HumanBodyBones? ikinci = null)
        {
            Physics.SyncTransforms();
            var h = an.GetBoneTransform(kemik).position;
            if (ikinci.HasValue) h = (h + an.GetBoneTransform(ikinci.Value).position) / 2f;
            // kafa geri savrulunca kemik tabanı boyun kutusuna düşüyor → kafa kutusunun ortasına nişan
            if (kemik == HumanBodyBones.Head)
                foreach (var b in kurt.GetComponentsInChildren<IsabetBolgesi>()) if (b.name == "Isabet_Head") h = b.GetComponent<BoxCollider>().bounds.center;
            var kaynak = new Vector3(h.x, h.y, h.z + mesafe);
            IsabetCozucu.Vur(kaynak, Vector3.back, veri, out var s);
            return s;
        }

        [UnityTest] public IEnumerator Kafa_DortAtistaOlur()   // kafa hasarı 110
        {
            var s = Ates(HumanBodyBones.Head);
            Assert.IsTrue(s.Isabet, "kafaya isabet yok"); Assert.AreEqual(Bolge.Kafa, s.Bolge);
            Assert.AreEqual(110f, s.Hasar, 0.01f);
            Assert.IsFalse(saglik.Olu); Assert.IsFalse(s.Oldurdu, "ilk mermi öldürmedi");
            Assert.AreEqual(IsaretTuru.Kafa, IsabetIsareti.TurBul(s), "sarı kafa çarpısı");
            yield return null;
            for (int i = 0; i < 2; i++) { var a = Ates(HumanBodyBones.Head); Assert.AreEqual(Bolge.Kafa, a.Bolge, $"{i + 2}. atış kafaya değil: {a.Nesne}"); yield return null; }
            Assert.IsFalse(saglik.Olu, "3 kafa vuruşunda ölmez");
            var s2 = Ates(HumanBodyBones.Head);
            Assert.AreEqual(Bolge.Kafa, s2.Bolge, "4. atış kafaya değil: " + s2.Nesne + " can " + saglik.Can);
            Assert.IsTrue(saglik.Olu, "4 kafa vuruşu");
            Assert.IsTrue(s2.Oldurdu, "öldüren mermi"); Assert.AreEqual(IsaretTuru.Oldurme, IsabetIsareti.TurBul(s2), "kırmızı çarpı");
        }

        [UnityTest] public IEnumerator Govde_SekizAtistaOlur()   // gövde hasarı 50
        {
            for (int i = 0; i < 7; i++)
            {
                var s = Ates(HumanBodyBones.Chest);
                Assert.AreEqual(Bolge.Govde, s.Bolge, "atış " + (i + 1) + ": " + s.Nesne);
                yield return null;
            }
            Assert.IsFalse(saglik.Olu, "7 gövde vuruşunda ölmez");
            Ates(HumanBodyBones.Chest);
            Assert.IsTrue(saglik.Olu, "8. vuruşta ölür");
        }

        [UnityTest] public IEnumerator Bacak_OnIkiAtistaOlur()   // kol-bacak hasarı 35
        {
            for (int i = 0; i < 11; i++)
            {
                var s = Ates(HumanBodyBones.LeftUpperLeg, 4f, HumanBodyBones.LeftLowerLeg);
                Assert.AreEqual(Bolge.KolBacak, s.Bolge, "atış " + (i + 1) + ": " + s.Nesne);
                yield return null;
            }
            Assert.IsFalse(saglik.Olu);
            Ates(HumanBodyBones.LeftUpperLeg, 4f, HumanBodyBones.LeftLowerLeg);
            Assert.IsTrue(saglik.Olu, "12. vuruşta ölür");
        }

        [UnityTest] public IEnumerator Uzakta_HasarAzalir_MenzilDisindaIsabetYok()
        {
            var s = Ates(HumanBodyBones.Chest, 50f);
            Assert.IsTrue(s.Isabet);
            Assert.AreEqual(50f * veri.Degerler.MesafeOrani(s.Mesafe), s.Hasar, 0.01f);
            Assert.Less(s.Hasar, 50f);
            yield return null;
            var s2 = Ates(HumanBodyBones.Chest, 70f);
            Assert.IsFalse(s2.Isabet, "menzil 60 m");
        }

        [UnityTest] public IEnumerator Vurulunca_Darbe_Olunce_Ol_SonraKalkar()
        {
            kurt.GetComponent<DusmanTepki>().CesetSuresi = 0.3f;
            Ates(HumanBodyBones.Chest);
            bool darbe = false;
            for (int i = 0; i < 20 && !darbe; i++) { yield return null; darbe = an.GetCurrentAnimatorStateInfo(0).IsTag("Darbe") || an.GetNextAnimatorStateInfo(0).IsTag("Darbe"); }
            Assert.IsTrue(darbe, "vurulunca Darbe durumu");
            for (int i = 0; i < 4; i++) Ates(HumanBodyBones.Head);   // gövde 50 + 4 kafa 110
            Assert.IsTrue(saglik.Olu);
            bool ol = false;
            for (int i = 0; i < 20 && !ol; i++) { yield return null; ol = an.GetCurrentAnimatorStateInfo(0).IsTag("Olum") || an.GetNextAnimatorStateInfo(0).IsTag("Olum"); }
            Assert.IsTrue(ol, "ölünce Olum durumu");
            Assert.IsFalse(Ates(HumanBodyBones.Chest).Isabet, "ölü kurdun isabet bölgeleri kapalı");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(kurt == null, "ceset kaldırıldı");
        }

        // bölgesel tepki — kafaya kafa darbesi, gövdeye göğüs darbesi; bacağa her mermide diz kırılması
        bool Durumda(string ad) => an.GetCurrentAnimatorStateInfo(0).IsName(ad) || an.GetNextAnimatorStateInfo(0).IsName(ad);

        [UnityTest] public IEnumerator Kafaya_KafaDarbesi_Govdeye_GogusDarbesi()
        {
            Ates(HumanBodyBones.Head);
            bool k = false; for (int i = 0; i < 20 && !k; i++) { yield return null; k = Durumda("DarbeKafa"); }
            Assert.IsTrue(k, "kafa vuruşu → DarbeKafa");
            yield return new WaitForSeconds(1.2f);
            Ates(HumanBodyBones.Chest);
            bool g = false; for (int i = 0; i < 20 && !g; i++) { yield return null; g = Durumda("Darbe"); }
            Assert.IsTrue(g, "gövde vuruşu → Darbe");
        }

        [UnityTest] public IEnumerator Bacaga_HerMermide_SolAyakKayar()
        {
            var ayak = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            for (int i = 0; i < 30; i++) yield return null;
            var once = ayak.position;
            var s = Ates(HumanBodyBones.LeftUpperLeg, 4f, HumanBodyBones.LeftLowerLeg);
            Assert.IsTrue(s.Isabet); Assert.AreEqual(Bolge.KolBacak, s.Bolge);
            float enCok = 0f;
            for (int i = 0; i < 8; i++) { yield return null; enCok = Mathf.Max(enCok, Vector3.Distance(ayak.position, once)); }
            Assert.Greater(enCok * 100f, 6f, "sol bacak vuruşu sol ayağı belirgin oynatır (cm)");
            Assert.IsFalse(Durumda("Darbe"), "bacakta göğüs klibi yok (diz kırılması örtülmesin)");
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Less(Vector3.Distance(ayak.position, once) * 100f, 2.5f, "sarsılma söner, ayak yerine döner");
        }
    }
}
