// Katana prefabı (kök = tutuş noktası, ileri = ağız), ninjada el / sırt / bel yuvaları, silah seçici,
// animatörde KatanaUst katmanı (Sword_Idle).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Oyun.Testler
{
    public class KatanaKurulumTestleri
    {
        [Test] public void Prefab_TutusNoktasiVeAgiz()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Silahlar/Katana/Katana.prefab");
            Assert.IsNotNull(p);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            try
            {
                var r = g.GetComponentsInChildren<MeshRenderer>(); Assert.IsNotEmpty(r);
                Assert.IsNotNull(r[0].sharedMaterial.GetTexture("_BaseMap"));
                var b = r[0].bounds;
                Assert.Greater(b.max.z, 0.8f, "ağız kökün önünde (+Z) ~0,9 m");
                Assert.Less(b.min.z, -0.1f, "kabzanın ucu kökün arkasında");
                Assert.Less(Mathf.Max(b.size.x, b.size.y), 0.2f, "ince (yan / dik)");
            }
            finally { Object.DestroyImmediate(g); }
        }

        [Test] public void Ninja_YuvalarSeciciKatman()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            Assert.IsNotNull(p.GetComponent<Oyun.Silah.SilahSecici>(), "silah seçici");
            var an = p.GetComponentInChildren<Animator>();
            var t = p.GetComponentsInChildren<Transform>(true);
            foreach (var ad in new[] { "Katana_El", "Katana_Sirt", "Tabanca_Bel" }) Assert.IsTrue(t.Any(x => x.name == ad), ad + " yuvası");
            Assert.AreEqual(1, t.Count(x => x.name == "Katana"), "tek katana örneği");
            var ac = (AnimatorController)an.runtimeAnimatorController;
            var k = ac.layers.FirstOrDefault(l => l.name == "KatanaUst");
            Assert.IsNotNull(k, "KatanaUst katmanı");
            Assert.IsTrue(k.stateMachine.states.Any(s => s.state.name == "KatanaTutus" && s.state.motion != null && s.state.motion.name == "Sword_Idle"));
        }

        // Yeni alan kalıba yazılmazsa Unity içe aktarma önbelleğindeki eski varsayılanı kullanır;
        // bu yüzden değer kalıpta açıkça 0 olmalı.
        // Denetleyicide çok durum var →
        // her durumun klibi olmalı (bilerek boş "Bos" hariç); ninja kalıbında kayıp betik olmamalı.
        [Test] public void Denetleyici_TumDurumlarinKlibiVar()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Karakterler/Ortak/insan_hareket.controller");
            var bos = new System.Collections.Generic.List<string>();
            foreach (var l in ac.layers)
                foreach (var s in l.stateMachine.states)
                    if (s.state.motion == null && s.state.name != "Bos") bos.Add(l.name + "/" + s.state.name);
            Assert.IsEmpty(bos, "klipsiz durumlar: " + string.Join(", ", bos));
        }

        // İsabette kılıç takılır: vuruş durumlarının hızı VurusHizi ile durur; Bos / Dinlen etkilenmez.
        [Test] public void Duraksama_VurusDurumlariVurusHizineBagli()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Karakterler/Ortak/insan_hareket.controller");
            AnimatorControllerParameter p = null; foreach (var x in ac.parameters) if (x.name == "VurusHizi") p = x;
            Assert.IsNotNull(p, "VurusHizi parametresi"); Assert.AreEqual(1f, p.defaultFloat, 1e-6f, "varsayılan 1 (durmaz)");
            int n = 0;
            foreach (var l in ac.layers)
                if (l.name == "KatanaVurus" || l.name == "KatanaVurusUst")
                    foreach (var s in l.stateMachine.states)
                    {
                        bool vurus = s.state.name != "Bos" && s.state.name != "Dinlen";
                        Assert.AreEqual(vurus, s.state.speedParameterActive, l.name + "/" + s.state.name);
                        if (vurus) { Assert.AreEqual("VurusHizi", s.state.speedParameter); n++; }
                    }
            Assert.GreaterOrEqual(n, 8, "iki katmanda dörder vuruş");
        }

        [Test] public void Duraksama_KaliptaAcikYazili()
        {
            string t = System.IO.File.ReadAllText("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            StringAssert.Contains("Duraksama: 0.055", t); StringAssert.Contains("DuraksamaAgir: 0.1", t);
        }

        [Test] public void Kalip_KayipBetikYok()
        {
            var np = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            int kayip = 0; foreach (var t in np.GetComponentsInChildren<Transform>(true)) kayip += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            Assert.AreEqual(0, kayip, "ninja kalıbında kayıp betik");
        }

        [Test] public void Kalip_HareketliGovdeKatilimi_Kapali()
        {
            var np = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            Assert.AreEqual(0f, np.GetComponent<Oyun.Silah.KatanaKullanimi>().HareketliGovdeKatilimi, 1e-6f);
            StringAssert.Contains("HareketliGovdeKatilimi: 0", System.IO.File.ReadAllText("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab"), "kalıp dosyasında açık değer");
        }
    }
}
