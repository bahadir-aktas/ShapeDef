// Tuş eşlemesi + deneme sahnesi: WASD + Space + fare; Shift yalnız koşu.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Oyun.Testler
{
    public class A2aGirdiVeSahneTestleri
    {
        // Resources altında (oyun çalışırken OyuncuGirdisi Resources.Load ile bulur)
        const string GirdiYol = "Assets/Ayarlar/Girdi/Resources/OyunGirdi.inputactions";
        const string SahneYol = "Assets/Sahneler/A2_deneme.unity";

        static InputActionMap Harita()
        {
            var a = AssetDatabase.LoadAssetAtPath<InputActionAsset>(GirdiYol);
            Assert.IsNotNull(a, "Girdi dosyası yok: " + GirdiYol);
            var h = a.FindActionMap("Oyuncu");
            Assert.IsNotNull(h, "'Oyuncu' eylem haritası yok");
            return h;
        }

        static string[] Yollar(InputAction e) => e.bindings.Where(b => !b.isComposite).Select(b => b.path).ToArray();

        [Test]
        public void Hareket_WASD_Vector2()
        {
            var e = Harita().FindAction("Hareket");
            Assert.IsNotNull(e, "Hareket eylemi yok");
            Assert.AreEqual("Vector2", e.expectedControlType);
            var y = Yollar(e);
            foreach (var t in new[] { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" })
                Assert.Contains(t, y, t + " bağlı değil");
        }

        [Test]
        public void Bak_Fare()
        {
            var e = Harita().FindAction("Bak");
            Assert.IsNotNull(e, "Bak eylemi yok");
            Assert.Contains("<Mouse>/delta", Yollar(e));
        }

        [Test]
        public void Zipla_Space()
        {
            var e = Harita().FindAction("Zipla");
            Assert.IsNotNull(e, "Zipla eylemi yok");
            Assert.AreEqual(InputActionType.Button, e.type);
            Assert.Contains("<Keyboard>/space", Yollar(e));
        }

        [Test]
        // Shift YALNIZ koşuya bağlı; başka eylem Shift kullanmaz
        public void Shift_YalnizKosu()
        {
            var h = Harita();
            Assert.IsNotNull(h.FindAction("Kos"), "Koşma eylemi olmalı");
            foreach (var e in h.actions)
                if (e.name != "Kos")
                    Assert.IsFalse(Yollar(e).Any(p => p.Contains("shift", System.StringComparison.OrdinalIgnoreCase)),
                        e.name + " Shift'e bağlı (Shift yalnız koşu)");
        }

        [Test]
        public void DenemeSahnesi_ParcalarVeCarpismalar()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(SahneYol), "Sahne yok: " + SahneYol);
            EditorSceneManager.OpenScene(SahneYol);
            foreach (var ad in new[] { "Zemin", "Rampa_20", "Rampa_40", "Merdiven", "Kutu_050", "Kutu_100", "Kutu_200", "Duvar" })
            {
                var go = GameObject.Find(ad);
                Assert.IsNotNull(go, ad + " yok");
                Assert.IsTrue(go.GetComponentsInChildren<Collider>().Length > 0, ad + " çarpışma kutusu yok");
            }
            Assert.IsNotNull(GameObject.Find("Baslangic"), "Başlangıç noktası yok");
            Assert.IsNotNull(GameObject.Find("Merdiven").transform.childCount >= 5 ? GameObject.Find("Merdiven") : null, "Merdiven en az 5 basamak");
        }
    }
}
