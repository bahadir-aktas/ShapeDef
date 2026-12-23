// Kurt_Dusman prefabında beden + davranış verisi; saldırı süresi klipten ölçülü, ~2,5 sn'de bir vuruş.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Oyun.Dusman;

namespace Oyun.Testler
{
    public class KurtBedeniTestleri
    {
        [Test] public void Prefab_BedenVeVeri()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
            var b = p.GetComponent<KurtBedeni>();
            Assert.IsNotNull(b, "KurtBedeni yok");
            Assert.IsNotNull(b.Veri, "davranış verisi bağlı değil");
            Assert.AreEqual("Assets/Karakterler/TemelKurt/temel_kurt_davranis.asset", AssetDatabase.GetAssetPath(b.Veri));
            var d = b.Veri.Degerler;
            CollectionAssert.IsEmpty(d.Dogrula());
            Assert.AreEqual(12f, d.Hasar, "kurt vuruşu hasarı");
            Assert.That(d.SaldiriSuresi, Is.InRange(0.7f, 2.0f), "pençe klibinden ölçülü");
            Assert.AreEqual(2.5f, d.SaldiriSuresi + d.ToparlanmaSuresi, 0.02f, "~2,5 sn'de bir vuruş");
            Assert.IsNull(p.GetComponent<UnityEngine.AI.NavMeshAgent>(), "ajan oyunda, NavMesh varsa eklenir (sabit deneme hedefleri kıpırdamasın)");
        }
    }
}
