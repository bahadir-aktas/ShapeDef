// Tabanca tutuşu (IK).
// Ninja prefab'ında NisanIK + tutuş profili + kalibrasyon; ölçüm (prefab'ın kendi ayarlarıyla, tek katmanlı denetleyici):
//  A İkizkenar nişan: gez-arpacık göz çizgisinde (±3 cm), sağ gözün önünde (±3 cm), IK hatası < 1 cm, sağ dirsek 150–170°, sol el kabzada (< 2 cm),
//  namlu bakış yönünde (< 2°) — dururken, 25° yukarı/aşağı, yürürken. Yüksek hazır: silah gözün 25–40 cm altında, dirsek 80–110°, namlu yatay.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class TutusProfiliTestleri
    {
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";
        const string Profil = "Assets/Karakterler/Ninja/ninja_tutus.asset";
        const string Q = "Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx";
        const string Yuru = "Assets/Animasyonlar/Mixamo/Tabanca/121_tabanca_yuru_ileri.fbx";
        static AnimationClip Klip(string yol, string ad = null) =>
            AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().First(x => ad == null ? !x.name.StartsWith("__preview__") : x.name == ad);

        [Test] public void Prefab_NisanIK_ProfilVeKalibrasyon()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Ninja);
            var ik = p.GetComponentInChildren<NisanIK>();
            Assert.IsNotNull(ik, "NisanIK yok");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<TutusProfili>(Profil), ik.Profil, "ninja tutuş profili");
            Assert.IsTrue(ik.Kalibre, "kurulumda kalibre edilmeli (goal ↔ kemik farkı)");
            Assert.IsNotNull(ik.Silah); Assert.IsNotNull(ik.NisanNoktasi); Assert.IsNotNull(ik.SolElHedefi);
            Assert.AreEqual(TutusModu.Kapali, ik.Mod, "prefab'da kapalı başlar (oyunda SilahKullanimi açar)");
            Assert.AreEqual(AnimatorCullingMode.AlwaysAnimate, ik.GetComponent<Animator>().cullingMode, "oyuncu karakteri her zaman canlanır (görünmez sayılınca IK atlanır)");
        }

        struct Olcum { public float gozY, yan, eris, yonH, dirR, sol; }

        static Olcum Olc(TutusModu mod, AnimationClip c, float hiz, float egim, bool yuruyor)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ninja));
            var ac = AnimatorController.CreateAnimatorControllerAtPath("Assets/_test_tutus.controller");
            try
            {
                var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var ls = ac.layers; ls[0].iKPass = true; ac.layers = ls;
                var st = ac.layers[0].stateMachine.AddState("k"); st.motion = c; st.speed = hiz;
                an.runtimeAnimatorController = ac;
                var ik = an.GetComponent<NisanIK>();
                var tutus = an.GetComponent<SilahTutus>(); if (tutus != null) tutus.Agirlik = 0f;
                var k = go.transform;
                var bak = Quaternion.AngleAxis(-egim, k.right) * k.forward;
                int n = yuruyor ? 12 : 1; var o = new Olcum();
                for (int i = 0; i < n; i++)
                {
                    float t = yuruyor ? c.length / hiz * i / n : 0.5f;
                    ik.Mod = TutusModu.Kapali;
                    an.Rebind(); an.Update(0f); an.Update(t); an.Update(0f);
                    ik.Mod = mod; ik.HedefNokta = null; ik.BakisYonu = bak; an.Update(0f);
                    var g = ik.GozNoktasi;
                    var v = ik.NisanNoktasi.position - g; var dik = v - Vector3.Dot(v, bak) * bak;
                    var yukari = Vector3.ProjectOnPlane(k.up, bak).normalized; var sag = Vector3.Cross(yukari, bak).normalized;
                    o.gozY += Vector3.Dot(dik, yukari) * 100f / n; o.yan += Vector3.Dot(dik, sag) * 100f / n;
                    o.eris += Vector3.Distance(ik.NisanNoktasi.position, ik.HedefNisan) * 100f / n;
                    var hy = mod == TutusModu.YuksekHazir ? Vector3.ProjectOnPlane(bak, k.up).normalized : bak;
                    o.yonH += Vector3.Angle(ik.Silah.forward, hy) / n;
                    var om = an.GetBoneTransform(HumanBodyBones.RightUpperArm).position; var di = an.GetBoneTransform(HumanBodyBones.RightLowerArm).position; var bi = an.GetBoneTransform(HumanBodyBones.RightHand).position;
                    o.dirR += Vector3.Angle(om - di, bi - di) / n;
                    o.sol += Vector3.Distance(an.GetBoneTransform(HumanBodyBones.LeftHand).position, ik.SolElHedefi.position) * 100f / n;
                }
                return o;
            }
            finally { Object.DestroyImmediate(go); AssetDatabase.DeleteAsset("Assets/_test_tutus.controller"); }
        }

        [TestCase(0f, false)] [TestCase(25f, false)] [TestCase(-25f, false)] [TestCase(0f, true)]
        public void Nisan_Ikizkenar_GozCizgisinde(float egim, bool yuruyor)
        {
            var o = yuruyor ? Olc(TutusModu.Nisan, Klip(Yuru), 0.65f, egim, true) : Olc(TutusModu.Nisan, Klip(Q, "Pistol_Idle_Loop"), 1f, egim, false);
            string s = $"göz {o.gozY:F1} cm, yan {o.yan:F1} cm, IK {o.eris:F1} cm, namlu {o.yonH:F1}°, dirsek {o.dirR:F0}°, sol el {o.sol:F1} cm";
            Assert.AreEqual(0f, o.gozY, 3f, "gez-arpacık göz çizgisinde — " + s);
            Assert.AreEqual(0f, o.yan, 3f, "sağ gözün önünde — " + s);
            Assert.Less(o.eris, 1f, "IK hedefe ulaşır — " + s);
            Assert.Less(o.yonH, 2f, "namlu bakış yönünde — " + s);
            Assert.That(o.dirR, Is.InRange(150f, 170f), "sağ dirsek hafif bükük — " + s);
            Assert.Less(o.sol, 2f, "sol el kabzada — " + s);
        }

        [TestCase(false)] [TestCase(true)]
        public void YuksekHazir_GogusOnunde(bool yuruyor)
        {
            var o = yuruyor ? Olc(TutusModu.YuksekHazir, Klip(Yuru), 0.65f, 0f, true) : Olc(TutusModu.YuksekHazir, Klip(Q, "Pistol_Idle_Loop"), 1f, 0f, false);
            string s = $"göz {o.gozY:F1} cm, IK {o.eris:F1} cm, namlu {o.yonH:F1}°, dirsek {o.dirR:F0}°, sol el {o.sol:F1} cm";
            Assert.That(-o.gozY, Is.InRange(25f, 40f), "silah göğüs önünde (gözün altında) — " + s);
            Assert.Less(o.eris, 1f, "IK hedefe ulaşır — " + s);
            Assert.Less(o.yonH, 2f, "namlu ileri, yatay — " + s);
            Assert.That(o.dirR, Is.InRange(80f, 110f), "dirsek bükük — " + s);
            Assert.Less(o.sol, 2f, "sol el kabzada — " + s);
        }
    }
}
