// Ninjanın elinde tabanca: varsayılan yürüme + Shift koşu, yürüme hızları
// animasyondan (ileri 1,52 / geri 0,98 / yan 1,26 m/s), tuşlar (Shift koş, sol tık ateş, sağ tık nişan, R doldur), katman,
// SilahKullanimi + nişangâh, animatör (SilahliHareket, TabancaUst katmanı: Tutus / Nisan / Ates / Doldur).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class D2eKurulumTestleri
    {
        const string Ninja = "Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab";
        const string Ac = "Assets/Karakterler/Ortak/insan_hareket.controller";   // ninja prefab'ının kullandığı ortak insan animatörü

        static HareketDegerleri Yuruyen() => new HareketDegerleri
        {
            YonModu = YonModu.Fare, YurumeVarsayilan = true, YuruHiz = 1.52f, YuruGeriHiz = 0.98f, YuruYanHiz = 1.26f,
            Hiz = 5f, GeriHiz = 3f, YanHiz = 3.5f, Ivme = 1000f,
        };

        static Vector3 Hiz(HareketDegerleri d, Vector2 yon, bool kos)
        {
            var m = new HareketMotoru(d); var s = new HareketDurumu();
            for (int i = 0; i < 10; i++) s = m.Adim(s, new HareketGirdisi { Yon = yon, Kos = kos }, true, 0.02f);
            return new Vector3(s.Hiz.x, 0, s.Hiz.z);
        }

        [Test] public void Motor_VarsayilanYurume_ShiftKosu()
        {
            var d = Yuruyen();
            Assert.AreEqual(1.52f, Hiz(d, Vector2.up, false).magnitude, 1e-3f, "ileri yürüme");
            Assert.AreEqual(0.98f, Hiz(d, Vector2.down, false).magnitude, 1e-3f, "geri yürüme");
            Assert.AreEqual(1.26f, Hiz(d, Vector2.right, false).magnitude, 1e-3f, "yana yürüme");
            Assert.AreEqual(5f, Hiz(d, Vector2.up, true).magnitude, 1e-3f, "Shift: koşu");
            Assert.AreEqual(3f, Hiz(d, Vector2.down, true).magnitude, 1e-3f);
        }

        [Test] public void Motor_YurumeKapaliysa_EskiDavranis()
        {
            var d = Yuruyen(); d.YurumeVarsayilan = false;
            Assert.AreEqual(5f, Hiz(d, Vector2.up, false).magnitude, 1e-3f, "kurtlar / eski karakterler etkilenmez");
        }

        [Test] public void Tuslar()
        {
            var a = Resources.Load<InputActionAsset>("OyunGirdi");
            var h = a.FindActionMap("Oyuncu", true);
            void Var(string eylem, string yol)
            {
                var x = h.FindAction(eylem, false);
                Assert.IsNotNull(x, "eylem yok: " + eylem);
                Assert.IsTrue(x.bindings.Any(b => b.path == yol), eylem + " → " + yol);
            }
            Var("Kos", "<Keyboard>/leftShift"); Var("Ates", "<Mouse>/leftButton"); Var("Nisan", "<Mouse>/rightButton"); Var("Doldur", "<Keyboard>/r");
        }

        [Test] public void Ninja_YurumeAyari_Katman_Silah()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Ninja);
            Assert.AreEqual(Katmanlar.Oyuncu, p.layer, "ninja Oyuncu katmanında (mermi kendine takılmasın)");
            var D = p.GetComponent<KarakterHareket>().Ayar.Degerler;
            Assert.IsTrue(D.YurumeVarsayilan);
            Assert.AreEqual(1.52f, D.YuruHiz, 0.02f); Assert.AreEqual(0.98f, D.YuruGeriHiz, 0.02f); Assert.AreEqual(1.26f, D.YuruYanHiz, 0.02f);
            var sk = p.GetComponent<SilahKullanimi>();
            Assert.IsNotNull(sk, "SilahKullanimi yok"); Assert.IsNotNull(sk.Veri, "silah verisi atanmamış");
            Assert.IsNotNull(p.GetComponent<Nisangah>(), "nişangâh yok");
            Assert.IsNotNull(p.GetComponent<Nisangah>().Doku, "nişangâh dokusu yok");
        }

        [Test] public void Animator_SilahliHareket_TabancaUst()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ac);
            foreach (var p in new[] { "Kos", "Nisan", "Egim", "Ates", "Doldur" })
                Assert.IsTrue(ac.parameters.Any(x => x.name == p), "parametre yok: " + p);
            Assert.IsTrue(ac.layers[0].stateMachine.states.Any(s => s.state.name == "SilahliHareket"), "SilahliHareket durumu yok");
            var ust = ac.layers.FirstOrDefault(l => l.name == "TabancaUst");
            Assert.IsNotNull(ust, "TabancaUst katmanı yok");
            Assert.IsTrue(ust.iKPass, "sol el IK için IK Pass");
            var katmanlar = ac.layers;   // her çağrı yeni kopya döndürür → adla bul
            Assert.Greater(System.Array.FindIndex(katmanlar, l => l.name == "TabancaUst"), System.Array.FindIndex(katmanlar, l => l.name == "KollarSade"), "KollarSade'nin üstünde (en üstte KatanaUst)");
            foreach (var d in new[] { "Tutus", "Nisan", "Ates", "Doldur" })
                Assert.IsTrue(ust.stateMachine.states.Any(s => s.state.name == d), "durum yok: " + d);
        }

        // Deneme sahnesinde ninjaya bakan, canlı ve vurulabilir hedef kurtlar
        [Test] public void DenemeSahnesi_HedefKurtlar()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Sahneler/A2_deneme.unity");
            var bas = GameObject.Find("Baslangic").transform.position;
            var kurtlar = Object.FindObjectsByType<Saglik>(FindObjectsSortMode.None)
                .Where(k => k.name.StartsWith("Hedef_")).OrderBy(k => Vector3.Distance(k.transform.position, bas)).ToArray();
            // 8 hedef (5–25 m) + yenileyici
            Assert.AreEqual(8, kurtlar.Length, "8 hedef kurt");
            var y = Object.FindFirstObjectByType<HedefYenileyici>();
            Assert.IsNotNull(y, "Hedefler (yenileyici) yok"); Assert.AreEqual(8, y.Yerler.Count); Assert.IsNotNull(y.Kalip);
            foreach (var (ad, m) in new[] { ("Hedef_05m", 5f), ("Hedef_08m", 8f), ("Hedef_15m", 15f), ("Hedef_25m", 25f) })
                Assert.AreEqual(m, Vector3.Distance(kurtlar.First(k => k.name == ad).transform.position, bas), 0.5f, ad + " mesafe");
            for (int i = 0; i < kurtlar.Length; i++)
            {
                var k = kurtlar[i];
                Assert.AreEqual("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab", PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(k.gameObject), k.name);
                var bakis = (bas - k.transform.position); bakis.y = 0;
                Assert.Greater(Vector3.Dot(k.transform.forward, bakis.normalized), 0.95f, k.name + " ninjaya bakıyor");
                Assert.AreEqual(400f, k.EnCok, 1e-3f, k.name + " can");
            }
        }
    }
}
