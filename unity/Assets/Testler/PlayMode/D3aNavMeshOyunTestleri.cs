// Oyunda NavMesh: her doğma noktasından oyuncuya ve korunan nesneye tam yol var;
// engeller yolu gerçekten keser (yol düz çizgiden uzun); oyuncu/kurt NavMesh üstünde.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Oyun.Dalga;

namespace Oyun.Testler
{
    public class D3aNavMeshOyunTestleri
    {
        [UnitySetUp] public IEnumerator Ac()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Sahneler/D3_dalga.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 10; i++) yield return null;   // NavMesh engeli (korunan nesne) kesimi birkaç karede oturur
        }

        // sahne açık kalırsa sonraki testleri bozar → ek sahne olarak açılır, sonra kapatılır
        [UnityTearDown] public IEnumerator Kapat()
        {
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Sahneler/D3_dalga.unity");
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
        }

        static Vector3 Yer(Vector3 p) { Assert.IsTrue(NavMesh.SamplePosition(p, out var h, 1.5f, NavMesh.AllAreas), $"{p} NavMesh'te değil"); return h.position; }
        static NavMeshPath Yol(Vector3 a, Vector3 b) { var y = new NavMeshPath(); NavMesh.CalculatePath(Yer(a), Yer(b), NavMesh.AllAreas, y); return y; }

        [UnityTest] public IEnumerator HerDogmadan_OyuncuyaVeNesneye_TamYol()
        {
            var oyuncu = Object.FindFirstObjectByType<Oyun.Karakter.KarakterHareket>().transform.position;
            var nesne = Object.FindFirstObjectByType<KorunanNesne>().transform;
            var nesneYani = nesne.position + Vector3.right * (nesne.GetComponent<KorunanNesne>().Yaricap + 1f);
            foreach (var d in Object.FindObjectsByType<DogmaNoktasi>(FindObjectsSortMode.None))
            {
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Yol(d.transform.position, oyuncu).status, d.name + " → oyuncu");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Yol(d.transform.position, nesneYani).status, d.name + " → korunan nesne");
            }
            yield return null;
        }

        [UnityTest] public IEnumerator Engeller_YoluKeser()
        {
            var e = GameObject.Find("Engel_Duvar_K");
            Assert.IsNotNull(e);
            var a = e.transform.position + Vector3.forward * 3f; var b = e.transform.position - Vector3.forward * 3f;
            var y = Yol(a, b); Assert.AreEqual(NavMeshPathStatus.PathComplete, y.status);
            float l = 0; for (int i = 1; i < y.corners.Length; i++) l += Vector3.Distance(y.corners[i - 1], y.corners[i]);
            Assert.Greater(l, Vector3.Distance(Yer(a), Yer(b)) + 1f, "duvarın içinden geçmemeli, dolanmalı");
            var kn = Object.FindFirstObjectByType<KorunanNesne>().transform.position;
            bool ic = NavMesh.SamplePosition(kn, out var h, 0.3f, NavMesh.AllAreas);
            Assert.IsFalse(ic, $"korunan nesnenin içi yürünemez (bulunan {h.position}, nesne {kn})");
            yield return null;
        }
    }
}
