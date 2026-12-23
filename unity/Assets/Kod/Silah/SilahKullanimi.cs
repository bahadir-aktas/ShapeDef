// Oyuncunun tabancayı kullanması: girdi (sol tık ateş, sağ tık nişan, R doldur),
// AtisCekirdegi, kameradan ekran ortasına ışın (sapmalı), IsabetCozucu, animatör (Ates/Doldur tetikleri, Kos/Nisan/Egim) ve
// tabanca üst katmanı: Shift ile koşarken katman kapanır → tabanca yanda, ateş yok. Sol el IK ağırlığı katmanla.
using System;
using UnityEngine;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Silah
{
    public struct SilahGirdisi
    {
        public bool Ates;       // sol tık basılı
        public bool AtesYeni;   // sol tık bu kare basıldı
        public bool Nisan;      // sağ tık basılı
        public bool DoldurYeni; // R bu kare basıldı
    }

    public interface ISilahGirdisi { SilahGirdisi Oku(); }

    [RequireComponent(typeof(KarakterHareket))]
    public class SilahKullanimi : MonoBehaviour
    {
        public SilahVerisi Veri;
        [Tooltip("ISilahGirdisi uygulayan bileşen (boşsa OyuncuGirdisi).")] public MonoBehaviour GirdiBileseni;
        [Tooltip("Boşsa ana kamera.")] public Camera Kamera;
        [Tooltip("Tabanca üst katmanının açılıp kapanma hızı (1/sn).")] public float KatmanHizi = 8f;

        public ISilahGirdisi Girdi { get; set; }
        /// Koşu bilgisi buradan (boşsa KarakterHareket.Girdi).
        public IGirdiKaynagi HareketGirdisi { get; set; }
        public AtisCekirdegi Cekirdek { get; private set; }
        public bool Nisanda { get; private set; }
        [Tooltip("Eğikken sapma çarpanı (−%30).")]
        public float EgikSapmaCarpani = 0.7f;
        public bool Kosuyor { get; private set; }
        public float UstAgirlik { get; private set; } = 1f;
        public float BakisEgimi { get; private set; }
        /// Her atışta: sonuç, ışın başlangıcı, yönü (efektler dinler).
        public event Action<IsabetSonucu, Vector3, Vector3> AtesEdildi;
        [Tooltip("Market hasar geliştirmesi: 1 + 0,15 × kademe")] public float HasarCarpani = 1f;
        /// Boş tetik (tık sesi).
        public event Action BosTetik;
        /// Şarjör değiştirme başladı (R ya da boşalınca kendiliğinden) — şarjör sesi.
        public event Action DoldurmaBasladi;
        bool oncekiDolduruyor;

        KarakterHareket kh; Animator an; SilahTutus tutus; NisanIK ik; int ustKatman = -1;
        readonly System.Random rnd = new System.Random();
        static readonly int KosId = Animator.StringToHash("Kos"), NisanId = Animator.StringToHash("Nisan"), EgimId = Animator.StringToHash("Egim"),
                            AtesId = Animator.StringToHash("Ates"), DoldurId = Animator.StringToHash("Doldur");

        void Awake()
        {
            kh = GetComponent<KarakterHareket>();
            an = GetComponentInChildren<Animator>();
            tutus = GetComponentInChildren<SilahTutus>();
            ik = GetComponentInChildren<NisanIK>();   // varsa sol eli de o tutar
            if (an != null) ustKatman = an.GetLayerIndex("TabancaUst");
            if (Girdi == null) Girdi = (GirdiBileseni as ISilahGirdisi) ?? GetComponent<OyuncuGirdisi>();
            Cekirdek = new AtisCekirdegi(Veri != null ? Veri.Degerler : new SilahDegerleri(), rnd);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Veri == null) return;
            var g = Girdi != null ? Girdi.Oku() : default;
            var hk = HareketGirdisi ?? kh.Girdi;
            var hg = hk != null ? hk.Oku() : default;
            // kayarken / eğikken koşu sayılmaz (ateş serbest); takla sırasında ateş + nişan yok; eğikken sapma × EgikSapmaCarpani
            var hd = kh.Durum;
            bool takla = hd.TaklaAktif;
            Kosuyor = hg.Kos && kh.YatayHiz > 0.5f && !hd.KaymaAktif && !hd.Egik;
            var durus = AtisCekirdegi.DurusBul(kh.YatayHiz, kh.Yerde, Kosuyor);
            Nisanda = g.Nisan && !Kosuyor && !Cekirdek.Dolduruyor && !takla;
            Cekirdek.SapmaCarpani = hd.Egik ? EgikSapmaCarpani : 1f;
            Cekirdek.Guncelle(dt, durus, Nisanda);

            if (g.DoldurYeni && Cekirdek.Doldur() && an != null) an.SetTrigger(DoldurId);
            if (g.Ates && !takla)
            {
                var r = Cekirdek.Tetik(g.AtesYeni, durus, Nisanda);
                if (r == AtisSonucu.Atildi) Ates();
                else if (r == AtisSonucu.Bos) { BosTetik?.Invoke(); if (Cekirdek.Dolduruyor && an != null) an.SetTrigger(DoldurId); }
            }

            if (Cekirdek.Dolduruyor && !oncekiDolduruyor) DoldurmaBasladi?.Invoke();
            oncekiDolduruyor = Cekirdek.Dolduruyor;

            var k = Kamera != null ? Kamera : Camera.main;
            if (k != null)
            {
                float pitch = Mathf.DeltaAngle(0f, k.transform.eulerAngles.x);
                BakisEgimi = Mathf.Clamp(-pitch / 45f, -1f, 1f);
            }
            UstAgirlik = Mathf.MoveTowards(UstAgirlik, Kosuyor ? 0f : 1f, KatmanHizi * dt);
            if (an != null)
            {
                an.SetBool(KosId, hg.Kos);
                an.SetBool(NisanId, Nisanda);
                an.SetFloat(EgimId, BakisEgimi, 0.08f, dt);
                if (ustKatman >= 0) an.SetLayerWeight(ustKatman, UstAgirlik);
            }
            if (ik != null)
            {
                // nişan = Modern İkizkenar, nişan dışı = yüksek hazır; koşu ve şarjör animasyonla
                ik.Mod = Kosuyor || takla || Cekirdek.Dolduruyor ? TutusModu.Kapali : (Nisanda ? TutusModu.Nisan : TutusModu.YuksekHazir);
                if (k != null)
                {
                    // nişangâh yakın bir düşmanın üstüne gelince kol oynamasın → nişan uzaklığı yumuşatılır (yön aynı: ekran ortası)
                    var hn = NisangahNoktasi(k); var o = k.transform.position;
                    nisanUzaklik = UzaklikYumusat(nisanUzaklik, Vector3.Distance(o, hn), ref nisanUzaklikHiz, dt);
                    ik.HedefNokta = o + k.transform.forward * nisanUzaklik;
                }
                else ik.HedefNokta = null;
                if (tutus != null) tutus.Agirlik = 0f;
            }
            else if (tutus != null) tutus.Agirlik = UstAgirlik * (Cekirdek.Dolduruyor ? 0f : 1f);
        }

        float nisanUzaklik = 30f, nisanUzaklikHiz;
        public const float EnAzNisanUzakligi = 3f, NisanYumusatma = 0.25f;   // 0,15 ilk geçişte kare başı 2,2 m sıçratıyor
        /// Nişan (IK) uzaklığı: hedef 8 m ↔ 60 m arası her kare atlasa da kol/silah sıçramasın (kritik sönümlü, ~0,25 sn).
        public static float UzaklikYumusat(float simdiki, float hedef, ref float hiz, float dt) =>
            Mathf.Max(EnAzNisanUzakligi, Mathf.SmoothDamp(simdiki, Mathf.Max(EnAzNisanUzakligi, hedef), ref hiz, NisanYumusatma, Mathf.Infinity, dt));

        /// Nişangâhın gösterdiği nokta: kameradan ileri ışın (mermi maskesiyle) — değmezse menzilde.
        public Vector3 NisangahNoktasi(Camera k)
        {
            var o = k.transform.position; var f = k.transform.forward;
            float menzil = Veri != null ? Veri.Degerler.Menzil : 60f;
            return Physics.Raycast(o, f, out var h, menzil, Oyun.Savas.Katmanlar.MermiMaskesi, QueryTriggerInteraction.Collide) ? h.point : o + f * menzil;
        }

        void Ates()
        {
            if (an != null) an.SetTrigger(AtesId);
            if (ik != null) ik.Tepme();
            var k = Kamera != null ? Kamera : Camera.main;
            if (k == null) return;
            var kaynak = k.transform.position;
            var yon = AtisCekirdegi.SapmaliYon(k.transform.forward, k.transform.up, Cekirdek.SonAtisSapmasi, rnd);
            IsabetCozucu.Vur(kaynak, yon, Veri, out var s, carpan: HasarCarpani);
            AtesEdildi?.Invoke(s, kaynak, yon);
        }

        /// Cephane paketi.
        public void CephanePaketi() => Cekirdek.CephanePaketi();
    }
}
