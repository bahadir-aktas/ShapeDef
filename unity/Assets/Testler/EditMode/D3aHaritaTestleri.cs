// Dalga deneme haritası: düz alan + engeller + korunan nesne yer tutucusu + 4 doğma noktası
// (oyuncudan uzak, kenarlarda) + NavMesh (kurtlar için; oyuncu/düşman/isabet katmanları NavMesh'e girmez).
using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Oyun.Dalga;

namespace Oyun.Testler
{
    public class D3aHaritaTestleri
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";

        [Test] public void Harita_ParcalarVar()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(Sahne), "D3_dalga sahnesi yok");
            EditorSceneManager.OpenScene(Sahne);
            var d = Object.FindObjectsByType<DogmaNoktasi>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(d.Length, 4, "en az 4 doğma noktası");
            var k = Object.FindObjectsByType<KorunanNesne>(FindObjectsSortMode.None);
            Assert.AreEqual(1, k.Length, "korunan nesne yer tutucusu");
            var ob = k[0].GetComponent<UnityEngine.AI.NavMeshObstacle>();
            Assert.IsNotNull(ob, "korunan nesne NavMesh'i keser"); Assert.IsTrue(ob.carving); Assert.AreEqual(k[0].Yaricap, ob.radius, 1e-4f);
            var oyuncu = Object.FindObjectsByType<Oyun.Karakter.KarakterHareket>(FindObjectsSortMode.None);
            Assert.AreEqual(1, oyuncu.Length, "oyuncu (ninja)");
            foreach (var n in d)
                Assert.GreaterOrEqual(Vector3.Distance(n.transform.position, oyuncu[0].transform.position), 20f, n.name + " oyuncuya çok yakın");
            Assert.GreaterOrEqual(GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Engel_")), 6, "siper / engel");
            Assert.IsNotNull(Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().Hedef, "kamera oyuncuyu izler");
        }

        // kurtlar üsse vurur → üssün canı 1500
        [Test] public void KorunanNesne_CaniVar()
        {
            EditorSceneManager.OpenScene(Sahne);
            var k = Object.FindFirstObjectByType<KorunanNesne>();
            var s = k.GetComponent<Oyun.Savas.Saglik>();
            Assert.IsNotNull(s, "üs Saglik taşır");
            Assert.AreEqual(1500f, s.EnCok, 1e-3f); Assert.AreEqual("us", s.Tur);
        }

        // sahnede elle konmuş düşman yok; düşmanlar dalga yöneticisinden gelir
        [Test] public void DalgaYoneticisi_Kurulu_HazirDusmanYok()
        {
            EditorSceneManager.OpenScene(Sahne);
            Assert.AreEqual(0, Object.FindObjectsByType<Oyun.Dusman.KurtBedeni>(FindObjectsSortMode.None).Length, "sahnede hazır düşman yok");
            Assert.IsNull(Object.FindFirstObjectByType<Oyun.Savas.HedefYenileyici>(), "F6 canlandırıcı yok");
            var y = Object.FindObjectsByType<DalgaYoneticisi>(FindObjectsSortMode.None);
            Assert.AreEqual(1, y.Length);
            Assert.IsNotNull(y[0].Veri); Assert.IsNotNull(y[0].KurtKalip); Assert.IsNotNull(y[0].TavukKalip);
            Assert.AreEqual(5, y[0].Veri.Ayar.Dalgalar.Count);
        }

        [Test] public void NavMesh_PisirilmisVeKatmanlarDogru()
        {
            EditorSceneManager.OpenScene(Sahne);
            var s = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
            Assert.AreEqual(1, s.Length);
            Assert.IsNotNull(s[0].navMeshData, "NavMesh pişirilmemiş");
            int m = s[0].layerMask;
            foreach (int k in new[] { Oyun.Savas.Katmanlar.Isabet, Oyun.Savas.Katmanlar.Oyuncu, Oyun.Savas.Katmanlar.Dusman })
                Assert.AreEqual(0, m & (1 << k), $"katman {k} NavMesh'e girmemeli (karakterler delik açmasın)");
            Assert.IsTrue(AssetDatabase.GetAssetPath(s[0].navMeshData).StartsWith("Assets/Sahneler/D3_dalga/"), "NavMesh verisi sahne klasöründe");
        }
    }
}
