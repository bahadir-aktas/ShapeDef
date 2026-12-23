// Oyuncunun maç içi skoru: silahın her atışını (SilahKullanimi.AtesEdildi) sayar, öldürmede para verir
// (EkonomiAyari), dalga bitince bonus; sağ üstte öldürme akışı ("testOyuncu [silah simgesi] Temel Kurt", kafadan → kafa simgesi),
// sağ altta para (+60 uçar). Market bu cüzdandan harcar; Tab skor tablosu bu istatistiği gösterir.
using System;
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Savas
{
    [RequireComponent(typeof(Saglik))]
    public class OyuncuSkoru : MonoBehaviour
    {
        [Tooltip("Öldürme akışı / skor tablosunda görünen ad (hesap sistemi yokken yer tutucu)")] public string Ad = "testOyuncu";
        public EkonomiAyari Ekonomi = new EkonomiAyari();
        [Tooltip("Kafadan öldürme simgesi")] public Texture2D KafaSimgesi;
        [Tooltip("Katana öldürme simgesi (yatay)")] public Texture2D KatanaSimgesi;

        public Cuzdan Cuzdan { get; private set; }
        public OyuncuIstatistik Istatistik { get; private set; }
        public OldurmeAkisi Akis { get; private set; }
        public event Action<string, bool, int> Oldurdu;   // tür, kafa, para

        SilahKullanimi silah; float ucanSayac; string ucanMetin = ""; Texture2D beyaz;

        void Awake()
        {
            Cuzdan = new Cuzdan(); Istatistik = new OyuncuIstatistik(); Akis = new OldurmeAkisi();
            Cuzdan.Degisti += d => { ucanMetin = (d > 0 ? "+" : "") + d; ucanSayac = 1.2f; };
            GetComponent<Saglik>().Oldu += () => Istatistik.Olum();
        }

        void Start()
        {
            silah = GetComponent<SilahKullanimi>();
            if (silah != null) silah.AtesEdildi += (s, k, y) => IsabetIsle(s);
            var d = FindFirstObjectByType<Oyun.Dalga.DalgaYoneticisi>();
            if (d != null && d.Cekirdek != null) d.Cekirdek.DalgaBitti += n => Cuzdan.Ekle(Ekonomi.DalgaBonusu(n));
        }

        /// Bir atışın sonucu: atış / isabet / hasar sayılır; öldürdüyse para + akış satırı.
        public void IsabetIsle(IsabetSonucu s) => IsabetIsle(s, silah != null && silah.Veri != null ? silah.Veri.Ad : "?");

        /// Silah adı verilerek (katana vuruşu da buradan geçer; öldürme akışında silah adı).
        public void IsabetIsle(IsabetSonucu s, string silahAdi) => IsabetIsle(s, silahAdi, false);

        /// yakin = yakın dövüş silahı (katana) — öldürme parası sabit (EkonomiAyari.YakinPara).
        public void IsabetIsle(IsabetSonucu s, string silahAdi, bool yakin)
        {
            Istatistik.Atis();
            if (!s.Isabet) return;
            Istatistik.Isabet(s.Hasar);
            if (!s.Oldurdu || s.Hedef == null) return;
            string tur = s.Hedef.Tur; bool kafa = s.Bolge == Bolge.Kafa;
            Istatistik.Oldurme(tur, kafa);
            int para = Ekonomi.OldurmeParasi(tur, kafa, yakin);
            Cuzdan.Ekle(para);
            Akis.Ekle(Ad, silahAdi, Ekonomi.DusmanAdi(tur), kafa);
            Oldurdu?.Invoke(tur, kafa, para);
        }

        void Update()
        {
            Akis.Guncelle(Time.deltaTime);
            if (ucanSayac > 0f) ucanSayac -= Time.deltaTime;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Akis == null) return;
            var simge = silah != null && silah.Veri != null ? silah.Veri.Simge : null;
            float y = 20 * Oyun.Arayuz.Hud.U;   // sağ üst
            foreach (var r in Akis.Satirlar) y += Oyun.Arayuz.Hud.AkisSatiri(y, r.Oldiren, r.Silah == "Katana" ? KatanaSimgesi : simge, KafaSimgesi, r.Kafa, r.Kurban, r.Saydamlik);   // katana simgesi yatay
            Oyun.Arayuz.Hud.Para(Cuzdan.Para, ucanMetin, Mathf.Clamp01(ucanSayac / 1.2f));
        }
    }
}
