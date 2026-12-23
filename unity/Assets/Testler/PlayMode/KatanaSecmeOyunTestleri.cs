// Ninja katanayla başlar (elde, tabanca belde, ateş kapalı); 2 → tabanca (katana sırtta), Q → son silah.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Karakter;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class KatanaSecmeOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            foreach (var dy in Object.FindObjectsByType<Oyun.Dalga.DalgaYoneticisi>(FindObjectsSortMode.None)) Object.DestroyImmediate(dy.gameObject);
            for (int i = 0; i < 10; i++) yield return null;
        }
        [UnityTearDown] public IEnumerator Kapat()
        {
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
        }

        class Girdi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }

        // Market kapanınca ve bedelli tekrarda dirilince tabanca ateşi yalnız tabanca eldeyse açılır
        [UnityTest] public IEnumerator KatanaElindeyken_MarketVeDirilme_TabancaAtesiniAcmaz()
        {
            var oy = Object.FindFirstObjectByType<KarakterHareket>(); var sk = oy.GetComponent<SilahKullanimi>();
            var m = Object.FindFirstObjectByType<Oyun.Dalga.MarketNoktasi>();
            var cc = oy.GetComponent<CharacterController>(); cc.enabled = false; oy.transform.position = m.transform.position + m.transform.forward * 1.5f; cc.enabled = true;
            for (int i = 0; i < 5; i++) yield return null;
            m.Ac(true); yield return null; m.Ac(false); yield return null;
            Assert.IsFalse(sk.enabled, "market kapanınca katana elindeyken ateş kapalı kalır");
            var d = oy.GetComponent<Oyun.Savas.OyuncuDurumu>(); d.OtomatikYenidenBasla = false;
            oy.GetComponent<Oyun.Savas.Saglik>().HasarAl(new Oyun.Savas.HasarBilgisi { Miktar = 1000f });
            yield return null;
            d.Dirilt(Vector3.zero); yield return null;
            Assert.IsFalse(sk.enabled, "dirilince katana elindeyken ateş kapalı kalır");
            Assert.AreEqual(SilahTuru.Katana, oy.GetComponent<SilahSecici>().Etkin);
            oy.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca); yield return null;
            Assert.IsTrue(sk.enabled);
        }

        // Katana eldeyken tabancanın sol el IK'sı (SilahTutus → SolEl_Hedefi, sağ elde) kapalı olmalı
        [UnityTest] public IEnumerator Katanada_SolElSerbest()
        {
            var oy = Object.FindFirstObjectByType<KarakterHareket>();
            var an = oy.GetComponentInChildren<Animator>();
            for (int i = 0; i < 40; i++) yield return null;
            float d = Vector3.Distance(an.GetBoneTransform(HumanBodyBones.LeftHand).position, an.GetBoneTransform(HumanBodyBones.RightHand).position);
            Assert.Greater(d, 0.35f, "sol el sağ elden (katanadan) uzak, yanda");
            var st = oy.GetComponentInChildren<SilahTutus>(); if (st != null) Assert.IsFalse(st.enabled, "tabanca sol el IK'sı kapalı");
            oy.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca);
            yield return null;
            if (st != null) Assert.IsTrue(st.enabled, "tabancada sol el yine silahı destekler");
        }

        // Katanayla yürürken de ayaklar adım atar (alt gövde koşu karışımında kalmamalı)
        [UnityTest] public IEnumerator KatanaylaYururken_AyaklarAdimAtar()
        {
            var oy = Object.FindFirstObjectByType<KarakterHareket>(); var g = new Girdi(); oy.Girdi = g;
            var an = oy.GetComponentInChildren<Animator>(); var sol = an.GetBoneTransform(HumanBodyBones.LeftFoot); var sag = an.GetBoneTransform(HumanBodyBones.RightFoot);
            g.G = new HareketGirdisi { Yon = new Vector2(0, 1), KameraYaw = 0f };
            for (int i = 0; i < 30; i++) yield return null;
            float enAz = 9f, enCok = -9f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float fark = Vector3.Dot(sol.position - sag.position, oy.transform.forward);   // ayaklar arası ileri-geri açıklık
                enAz = Mathf.Min(enAz, fark); enCok = Mathf.Max(enCok, fark);
            }
            Assert.AreEqual(SilahTuru.Katana, oy.GetComponent<SilahSecici>().Etkin);
            Assert.Greater(enCok - enAz, 0.4f, "adımlarda ayaklar öne-arkaya geçer");
            Assert.IsFalse(an.GetBool("Kos"), "Shift yok → yürüme karışımı");
        }

        [UnityTest] public IEnumerator KatanaylaBaslar_2Tabanca_QSon()
        {
            var oy = Object.FindFirstObjectByType<KarakterHareket>();
            var sec = oy.GetComponent<SilahSecici>(); var sk = oy.GetComponent<SilahKullanimi>();
            var an = oy.GetComponentInChildren<Animator>();
            int kt = an.GetLayerIndex("KatanaUst"), tu = an.GetLayerIndex("TabancaUst");
            Assert.AreEqual(SilahTuru.Katana, sec.Etkin, "ninjanın asıl silahı katana");
            Assert.AreEqual("Katana_El", sec.Katana.parent.name); Assert.AreEqual("Tabanca_Bel", sec.Tabanca.parent.name);
            Assert.IsFalse(sk.enabled, "katana elindeyken ateş yok");
            for (int i = 0; i < 20; i++) yield return null;
            Assert.Greater(an.GetLayerWeight(kt), 0.9f); Assert.Less(an.GetLayerWeight(tu), 0.1f);
            sec.SecAnlik(SilahTuru.Tabanca);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual("Katana_Sirt", sec.Katana.parent.name); Assert.AreEqual("Silah_Soketi", sec.Tabanca.parent.name);
            Assert.IsTrue(sk.enabled);
            Assert.Less(an.GetLayerWeight(kt), 0.1f);
            sec.SonSilah();
            Assert.AreEqual(SilahTuru.Katana, sec.Etkin, "Q = son silah");
        }
    }
}
