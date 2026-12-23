// Kurt bedeni: beynin çıktısı NavMesh ajanı + Animator'a uygulanır (D3_dalga haritasında).
// Koşarak yaklaşır (ajan hızı = klip hızı → ayak kaymaz), duvarın çevresinden dolanır, yakında saldırır (vuruş olayı),
// saldıran sayısında sınır yok, ölünce durur; NavMesh olmayan sahnede (deneme hedefleri) yerinde kalır.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Oyun.Dusman;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class KurtBedeniOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        GameObject kalip, kok; Transform oyuncu;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            kalip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            // sahnedeki deneme kurtları (DalgaSahnesi.DenemeKurtlari) testin kurtlarıyla sıra paylaşmasın
            foreach (var y in Object.FindObjectsByType<HedefYenileyici>(FindObjectsSortMode.None)) Object.DestroyImmediate(y.gameObject);
            foreach (var dy in Object.FindObjectsByType<Oyun.Dalga.DalgaYoneticisi>(FindObjectsSortMode.None)) Object.DestroyImmediate(dy.gameObject);
            foreach (var k in Object.FindObjectsByType<KurtBedeni>(FindObjectsSortMode.None)) Object.DestroyImmediate(k.gameObject);
            KurtBedeni.SiralariSifirla();
            for (int i = 0; i < 10; i++) yield return null;
            oyuncu = Object.FindFirstObjectByType<Oyun.Karakter.KarakterHareket>().transform;
            kok = new GameObject("TestKurtlari");
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Object.Destroy(kok); Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        KurtBedeni Kurt(Vector3 p)
        {
            var k = Object.Instantiate(kalip, p, Quaternion.identity, kok.transform);
            k.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var b = k.GetComponent<KurtBedeni>(); b.UsseGider = false;   // bu testler oyuncu kovalamayı ölçer
            return b;
        }
        float Yatay(Transform a) { var d = a.position - oyuncu.position; d.y = 0; return d.magnitude; }

        [UnityTest] public IEnumerator Kosarak_Yaklasir_AjanHiziKlipHizi()
        {
            var k = Kurt(oyuncu.position + new Vector3(14f, 0, 0));
            yield return null; yield return null;
            Assert.IsTrue(k.Aktif, "NavMesh'te ajan kuruldu");
            float d0 = Yatay(k.transform);
            for (int i = 0; i < 180; i++) yield return null;   // 3 sn
            Assert.AreEqual(KurtDurumu.Yaklas, k.Beyin.Durum);
            float gidilen = d0 - Yatay(k.transform);
            Assert.That(gidilen, Is.InRange(6.3f, 8.0f), "3 sn'de ~7,5 m (koşu 2,549 m/s)");
            float v = k.Ajan.velocity.magnitude;
            Assert.AreEqual(k.Veri.Degerler.YaklasmaHizi, v, 0.08f, "ajan hızı = koşu klibi hızı (ayak kaymaz)");
            Assert.AreEqual(v, k.Anim.GetFloat("Hiz"), 0.15f, "animasyon hızı ajan hızından");
            var ileri = k.transform.forward; var hedefYon = (oyuncu.position - k.transform.position); hedefYon.y = 0;
            Assert.Greater(Vector3.Dot(ileri, hedefYon.normalized), 0.9f, "yüzü oyuncuya dönük");
        }

        [UnityTest] public IEnumerator Duvarin_Cevresinden_Dolanir()
        {
            var duvar = GameObject.Find("Engel_Duvar_K").transform.position;   // z = 14, 8 m genişlik
            var k = Kurt(new Vector3(oyuncu.position.x, 0, duvar.z + 3f));
            yield return null; yield return null;
            Assert.Greater(k.Ajan.path.corners.Length, 2, "yol duvarın kenarından kırılır");
            float enYakinDuvar = 99f;
            for (int i = 0; i < 60 * 30 && Yatay(k.transform) > 4f; i++)   // ~22 m + dolanma
            {
                yield return null;
                var p = k.transform.position;
                if (Mathf.Abs(p.z - duvar.z) < 0.5f) enYakinDuvar = Mathf.Min(enYakinDuvar, Mathf.Abs(p.x - duvar.x));
            }
            Assert.LessOrEqual(Yatay(k.transform), 4.5f, "duvarı dolanıp oyuncuya ulaştı");
            Assert.Greater(enYakinDuvar, 4f, "duvarın içinden geçmedi (kenarından dolandı)");
        }

        [UnityTest] public IEnumerator Yakinda_Saldirir_VurusOlayi()
        {
            var k = Kurt(oyuncu.position + new Vector3(6f, 0, 0));   // +z yönünde korunan nesne var
            int vurus = 0, isabet = 0; k.Vurdu += c => { vurus++; if (c.VurusIsabet) isabet++; };
            bool saldiriAnimi = false;
            for (int i = 0; i < 60 * 6; i++)
            {
                yield return null;
                var a = k.Anim;
                for (int l = 1; l < a.layerCount; l++) saldiriAnimi |= a.GetCurrentAnimatorStateInfo(l).IsTag("Saldiri");
            }
            Assert.GreaterOrEqual(vurus, 1, "6 sn içinde saldırdı");
            Assert.AreEqual(vurus, isabet, "oyuncu kıpırdamadı → hepsi isabet");
            Assert.IsTrue(saldiriAnimi, "saldırı animasyonu oynadı");
            Assert.That(Yatay(k.transform), Is.InRange(0.8f, k.Veri.Degerler.SaldiriMenzili + 0.3f), "oyuncunun içine girmedi");
        }

        // Saldırı sırasında sınır yok:
        // hepsi saldırır, kimse kuşatıp beklemez; çevredeki yer (ajan kaçınması) kalabalığı doğal sınırlar, iç içe girmezler.
        [UnityTest] public IEnumerator BesKurt_HepsiSaldirir_KimseBeklemez_IcIceGirmez()
        {
            var l = Enumerable.Range(0, 5).Select(i => Kurt(oyuncu.position + Quaternion.Euler(0, 36f + i * 72f, 0) * Vector3.forward * 7f)).ToList();
            int kusatan = 0; var saldiran = new System.Collections.Generic.HashSet<int>(); float enYakinCift = 99f;
            for (int f = 0; f < 60 * 8; f++)
            {
                yield return null;
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i].Beyin.Durum == KurtDurumu.Kusat) kusatan++;
                    if (l[i].Beyin.Durum == KurtDurumu.Saldir) saldiran.Add(i);
                    if (f > 60 * 5) for (int j = i + 1; j < l.Count; j++) enYakinCift = Mathf.Min(enYakinCift, KurtBedeni.YatayMesafe(l[i].transform.position, l[j].transform.position));
                }
            }
            Assert.AreEqual(0, kusatan, "kimse sırasını beklemedi");
            Assert.AreEqual(5, saldiran.Count, "beşi de saldırdı");
            Assert.Greater(enYakinCift, 0.6f, "kurtlar iç içe girmedi");
        }

        [UnityTest] public IEnumerator Olunce_Durur()
        {
            var k = Kurt(oyuncu.position + new Vector3(12f, 0, 0));
            for (int i = 0; i < 30; i++) yield return null;
            k.GetComponent<Saglik>().HasarAl(new HasarBilgisi { Miktar = 10000f });
            var p = k.transform.position;
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(KurtDurumu.Olu, k.Beyin.Durum);
            Assert.Less(Vector3.Distance(p, k.transform.position), 0.1f, "ölünce kaymaz");
        }

        [UnityTest] public IEnumerator NavMeshYoksa_YerindeKalir()
        {
            // haritanın çok dışında (NavMesh yok) = sabit deneme hedefleri gibi
            LogAssert.NoUnexpectedReceived();
            var k = Kurt(new Vector3(500f, 0, 500f));
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsFalse(k.Aktif); Assert.IsNull(k.Ajan, "ajan eklenmedi (uyarı da yok)");
            Assert.Less(Vector3.Distance(new Vector3(500f, 0, 500f), k.transform.position), 0.01f);
        }
    }
}
