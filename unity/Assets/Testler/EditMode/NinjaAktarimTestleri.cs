// Ninja Unity'ye doğru girdi mi (Humanoid, ölçü, yön, malzeme, dokular).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Oyun.Testler
{
    public class NinjaAktarimTestleri
    {
        const string Klasor = "Assets/Karakterler/Ninja/";
        const string Fbx = Klasor + "ninja.fbx";
        const string Malzeme = Klasor + "ninja_mat.mat";

        static GameObject Model()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Assert.IsNotNull(go, "FBX yok: " + Fbx);
            return go;
        }

        [Test]
        public void Rig_Humanoid_AvatarGecerli()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            Assert.IsNotNull(imp, "ModelImporter yok");
            Assert.AreEqual(ModelImporterAnimationType.Human, imp.animationType);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            Assert.IsNotNull(avatar, "Avatar oluşmamış");
            Assert.IsTrue(avatar.isValid, "Avatar geçersiz");
            Assert.IsTrue(avatar.isHuman, "Avatar insan değil");
        }

        [Test]
        public void Humanoid_ZorunluKemiklerEslesmis()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            var eslesen = imp.humanDescription.human.Select(h => h.humanName).ToList();
            foreach (var k in HumanTrait.BoneName.Where((ad, i) => HumanTrait.RequiredBone(i)))
                Assert.Contains(k, eslesen, "Eşleşmeyen zorunlu kemik: " + k);
        }

        [Test]
        public void Boy_180_AyakZeminde()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr, "SkinnedMeshRenderer yok");
                var m = new Mesh();
                smr.BakeMesh(m, true);
                var b = m.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
                float alt = b.Min(v => v.y), ust = b.Max(v => v.y);
                Assert.AreEqual(1.80f, ust - alt, 0.02f, "Boy");
                Assert.AreEqual(0f, alt, 0.02f, "Ayak zemini");
                Object.DestroyImmediate(m);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Yon_IleriArtiZ()
        {
            var go = (GameObject)Object.Instantiate(Model());
            try
            {
                var anim = go.GetComponent<Animator>();
                Assert.IsNotNull(anim, "Animator yok");
                var ayak = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                var parmak = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                Assert.IsNotNull(parmak, "Ayak parmağı kemiği eşleşmemiş");
                Assert.Greater(parmak.position.z, ayak.position.z, "Karakter +Z'ye bakmıyor");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Yurume_KlibiDongulu()
        {
            var klip = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__") && c.name.Contains("yurume"));
            Assert.IsNotNull(klip, "Yürüme klibi yok");
            Assert.IsTrue(klip.isLooping, "Döngü kapalı");
            Assert.IsTrue(klip.isHumanMotion, "Humanoid klip değil");
            Assert.AreEqual(1f, klip.length, 0.05f, "Süre ~1 sn olmalı");
        }

        [Test]
        public void Malzeme_URPLit_DokularBagli_CiftYuzlu()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Malzeme);
            Assert.IsNotNull(mat, "Malzeme yok: " + Malzeme);
            Assert.AreEqual("Universal Render Pipeline/Lit", mat.shader.name);
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), "Renk dokusu yok");
            Assert.IsNotNull(mat.GetTexture("_BumpMap"), "Normal dokusu yok");
            Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), "Metal-parlaklık dokusu yok");
            Assert.AreEqual(0f, mat.GetFloat("_Cull"), "Çift yüzlü değil (Render Face = Both olmalı)");
            Assert.AreEqual(0f, mat.GetFloat("_SmoothnessTextureChannel"), "Parlaklık metal dokusunun alfasından okunmalı");
            Assert.IsTrue(mat.IsKeywordEnabled("_NORMALMAP"));
            Assert.IsTrue(mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));

            var r = Model().GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual(mat, r.sharedMaterial, "Modelde bu malzeme kullanılmıyor");
        }

        [Test]
        public void Dokular_TurVeRenkUzayi()
        {
            var renk = (TextureImporter)AssetImporter.GetAtPath(Klasor + "ninja_renk.png");
            var normal = (TextureImporter)AssetImporter.GetAtPath(Klasor + "ninja_normal.png");
            var metal = (TextureImporter)AssetImporter.GetAtPath(Klasor + "ninja_metal_parlaklik.png");
            Assert.IsNotNull(renk); Assert.IsNotNull(normal); Assert.IsNotNull(metal);
            Assert.IsTrue(renk.sRGBTexture, "Renk sRGB olmalı");
            Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType);
            Assert.IsFalse(metal.sRGBTexture, "Metal-parlaklık doğrusal (sRGB kapalı) olmalı");
            Assert.AreEqual(TextureImporterAlphaSource.FromInput, metal.alphaSource);
        }

        // karakter dokuları oyunda 2K, parlaklık çarpanı 1.0 (aslına uygun)
        [Test]
        public void Karar_Dokular2K_Parlaklik1()
        {
            foreach (var d in new[] { "ninja_renk.png", "ninja_normal.png", "ninja_metal_parlaklik.png" })
                Assert.AreEqual(2048, ((TextureImporter)AssetImporter.GetAtPath(Klasor + d)).maxTextureSize, d);
            Assert.AreEqual(1f, AssetDatabase.LoadAssetAtPath<Material>(Malzeme).GetFloat("_Smoothness"), 0.001f);
        }
    }
}
