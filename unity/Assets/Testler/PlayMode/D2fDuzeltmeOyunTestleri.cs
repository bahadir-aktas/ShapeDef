// Bulunan hataların testleri (oyunda): kola vurunca yalnız kol oynar (klip yok), gövdeye vurunca bütün gövde geri
// (kalça mermi yönüne itilir), ölen deneme hedefi yeniden çıkar.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class D2fDuzeltmeOyunTestleri
    {
        GameObject kurt, kalip; Animator an; SilahVerisi veri;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            kalip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            veri = UnityEditor.AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
#endif
            kurt = Object.Instantiate(kalip, Vector3.zero, Quaternion.identity);
            an = kurt.GetComponentInChildren<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (int i = 0; i < 30; i++) yield return null;
        }

        [TearDown] public void Temizle()
        {
            if (kurt != null) Object.DestroyImmediate(kurt);
            foreach (var y in Object.FindObjectsByType<HedefYenileyici>(FindObjectsSortMode.None)) { foreach (var o in y.Yerler) if (o.Ornek) Object.DestroyImmediate(o.Ornek); Object.DestroyImmediate(y.gameObject); }
            Time.captureDeltaTime = 0;
        }

        IsabetSonucu Ates(GameObject k, HumanBodyBones kemik)
        {
            Physics.SyncTransforms();
            var a = k.GetComponentInChildren<Animator>();
            var h = a.GetBoneTransform(kemik).position;
            // sıkı kutularda (KafaBuyutme 1,0) kemiğin dönme noktası animasyonda kutunun dışına çıkabilir → kutunun ortasına nişan
            var kutu = k.GetComponentsInChildren<IsabetBolgesi>().FirstOrDefault(b => b.name == "Isabet_" + kemik);
            if (kutu != null) h = kutu.GetComponent<BoxCollider>().bounds.center;
            IsabetCozucu.Vur(new Vector3(h.x, h.y, h.z + 4f), Vector3.back, veri, out var s);
            return s;
        }
        bool DarbeDe() => an.GetCurrentAnimatorStateInfo(0).IsTag("Darbe") || an.GetNextAnimatorStateInfo(0).IsTag("Darbe");

        [UnityTest] public IEnumerator Kola_YalnizKolOynar_KlipYok()
        {
            var el = an.GetBoneTransform(HumanBodyBones.RightHand); var kafa = an.GetBoneTransform(HumanBodyBones.Head);
            Vector3 el0 = el.position, kafa0 = kafa.position;
            var s = Ates(kurt, HumanBodyBones.RightLowerArm);
            Assert.IsTrue(s.Isabet); Assert.AreEqual(Bolge.KolBacak, s.Bolge);
            float elEn = 0f, kafaEn = 0f; bool darbe = false;
            for (int i = 0; i < 10; i++) { yield return null; elEn = Mathf.Max(elEn, Vector3.Distance(el.position, el0)); kafaEn = Mathf.Max(kafaEn, Vector3.Distance(kafa.position, kafa0)); darbe |= DarbeDe(); }
            Assert.IsFalse(darbe, "kolda göğüs klibi yok");
            Assert.Greater(elEn * 100f, 4f, "el oynar (cm)");
            Assert.Less(kafaEn * 100f, 2f, "kafa yerinde (yalnız kol)");
        }

        [UnityTest] public IEnumerator Govdeye_KomplGeri_KalcaItilir()
        {
            var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            float z0 = kalca.position.z;
            Ates(kurt, HumanBodyBones.Chest);
            float enGeri = 0f;
            for (int i = 0; i < 6; i++) { yield return null; enGeri = Mathf.Max(enGeri, z0 - kalca.position.z); }
            Assert.Greater(enGeri * 100f, 4f, "kalça mermi yönüne (geri) itilir (cm)");
        }

        [UnityTest] public IEnumerator OlenHedef_KendiligindenCikmaz_F6ileCanlanir()
        {
            Object.DestroyImmediate(kurt);
            var y = new GameObject("Hedefler").AddComponent<HedefYenileyici>();
            y.Kalip = kalip; y.CesetSuresi = 0.3f; y.Bekleme = 0.2f;
            var h = y.Ekle("Hedef_test", new Vector3(0, 0, 0), Quaternion.identity);
            for (int i = 0; i < 10; i++) yield return null;
            // savrulan kafada son mermi boyna gelebiliyor — bu test canlandırma içindir, ölene dek vur
            for (int i = 0; i < 12 && !h.GetComponent<Saglik>().Olu; i++) { Ates(h, HumanBodyBones.Head); yield return null; }
            Assert.IsTrue(h.GetComponent<Saglik>().Olu);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(y.Yerler[0].Ornek == null, "kendiliğinden yeniden doğmaz");
            Assert.AreEqual(1, y.Canlandir(), "F6 = Canlandir");
            var yeni = y.Yerler[0].Ornek;
            Assert.IsNotNull(yeni, "yeniden çıktı"); Assert.AreNotSame(h, yeni);
            Assert.AreEqual(400f, yeni.GetComponent<Saglik>().Can, "tam can");
            Assert.AreEqual("Hedef_test", yeni.name);
        }
    }
}
