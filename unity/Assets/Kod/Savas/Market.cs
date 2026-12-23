// Market çekirdeği (saf C#, birim testli). Fiyatlar:
// cephane paketi 200 · şırınga 250 · üs tamiri 300 (+500) · hasar I/II/III 600/900/1300 (+%15 her kademe) · üs zırhı 700 (%25 az hasar).
// Şırınga / paket 1'er taşınır.
using System;
using System.Collections.Generic;

namespace Oyun.Savas
{
    public enum UrunTuru { CephanePaketi, Siringa, UsTamiri, Hasar, UsZirhi }
    public enum AlimSonucu { Alindi, ParaYetmez, ZatenVar, Gereksiz, EnUstte }

    [Serializable] public class MarketUrunu { public UrunTuru Tur; public string Ad; public string Aciklama; public int[] Fiyatlar; }

    [Serializable]
    public class MarketAyari
    {
        public List<MarketUrunu> Urunler = new()
        {
            new MarketUrunu { Tur = UrunTuru.CephanePaketi, Ad = "Cephane paketi", Aciklama = "Yedek mermiyi tamamen doldurur · T ile kullan", Fiyatlar = new[] { 200 } },
            new MarketUrunu { Tur = UrunTuru.Siringa, Ad = "Şırınga", Aciklama = "Canı doldurur · H ile kullan", Fiyatlar = new[] { 250 } },
            new MarketUrunu { Tur = UrunTuru.UsTamiri, Ad = "Üs tamiri", Aciklama = "Üsse +500 can", Fiyatlar = new[] { 300 } },
            new MarketUrunu { Tur = UrunTuru.Hasar, Ad = "Hasar geliştirmesi", Aciklama = "Tabanca hasarı +%15 (3 kademe)", Fiyatlar = new[] { 600, 900, 1300 } },
            new MarketUrunu { Tur = UrunTuru.UsZirhi, Ad = "Üs zırhı", Aciklama = "Üs %25 daha az hasar alır", Fiyatlar = new[] { 700 } },
        };
        public float TamirMiktari = 500f;
        public float HasarArtisi = 0.15f;
        public float ZirhCarpani = 0.75f;

        public MarketUrunu Bul(UrunTuru t) { foreach (var u in Urunler) if (u.Tur == t) return u; return null; }
        /// Kademe için fiyat (tek fiyatlı üründe kademe 0); en üst kademe geçildiyse −1.
        public int Fiyat(UrunTuru t, int kademe) { var u = Bul(t); if (u == null || kademe < 0 || kademe >= u.Fiyatlar.Length) return -1; return u.Fiyatlar[kademe]; }
    }

    /// Marketin etki ettiği yerler (oyuncu envanteri, üs, silah) — sahnede MarketNoktasi, testte sahte.
    public interface IMarketHedefi
    {
        bool SiringaVar { get; } bool PaketVar { get; }
        void SiringaVer(); void PaketVer();
        float UsCanEksigi { get; } void UsTamir(float miktar);
        int HasarKademesi { get; } void HasarKademeArtir();
        bool UsZirhli { get; } void UsZirhla();
    }

    /// Ölen düşmandan şırınga / cephane paketi düşme oranları.
    [Serializable] public class DusmeSatiri { public string Tur; public float Siringa; public float Paket; }
    [Serializable]
    public class DusmeAyari
    {
        public List<DusmeSatiri> Satirlar = new()
        {
            new DusmeSatiri { Tur = "temel_kurt", Siringa = 0.05f, Paket = 0.08f },
            new DusmeSatiri { Tur = "tavuk", Siringa = 0.03f, Paket = 0.05f },
        };
        public float YerdeKalma = 20f;
        /// zar ∈ [0,1): önce şırınga, sonra paket aralığı; dışında düşme yok.
        public UrunTuru? Dus(string tur, double zar)
        {
            foreach (var s in Satirlar)
                if (s.Tur == tur)
                {
                    double es = Math.Round((double)s.Siringa, 6), ep = Math.Round((double)s.Siringa + s.Paket, 6);   // float yuvarlaması: 0,05f > 0,05
                    if (zar < es) return UrunTuru.Siringa; if (zar < ep) return UrunTuru.CephanePaketi; return null;
                }
            return null;
        }
    }

    public class Market
    {
        public MarketAyari Ayar { get; }
        public Market(MarketAyari a) { Ayar = a; }
        public static float HasarCarpani(MarketAyari a, int kademe) => 1f + a.HasarArtisi * kademe;

        public int GuncelFiyat(UrunTuru t, IMarketHedefi h) => Ayar.Fiyat(t, t == UrunTuru.Hasar ? h.HasarKademesi : 0);

        /// Engel varsa onu döndürür (para gitmez); yoksa para düşer, etki uygulanır.
        public AlimSonucu Durum(UrunTuru t, Cuzdan c, IMarketHedefi h)
        {
            switch (t)
            {
                case UrunTuru.Siringa: if (h.SiringaVar) return AlimSonucu.ZatenVar; break;
                case UrunTuru.CephanePaketi: if (h.PaketVar) return AlimSonucu.ZatenVar; break;
                case UrunTuru.UsTamiri: if (h.UsCanEksigi <= 0.5f) return AlimSonucu.Gereksiz; break;
                case UrunTuru.UsZirhi: if (h.UsZirhli) return AlimSonucu.ZatenVar; break;
            }
            int f = GuncelFiyat(t, h);
            if (f < 0) return AlimSonucu.EnUstte;
            return c.Para >= f ? AlimSonucu.Alindi : AlimSonucu.ParaYetmez;
        }

        public AlimSonucu SatinAl(UrunTuru t, Cuzdan c, IMarketHedefi h)
        {
            var d = Durum(t, c, h);
            if (d != AlimSonucu.Alindi) return d;
            c.Harca(GuncelFiyat(t, h));
            switch (t)
            {
                case UrunTuru.Siringa: h.SiringaVer(); break;
                case UrunTuru.CephanePaketi: h.PaketVer(); break;
                case UrunTuru.UsTamiri: h.UsTamir(Math.Min(Ayar.TamirMiktari, h.UsCanEksigi)); break;
                case UrunTuru.Hasar: h.HasarKademeArtir(); break;
                case UrunTuru.UsZirhi: h.UsZirhla(); break;
            }
            return AlimSonucu.Alindi;
        }
    }
}
