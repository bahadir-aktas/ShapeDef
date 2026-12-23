// Ortak hareket animatörü + ninja oyuncu prefab'ı (dosya düzeyi).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class A2cAnimasyonTestleri
    {
        public const string Denetleyici = "Assets/Karakterler/Ortak/insan_hareket.controller";
        public const string Prefab = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";
        public const string Ayar = "Assets/Karakterler/Ninja/ninja_hareket.asset";

        static AnimatorController AC()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Denetleyici);
            Assert.IsNotNull(ac, "Denetleyici yok: " + Denetleyici);
            return ac;
        }

        [Test]
        public void Parametreler()
        {
            var p = AC().parameters.ToDictionary(x => x.name, x => x.type);
            Assert.AreEqual(AnimatorControllerParameterType.Float, p["Hiz"]);
            Assert.AreEqual(AnimatorControllerParameterType.Bool, p["Yerde"]);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, p["Zipla"]);
        }

        [Test]
        public void Hareket_VarsayilanDurum_KarisimAgaci()
        {
            // Yön karışımının
            // ayrıntısı YonluKosuTestleri.Hareket_2BYonKarisimi_8YonVeDurma'da. Burada yalnız varsayılan durum + ağaç var mı.
            var sm = AC().layers[0].stateMachine;
            var h = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Hareket");
            Assert.IsNotNull(h, "Hareket durumu yok");
            Assert.AreEqual(h, sm.defaultState, "Varsayılan durum Hareket");
            Assert.IsNotNull(h.motion as BlendTree, "Hareket bir karışım ağacı olmalı");
        }

        [Test]
        public void Ziplama_Durumlari()
        {
            var adlar = AC().layers[0].stateMachine.states.Select(s => s.state.name).ToList();
            foreach (var a in new[] { "ZiplaBasla", "Havada", "Inis" }) Assert.Contains(a, adlar);
        }

        // inişten ve havadan doğrudan yeniden zıplamaya geçiş (ardı ardına zıplamada animasyon gecikmesin)
        [Test]
        public void Bhop_InistenVeHavadanZiplamaya()
        {
            var sm = AC().layers[0].stateMachine;
            AnimatorState S(string ad) => sm.states.Select(s => s.state).First(s => s.name == ad);
            foreach (var kaynak in new[] { "Inis", "Havada" })
                Assert.IsTrue(S(kaynak).transitions.Any(t => t.destinationState == S("ZiplaBasla")
                    && t.conditions.Any(c => c.parameter == "Zipla")), kaynak + " → ZiplaBasla (Zipla) geçişi yok");
        }

        // Ayar DOSYASI koddaki varsayılanın önüne geçer: kodda değiştirilen bir değer
        // dosya eskiyse oyunda hiç devreye girmez. Dosyadaki değerler beklenenle aynı olmalı.
        [Test]
        public void NinjaAyari_BeklenenDegerler()
        {
            var a = AssetDatabase.LoadAssetAtPath<HareketAyari>(Ayar).Degerler;
            Assert.AreEqual(5.0f, a.Hiz, 1e-3f, "hız");
            Assert.AreEqual(0.75f, a.HavaKontrolu, 1e-3f, "havada esneklik");
            Assert.AreEqual(0.12f, a.ZiplamaTamponu, 1e-3f);
            Assert.AreEqual(0.10f, a.KenarToleransi, 1e-3f);
            Assert.AreEqual(YonModu.Fare, a.YonModu, "yönü fare verir");
            Assert.IsFalse(a.HavaKazanci, "bunny hop hız kazancı kapalı");
        }

        [Test]
        public void NinjaAyari_Var()
        {
            var a = AssetDatabase.LoadAssetAtPath<HareketAyari>(Ayar);
            Assert.IsNotNull(a, "Ninja hareket ayarı yok");
            Assert.AreEqual(1.8f, a.Degerler.KapsulYukseklik, 1e-3f, "Ninja boyu 1,80 m");
        }

        [Test]
        public void NinjaOyuncuPrefab_Bilesenler()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            Assert.IsNotNull(p, "Prefab yok: " + Prefab);
            Assert.IsNotNull(p.GetComponent<CharacterController>());
            var kh = p.GetComponent<KarakterHareket>();
            Assert.IsNotNull(kh);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<HareketAyari>(Ayar), kh.Ayar);
            Assert.IsNotNull(p.GetComponent<OyuncuGirdisi>());
            Assert.AreEqual(p.GetComponent<OyuncuGirdisi>(), kh.GirdiBileseni);
            Assert.IsNotNull(p.GetComponent<KarakterAnimasyon>());
            var an = p.GetComponentInChildren<Animator>();
            Assert.IsNotNull(an, "Model (Animator) çocuk olarak yok");
            Assert.AreNotEqual(p, an.gameObject, "Animator model çocuğunda olmalı (kök = hareket)");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Denetleyici), an.runtimeAnimatorController);
            Assert.IsTrue(an.avatar != null && an.avatar.isHuman);
            Assert.IsFalse(an.applyRootMotion);
            Assert.IsNotNull(an.GetComponent<AdimOlaylari>(), "Adım olayları Animator'ın yanında olmalı");
        }

        // deneme sahnesinde ana kamera ninjayı takip eder
        [Test]
        public void A2dSahne_KameraNinjayiTakipEder()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Sahneler/A2_deneme.unity");
            var kam = Camera.main;
            Assert.IsNotNull(kam, "Ana kamera yok");
            var kt = kam.GetComponent<Oyun.Kamera.KameraTakip>();
            Assert.IsNotNull(kt, "Kamerada KameraTakip yok");
            var kh = Object.FindFirstObjectByType<KarakterHareket>();
            Assert.IsNotNull(kh, "Sahnede ninja yok");
            Assert.AreEqual(kh.transform, kt.Hedef);
            Assert.AreEqual(kh.GetComponent<OyuncuGirdisi>(), kt.Girdi);
            Assert.AreEqual(kam.transform, kh.GetComponent<OyuncuGirdisi>().Kamera, "Yön bu kameraya göre");
        }

        // Yakın omuz üstü kamera (3,0 m, omuz 0,6, pitch 10). Hem kod varsayılanı hem sahne.
        [Test]
        public void Kamera_YakinOmuzUstu()
        {
            var yeni = new GameObject("k").AddComponent<Camera>().gameObject.AddComponent<Oyun.Kamera.KameraTakip>();
            Assert.AreEqual(3.0f, yeni.Mesafe, 1e-3f); Assert.AreEqual(0.6f, yeni.Omuz, 1e-3f); Assert.AreEqual(10f, yeni.BaslangicPitch, 1e-3f);
            Object.DestroyImmediate(yeni.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Sahneler/A2_deneme.unity");
            var kt = Camera.main.GetComponent<Oyun.Kamera.KameraTakip>();
            Assert.AreEqual(3.0f, kt.Mesafe, 1e-3f); Assert.AreEqual(0.6f, kt.Omuz, 1e-3f);
        }
    }
}
