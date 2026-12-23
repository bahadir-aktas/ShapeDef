// Silahın sayıları (saf C#; Unity'siz test edilebilir).
// Değerler "fark eklenebilir": eklenti/geliştirme aynı türde bir fark nesnesi olarak FarkEkle ile eklenir.
// Hasar tablosu (silah × bölge × düşman türü) SilahVerisi'nde.
using System.Collections.Generic;
using UnityEngine;

namespace Oyun.Silah
{
    public enum Bolge { Govde, Kafa, KolBacak }

    [System.Serializable]
    public class SilahDegerleri
    {
        [Header("Hasar (vurulan bölgeye göre)")]
        public float GovdeHasar;
        public float KafaHasar;
        public float KolBacakHasar;

        [Header("Cephane")]
        public int Sarjor;
        public int Yedek;
        [Tooltip("Şarjör değiştirme süresi (sn)")] public float DoldurmaSuresi;

        [Header("Atış")]
        [Tooltip("Tekli atışta iki atış arası en az süre (sn)")] public float TekliAralik;
        [Tooltip("Seri atışta iki atış arası (sn); 0 = seri yok")] public float SeriAralik;

        [Header("Sapma (derece): ilk mermi sapması + açılıp toplanma")]
        public float SapmaDurma, SapmaYurume, SapmaHavada;
        [Tooltip("Nişan alınca sapma çarpanı")] public float NisanCarpani;
        [Tooltip("Her atışta sapmaya eklenen")] public float AtisBasinaSapma;
        public float EnBuyukSapma;
        [Tooltip("Sapmanın taban değere dönüş hızı (derece/sn)")] public float SapmaToparlanma;

        [Header("Geri tepme (derece)")]
        public float GeriTepmeDikey;
        [Tooltip("Yatay geri tepme ±")] public float GeriTepmeYatay;
        [Tooltip("Görüşün geri dönüş hızı (derece/sn)")] public float GeriTepmeToparlanma;

        [Header("Menzil (m)")]
        public float Menzil;
        [Tooltip("Hasar düşüşünün başladığı mesafe")] public float DususBaslangic;
        [Tooltip("Menzil sonunda hasar oranı (0–1)")] public float MenzilSonuOran;

        public bool SeriAtisVar => SeriAralik > 0f;

        public float BolgeHasari(Bolge b) => b == Bolge.Kafa ? KafaHasar : b == Bolge.KolBacak ? KolBacakHasar : GovdeHasar;

        /// Verilen canı bu bölgeye vurarak kaç atışta indirir (mesafe düşüşü yok).
        public int OldurmeAtisi(float can, Bolge b)
        {
            float h = BolgeHasari(b);
            return h <= 0f ? int.MaxValue : Mathf.CeilToInt(can / h - 1e-4f);
        }

        /// Mesafeye göre hasar oranı: DususBaslangic'a kadar 1, menzil sonunda MenzilSonuOran (doğrusal); menzil dışında 0.
        public float MesafeOrani(float mesafe)
        {
            if (mesafe > Menzil) return 0f;
            if (mesafe <= DususBaslangic || Menzil <= DususBaslangic) return 1f;
            return Mathf.Lerp(1f, MenzilSonuOran, (mesafe - DususBaslangic) / (Menzil - DususBaslangic));
        }

        /// Eklenti/geliştirme farkını ekler; yeni nesne döner, asıl değişmez.
        public SilahDegerleri FarkEkle(SilahDegerleri f)
        {
            var y = (SilahDegerleri)MemberwiseClone();
            y.GovdeHasar += f.GovdeHasar; y.KafaHasar += f.KafaHasar; y.KolBacakHasar += f.KolBacakHasar;
            y.Sarjor += f.Sarjor; y.Yedek += f.Yedek; y.DoldurmaSuresi += f.DoldurmaSuresi;
            y.TekliAralik += f.TekliAralik; y.SeriAralik += f.SeriAralik;
            y.SapmaDurma += f.SapmaDurma; y.SapmaYurume += f.SapmaYurume; y.SapmaHavada += f.SapmaHavada;
            y.NisanCarpani += f.NisanCarpani; y.AtisBasinaSapma += f.AtisBasinaSapma; y.EnBuyukSapma += f.EnBuyukSapma;
            y.SapmaToparlanma += f.SapmaToparlanma;
            y.GeriTepmeDikey += f.GeriTepmeDikey; y.GeriTepmeYatay += f.GeriTepmeYatay; y.GeriTepmeToparlanma += f.GeriTepmeToparlanma;
            y.Menzil += f.Menzil; y.DususBaslangic += f.DususBaslangic; y.MenzilSonuOran += f.MenzilSonuOran;
            return y;
        }

        /// Geçersiz değerlerin listesi (boş = geçerli).
        public List<string> Dogrula()
        {
            var h = new List<string>();
            if (GovdeHasar <= 0 || KafaHasar <= 0 || KolBacakHasar <= 0) h.Add("hasar > 0 olmalı");
            if (Sarjor <= 0) h.Add("şarjör > 0 olmalı");
            if (Yedek < 0) h.Add("yedek ≥ 0 olmalı");
            if (DoldurmaSuresi <= 0) h.Add("doldurma süresi > 0 olmalı");
            if (TekliAralik <= 0) h.Add("tekli aralık > 0 olmalı");
            if (SeriAralik < 0) h.Add("seri aralık ≥ 0 olmalı");
            if (Menzil <= 0 || DususBaslangic < 0 || DususBaslangic > Menzil) h.Add("menzil / düşüş başlangıcı tutarsız");
            if (MenzilSonuOran < 0 || MenzilSonuOran > 1) h.Add("menzil sonu oranı 0–1 olmalı");
            if (NisanCarpani < 0 || EnBuyukSapma < 0 || SapmaToparlanma < 0) h.Add("sapma değerleri ≥ 0 olmalı");
            return h;
        }
    }
}
