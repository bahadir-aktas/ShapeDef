// Oyunda efektler: ateşte namlu alevi + ışık + iz (kısa sürüp söner), duvara mermi deliği,
// kurda kan + arkadaki duvara kan lekesi, izler sınırlı (30).
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class EfektOyunTestleri
    {
        GameObject kok, ninja, kurt; AtisEfektleri ef; SilahVerisi veri;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube); z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(80, 0.1f, 80);
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube); d.name = "duvar"; d.transform.SetParent(kok.transform);
            d.transform.position = new Vector3(0, 2f, 12f); d.transform.localScale = new Vector3(20, 4, 0.3f);
#if UNITY_EDITOR
            var np = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            var kp = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            veri = UnityEditor.AssetDatabase.LoadAssetAtPath<SilahVerisi>("Assets/Silahlar/Kuzgun/kuzgun_verisi.asset");
#else
            GameObject np = null, kp = null;
#endif
            ninja = Object.Instantiate(np, Vector3.zero, Quaternion.identity, kok.transform);
            ef = ninja.GetComponent<AtisEfektleri>();
            kurt = Object.Instantiate(kp, new Vector3(3f, 0, 10.5f), Quaternion.Euler(0, 180, 0), kok.transform);
            kurt.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (int i = 0; i < 20; i++) yield return null;
            Physics.SyncTransforms();
        }

        [TearDown] public void Temizle() { Object.DestroyImmediate(kok); foreach (var g in Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsSortMode.None)) Object.DestroyImmediate(g.gameObject); Time.captureDeltaTime = 0; }

        IsabetSonucu At(Vector3 kaynak, Vector3 yon) { Physics.SyncTransforms(); IsabetCozucu.Vur(kaynak, yon, veri, out var s); ef.Goster(s, kaynak, yon); return s; }

        [UnityTest] public IEnumerator Duvara_AlevIzDelik_KisaSurer()
        {
            Assert.IsNotNull(ef, "ninjada AtisEfektleri");
            var s = At(new Vector3(-3f, 1.5f, 0f), Vector3.forward);
            Assert.IsTrue(s.Carpti); Assert.IsFalse(s.Isabet);
            Assert.AreEqual(EfektTuru.Kivilcim, ef.SonTur);
            Assert.IsTrue(ef.AlevIsigi.enabled, "namlu ışığı yandı"); Assert.IsTrue(ef.Iz.enabled, "mermi izi");
            Assert.Less(Vector3.Distance(ef.Iz.GetPosition(1), s.Nokta), 1e-3f, "iz duvarda biter");
            Assert.AreEqual(1, ef.DelikSayisi, "mermi deliği");
            yield return null;
            Assert.Greater(ef.AlevPS.particleCount, 0, "alev parçacığı"); Assert.Greater(ef.KivilcimPS.particleCount, 0, "kıvılcım");
            yield return new WaitForSeconds(0.12f);
            Assert.IsFalse(ef.AlevIsigi.enabled, "ışık söndü"); Assert.IsFalse(ef.Iz.enabled, "iz kayboldu");
        }

        [UnityTest] public IEnumerator Kurda_Kan_ArkadakiDuvaraLeke()
        {
            var an = kurt.GetComponentInChildren<Animator>();
            var g = an.GetBoneTransform(HumanBodyBones.Chest).position;
            var kaynak = new Vector3(g.x, g.y, 2f);
            var s = At(kaynak, (g - kaynak).normalized);
            Assert.IsTrue(s.Isabet, "kurt vuruldu");
            Assert.AreEqual(EfektTuru.Kan, ef.SonTur);
            Assert.AreEqual(1, ef.LekeSayisi, "arkadaki duvara kan lekesi");
            Assert.AreEqual(0, ef.DelikSayisi, "kurtta delik yok");
            yield return null;
            Assert.Greater(ef.KanPS.particleCount, 0, "kan parçacığı");
        }

        [UnityTest] public IEnumerator CokAtis_IzlerSinirli()
        {
            for (int i = 0; i < 40; i++) At(new Vector3(-6f + i * 0.1f, 1.5f, 0f), Vector3.forward);
            yield return null;
            Assert.LessOrEqual(ef.IzSayisi, ef.EnCokIz);
            Assert.LessOrEqual(Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsSortMode.None).Length, ef.EnCokIz);
        }
    }
}
