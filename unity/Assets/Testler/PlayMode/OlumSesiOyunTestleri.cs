// Kurt ölünce ölüm sesi çalar; ses ayrı nesnede (ceset hemen kaldırılsa / F6 canlandırma
// olsa da kesilmez), ses bitince nesne silinir; iki kurt art arda ölünce aynı ses gelmez; vurulmada ses yok.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class OlumSesiOyunTestleri
    {
        GameObject kok, kalip;

        [UnitySetUp] public IEnumerator Kur()
        {
            OlumSesi.HavuzlariSifirla();
            kok = new GameObject("TestDunyasi");
#if UNITY_EDITOR
            kalip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
#endif
            yield return null;
        }
        [TearDown] public void Temizle() { Object.DestroyImmediate(kok); foreach (var s in Object.FindObjectsByType<OlumSesiCalar>(FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject); }

        Saglik Kurt(Vector3 p) => Object.Instantiate(kalip, p, Quaternion.identity, kok.transform).GetComponent<Saglik>();
        static void Oldur(Saglik s) => s.HasarAl(new HasarBilgisi { Miktar = 10000f });
        static OlumSesiCalar[] Calanlar() => Object.FindObjectsByType<OlumSesiCalar>(FindObjectsSortMode.None);

        [UnityTest] public IEnumerator Olunce_SesCalar_CesetSilinseDeKesilmez()
        {
            var k = Kurt(new Vector3(0, 0, 6)); yield return null;
            k.HasarAl(new HasarBilgisi { Miktar = 10f });
            Assert.AreEqual(0, Calanlar().Length, "vurulmada ses yok");
            Oldur(k);
            var c = Calanlar(); Assert.AreEqual(1, c.Length, "ölüm sesi");
            var a = c[0].Kaynak;
            Assert.IsNotNull(a.clip); Assert.AreEqual(1f, a.spatialBlend, 1e-4f);
            Assert.AreEqual(AudioRolloffMode.Custom, a.rolloffMode, "mesafe eğrisi bizim");
            Assert.AreEqual(40f, a.maxDistance, 1e-4f);
            var e = a.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
            Assert.AreEqual(1f, e.Evaluate(5f / 40f), 0.02f, "5 m tam"); Assert.AreEqual(0f, e.Evaluate(1f), 1e-3f, "40 m sessiz");
            Assert.AreEqual(OlumSesi.Kisilma(25f, 5f, 40f), e.Evaluate(25f / 40f), 0.01f, "eğri hesapla aynı");
            Assert.Less(Vector3.Distance(c[0].transform.position, k.transform.position + Vector3.up * 1.2f), 0.01f, "kurdun ağzı hizasında");
            Object.Destroy(k.gameObject); yield return null; yield return null;
            Assert.AreEqual(1, Calanlar().Length, "ceset gitse de ses sürer");
        }

        [UnityTest] public IEnumerator SesBitince_NesneSilinir()
        {
            var k = Kurt(Vector3.zero); yield return null;
            Oldur(k); var c = Calanlar()[0]; float sure = c.Kaynak.clip.length;
            Oldur(k); Assert.AreEqual(1, Calanlar().Length, "ölü kurt tekrar ses çıkarmaz");
            yield return new WaitForSeconds(sure + 0.3f);
            Assert.AreEqual(0, Calanlar().Length, "ses bitince silindi");
        }

        [UnityTest] public IEnumerator ArtArdaOlenKurtlar_AyniSesGelmez()
        {
            AudioClip onceki = null;
            for (int i = 0; i < 6; i++)
            {
                var k = Kurt(new Vector3(i * 2, 0, 5)); yield return null;
                Oldur(k);
                var c = Calanlar(); AudioClip son = null;
                foreach (var x in c) if (x.Sira == i) son = x.Kaynak.clip;
                Assert.IsNotNull(son); Assert.AreNotSame(onceki, son, $"{i}. kurt öncekiyle aynı ses"); onceki = son;
            }
        }
    }
}
