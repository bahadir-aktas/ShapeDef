// Dalga yöneticisi (sahne): DalgaCekirdek'in doğma komutlarını doğma noktalarında prefab olarak çıkarır,
// ölümleri çekirdeğe bildirir, üstte dalga sayacı / hazırlık geri sayımı / kalan düşman yazar.
// G = hazırlığı atla (erken başlat). Oyuncu ölünce ya da üs düşünce doğma durur (sahne zaten yeniden başlar).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Oyun.Savas;

namespace Oyun.Dalga
{
    public class DalgaYoneticisi : MonoBehaviour
    {
        public DalgaVerisi Veri;
        public GameObject KurtKalip, TavukKalip;
        [Tooltip("Boşsa sahnedeki tüm doğma noktaları (ada göre)")] public List<DogmaNoktasi> Noktalar = new();

        [Tooltip("Ölen düşmandan düşme oranları")] public DusmeAyari Dusme = new DusmeAyari();
        public Material SiringaMalzeme, PaketMalzeme;
        [Tooltip("Ölünce dalga tekrarından önce hazırlık (sn)")] public float TekrarHazirlik = 10f;
        [Tooltip("Kazanınca baştan başlamadan önce (sn) — sonuç tablosu görünür")] public float KazanincaBastan = 8f;
        public DalgaCekirdek Cekirdek { get; private set; }
        readonly List<GameObject> canlilar = new(); readonly System.Random zar = new();
        float usBasta = -1f; int sarjorBasta = -1, yedekBasta = -1; float kazanmaSayac = -1f;
        readonly Dictionary<GameObject, Vector3> dogduguYer = new();
        int siradaki; KorunanNesne us; OyuncuDurumu oyuncu; float kazanmaYazisi;

        public Vector3 DogduguYer(GameObject g) => dogduguYer.TryGetValue(g, out var p) ? p : g.transform.position;

        void Awake()
        {
            Cekirdek = new DalgaCekirdek(Veri != null ? Veri.Ayar : new DalgaAyari());
            Cekirdek.Kazanildi += () => { kazanmaYazisi = 6f; kazanmaSayac = KazanincaBastan; };
            Cekirdek.DalgaBasladi += n => AnlikKaydet();
        }

