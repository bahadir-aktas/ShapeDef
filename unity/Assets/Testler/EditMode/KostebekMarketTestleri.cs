// Köstebek market prefabı ve dalga sahnesindeki yeri.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Oyun.Dalga;

namespace Oyun.Testler
{
    public class KostebekMarketTestleri
    {
        [Test] public void Prefab_KarakterVeMarket()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Market/Kostebek/Kostebek_Market.prefab");
            Assert.IsNotNull(p);
            Assert.IsNotNull(p.GetComponent<MarketNoktasi>(), "satan o");
            Assert.IsNotNull(p.GetComponentInChildren<MarketKarakteri>(), "nefes + oyuncuya dönme");
            Assert.IsNotNull(p.GetComponent<UnityEngine.AI.NavMeshObstacle>(), "kurtlar içinden geçmez");
            var r = p.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(r);
            Assert.IsNotNull(r[0].sharedMaterial.GetTexture("_BaseMap"), "renk dokusu");
            var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
            Assert.That(b.size.y, Is.InRange(0.95f, 1.1f), "boy 1,03");
        }

        // Modelde delik (beyaz benek) olmasın: küçültmede doku dikişleri açılırsa açık kenar sayısı çok artar (30.948; kaynakta 18).
        [Test] public void Model_DikislerKapali_BenekYok()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Market/Kostebek/Kostebek_Market.prefab");
            var m = p.GetComponentInChildren<MeshFilter>().sharedMesh; var v = m.vertices; var u = m.triangles;
            var no = new System.Collections.Generic.Dictionary<Vector3Int, int>(); var k = new int[v.Length];
            for (int i = 0; i < v.Length; i++)   // aynı yerdeki köşeler tek köşe (0,01 mm)
            {
                var a = Vector3Int.RoundToInt(v[i] * 100000f);
                if (!no.TryGetValue(a, out k[i])) no[a] = k[i] = no.Count;
            }
            var kenar = new System.Collections.Generic.Dictionary<(int, int), int>();
            for (int i = 0; i < u.Length; i += 3)
                for (int j = 0; j < 3; j++)
                {
                    int a = k[u[i + j]], b = k[u[i + (j + 1) % 3]]; if (a == b) continue;
                    var e = a < b ? (a, b) : (b, a); kenar[e] = kenar.TryGetValue(e, out var n) ? n + 1 : 1;
                }
            Assert.Less(kenar.Values.Count(n => n == 1), 100, "açık kenar (delik)");
            Assert.That(u.Length / 3, Is.InRange(25000, 31000), "üçgen bütçesi aynı");
        }

        [Test] public void Sahnede_TezgahYerineKostebek()
        {
            EditorSceneManager.OpenScene("Assets/Sahneler/D3_dalga.unity");
            var m = Object.FindObjectsByType<MarketNoktasi>(FindObjectsSortMode.None);
            Assert.AreEqual(1, m.Length);
            Assert.IsNotNull(m[0].GetComponentInChildren<MarketKarakteri>());
            Assert.AreEqual("Assets/Market/Kostebek/Kostebek_Market.prefab", PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(m[0].gameObject));
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "tezgah"), "eski tezgah yok");
        }
    }
}
