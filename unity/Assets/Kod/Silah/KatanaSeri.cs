// Katana vuruş serisi çekirdeği (saf C#, Unity'siz, birim testli).
// A → B → C → ağır vuruş. Süreler kliplerden ölçüldü: değme anı = sağ elin
// en hızlı anı. İptal anı = değme + 0,15 sn: buradan sonra sıradaki vuruş başlayabilir. Tampon: iptal anından önceki son 0,25 sn'de
// basılan tık saklanır. Hasar 55/55/65/85 (tek hedefte ≈ tabanca; alan hasarı yakın dövüşün ödülü). Seri bitip 0,6 sn tık gelmezse baştan.
using System;
using System.Collections.Generic;

namespace Oyun.Silah
{
    [Serializable]
    public class KatanaVurusu
    {
        public string Klip;
        [UnityEngine.Tooltip("Kılıcın değdiği an (sn)")] public float DegmeAni;
        [UnityEngine.Tooltip("Bundan sonra sıradaki vuruş başlayabilir (sn)")] public float IptalAni;
        [UnityEngine.Tooltip("Vuruşun bittiği an; klibin geri kalanı kesilir (sn)")] public float Sure;
        public float Hasar;
        [UnityEngine.Tooltip("Klip gövdeyi döndürüyorsa vuruş süresince geri al (ikinci vuruş)")] public bool GovdeTelafisi;
        [UnityEngine.Tooltip("Klibin başlangıç noktası (sn; ağır kombonun 1. savuruşu için 0)")] public float KlipBasi;
        [UnityEngine.Tooltip("Bu klibe karışarak geçiş süresi (sn); değme anından kısa. Çok kısa olursa (0,06) sıçrar")] public float GirisGecisi = 0.1f;
        [UnityEngine.Tooltip("Klipteki kesik sağa gidiyorsa karşıya çevirir: vuruş boyunca üst gövde (omurga) bu kadar döner (° ; − = sola). Bacaklar etkilenmez")] public float GovdeYonu;
    }

    [Serializable]
    public class KatanaSeriAyari
    {
        public List<KatanaVurusu> Vuruslar = new();
        public float Tampon = 0.25f, Sifirlama = 0.6f, KafaCarpani = 1.5f;

        public static KatanaSeriAyari Ayakta() => new()
        {
            Vuruslar = new()
            {
                new KatanaVurusu { Klip = "Sword_Regular_A", DegmeAni = 0.23f, IptalAni = 0.38f, Sure = 0.43f, Hasar = 55f, GirisGecisi = 0.10f },
                new KatanaVurusu { Klip = "Sword_Regular_B", DegmeAni = 0.27f, IptalAni = 0.42f, Sure = 0.53f, Hasar = 55f, GovdeTelafisi = true, GirisGecisi = 0.12f },
                new KatanaVurusu { Klip = "Sword_Regular_C", DegmeAni = 0.67f, IptalAni = 0.82f, Sure = 1.2f, Hasar = 65f, GirisGecisi = 0.20f },   // klip 2,0 sn; uzun toparlanma kesilir
                new KatanaVurusu { Klip = "Sword_Heavy_Combo", DegmeAni = 0.40f, IptalAni = 0.55f, Sure = 0.9f, Hasar = 85f, GirisGecisi = 0.15f },  // kombonun yalnız 1. savuruşu
            }
        };

        public float HasarHesapla(int sira, bool kafa) => Vuruslar[sira].Hasar * (kafa ? KafaCarpani : 1f);

        public List<string> Dogrula()
        {
            var h = new List<string>();
            if (Vuruslar == null || Vuruslar.Count == 0) { h.Add("en az bir vuruş"); return h; }
            foreach (var v in Vuruslar)
                if (!(v.DegmeAni > 0f && v.DegmeAni < v.IptalAni && v.IptalAni <= v.Sure)) h.Add(v.Klip + ": 0 < değme < iptal ≤ süre olmalı");
            foreach (var v in Vuruslar)
                if (v.GirisGecisi < 0f || v.GirisGecisi >= v.DegmeAni) h.Add(v.Klip + ": 0 ≤ giriş geçişi < değme olmalı");
            if (Tampon < 0f || Sifirlama < 0f) h.Add("tampon / sıfırlama ≥ 0");
            return h;
        }
    }

    public enum SeriOlayTuru { Basladi, Degdi, Bitti }
    public struct SeriOlayi { public SeriOlayTuru Tur; public int Sira; }

    public class KatanaSeri
    {
        public KatanaSeriAyari Ayar { get; }
        public bool Vuruyor { get; private set; }
        /// Şu anki (ya da son) vuruşun sırası (0'dan).
        public int Sira { get; private set; }
        public float Zaman { get; private set; }
        public KatanaVurusu Simdiki => Ayar.Vuruslar[Sira];

        bool istek, tampondaki; float bosSure = float.MaxValue; bool zincir;   // zincir: sıradaki tık seriyi sürdürür mü
        readonly List<SeriOlayi> olaylar = new();

        public KatanaSeri(KatanaSeriAyari ayar) { Ayar = ayar; }

        public void Tikla()
        {
            if (!Vuruyor) { istek = true; return; }
            if (Zaman >= Simdiki.IptalAni - Ayar.Tampon) tampondaki = true;   // daha erken tık yok sayılır (ezme cezası)
        }

        /// Silah değişti / öldü / sersemledi: vuruş yarıda kalır, sıradaki tık baştan.
        public void Kes() { Vuruyor = false; istek = tampondaki = false; zincir = false; bosSure = float.MaxValue; Zaman = 0f; }

        void Baslat(int sira) { Sira = sira; Zaman = 0f; Vuruyor = true; tampondaki = false; olaylar.Add(new SeriOlayi { Tur = SeriOlayTuru.Basladi, Sira = sira }); }
        int Sonraki => (Sira + 1) % Ayar.Vuruslar.Count;

        public List<SeriOlayi> Guncelle(float dt)
        {
            olaylar.Clear();
            if (dt < 0f) dt = 0f;
            if (!Vuruyor)
            {
                if (bosSure < float.MaxValue) bosSure += dt;
                if (!istek) return olaylar;
                istek = false;
                bool surer = zincir && bosSure <= Ayar.Sifirlama;
                Baslat(surer ? Sonraki : 0);
            }
            float once = Zaman; Zaman += dt; var v = Simdiki;
            if (once < v.DegmeAni && Zaman >= v.DegmeAni) olaylar.Add(new SeriOlayi { Tur = SeriOlayTuru.Degdi, Sira = Sira });
            if (tampondaki && Zaman >= v.IptalAni) { Baslat(Sonraki); return olaylar; }
            if (Zaman >= v.Sure)
            {
                olaylar.Add(new SeriOlayi { Tur = SeriOlayTuru.Bitti, Sira = Sira });
                Vuruyor = false; bosSure = 0f; zincir = Sira < Ayar.Vuruslar.Count - 1;   // 4. vuruştan sonra baştan
            }
            return olaylar;
        }
    }
}