        void Start()
        {
            if (Noktalar.Count == 0) { Noktalar.AddRange(FindObjectsByType<DogmaNoktasi>(FindObjectsSortMode.None)); Noktalar.Sort((x, y) => string.CompareOrdinal(x.name, y.name)); }
            us = FindFirstObjectByType<KorunanNesne>(); oyuncu = FindFirstObjectByType<OyuncuDurumu>();
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.gKey.wasPressedThisFrame) Cekirdek.ErkenBaslat();
            if ((us != null && us.Dustu) || (oyuncu != null && oyuncu.Olu)) return;
            foreach (var t in Cekirdek.Guncelle(Time.deltaTime)) Dogur(t);
            if (kazanmaYazisi > 0f) kazanmaYazisi -= Time.deltaTime;
            if (kazanmaSayac > 0f) { kazanmaSayac -= Time.deltaTime; if (kazanmaSayac <= 0f) UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name); }
        }

        void Dogur(DusmanTuru t)
        {
            var kalip = t == DusmanTuru.Tavuk ? TavukKalip : KurtKalip;
            if (kalip == null || Noktalar.Count == 0) { Cekirdek.Oldu(); return; }
            var n = Noktalar[siradaki++ % Noktalar.Count];
            var r = Random.insideUnitCircle * n.Yaricap;
            var p = n.transform.position + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) p = h.position;
            var hedef = us != null ? us.transform.position : Vector3.zero;
            var g = Instantiate(kalip, p, Quaternion.LookRotation(new Vector3(hedef.x - p.x, 0f, hedef.z - p.z) + Vector3.forward * 1e-4f));
            g.name = (t == DusmanTuru.Tavuk ? "Tavuk_" : "Kurt_") + Cekirdek.DalgaNo + "_" + siradaki;
            dogduguYer[g] = p; canlilar.Add(g);
            var s = g.GetComponent<Saglik>();
            if (s != null)
            {
                bool sayildi = false;
                s.Oldu += () =>
                {
                    if (sayildi) return; sayildi = true; Cekirdek.Oldu(); canlilar.Remove(g);
                    var d = Dusme.Dus(s.Tur, zar.NextDouble());
                    if (d.HasValue) YerdekiEsya.Olustur(d.Value, new Vector3(g.transform.position.x, p.y, g.transform.position.z), Dusme.YerdeKalma, d.Value == UrunTuru.Siringa ? SiringaMalzeme : PaketMalzeme);
                };
            }
        }

        // ---------- bedelli tekrar: ölünce dalga başı, para −%25, dalga ölüm başına −%10 (en çok −%30)
        void AnlikKaydet()
        {
            if (us != null) usBasta = us.Can.Can;
            var sk = oyuncu != null ? oyuncu.GetComponent<Oyun.Silah.SilahKullanimi>() : null;
            if (sk != null && sk.Cekirdek != null) { sarjorBasta = sk.Cekirdek.Sarjordaki; yedekBasta = sk.Cekirdek.Yedekte; }
        }

        public bool DalgaSurerken => Cekirdek.Evre == DalgaEvresi.Dalga;
        public int BeklenenKayip { get { var s = FindFirstObjectByType<OyuncuSkoru>(); return s == null ? 0 : Mathf.FloorToInt(s.Cuzdan.Para * 0.25f); } }
        public string TekrarOzeti()
        {
            if (!DalgaSurerken) return "hazırlıktan devam";
            return "dalga " + Cekirdek.DalgaNo + " baştan  ·  para −" + BeklenenKayip + "  ·  dalga %" + Mathf.RoundToInt(100f * (1f - Mathf.Max(0.7f, Cekirdek.Kolaylasma - 0.1f))) + " kolay";
        }

        /// OyuncuDurumu ölüm ekranından sonra çağırır.
        public void OyuncuOlduTekrarla(OyuncuDurumu o)
        {
            bool surerken = DalgaSurerken;
            foreach (var g in canlilar) if (g != null) Destroy(g);
            canlilar.Clear();
            if (surerken)
            {
                var s = FindFirstObjectByType<OyuncuSkoru>(); if (s != null) s.Cuzdan.Kaybet(0.25f);
                Cekirdek.DalgayiTekrarla(TekrarHazirlik);
                if (us != null && usBasta > 0f && us.Can.Can < usBasta) us.Can.Iyiles(usBasta - us.Can.Can);
                var sk = o.GetComponent<Oyun.Silah.SilahKullanimi>();
                if (sk != null && sk.Cekirdek != null && sarjorBasta >= 0) sk.Cekirdek.CephaneAyarla(sarjorBasta, yedekBasta);
            }
            var b = GameObject.Find("Baslangic");
            o.Dirilt(b != null ? b.transform.position : o.transform.position);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Cekirdek == null) return;
            string ust = Cekirdek.Evre == DalgaEvresi.Kazanildi ? "BÜTÜN DALGALAR BİTTİ" : $"DALGA {Cekirdek.DalgaNo} / {Cekirdek.DalgaSayisi}";
            string alt = Cekirdek.Evre switch
            {
                DalgaEvresi.Hazirlik => $"hazırlık {Mathf.CeilToInt(Cekirdek.HazirlikKalan)} sn  ·  [G] hemen başlat",
                DalgaEvresi.Dalga => $"kalan düşman {Cekirdek.Sahada + Cekirdek.DogacakKalan}",
                _ => "tebrikler",
            };
            Oyun.Arayuz.Hud.Dalga(ust, alt);
            if (Cekirdek.Evre == DalgaEvresi.Kazanildi && kazanmaYazisi > 0f) Oyun.Arayuz.Hud.BuyukYazi("Kazandın!", "", Oyun.Arayuz.Hud.T.Para, false);
        }
    }
}
