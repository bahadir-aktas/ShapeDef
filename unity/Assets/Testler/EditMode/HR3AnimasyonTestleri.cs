// Eğilme / kayma / takla animasyon bağlama: hesaplar + denetleyici + prefab.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class HR3AnimasyonTestleri
    {
        const string Denetleyici = "Assets/Karakterler/Ortak/insan_hareket.controller";
        const string Prefab = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";

        // ---------- yön bükme ----------
        [Test] public void YonBuk_Ileri_Bukmesiz()
        {
            var (b, i) = HareketPozuHesap.YonBuk(new Vector2(0f, 0.76f));
            Assert.AreEqual(0f, b, 1e-3f); Assert.AreEqual(0.76f, i, 1e-3f);
        }

        [Test] public void YonBuk_Geri_TersOynatma()
        {
            var (b, i) = HareketPozuHesap.YonBuk(new Vector2(0f, -0.49f));
            Assert.AreEqual(0f, b, 1e-3f); Assert.AreEqual(-0.49f, i, 1e-3f, "geri → ileri klip ters");
        }

        [Test] public void YonBuk_Yan_75deSinirli_IleriKlip()
        {
            var (bs, isag) = HareketPozuHesap.YonBuk(new Vector2(0.63f, 0f));
            Assert.AreEqual(75f, bs, 1e-3f, "sağa: kalça +75° (sınır)"); Assert.AreEqual(0.63f, isag, 1e-3f);
            var (bl, _) = HareketPozuHesap.YonBuk(new Vector2(-0.63f, 0f));
            Assert.AreEqual(-75f, bl, 1e-3f);
        }

        [Test] public void YonBuk_CaprazIleri_45()
        {
            var (b, i) = HareketPozuHesap.YonBuk(new Vector2(0.5f, 0.5f));
            Assert.AreEqual(45f, b, 1e-2f); Assert.Greater(i, 0f);
        }

        [Test] public void YonBuk_CaprazGeri_TersVeEksi45()
        {
            var (b, i) = HareketPozuHesap.YonBuk(new Vector2(0.5f, -0.5f));   // geri-sağ: 135°
            Assert.AreEqual(-45f, b, 1e-2f, "ters klipte kalça 135 − 180 = −45°");
            Assert.Less(i, 0f);
        }

        [Test] public void YonBuk_Dururken_Sifir()
        {
            var (b, i) = HareketPozuHesap.YonBuk(new Vector2(0.01f, 0.01f));
            Assert.AreEqual(0f, b); Assert.AreEqual(0f, i);
        }

        // ---------- kafa / hız ----------
        [Test] public void Kafa_Taban30_KameraYukariBakinca_Artar()
        {
            Assert.AreEqual(30f, HareketPozuHesap.KafaAcisi(0f), 1e-3f, "kafa 30° yukarı");
            Assert.Greater(HareketPozuHesap.KafaAcisi(-20f), 30f, "kamera yukarı → kafa daha yukarı");
            Assert.Less(HareketPozuHesap.KafaAcisi(20f), 30f, "kamera aşağı → daha az");
            Assert.LessOrEqual(HareketPozuHesap.KafaAcisi(-90f), 60f, "sınır");
            Assert.GreaterOrEqual(HareketPozuHesap.KafaAcisi(90f), 0f);
        }

        [Test] public void EgikAnimHiz_076de_159()
        {
            Assert.AreEqual(0.76f / 0.477f, HareketPozuHesap.EgikAnimHiz(0.76f), 1e-3f, "klip ×1,59");
            Assert.AreEqual(1f, HareketPozuHesap.EgikAnimHiz(0f), 1e-3f);
        }

        // ---------- denetleyici + prefab ----------
        static AnimatorController AC() => AssetDatabase.LoadAssetAtPath<AnimatorController>(Denetleyici);

        [Test] public void Denetleyici_Parametreler()
        {
            var ad = AC().parameters.Select(p => p.name).ToArray();
            foreach (var p in new[] { "Egik", "Kayma", "EgikIleri", "EgikAnimHiz" }) CollectionAssert.Contains(ad, p);
        }

        [Test] public void Denetleyici_TabanDurumlari_VeTersEgilme()
        {
            var sm = AC().layers[0].stateMachine;
            var durumlar = sm.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var d in new[] { "Egik", "KaymaBasla", "KaymaDongu", "KaymaCikis" }) Assert.IsTrue(durumlar.ContainsKey(d), d);
            var bt = durumlar["Egik"].motion as BlendTree;
            Assert.IsNotNull(bt, "Egik = karışım");
            Assert.AreEqual("EgikIleri", bt.blendParameter);
            Assert.IsTrue(bt.children.Any(c => c.timeScale < 0f && c.motion.name == "Crouch_Fwd_Loop"), "geri = ters oynatma");
            Assert.IsTrue(bt.children.Any(c => c.motion.name == "Crouch_Idle_Loop"));
            Assert.AreEqual("EgikAnimHiz", durumlar["Egik"].speedParameter);
            Assert.AreEqual("Slide_Start", durumlar["KaymaBasla"].motion.name);
            Assert.AreEqual("Slide_Loop", durumlar["KaymaDongu"].motion.name);
            Assert.AreEqual("Slide_Exit", durumlar["KaymaCikis"].motion.name);
        }

        [Test] public void Denetleyici_TaklaKatmani_EnUstte_x15()
        {
            var ls = AC().layers;
            var son = ls[ls.Length - 1];
            Assert.AreEqual("Takla", son.name, "takla en üstte (tüm katmanları ezer)");
            Assert.IsNull(son.avatarMask, "tam gövde");
            Assert.AreEqual(0f, son.defaultWeight);
            var y = son.stateMachine.states.Select(s => s.state).First(s => s.name == "Yuvarlan");
            Assert.AreEqual("Roll", y.motion.name);
            float beklenen = ((AnimationClip)y.motion).length / new HareketDegerleri().TaklaSure;
            Assert.AreEqual(beklenen, y.speed, 1e-3f, "×1,5 (klip / 0,98 sn)");
            Assert.AreEqual(1.5f, y.speed, 0.02f);
        }

        [Test] public void Prefab_HareketPozuVar()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            Assert.IsNotNull(p.GetComponent<HareketPozu>());
        }
    }
}
