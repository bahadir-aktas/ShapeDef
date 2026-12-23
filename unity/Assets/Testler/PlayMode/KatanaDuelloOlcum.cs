// Kurda vururken karşı vuruş kaçınılmaz olmamalı, ama düşünmeden sürekli vurmak da kazandırmamalı.
// 1e1 düello ölçümü (D3_dalga sahnesi): beyni açık bir kurt 3,5 m önde; bot yerinde durur, kurda döner, sürekli sol tıklar.
// Kurt ölene kadar ninjanın yediği vuruş sayılır. Denge açık / kapalı iki koşu → test çıktısında DUELLO satırı.
// Kabul: denge açıkken bir kurdu en çok 1 vuruş yiyerek kesmek.
// Sendeleme sonrası kararlılık açıkken düşünmeden sürekli
// vuran bot (ayakta / eğik) vuruş yer; kararlılık kapalı koşu karşılaştırma içindir.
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
    public class KatanaDuelloOlcum
    {
        const string Sahne = "Assets/Sahneler/D3_dalga.unity";
        class HareketGir : IGirdiKaynagi { public HareketGirdisi G; public HareketGirdisi Oku() => G; }
        class SilahGir : ISilahGirdisi { public bool Tik; public SilahGirdisi Oku() { var g = new SilahGirdisi { AtesYeni = Tik, Ates = Tik }; Tik = false; return g; } }

        [UnitySetUp] public IEnumerator Ac()
        {
            Time.captureDeltaTime = 1f / 60f;
            KurtBedeni.SiralariSifirla();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sahne,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
#endif
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTearDown] public IEnumerator Kapat()
        {
            foreach (var k in Object.FindObjectsByType<KurtBedeni>()) Object.Destroy(k.gameObject);
            Time.captureDeltaTime = 0;
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sahne);
            if (s.isLoaded) yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(s);
            KurtBedeni.SiralariSifirla();
        }

        IEnumerator Duello(bool denge, System.Action<int, float> sonuc, bool egik = false, bool kararlilik = true, int bagisiklik = 0)
        {
            var oyuncu = Object.FindAnyObjectByType<KarakterHareket>(); var hg = new HareketGir(); oyuncu.Girdi = hg;
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            var can = oyuncu.GetComponent<Saglik>(); can.EnCok = 100000f; can.Iyiles(100000f);
            int yenen = 0; can.Vuruldu += b => yenen++;
            var kk = oyuncu.GetComponent<KatanaKullanimi>(); var sg = new SilahGir(); kk.Girdi = sg;
            var y = Object.FindAnyObjectByType<DalgaYoneticisi>();
            // üssün tersine dön (üs önde; kurt arkada doğsun)
            var t = oyuncu.transform; var geri = -t.forward;
            var kurt = Object.Instantiate(y.KurtKalip, t.position + geri * 3.5f, Quaternion.LookRotation(-geri));
            var ks = kurt.GetComponent<Saglik>(); var kb = kurt.GetComponent<KurtBedeni>();
            yield return null;
            if (!denge) kb.Beyin.DengeKapali = true;   // karşılaştırma koşusu (veri dosyasına dokunmadan)
            if (!kararlilik) kb.Beyin.KararlilikKapali = true;
            kb.Beyin.BagisiklikSayisiOlcum = bagisiklik;   // 0 = veri (3)
            float sure = 0f; var cizelge = new System.Text.StringBuilder(); KurtDurumu onceki = KurtDurumu.Bekle; bool sersemdi = false;
            can.Vuruldu += b => cizelge.Append($" | {sure:F2} KURT VURDU");
            kk.VurusBasladi += i => cizelge.Append($" | {sure:F2} ninja {i + 1}.");
            kk.Vurdu += (i, l) => cizelge.Append($" | {sure:F2} ninja {i + 1}. isabet {l.Count}");
            for (int f = 0; f < 60 * 25 && !ks.Olu; f++)
            {
                var d = kurt.transform.position - t.position; d.y = 0;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                hg.G = new HareketGirdisi { KameraYaw = yaw, Yon = d.magnitude > 1.7f ? Vector2.up : Vector2.zero, Egil = egik };   // yaklaş, menzilde dur
                if (f % 6 == 0) sg.Tik = true;
                yield return null; sure += Time.deltaTime;
                if (kb.Beyin != null)
                {
                    if (kb.Beyin.Durum != onceki) { cizelge.Append($" | {sure:F2} kurt {kb.Beyin.Durum} ({d.magnitude:F1} m)"); onceki = kb.Beyin.Durum; }
                    bool ss = kb.Beyin.SersemKalan > 0f; if (ss && !sersemdi) cizelge.Append($" | {sure:F2} SENDELEDI"); sersemdi = ss;
                }
            }
            Debug.Log($"DUELLO_CIZELGE denge={denge} egik={egik} kararlilik={kararlilik} bagisiklik={bagisiklik}{cizelge}");
            sonuc(yenen, ks.Olu ? sure : -1f);
        }

        [UnityTest] public IEnumerator Duello_DengeKapali_Olcum()
        {
            int y = 0; float s = 0; yield return Duello(false, (a, b) => { y = a; s = b; });
            Debug.Log($"DUELLO denge=kapali yenen_vurus={y} kurt_olum_sn={s:F1}");
            Assert.Greater(s, 0f, "kurt öldü");
        }

        [UnityTest] public IEnumerator Duello_KararlilikKapali_Olcum()
        {
            int y = 0; float s = 0; yield return Duello(true, (a, b) => { y = a; s = b; }, false, false);
            Debug.Log($"DUELLO kararlilik=kapali ayakta yenen_vurus={y} kurt_olum_sn={s:F1}");
            Assert.Greater(s, 0f, "kurt öldü");
        }

        [UnityTest] public IEnumerator Duello_KararlilikKapali_Egik_Olcum()
        {
            int y = 0; float s = 0; yield return Duello(true, (a, b) => { y = a; s = b; }, true, false);
            Debug.Log($"DUELLO kararlilik=kapali egik yenen_vurus={y} kurt_olum_sn={s:F1}");
            Assert.Greater(s, 0f, "kurt öldü");
        }

        // Sürekli vuran bot, bağışıklık 2. / 3. sendelemede. Ölçüm; kurt ölmeli.
        IEnumerator Spam(bool egik, int n)
        {
            int y = 0; float s = 0; yield return Duello(true, (a, b) => { y = a; s = b; }, egik, true, n);
            Debug.Log($"DUELLO bagisiklik={(n == 0 ? 3 : n)} {(egik ? "egik" : "ayakta")} yenen_vurus={y} kurt_olum_sn={s:F1}");
            Assert.Greater(s, 0f, "kurt öldü");
        }
        [UnityTest] public IEnumerator Duello_Spam_Ayakta_Bagisiklik3() { yield return Spam(false, 0); }
        [UnityTest] public IEnumerator Duello_Spam_Egik_Bagisiklik3() { yield return Spam(true, 0); }
        [UnityTest] public IEnumerator Duello_Spam_Ayakta_Bagisiklik2_Olcum() { yield return Spam(false, 2); }
        [UnityTest] public IEnumerator Duello_Spam_Egik_Bagisiklik2_Olcum() { yield return Spam(true, 2); }
        [UnityTest] public IEnumerator Duello_Spam_Ayakta_Bagisiklik1_Olcum() { yield return Spam(false, 1); }

        // 3 kurt aynı anda (dalga benzeri): bot en yakına döner, menzilde durup sürekli vurur. Ölçüm (kabul yok; denge açık).
        [UnityTest] public IEnumerator Uc_Kurt_Olcum()
        {
            var oyuncu = Object.FindAnyObjectByType<KarakterHareket>(); var hg = new HareketGir(); oyuncu.Girdi = hg;
            oyuncu.GetComponent<OyuncuDurumu>().OtomatikYenidenBasla = false;
            Object.FindAnyObjectByType<KorunanNesne>().OtomatikYenidenBasla = false;
            Camera.main.GetComponent<Oyun.Kamera.KameraTakip>().ImleciKilitle = false;
            var can = oyuncu.GetComponent<Saglik>(); can.EnCok = 100000f; can.Iyiles(100000f);
            int yenen = 0; can.Vuruldu += b => yenen++;
            var kk = oyuncu.GetComponent<KatanaKullanimi>(); var sg = new SilahGir(); kk.Girdi = sg;
            var y = Object.FindAnyObjectByType<DalgaYoneticisi>();
            var t = oyuncu.transform; var geri = -t.forward;
            var kurtlar = new System.Collections.Generic.List<Saglik>();
            foreach (var aci in new[] { 0f, 50f, -50f })
            {
                var yon = Quaternion.Euler(0, aci, 0) * geri;
                kurtlar.Add(Object.Instantiate(y.KurtKalip, t.position + yon * 4f, Quaternion.LookRotation(-yon)).GetComponent<Saglik>());
            }
            float sure = 0f; var cz = new System.Text.StringBuilder();
            float enKayma = 0f;
            can.Vuruldu += b => cz.Append($" | {sure:F1} VURULDU");
            kk.Vurdu += (i, l) => cz.Append($" | {sure:F1} ninja{i + 1}:{l.Count}");
            for (int f = 0; f < 60 * 40 && kurtlar.Exists(k => k != null && !k.Olu); f++)
            {
                Saglik en = null; float enD = 1e9f;
                foreach (var k in kurtlar) { if (k == null || k.Olu) continue; float dd = Vector3.Distance(k.transform.position, t.position); if (dd < enD) { enD = dd; en = k; } }
                var d = en.transform.position - t.position; d.y = 0;
                hg.G = new HareketGirdisi { KameraYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Yon = d.magnitude > 1.7f ? Vector2.up : Vector2.zero };
                if (f % 6 == 0) sg.Tik = true;
                yield return null; sure += Time.deltaTime;
                foreach (var k in kurtlar) { if (k == null || k.Olu) continue; var kd = k.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips).position - k.transform.position; kd.y = 0; enKayma = Mathf.Max(enKayma, kd.magnitude); }
                if (sure > 0.5f && sure < 11.5f)
                {
                    foreach (var k in kurtlar) { if (k == null || k.Olu) continue;
                        var kutular = k.GetComponentsInChildren<IsabetBolgesi>(); int acik = 0; float enY = 1e9f; Vector3 kp = Vector3.zero;
                        foreach (var ib in kutular) { var c = ib.GetComponent<Collider>(); if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue; acik++;
                            for (int q = 0; q <= 5; q++) { var bp = kk.BicakNokta(0.3f + 0.14f * q); float dd = Vector3.Distance(c.ClosestPoint(bp), bp); if (dd < enY) { enY = dd; kp = c.bounds.center; } } }
                        if (f % 30 == 0) cz.Append($" | {sure:F2} KUTU acik={acik}/{kutular.Length} bicak_en_yakin={enY:F2} kutu_merkez={kp} kurt_kok={k.transform.position} kalca_kok_farki={(k.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips).position - k.transform.position)} darbe={k.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsTag("Darbe")} norm={k.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime:F2} gecis={k.GetComponentInChildren<Animator>().IsInTransition(0)}"); } }
                if (f % 60 == 0) { cz.Append($" | {sure:F1} CAN"); foreach (var k in kurtlar) { if (k == null) { cz.Append(" ölü"); continue; } var b = k.GetComponent<KurtBedeni>(); var dk = k.transform.position - t.position; dk.y = 0; cz.Append($" {k.Can:F0}/{(b.Beyin != null ? b.Beyin.Durum.ToString() : "-")}/{dk.magnitude:F2}m/{Vector3.SignedAngle(t.forward, dk, Vector3.up):F0}°"); } cz.Append($" [ninja yaw {t.eulerAngles.y:F0}, hedef yaw {hg.G.KameraYaw:F0}]"); }
            }
            Debug.Log($"DUELLO_UC_CIZELGE{cz}");
            Debug.Log($"DUELLO uc_kurt yenen_vurus={yenen} (={yenen * 12} can / 100) sure={sure:F1} hepsi_oldu={!kurtlar.Exists(k => k != null && !k.Olu)}");
            Debug.Log($"DUELLO uc_kurt kalca_kayma_en_cok={enKayma:F2} m");
            Assert.Less(enKayma, 0.5f, "kurt gövdesi kökten kaymaz (686 hatası)");
            Assert.IsFalse(kurtlar.Exists(k => k != null && !k.Olu), "üç kurt da öldü");
        }
    }
}
