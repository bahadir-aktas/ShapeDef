// Tavuğun kafa kutusu yüzü de kapsamalı: yalnız ibik altını (11×13 cm) kapsarsa
// yüze atış gövde sayılır (yüz / gözler boyun-göğüs kemiğine bağlı). Ölçüt: yüzün ortasına (göz hizası) ve
// alnına önden atış KAFA; göğse (bandana altı) atış GÖVDE.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class TavukKafaOyunTestleri
    {
        GameObject t; SilahVerisi veri;
        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/BoksorTavuk/Tavuk_Dusman.prefab");
            veri = UnityEditor.AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
#else
            GameObject p = null;
#endif
            t = Object.Instantiate(p, new Vector3(300f, 0, 300f), Quaternion.identity);   // +Z'ye bakar
            t.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (int i = 0; i < 20; i++) yield return null;
        }
        [TearDown] public void Kapat() { Object.DestroyImmediate(t); Time.captureDeltaTime = 0; }

        Bolge? Ates(float y, float x = 0f)
        {
            Physics.SyncTransforms();
            var k = t.transform.position + new Vector3(x, y, 4f);
            IsabetCozucu.Vur(k, Vector3.back, veri, out var s);
            if (s.Isabet) t.GetComponent<Saglik>().Iyiles(1000f);   // ölmesin
            return s.Isabet ? s.Bolge : (Bolge?)null;
        }

        [UnityTest] public IEnumerator YuzVeAlin_Kafa_Gogus_Govde()
        {
            yield return null;
            Assert.AreEqual(Bolge.Kafa, Ates(0.60f), "göz hizası (yüz ortası) kafa");
            Assert.AreEqual(Bolge.Kafa, Ates(0.68f), "alın kafa");
            Assert.AreEqual(Bolge.Kafa, Ates(0.60f, 0.09f), "yanağa kafa");
            Assert.AreEqual(Bolge.Govde, Ates(0.38f), "göğüs (bandana altı) gövde");
        }
    }
}
