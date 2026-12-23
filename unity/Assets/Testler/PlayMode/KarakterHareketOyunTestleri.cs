// KarakterHareket gerçek fizikte (CharacterController).
// Her test kendi küçük dünyasını kurar; karakter TestGirdisi (IGirdiKaynagi) ile sürülür → oyuncu/yapay zekâ/ağ ile aynı yol.
// Zaman: Time.captureDeltaTime = 1/60 → her kare tam 1/60 sn (arka planda hızlı ve tekrarlanabilir).
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Oyun.Karakter;

// Test yalıtımı: TearDown'da DestroyImmediate (Destroy bir sonraki kareye kalır, sonraki testin karakteri eskisinin
// kapsülüne çarpıp havaya itilir).
namespace Oyun.Testler
{
    public class KarakterHareketOyunTestleri
    {
        class TestGirdisi : IGirdiKaynagi
        {
            public HareketGirdisi G;
            public HareketGirdisi Oku() => G;
        }

        GameObject kok;
        TestGirdisi girdi;
        KarakterHareket kh;

        [SetUp]
        public void Kur()
        {
            Time.captureDeltaTime = 1f / 60f;
            kok = new GameObject("TestDunyasi");
            Kutu("Zemin", new Vector3(0, -0.05f, 0), new Vector3(80, 0.1f, 80), Quaternion.identity);
        }

        [TearDown]
        public void Temizle()
        {
            Object.DestroyImmediate(kok);
            Time.captureDeltaTime = 0;
        }

        GameObject Kutu(string ad, Vector3 konum, Vector3 boyut, Quaternion don)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = ad; go.transform.SetParent(kok.transform);
            go.transform.SetPositionAndRotation(konum, don);
            go.transform.localScale = boyut;
            return go;
        }

        void Rampa(float derece, float z0)
        {
            const float boy = 8f; float r = derece * Mathf.Deg2Rad;
            Kutu("Rampa", new Vector3(0, Mathf.Sin(r) * boy / 2, z0 + Mathf.Cos(r) * boy / 2), new Vector3(3, 0.2f, boy), Quaternion.Euler(-derece, 0, 0));
        }

        IEnumerator Karakter(Vector3 konum)
        {
            var go = new GameObject("TestKarakter");
            go.transform.SetParent(kok.transform);
            go.transform.position = konum;
            go.AddComponent<CharacterController>();
            kh = go.AddComponent<KarakterHareket>();
            girdi = new TestGirdisi();
            kh.Girdi = girdi;
            yield return Kare(20);   // yere otursun
        }

        static IEnumerator Kare(int n) { for (int i = 0; i < n; i++) yield return null; }
        static IEnumerator Sure(float sn) => Kare(Mathf.RoundToInt(sn * 60f));

        Vector3 P => kh.transform.position;

        [UnityTest]
        public IEnumerator Duz_IkiSaniyeIleri()
        {
            yield return Karakter(Vector3.zero);
            float z0 = P.z;
            girdi.G.Yon = Vector2.up;
            yield return Sure(2f);
            float hiz = kh.Degerler.Hiz;
            Assert.That(P.z - z0, Is.InRange(2f * hiz * 0.9f, 2f * hiz * 1.01f), "2 sn'de ~2 × hız yol");
            Assert.AreEqual(0f, P.y, 0.05f, "Zeminde kalmalı");
        }

        [UnityTest]
        public IEnumerator Rampa20_Cikar()
        {
            Rampa(20f, 3f);
            yield return Karakter(Vector3.zero);
            girdi.G.Yon = Vector2.up;
            yield return Sure(2.2f);
            Assert.Greater(P.y, 1.2f, "20° rampaya çıkabilmeli");
        }

        [UnityTest]
        public IEnumerator Rampa40_Cikamaz()
        {
            Rampa(40f, 3f);
            yield return Karakter(Vector3.zero);
            girdi.G.Yon = Vector2.up;
            yield return Sure(3f);
            Assert.Less(P.y, 0.6f, "40° rampaya çıkamamalı (eğim sınırı)");
        }

        [UnityTest]
        public IEnumerator Merdiven18cm_Cikar()
        {
            for (int i = 0; i < 8; i++)
                Kutu("Basamak", new Vector3(0, 0.09f * (i + 1), 3f + i * 0.35f), new Vector3(3, 0.18f * (i + 1), 0.35f), Quaternion.identity);
            yield return Karakter(Vector3.zero);
            // Karakter merdiveni 1 sn'de çıkıp diğer uçtan inebilir → son y değil EN YÜKSEK y ölçülür.
            girdi.G.Yon = Vector2.up;
            float enYuksek = 0f;
            for (int i = 0; i < 150; i++) { yield return null; enYuksek = Mathf.Max(enYuksek, P.y); }
            Assert.Greater(enYuksek, 1.2f, "18 cm basamaklı merdiveni çıkabilmeli");
        }

