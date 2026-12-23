// Oyunda ninja + tabanca: ateş kurdu vurur, koşarken ateş yok, R doldurur (animasyon süresi),
// yürüme 1,52 / Shift koşu 5 m/s, koşarken tabanca üst katmanı kapanır, nişanda kamera yaklaşır.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Kamera;
using Oyun.Karakter;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class SilahOyunTestleri
    {
        class HGirdi : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }
        class SGirdi : ISilahGirdisi { public SilahGirdisi G; public SilahGirdisi Oku() => G; }

        GameObject kok, ninja, kurt;
        HGirdi hg; SGirdi sg;
        SilahKullanimi silah; KarakterHareket kh; KameraTakip kt; Camera kam;

        [UnitySetUp]
        public IEnumerator Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            var z = GameObject.CreatePrimitive(PrimitiveType.Cube); z.transform.SetParent(kok.transform);
            z.transform.position = new Vector3(0, -0.05f, 0); z.transform.localScale = new Vector3(80, 0.1f, 80);
            Physics.SyncTransforms();
#if UNITY_EDITOR
            var np = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            var kp = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/TemelKurt/Kurt_Dusman.prefab");
#else
            GameObject np = null, kp = null;
#endif
            ninja = Object.Instantiate(np, Vector3.zero, Quaternion.identity, kok.transform);
            kh = ninja.GetComponent<KarakterHareket>(); hg = new HGirdi(); kh.Girdi = hg;
            ninja.GetComponent<SilahSecici>().SecAnlik(SilahTuru.Tabanca);   // ninja katanayla başlar; bu testler tabancayı sınar
            silah = ninja.GetComponent<SilahKullanimi>(); sg = new SGirdi(); silah.Girdi = sg; silah.HareketGirdisi = hg;
            var kg = new GameObject("Kamera", typeof(Camera)); kg.transform.SetParent(kok.transform);
            kam = kg.GetComponent<Camera>(); kt = kg.AddComponent<KameraTakip>(); kt.Hedef = ninja.transform; kt.ImleciKilitle = false;
            silah.Kamera = kam;
            kurt = Object.Instantiate(kp, new Vector3(0, 0, 8), Quaternion.Euler(0, 180, 0), kok.transform);   // ninjaya bakan kurt
            for (int i = 0; i < 20; i++) yield return null;
        }

        [TearDown] public void Temizle() { Object.DestroyImmediate(kok); Time.captureDeltaTime = 0; }

        IEnumerator KurdaNisanla()
        {
            // kamerayı kurdun göğsüne çevir (yaw + pitch), bir kare bekle
            var an = kurt.GetComponentInChildren<Animator>();
            for (int i = 0; i < 3; i++)
            {
                var hedef = an.GetBoneTransform(HumanBodyBones.Chest).position;
                var d = hedef - kam.transform.position;
                kt.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                kt.Pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
                yield return null;
            }
        }

        IEnumerator Tikla() { sg.G.Ates = true; sg.G.AtesYeni = true; yield return null; sg.G.AtesYeni = false; sg.G.Ates = false; yield return null; }

        [UnityTest] public IEnumerator Ates_KurduVurur_MermiAzalir()
        {
            yield return KurdaNisanla();
            sg.G.Nisan = true; yield return new WaitForSeconds(0.3f); yield return KurdaNisanla();
            var s = kurt.GetComponent<Saglik>();
            yield return Tikla();
            Assert.AreEqual(14, silah.Cekirdek.Sarjordaki, "bir mermi gitti");
            Assert.Less(s.Can, 400f, "kurt vuruldu");
        }

        [UnityTest] public IEnumerator Kosarken_AtesYok()
        {
            hg.G.Yon = Vector2.up; hg.G.Kos = true;
            yield return new WaitForSeconds(0.5f);
            yield return Tikla();
            Assert.AreEqual(15, silah.Cekirdek.Sarjordaki, "koşarken ateş yok");
        }

        [UnityTest] public IEnumerator R_Doldurur_AnimasyonSuresinde()
        {
            yield return Tikla(); yield return new WaitForSeconds(0.25f); yield return Tikla();
            Assert.AreEqual(13, silah.Cekirdek.Sarjordaki);
            int baslama = 0; silah.DoldurmaBasladi += () => baslama++;   // şarjör sesi bu olayla çalar
            sg.G.DoldurYeni = true; yield return null; sg.G.DoldurYeni = false;
            Assert.IsTrue(silah.Cekirdek.Dolduruyor);
            yield return null; Assert.AreEqual(1, baslama, "şarjör başlayınca bir kez olay");
            yield return new WaitForSeconds(silah.Veri.Degerler.DoldurmaSuresi * 0.8f);
            Assert.IsTrue(silah.Cekirdek.Dolduruyor, "süre dolmadan bitmez");
            yield return new WaitForSeconds(silah.Veri.Degerler.DoldurmaSuresi * 0.3f);
            Assert.AreEqual(15, silah.Cekirdek.Sarjordaki); Assert.AreEqual(148, silah.Cekirdek.Yedekte);
        }

        [UnityTest] public IEnumerator Yurume152_ShiftKosu5()
        {
            hg.G.Yon = Vector2.up;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1.52f, kh.YatayHiz, 0.08f, "tabanca elde yürüme (animasyondan)");
            hg.G.Kos = true;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(5f, kh.YatayHiz, 0.15f, "Shift: koşu");
            Assert.Less(silah.UstAgirlik, 0.1f, "koşarken tabanca katmanı kapalı (tabanca yanda)");
            hg.G.Kos = false;
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(silah.UstAgirlik, 0.9f, "yürürken tabanca karşıya");
        }

        [UnityTest] public IEnumerator Nisanda_KameraYaklasir()
        {
            yield return new WaitForSeconds(0.2f);
            float uzak = Vector3.Distance(kam.transform.position, ninja.transform.position + Vector3.up * kt.PivotYukseklik);
            sg.G.Nisan = true;
            yield return new WaitForSeconds(0.5f);
            float yakin = Vector3.Distance(kam.transform.position, ninja.transform.position + Vector3.up * kt.PivotYukseklik);
            Assert.IsTrue(silah.Nisanda);
            Assert.Less(yakin, uzak - 0.8f, "nişanda kamera omuza yaklaşır");
            Assert.Less(kam.fieldOfView, 55f, "nişanda görüş daralır");
        }

        // Tutuş IK'sı oyunda — nişan dışı yüksek hazır, nişanda İkizkenar (namlu nişangâh
        // noktasına), koşu / şarjör IK kapalı, ateşte geri tepme.
        NisanIK IK => ninja.GetComponentInChildren<NisanIK>();

        [UnityTest] public IEnumerator Tutus_NisanDisi_YuksekHazir()
        {
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(TutusModu.YuksekHazir, IK.Mod);
            Assert.Greater(IK.EtkinAgirlik, 0.9f);
            float alt = IK.GozNoktasi.y - IK.NisanNoktasi.position.y;
            Assert.That(alt * 100f, Is.InRange(20f, 45f), $"silah göğüs önünde (IK çağrı {IK.IKCagri}, uygulama {IK.IKUygulama}, kalibre {IK.Kalibre}, w {IK.EtkinAgirlik:F2}, silah {IK.Silah != null})");
            hg.G.Yon = Vector2.up; yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(TutusModu.YuksekHazir, IK.Mod, "yürürken de yüksek hazır");
        }

        [UnityTest] public IEnumerator Tutus_Nisanda_NamluNisangahaBakar()
        {
            yield return KurdaNisanla();
            sg.G.Nisan = true; yield return new WaitForSeconds(0.5f); yield return KurdaNisanla();
            Assert.AreEqual(TutusModu.Nisan, IK.Mod);
            Assert.Greater(IK.NisanT, 0.95f, "nişana geçiş bitti");
            Assert.IsTrue(IK.HedefNokta.HasValue, "nişangâh noktası verildi");
            var n = IK.NisanNoktasi.position;
            Assert.Less(Vector3.Angle(IK.Silah.forward, IK.HedefNokta.Value - n), 3f, "namlu nişangâhın gösterdiği noktaya");
            var cizgi = (IK.HedefNokta.Value - IK.GozNoktasi).normalized; var v = n - IK.GozNoktasi;
            Assert.Less((v - Vector3.Dot(v, cizgi) * cizgi).magnitude * 100f, 4f, "gez-arpacık göz çizgisinde");
        }

        [UnityTest] public IEnumerator Tutus_KosuVeSarjor_IKKapali()
        {
            hg.G.Yon = Vector2.up; hg.G.Kos = true; yield return new WaitForSeconds(0.6f);
            Assert.Less(IK.EtkinAgirlik, 0.1f, "koşarken tabanca yanda (IK kapalı)");
            hg.G.Kos = false; hg.G.Yon = Vector2.zero; yield return new WaitForSeconds(0.5f);
            Assert.Greater(IK.EtkinAgirlik, 0.9f);
            yield return Tikla(); yield return new WaitForSeconds(0.3f);
            sg.G.DoldurYeni = true; yield return null; sg.G.DoldurYeni = false;
            yield return new WaitForSeconds(0.4f);
            Assert.Less(IK.EtkinAgirlik, 0.1f, "şarjör değiştirirken IK kapalı (animasyon)");
            yield return new WaitForSeconds(silah.Veri.Degerler.DoldurmaSuresi);
            Assert.Greater(IK.EtkinAgirlik, 0.9f, "şarjör bitince tutuşa döner");
        }

        [UnityTest] public IEnumerator Tutus_Ates_GeriTepme()
        {
            sg.G.Nisan = true; yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, IK.TepmeMiktari, 1e-3f);
            yield return Tikla();
            Assert.Greater(IK.TepmeMiktari, 0.3f, "ateşte silah kısa kalkar");
            yield return new WaitForSeconds(0.4f);
            Assert.Less(IK.TepmeMiktari, 0.05f, "geri toparlanır");
        }
    }
}
