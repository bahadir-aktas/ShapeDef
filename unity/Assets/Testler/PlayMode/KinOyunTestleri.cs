// Katana kını sırtta.
// Kın modeli katananın koordinatlarına hizalı: Katana_Sirt yuvasında katanayla aynı yerde durunca
// katana kınında görünür. Kın hep sırtta: katana eldeyken de, tabanca eldeyken de.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Dalga;
using Oyun.Dusman;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class KinOyunTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        KarakterHareket oyuncu; SilahSecici sec;

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            oyuncu = Object.FindAnyObjectByType<KarakterHareket>();
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            sec = oyuncu.GetComponent<SilahSecici>();
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        Transform Kin() => sec.KatanaSirt != null ? sec.KatanaSirt.Find("Kin") : null;

        [UnityTest] public IEnumerator Kin_SirttaHepDurur()
        {
            var kin = Kin(); Assert.IsNotNull(kin, "Katana_Sirt altında Kin");
            Assert.IsTrue(kin.gameObject.activeInHierarchy && kin.GetComponentInChildren<MeshRenderer>().enabled, "katana eldeyken kın sırtta görünür");
            Assert.AreEqual(SilahTuru.Katana, sec.Etkin);
            Assert.AreEqual(sec.KatanaEl, sec.Katana.parent, "katana elde");
            sec.SecAnlik(SilahTuru.Tabanca); yield return null;
            Assert.AreEqual(sec.KatanaSirt, sec.Katana.parent, "tabanca eldeyken katana sırtta");
            Assert.AreEqual(sec.KatanaSirt, kin.parent, "kın yine sırtta");
            Assert.IsTrue(kin.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator Katana_KinindaOturur()
        {
            sec.SecAnlik(SilahTuru.Tabanca); yield return null;
            var kin = Kin();
            Assert.Less(Vector3.Distance(kin.position, sec.Katana.position), 0.001f, "kın ve katana aynı kökte (tutuş noktası)");
            Assert.Less(Quaternion.Angle(kin.rotation, sec.Katana.rotation), 0.1f, "aynı yön");
            var kk = oyuncu.GetComponent<KatanaKullanimi>();
            var kinAg = kin.GetComponentInChildren<MeshFilter>(); var kinR = kinAg.transform;
            var b = kinAg.sharedMesh.bounds; b.Expand(0.01f);
            // BicakNokta(t): t katananın tüm boyu (0 = uç, 1 = kabza sonu, 1,193 m); bıçak 0,86 m'de biter → t ≤ 0,72
            for (int i = 0; i <= 8; i++)   // bıçak boyunca noktalar kının sınır kutusunun içinde (kın kendi uzayında)
            {
                float t = 0.02f + 0.085f * i;
                var p = kinR.InverseTransformPoint(kk.BicakNokta(t));
                Assert.IsTrue(b.Contains(p), $"bıçak noktası {t:F2} kının içinde ({p}, sınır {b})");
            }
            var kabza = kinR.InverseTransformPoint(kk.BicakNokta(0.9f));
            Assert.IsFalse(b.Contains(kabza), "kabza kının dışında");
        }

        /// Kının desenli geniş yüzü arkaya bakar (yuvanın yukarısı = keskin taraf geriye değil, yana).
        [UnityTest] public IEnumerator Kin_YanCevrik_DesenliYuzArkada()
        {
            var y = sec.KatanaSirt; var ileri = oyuncu.transform.forward;
            // çevrilmemiş olsa keskin taraf tam geriye bakardı (up·ileri ≈ −1); oyunda göğüs öne eğik olduğundan ≈ −0,41
            Assert.Less(Mathf.Abs(Vector3.Dot(y.up, ileri)), 0.6f, $"keskin taraf geriye bakmaz (yan çevrik); up={y.up} ileri={ileri}");
            Debug.Log($"KIN_YON keskin·sag={Vector3.Dot(y.up, oyuncu.transform.right):F2} keskin·ileri={Vector3.Dot(y.up, ileri):F2}");
            yield return null;
        }

        [UnityTest] public IEnumerator Kin_KatanaOlcusunde()
        {
            var r = Kin().GetComponentInChildren<MeshRenderer>(); var m = r.GetComponent<MeshFilter>().sharedMesh;
            float boy = Mathf.Max(m.bounds.size.x, m.bounds.size.y, m.bounds.size.z) * r.transform.lossyScale.x;
            Assert.AreEqual(0.932f, boy, 0.01f, "kın boyu (bıçağa göre; ölçüm 0,932)");
            Assert.Less(m.GetIndexCount(0) / 3, 20001u, "20k bütçe");   // triangles okuma izni ister (isReadable kapalı)
            yield return null;
        }
    }
}
