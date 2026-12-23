// Yürüme animasyonu Humanoid üzerinden doğru oynuyor mu?
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Oyun.Testler
{
    public class NinjaYurumeTestleri
    {
        const string Fbx = "Assets/Karakterler/Ninja/ninja.fbx";
        const string Denetleyici = "Assets/Karakterler/Ninja/ninja_animator.controller";
        const string Sahne = "Assets/Sahneler/F6_ninja_test.unity";

        // Varsayılan yürüyüş hazır bir "Walk_N" klibi (gerçek hareket kaydı);
        // elle yapılmış test yürümesi ayrı durum "yurume_test" olarak kalır (deformasyon testi için).
        [Test]
        public void Denetleyici_VarsayilanDurum_StarterWalkN_TestYurumesiDeVar()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Denetleyici);
            Assert.IsNotNull(ac, "Animator denetleyicisi yok: " + Denetleyici);
            var sm = ac.layers[0].stateMachine;
            var durum = sm.defaultState;
            Assert.IsNotNull(durum, "Varsayılan durum yok");
            Assert.IsNotNull(durum.motion, "Durumda klip yok");
            Assert.AreEqual("yurume", durum.name);
            StringAssert.Contains("Walk_N", durum.motion.name);
            StringAssert.Contains("Starter Assets", AssetDatabase.GetAssetPath(durum.motion));
            var test = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "yurume_test");
            Assert.IsNotNull(test, "yurume_test durumu yok");
            StringAssert.Contains("yurume_test", test.motion.name);
        }

        [Test]
        public void Sahne_NinjaDenetleyiciyleBagli_KokHareketiKapali()
        {
            EditorSceneManager.OpenScene(Sahne);
            var ninja = GameObject.Find("Ninja");
            Assert.IsNotNull(ninja, "Sahnede Ninja yok");
            var a = ninja.GetComponent<Animator>();
            Assert.IsNotNull(a);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Denetleyici), a.runtimeAnimatorController);
            Assert.IsNotNull(a.avatar);
            Assert.IsFalse(a.applyRootMotion, "Kök hareketi kapalı olmalı (ilerlemeyi kod verecek)");
            Assert.IsNotNull(ninja.GetComponent<Oyun.Karakter.AdimOlaylari>(), "Adım olaylarını karşılayan betik yok (Walk_N OnFootstep gönderir)");
        }

        [Test]
        public void Yurume_AyaklarSirayla_GovdeYerinde_AyakZemindenGecmiyor()
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
            try
            {
                var a = go.GetComponent<Animator>();
                a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Denetleyici);
                Assert.IsNotNull(a.runtimeAnimatorController, "Denetleyici yok");
                a.applyRootMotion = false;
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                go.AddComponent<Oyun.Karakter.AdimOlaylari>();   // sahnedeki Ninja ile aynı (OnFootstep karşılanır)
                var klip = ((AnimatorController)a.runtimeAnimatorController).layers[0].stateMachine.defaultState.motion as AnimationClip;
                Assert.IsNotNull(klip);
                var sol = new List<float>(); var sag = new List<float>(); var kalca = new List<Vector3>(); var ayakY = new List<float>();
                for (int k = 0; k < 24; k++)
                {
                    a.Rebind();
                    a.Update(0f);
                    a.Update(k / 24f * klip.length);   // klibin kendi süresi boyunca 24 örnek
                    var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                    var rf = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    sol.Add(lf.z); sag.Add(rf.z);
                    ayakY.Add(Mathf.Min(lf.y, rf.y));
                    kalca.Add(a.GetBoneTransform(HumanBodyBones.Hips).position);
                }
                float genlik = sol.Max() - sol.Min();
                Assert.Greater(genlik, 0.15f, "Sol ayak ileri-geri yeterince gitmiyor (animasyon oynamıyor olabilir)");
                Assert.Less(Korelasyon(sol, sag), -0.5f, "Ayaklar sırayla gitmiyor");
                float kayma = kalca.Max(p => new Vector2(p.x - kalca[0].x, p.z - kalca[0].z).magnitude);
                Assert.Less(kayma, 0.05f, "Gövde yerinde durmuyor");
                Assert.Greater(ayakY.Min(), 0.02f, "Ayak bileği zemine gömülüyor");
                Debug.Log($"YURUME_OLCUM genlik={genlik:F3} korelasyon={Korelasyon(sol, sag):F2} kalca_kayma={kayma:F3} ayak_bilegi_min_y={ayakY.Min():F3}");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static float Korelasyon(List<float> x, List<float> y)
        {
            float mx = x.Average(), my = y.Average();
            float sxy = 0, sx = 0, sy = 0;
            for (int i = 0; i < x.Count; i++) { sxy += (x[i] - mx) * (y[i] - my); sx += (x[i] - mx) * (x[i] - mx); sy += (y[i] - my) * (y[i] - my); }
            return sxy / Mathf.Sqrt(sx * sy + 1e-9f);
        }
    }
}
