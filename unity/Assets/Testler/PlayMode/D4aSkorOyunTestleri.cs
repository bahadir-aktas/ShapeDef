// Gerçek mermi (IsabetCozucu) kurdu kafadan öldürünce: para 100 (60 + 40), istatistik, öldürme akışı satırı.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class D4aSkorOyunTestleri
    {
        GameObject kurt, oyuncu;
        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
#else
            GameObject p = null;
#endif
            kurt = Object.Instantiate(p, new Vector3(300f, 0, 300f), Quaternion.identity);   // NavMesh yok → yerinde
            kurt.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            oyuncu = new GameObject("TestOyuncu"); oyuncu.AddComponent<Saglik>(); oyuncu.AddComponent<OyuncuSkoru>();
            for (int i = 0; i < 10; i++) yield return null;
        }
        [TearDown] public void Kapat() { Object.DestroyImmediate(kurt); Object.DestroyImmediate(oyuncu); Time.captureDeltaTime = 0; }

        [UnityTest] public IEnumerator KafadanOldurme_Para100_AkisSatiri()
        {
#if UNITY_EDITOR
            var veri = UnityEditor.AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
#else
            SilahVerisi veri = null;
#endif
            var sk = oyuncu.GetComponent<OyuncuSkoru>();
            bool oldu = false;
            for (int i = 0; i < 8 && !oldu; i++)
            {
                Physics.SyncTransforms();
                Vector3 h = Vector3.zero;
                foreach (var b in kurt.GetComponentsInChildren<IsabetBolgesi>()) if (b.name == "Isabet_Head") h = b.GetComponent<BoxCollider>().bounds.center;
                IsabetCozucu.Vur(new Vector3(h.x, h.y, h.z + 4f), Vector3.back, veri, out var s);
                sk.IsabetIsle(s); oldu = s.Oldurdu;
                yield return null;
            }
            Assert.IsTrue(oldu, "kafadan öldü");
            Assert.AreEqual(100, sk.Cuzdan.Para, "kurt 60 + kafa 40");
            Assert.AreEqual(1, sk.Istatistik.OldurmeSayisi("temel_kurt")); Assert.AreEqual(1, sk.Istatistik.KafaVurusu);
            Assert.AreEqual(4, sk.Istatistik.AtisSayisi, "kafa 4 atış"); Assert.AreEqual(100f, sk.Istatistik.IsabetYuzdesi, 1e-3f);
            Assert.AreEqual(1, sk.Akis.Satirlar.Count);
            var r = sk.Akis.Satirlar[0];
            Assert.AreEqual("testOyuncu", r.Oldiren); Assert.AreEqual("Temel Kurt", r.Kurban); Assert.IsTrue(r.Kafa);
        }

        /// Katana (yakın) öldürmesi sabit para — kafaya değse de 110; akışta silah adı Katana.
        [UnityTest] public IEnumerator KatanaOldurme_Para110_KafaEkiYok()
        {
            var sk = oyuncu.GetComponent<OyuncuSkoru>(); var s = kurt.GetComponent<Saglik>();
            s.HasarAl(new HasarBilgisi { Miktar = 10000f, Bolge = Bolge.Kafa, Nokta = kurt.transform.position, Yon = Vector3.back });
            yield return null;
            sk.IsabetIsle(new IsabetSonucu { Isabet = true, Oldurdu = true, Hedef = s, Bolge = Bolge.Kafa, Hasar = 85f }, "Katana", true);
            Assert.AreEqual(110, sk.Cuzdan.Para, "yakın: kurt 110 (kafa eki yok)");
            Assert.AreEqual("Katana", sk.Akis.Satirlar[0].Silah);
        }
    }
}
