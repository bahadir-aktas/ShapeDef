// Boksör tavuk (hızlı düşman) prefabı: boy 0,8 m, can az (150), oyuncuyu kovalar (üsse gitmez),
// koşu hızı 5,5 m/s ve koşu animasyonunun ayak hızı bu hıza eşit (ayak kaymaz), isabet bölgeleri var.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Dusman;
using Oyun.Savas;

namespace Oyun.Testler
{
    public class TavukTestleri
    {
        const string Prefab = "Assets/Karakterler/BoksorTavuk/Tavuk_Dusman.prefab";
        static GameObject P() { var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab); Assert.IsNotNull(p, "prefab yok"); return p; }

        [Test] public void Prefab_CanBedenVeri()
        {
            var p = P();
            var s = p.GetComponent<Saglik>();
            Assert.AreEqual(150f, s.EnCok, "canı az (kurt 400)"); Assert.AreEqual("tavuk", s.Tur);
            var b = p.GetComponent<KurtBedeni>();
            Assert.IsFalse(b.UsseGider, "hızlı tür oyuncuyu kovalar");
            Assert.AreEqual("Assets/Karakterler/BoksorTavuk/tavuk_davranis.asset", AssetDatabase.GetAssetPath(b.Veri));
            var d = b.Veri.Degerler;
            CollectionAssert.IsEmpty(d.Dogrula());
            Assert.AreEqual(5.5f, d.YaklasmaHizi, 0.01f, "hız 5–6");
            Assert.Less(d.Hasar, 12f, "kurttan az vurur");
            Assert.That(d.SaldiriSuresi, Is.InRange(0.3f, 1.5f), "yumruk klibinden ölçülü");
            Assert.IsNotEmpty(p.GetComponentsInChildren<IsabetBolgesi>(true), "isabet bölgeleri");
            Assert.IsNull(p.GetComponent<UnityEngine.AI.NavMeshAgent>());
        }

        [Test] public void Boy_SekizDesimetre()
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(P());
            try
            {
                var r = p.GetComponentsInChildren<SkinnedMeshRenderer>();
                var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
                Assert.That(b.size.y, Is.InRange(0.72f, 0.9f), "boy 0,8 (T-poz kollar dahil)");
            }
            finally { Object.DestroyImmediate(p); }
        }

        [Test] public void Avatar_ModelBoyunda()   // içe alıcı eski boydaki iskeleti saklamasın
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(P());
            try
            {
                var an = p.GetComponentInChildren<Animator>();
                Assert.IsTrue(an.isHuman, "Humanoid");
                float kalca = an.GetBoneTransform(HumanBodyBones.Hips).position.y - p.transform.position.y;
                Assert.That(kalca, Is.InRange(0.2f, 0.27f), "0,8 m tavukta kalça ~0,24");
                var imp = (ModelImporter)AssetImporter.GetAtPath("Assets/Karakterler/BoksorTavuk/boksor_tavuk.fbx");
                var h = imp.humanDescription.skeleton.FirstOrDefault(x => x.name == "Hips");
                Assert.That(Mathf.Abs(h.position.z) + Mathf.Abs(h.position.y), Is.InRange(0.2f, 0.27f), "içe alıcının iskelet kaydı da 0,8 m boyda");
            }
            finally { Object.DestroyImmediate(p); }
        }

        [Test] public void Kosu_AyakHiziHizaEsit()
        {
            var p = P();
            var ac = (AnimatorController)p.GetComponentInChildren<Animator>().runtimeAnimatorController;
            Assert.IsNotNull(ac);
            var bt = ac.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Hareket").motion as BlendTree;
            Assert.IsNotNull(bt, "Hareket karışımı");
            var kosu = bt.children.Last();
            Assert.AreEqual(5.5f, kosu.threshold, 0.01f, "koşu eşiği = koşu hızı");
            float ayak = p.GetComponent<KurtBedeni>().Veri.Degerler.KosuKlipHizi;   // kurulumda ölçülür (klip 1× hızında)
            Assert.Greater(ayak, 0.3f, "ölçüm yapıldı");
            Assert.AreEqual(5.5f, ayak * kosu.timeScale, 0.2f, "klip hızı × zaman ölçeği = 5,5 m/s (ayak kaymaz)");
        }
    }
}