        [UnityTest]
        public IEnumerator Kutu1m_YuruyerekGecilmez_ZiplayincaUstune()
        {
            Kutu("Kutu1m", new Vector3(0, 0.5f, 3f), new Vector3(2, 1, 2), Quaternion.identity);
            yield return Karakter(Vector3.zero);
            girdi.G.Yon = Vector2.up;
            yield return Sure(1.5f);
            Assert.Less(P.z, 2.1f, "1 m kutunun içinden/üstünden yürüyerek geçmemeli");
            Assert.Less(P.y, 0.2f);
            // Kutuya dibinden zıplayınca yan yüze çarpar (yükselirken y < 1 m). Hesap: v0≈6 m/s,
            // y(t) = 6t − 7,5t² > 1 m için t ∈ (0,23; 0,57) sn → 5 m/s'de kutu yüzünden ~1,2–2,8 m önce zıplanmalı → 1,9 m.
            var cc = kh.GetComponent<CharacterController>();
            cc.enabled = false;   // CharacterController açıkken konum doğrudan değiştirilemez
            kh.transform.position = new Vector3(0, 0.05f, -4f);
            cc.enabled = true;
            girdi.G.Yon = Vector2.zero;
            yield return Kare(20);
            Assert.AreEqual(-4f, P.z, 0.05f, "Işınlama tutmadı");
            const float yuzZ = 2f;   // kutu ön yüzü
            girdi.G.Yon = Vector2.up;
            for (int i = 0; i < 180 && P.z < yuzZ - 1.9f; i++) yield return null;
            girdi.G.Zipla = true; yield return Kare(2); girdi.G.Zipla = false;
            // ileri basılı kalırsa kutunun üstünden atlayıp diğer yana iner → kutu üstüne gelince bırak
            for (int i = 0; i < 90 && P.z < yuzZ + 0.6f; i++) yield return null;
            girdi.G.Yon = Vector2.zero; yield return Sure(0.8f);
            Assert.AreEqual(1f, P.y, 0.1f, $"Zıplayınca 1 m kutunun üstüne çıkmalı (son konum {P})");
        }

        // Duvara dayanırken motor hızı 5 m/s kalırsa bırakınca karakter kayar (kutu testinde 27 cm).
        [UnityTest]
        public IEnumerator DuvaraDayaninca_HizSifir_BirakincaKaymaz()
        {
            Kutu("Duvar", new Vector3(0, 1f, 3f), new Vector3(6, 2, 0.5f), Quaternion.identity);
            yield return Karakter(Vector3.zero);
            girdi.G.Yon = Vector2.up;
            yield return Sure(1.5f);
            Assert.Less(kh.YatayHiz, 0.8f, "Duvara dayanınca yatay hız ~0 olmalı (animasyon yerinde koşmasın)");
            float z = P.z;
            girdi.G.Yon = Vector2.zero;
            yield return Sure(0.5f);
            Assert.AreEqual(z, P.z, 0.03f, "Tuş bırakınca geri/ileri kaymamalı");
        }

        [UnityTest]
        public IEnumerator Zipla_GercekFizikteTepe()
        {
            yield return Karakter(Vector3.zero);
            float y0 = P.y, enYuksek = y0;
            girdi.G.Zipla = true; yield return null; girdi.G.Zipla = false;
            for (int i = 0; i < 120; i++) { yield return null; enYuksek = Mathf.Max(enYuksek, P.y); }
            Assert.AreEqual(kh.Degerler.ZiplamaYuksekligi, enYuksek - y0, 0.06f, "Tepe ≈ zıplama yüksekliği");
            Assert.AreEqual(y0, P.y, 0.05f, "Yere geri inmeli");
        }

        [UnityTest]
        public IEnumerator Kapsul_AyardanBoyut()
        {
            yield return Karakter(Vector3.zero);
            var cc = kh.GetComponent<CharacterController>();
            Assert.AreEqual(kh.Degerler.KapsulYukseklik, cc.height, 1e-3f);
            Assert.AreEqual(kh.Degerler.KapsulYukseklik / 2f, cc.center.y, 1e-3f, "Kapsül tabanı ayakta (kök = ayak)");
            Assert.AreEqual(kh.Degerler.EgimSiniri, cc.slopeLimit, 1e-3f);
        }
    }
}
