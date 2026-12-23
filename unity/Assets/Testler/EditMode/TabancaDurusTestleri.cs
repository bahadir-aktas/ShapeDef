// Tabanca duruşu: silah indirilmiş ve göğüs önünde, yürürken / yana yürürken
// karşıya bakar.
// Ölçütler: indirilmiş duruşta tabanca hedef kadar alçalır (±2 cm), namlu ileri (yaw), düz (eğim < 4°), dik (yuvarlanma < 6°);
// sol el IK hedefi tabancanın üstünde; tutuş yumruk merkezinde.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class TabancaDurusTestleri
    {
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";
        const string Klasor = "Assets/Silahlar/Kuzgun/Animasyon/";
        const string Q = "Assets/Animasyonlar/Quaternius/UAL1_Standard.fbx";

        static (Vector3 kabza, Vector3 ileri, Vector3 ust, Vector3 solEl, Vector3 solHedef) Olc(AnimationClip c, float t)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ninja));
            var ac = AnimatorController.CreateAnimatorControllerAtPath("Assets/_test_durus.controller");
            try
            {
                var an = go.GetComponentInChildren<Animator>();
                ac.layers[0].stateMachine.AddState("k").motion = c;
                var ls = ac.layers; ls[0].iKPass = true; ac.layers = ls;
                an.runtimeAnimatorController = ac; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                an.Rebind(); an.Update(0f); an.Update(t);
                var soket = an.GetBoneTransform(HumanBodyBones.RightHand).Find("Silah_Soketi");
                var silah = soket.GetChild(0);
                var st = an.GetComponent<SilahTutus>();
                var k = go.transform;   // yönler karakter ekseninde (go silinmeden önce)
                return (silah.position, k.InverseTransformDirection(silah.forward), k.InverseTransformDirection(silah.up),
                        an.GetBoneTransform(HumanBodyBones.LeftHand).position, st != null && st.SolElHedefi != null ? st.SolElHedefi.position : Vector3.zero);
            }
            finally { Object.DestroyImmediate(go); AssetDatabase.DeleteAsset("Assets/_test_durus.controller"); }
        }

        static AnimationClip Klip(string yol, string ad = null) =>
            AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().First(x => ad == null ? !x.name.StartsWith("__preview__") : x.name == ad);

        [Test]
        public void Ninja_SolElHedefi_SilahTutusBileseni()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Ninja);
            var st = p.GetComponentInChildren<SilahTutus>();
            Assert.IsNotNull(st, "SilahTutus yok (sol el IK)");
            Assert.IsNotNull(st.SolElHedefi, "SolEl_Hedefi atanmamış");
            Assert.AreEqual("Silah_Soketi", st.SolElHedefi.parent.name, "sol el hedefi tabancayla birlikte hareket etmeli");
        }

        [TestCase("tabanca_durma_indir10", 0.10f)]
        public void Indirilmis_Durus_AlcakDuzIleri(string ad, float hedef)
        {
            var asil = Olc(Klip(Q, "Pistol_Idle_Loop"), 0.5f);
            var yeni = Olc(Klip(Klasor + ad + ".anim"), 0.5f);
            Assert.AreEqual(hedef, asil.kabza.y - yeni.kabza.y, 0.02f, "alçalma (m)");
            var f = yeni.ileri;
            Assert.Less(Mathf.Abs(Mathf.Asin(f.y) * Mathf.Rad2Deg), 4f, "namlu eğimi (düz)");
            Assert.Less(Mathf.Abs(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg), 8f, "namlu yönü (karşıya)");
            var u = yeni.ust;
            Assert.Less(Vector3.Angle(Vector3.ProjectOnPlane(u, f), Vector3.up), 6f, "tabanca dik (yana yatmıyor)");
            Assert.Less(Vector3.Distance(yeni.solEl, yeni.solHedef), 0.03f, "sol el tabancanın üstünde (IK)");
        }

        [Test]
        public void Indirilmis_Ates_Var_VeAlcak()
        {
            var asil = Olc(Klip(Q, "Pistol_Shoot"), 0f);
            var yeni = Olc(Klip(Klasor + "tabanca_ates_indir10.anim"), 0f);
            Assert.AreEqual(0.10f, asil.kabza.y - yeni.kabza.y, 0.03f, "ateşte de alçak");
        }

        // Yürürken namlu düz ve KOLLA birlikte — bilek bükümü duruştaki doğal değerde
        [Test]
        public void Yurume_NamluDuz_BilekDogal()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ninja));
            var ac = AnimatorController.CreateAnimatorControllerAtPath("Assets/_test_yuru.controller");
            var maske = new AvatarMask();
            foreach (AvatarMaskBodyPart b in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
                if (b != AvatarMaskBodyPart.LastBodyPart)
                    maske.SetHumanoidBodyPartActive(b, b == AvatarMaskBodyPart.Head || b == AvatarMaskBodyPart.LeftArm || b == AvatarMaskBodyPart.RightArm
                        || b == AvatarMaskBodyPart.LeftFingers || b == AvatarMaskBodyPart.RightFingers || b == AvatarMaskBodyPart.LeftHandIK || b == AvatarMaskBodyPart.RightHandIK);
            AssetDatabase.CreateAsset(maske, "Assets/_test_yuru.mask");
            try
            {
                var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var alt = Klip("Assets/Animasyonlar/Mixamo/Tabanca/121_tabanca_yuru_ileri.fbx");
                var ls = ac.layers; ls[0].iKPass = true; ac.layers = ls;
                var s0 = ac.layers[0].stateMachine.AddState("k"); s0.motion = alt; s0.speed = 0.65f;
                ac.AddLayer("ust"); var l2 = ac.layers; l2[1].avatarMask = maske; l2[1].defaultWeight = 1f; l2[1].iKPass = true; ac.layers = l2;
                ac.layers[1].stateMachine.AddState("u").motion = Klip(Klasor + "tabanca_yuru_kol.anim");
                an.runtimeAnimatorController = ac;
                var silah = an.GetBoneTransform(HumanBodyBones.RightHand).Find("Silah_Soketi").GetChild(0);
                float onkol = 0, namlu = 0; int n = 24;
                for (int k = 0; k < n; k++)
                {
                    an.Rebind(); an.Update(0f); an.Update(alt.length / 0.65f * k / n);
                    var kk = go.transform;
                    var d = kk.InverseTransformDirection((an.GetBoneTransform(HumanBodyBones.RightHand).position - an.GetBoneTransform(HumanBodyBones.RightLowerArm).position).normalized);
                    onkol += Mathf.Asin(d.y) * Mathf.Rad2Deg / n;
                    namlu += Mathf.Asin(kk.InverseTransformDirection(silah.forward).y) * Mathf.Rad2Deg / n;
                }
                Assert.AreEqual(0f, namlu, 3f, "yürürken namlu düz (ortalama)");
                Assert.AreEqual(-8.5f, namlu - onkol, 3f, "bilek bükümü duruştaki doğal değerde (BilekOlc: −8,5°)");
            }
            finally
            {
                Object.DestroyImmediate(go);
                AssetDatabase.DeleteAsset("Assets/_test_yuru.controller"); AssetDatabase.DeleteAsset("Assets/_test_yuru.mask");
            }
        }

        // Nişanda yürürken namlu yukarı kalkmasın (düzeltmesiz ~20° kalkıyor): nişan/ateş klipleri
        // yürüyüşün gövdesine göre düzeltilir (tabanca_yuru_kol ile aynı omuz düzeltmesi): namlu dururkenkiyle aynı (±3°).
        static float NamluOrt(AnimationClip alt, float altHiz, AnimationClip ust)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ninja));
            var ac = AnimatorController.CreateAnimatorControllerAtPath("Assets/_test_ny.controller");
            var maske = new AvatarMask();
            foreach (AvatarMaskBodyPart b in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
                if (b != AvatarMaskBodyPart.LastBodyPart)
                    maske.SetHumanoidBodyPartActive(b, b == AvatarMaskBodyPart.Head || b == AvatarMaskBodyPart.LeftArm || b == AvatarMaskBodyPart.RightArm
                        || b == AvatarMaskBodyPart.LeftFingers || b == AvatarMaskBodyPart.RightFingers || b == AvatarMaskBodyPart.LeftHandIK || b == AvatarMaskBodyPart.RightHandIK);
            AssetDatabase.CreateAsset(maske, "Assets/_test_ny.mask");
            try
            {
                var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var ls = ac.layers; ls[0].iKPass = true; ac.layers = ls;
                var s0 = ac.layers[0].stateMachine.AddState("k"); s0.motion = alt; s0.speed = altHiz;
                ac.AddLayer("ust"); var l2 = ac.layers; l2[1].avatarMask = maske; l2[1].defaultWeight = 1f; l2[1].iKPass = true; ac.layers = l2;
                ac.layers[1].stateMachine.AddState("u").motion = ust;
                an.runtimeAnimatorController = ac;
                var silah = an.GetBoneTransform(HumanBodyBones.RightHand).Find("Silah_Soketi").GetChild(0);
                float namlu = 0; int n = 24;
                for (int k = 0; k < n; k++)
                {
                    an.Rebind(); an.Update(0f); an.Update(alt.length / altHiz * k / n);
                    namlu += Mathf.Asin(go.transform.InverseTransformDirection(silah.forward).y) * Mathf.Rad2Deg / n;
                }
                return namlu;
            }
            finally
            {
                Object.DestroyImmediate(go);
                AssetDatabase.DeleteAsset("Assets/_test_ny.controller"); AssetDatabase.DeleteAsset("Assets/_test_ny.mask");
            }
        }

        [TestCase("Pistol_Aim_Neutral", "tabanca_nisan_notr_yuru")]
        [TestCase("Pistol_Aim_Down", "tabanca_nisan_asagi_yuru")]
        [TestCase("Pistol_Aim_Up", "tabanca_nisan_yukari_yuru")]
        [TestCase("Pistol_Shoot", "tabanca_ates_yuru")]
        public void NisanYurume_NamluDurustakiGibi(string qKlip, string yuruKlip)
        {
            var yk = AssetDatabase.LoadAssetAtPath<AnimationClip>(Klasor + yuruKlip + ".anim");
            Assert.IsNotNull(yk, "yürüme sürümü yok: " + yuruKlip);
            float dur = NamluOrt(Klip(Q, "Pistol_Idle_Loop"), 1f, Klip(Q, qKlip));
            float yur = NamluOrt(Klip("Assets/Animasyonlar/Mixamo/Tabanca/121_tabanca_yuru_ileri.fbx"), 0.65f, yk);
            Assert.AreEqual(dur, yur, 3f, $"{qKlip}: dururken {dur:F1}°, yürürken {yur:F1}°");
        }
    }
}
