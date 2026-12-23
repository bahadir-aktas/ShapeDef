// KameraTakip gerçek sahnede: takip, duvar, kameraya göre yön.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Karakter;
using Oyun.Kamera;

// Test yalıtımı: TearDown'da DestroyImmediate (Destroy bir sonraki kareye kalır, sonraki testin karakteri eskisinin
// kapsülüne çarpıp havaya itilir).
namespace Oyun.Testler
{
    public class KameraOyunTestleri
    {
        class TestGirdisi : IGirdiKaynagi
        {
            public HareketGirdisi G; public Transform Kam;
            public HareketGirdisi Oku() { var g = G; g.KameraYaw = Kam.eulerAngles.y; return g; }
        }

        GameObject kok, kar, kamGo;
        KarakterHareket kh;
        KameraTakip kt;
        TestGirdisi girdi;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube); z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(80, 0.1f, 80);
            kar = new GameObject("Kar"); kar.transform.SetParent(kok.transform);
            kar.AddComponent<CharacterController>();
            kh = kar.AddComponent<KarakterHareket>();
            kamGo = new GameObject("Kamera"); kamGo.transform.SetParent(kok.transform);
            kamGo.AddComponent<Camera>();
            kt = kamGo.AddComponent<KameraTakip>();
            kt.Hedef = kar.transform;
            kt.ImleciKilitle = false;
            girdi = new TestGirdisi { Kam = kamGo.transform };
            kh.Girdi = girdi;
            yield return Kare(20);
        }

        [TearDown]
        public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        static IEnumerator Kare(int n) { for (int i = 0; i < n; i++) yield return null; }
        float Mesafe => Vector3.Distance(kamGo.transform.position, kar.transform.position + Vector3.up * kt.PivotYukseklik);
        // omuz kaydırması da uzaklığa girer (3,0 m + 0,6 omuz → 3,06 m)
        float Beklenen => new Vector2(kt.Mesafe, kt.Omuz).magnitude;

        [UnityTest]
        public IEnumerator Basta_KarakterinArkasinda_IstenenMesafede()
        {
            Assert.AreEqual(Beklenen, Mesafe, 0.05f);
            Assert.Less(kamGo.transform.position.z, kar.transform.position.z, "Kamera arkada (−Z)");
            yield return null;
        }

        [UnityTest]
        public IEnumerator KarakterIlerleyince_TakipEder()
        {
            girdi.G.Yon = Vector2.up;
            yield return Kare(90);
            girdi.G.Yon = Vector2.zero;
            yield return Kare(30);
            Assert.AreEqual(Beklenen, Mesafe, 0.1f, "Takipte mesafe korunur");
            Assert.Less(kamGo.transform.position.z, kar.transform.position.z);
        }

        [UnityTest]
        public IEnumerator Kamera90Donunce_W_KameraYonune()
        {
            kt.Yaw = 90f;
            yield return Kare(5);
            float x0 = kar.transform.position.x;
            girdi.G.Yon = Vector2.up;
            yield return Kare(60);
            Assert.Greater(kar.transform.position.x - x0, 2f, "Kamera +X'e bakarken W → +X");
        }

        // Zıplarken kamera karakterle birlikte sert inip kalkmaz.
        [UnityTest]
        public IEnumerator Ziplarken_KameraDikeyiYumusak()
        {
            float kamY0 = kamGo.transform.position.y, karY0 = kar.transform.position.y;
            girdi.G.Zipla = true; yield return null; girdi.G.Zipla = false;
            float enKar = 0, enKam = 0;
            for (int i = 0; i < 70; i++)
            {
                yield return null;
                enKar = Mathf.Max(enKar, kar.transform.position.y - karY0);
                enKam = Mathf.Max(enKam, kamGo.transform.position.y - kamY0);
            }
            Assert.Greater(enKar, 1.0f, "Karakter zıpladı");
            Assert.Less(enKam, enKar * 0.75f, $"Kamera dikeyde karakterden daha az oynamalı (yumuşatma) — karakter {enKar:F2} m, kamera {enKam:F2} m");
            yield return Kare(60);
            Assert.AreEqual(kamY0, kamGo.transform.position.y, 0.05f, "İnişten sonra yerine oturur");
        }

        [UnityTest]
        public IEnumerator DuvarArayaGirince_KameraDuvarinOnunde()
        {
            // karakterin 2 m arkasına duvar (kamera mesafesi > 2 m)
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube); d.transform.SetParent(kok.transform);
            d.transform.position = new Vector3(0, 2, -2f); d.transform.localScale = new Vector3(10, 4, 0.4f);
            yield return Kare(30);
            Assert.Greater(kamGo.transform.position.z, -1.8f, "Kamera duvarın içinde/arkasında olmamalı");
            Assert.IsFalse(Physics.CheckSphere(kamGo.transform.position, 0.1f), "Kamera bir çarpışma kutusunun içinde");
            Object.DestroyImmediate(d);
            yield return Kare(90);
            Assert.AreEqual(Beklenen, Mesafe, 0.15f, "Duvar kalkınca istenen mesafeye döner");
        }
    }
}
