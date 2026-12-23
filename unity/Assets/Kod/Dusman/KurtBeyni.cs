// Düşman kurt beyni: saf C# durum makinesi (Unity'siz, birim testli).
// Durum makinesi + saldırı verisi; saldırı hakkı (token) ile
// oyuncunun üstüne yığılma sınırlanabilir; saldırıdan kaçılabilir (menzile vuruş anında bakılır).
// Beden (NavMesh + Animator, KurtBedeni) bu beynin çıktısını uygular: Hiz → ajan hızı + animasyon, SaldiriBasladi → "Saldir" tetiği.
using System;
using System.Collections.Generic;

namespace Oyun.Dusman
{
    public enum KurtDurumu { Bekle, Yaklas, Kusat, Atilim, Saldir, Toparlan, Olu }
    public enum KurtHedefi { Us, Oyuncu }   // kurt üsse gider, yakındaki oyuncuya döner

    [Serializable]
    public class KurtDavranisDegerleri
    {
        public float YurumeHizi = 1.146f;          // m/s — yürüme klibinin ayak hızı (ayak kaymasın)
        public float AtilimHizi = 2.549f;          // m/s — koşu klibi (son metrelerde kısa atılım)
        public float YaklasmaHizi = 2.549f;        // m/s — yaklaşırken koşu klibi
        public float IlgiMesafesi = 6f;            // m — üsse giderken oyuncu bu kadar yakındaysa ona döner
        public float IlgiBirakma = 10f;            // m — oyuncu bundan uzaklaşınca üsse geri döner (gecikme farkı: sınırda titremez)
        public float AtilimMesafesi = 4f;          // m — bu mesafede saldırı hakkı ister, varsa atılır
        public float VazgecmeFarki = 1.5f;         // m — atılımda oyuncu AtilimMesafesi + bu kadar uzaklaşırsa vazgeçer
        public float AtilimEnUzunSure = 1.5f;      // sn — atılım bundan uzun sürerse (oyuncu kaçıyor) vazgeçer
        public float VazgecinceBekleme = 1f;       // sn — vazgeçtikten sonra yeniden hak istemeden önce
        public float BeklemeMesafesi = 5f;         // m — hakkı olmayan kurt bu mesafede durup sırasını bekler (kuşatma)
        public float KusatPayi = 3f;               // m — kuşatmadan çıkıp yeniden yaklaşma eşiği: BeklemeMesafesi + bu
        public float SaldiriMenzili = 1.8f;        // m — saldırıya başlama
        public float VurusMenzili = 2.2f;          // m — vuruş anında oyuncu bundan uzaktaysa ıska. Ölçüm: takipli saldırıda yana koşan 2,41 m, geri yürüyen ~1,9 m uzakta → 2,2 koşanı kurtarır, yürüyeni değil
        public float VurusYayi = 60f;              // ° — pençe kurdun önündeki ±yaya iner (bedende); yana kaçan kurtulur
        public float SaldiriSuresi = 1.58f;        // sn — saldırı animasyonu (kurulumda klipten: 2,67 × 0,92 / 1,55)
        public float VurusAni = 0.71f;             // sn — pençenin indiği an (klibin %45'i)
        public float ToparlanmaSuresi = 0.92f;     // sn — saldırı sonrası (≈ 2,5 sn'de bir vuruş)
        public float TakipHizi = 2.0f;             // m/s — hazırlıkta oyuncuya kayma (geri yürüyen ≈ 1,5 m/s'den hızlı)
        public float TakipBirakma = 0.2f;          // sn — vuruştan bu kadar önce takip biter, yön kilitlenir (kaçış penceresi)
        public float TakipYakinlik = 1.0f;         // m — bundan yakında kaymaz (oyuncunun içine girmez), yalnız döner
        public float DarbeDuraksama = 0.25f;       // sn — vurulunca yürüyüş/atılımda kısa duraksama
        public float Hasar = 12f;
        // Denge (poise): kurda vururken karşı vuruş kaçınılmaz olmasın diye yeterli denge hasarı kurdu sendeletir.
        public float DengeSiniri = 1f;             // bu kadar denge hasarı → sendeleme (katana vuruşu 1, ağır 2); 0 = kapalı. Sıradan düşman 1 (her isabet), dayanıklılarda daha yüksek olabilir
        public float DengeSendeleme = 0.5f;        // sn — sendeleme (Sersemlet)
        public float DengeBekleme = 1f;            // sn — son vuruştan bu kadar sonra denge tam dolar
        // Sendeleme sonrası kararlılık: aynı düşman arka arkaya vurularak sonsuza dek sersem tutulamasın.
        // Sendeleme bitince bu kadar sn vuruşlar saldırıyı kesmez (hasar sürer). 0 = kapalı.
        public float DengeKararlilik = 1.5f;
        // bu süre içinde bu kadar sendeleme → kararlılık
        public int DengeBagisiklikSayisi = 3;
        public float DengeSayimSuresi = 4f;        // sn — son sendelemeden bu kadar sonra sayım sıfırlanır
        public float KosuKlipHizi = 0f;            // m/s — kurulumda ölçülen koşu klibi ayak hızı (1× oynatımda; 0 = ölçülmedi). Tavuk: zaman ölçeği = YaklasmaHizi / bu

        public List<string> Dogrula()
        {
            var h = new List<string>();
            if (VurusMenzili < SaldiriMenzili) h.Add("VurusMenzili ≥ SaldiriMenzili olmalı");
            if (VurusAni <= 0f || VurusAni >= SaldiriSuresi) h.Add("VurusAni saldırı süresinin içinde olmalı");
            if (SaldiriMenzili >= AtilimMesafesi) h.Add("SaldiriMenzili < AtilimMesafesi olmalı");
            if (YurumeHizi <= 0f || AtilimHizi < YurumeHizi) h.Add("hızlar: 0 < yürüme ≤ atılım");
            if (Hasar < 0f) h.Add("Hasar ≥ 0");
            if (TakipBirakma < 0f || TakipBirakma >= VurusAni) h.Add("TakipBirakma vuruş anından küçük olmalı");
            if (IlgiBirakma <= IlgiMesafesi) h.Add("IlgiBirakma > IlgiMesafesi olmalı");
            if (YaklasmaHizi < YurumeHizi) h.Add("YaklasmaHizi ≥ YurumeHizi");
            return h;
        }
    }

    /// Oyuncu çevresinde aynı anda saldırabilecek kurt sayısı (saldırı hakkı / token). Boşalan hak önce sırada bekleyene gider.
    public class SaldiriSirasi
    {
        public int HakSayisi;
        readonly HashSet<int> tutan = new();
        readonly List<int> bekleyen = new();
        public SaldiriSirasi(int hak) { HakSayisi = hak; }
        public int Tutan => tutan.Count;
        public int Bekleyen => bekleyen.Count;

        public bool Iste(int id)
        {
            if (tutan.Contains(id)) return true;
            int bos = HakSayisi - tutan.Count;
            int sira = bekleyen.IndexOf(id);
            bool verilir = sira >= 0 ? sira < bos : bekleyen.Count < bos;
            if (verilir) { if (sira >= 0) bekleyen.RemoveAt(sira); tutan.Add(id); return true; }
            if (sira < 0) bekleyen.Add(id);
            return false;
        }
        /// Hakkı bırakır ve sıradan çıkar (ölüm, vazgeçme, hedef kaybı, saldırı sonu).
        public void Birak(int id) { tutan.Remove(id); bekleyen.Remove(id); }
    }

    /// Hedefin (üs) çevresinde çember üstünde yuvalar; her kurt geldiği yöne en yakın boş yuvayı ayırır → üssü sarar.
    /// Doluysa en yakın yuvayı paylaşır.
    public class CevreYuvalari
    {
        readonly int[] sahip;
        readonly Dictionary<int, int> kurtYuva = new();
        public CevreYuvalari(int sayi) { sahip = new int[Math.Max(1, sayi)]; }
        public int YuvaSayisi => sahip.Length;
        public int Dolu => kurtYuva.Count;
        /// çevre uzunluğundan yuva sayısı: 2π(yarıçap + pay) / aralık, en az 6
        public static int Sayi(float yaricap, float pay, float aralik) => Math.Max(6, (int)Math.Floor(2 * Math.PI * (yaricap + pay) / aralik));
        public float Aci(int i) => i * 360f / sahip.Length;   // 0° = +z, saat yönü (Unity yaw)
        static float Fark(float a, float b) { float d = (a - b) % 360f; if (d < 0) d += 360f; return d > 180f ? 360f - d : d; }

        public int Al(int id, float aci)
        {
            if (kurtYuva.TryGetValue(id, out var v)) return v;
            int enIyi = -1, enYakin = 0; float enIyiF = 999f, enYakinF = 999f;
            for (int i = 0; i < sahip.Length; i++)
            {
                float f = Fark(Aci(i), aci);
                if (f < enYakinF) { enYakinF = f; enYakin = i; }
                if (sahip[i] == 0 && f < enIyiF) { enIyiF = f; enIyi = i; }
            }
            if (enIyi < 0) return enYakin;   // doluysa paylaşır (kayda geçmez)
            sahip[enIyi] = id; kurtYuva[id] = enIyi; return enIyi;
        }
        public void Birak(int id) { if (kurtYuva.TryGetValue(id, out var v)) { sahip[v] = 0; kurtYuva.Remove(id); } }
    }

    public struct BeyinCiktisi
    {
        public KurtDurumu Durum;
        public bool Sersem;             // bu karede sersemledi (tepki animasyonu)
        public float Hiz;               // m/s, hedefe doğru
        public bool SaldiriBasladi;     // bu karede saldırı başladı (animasyon tetiği)
        public int SaldiriNo;           // 0 pençe / 1 kılıç (dönüşümlü)
        public bool Vurus;              // bu karede pençe indi
        public bool VurusIsabet;        // indiği anda oyuncu menzildeydi
        public float Hasar;
        public bool Takip;              // saldırı hazırlığında oyuncuyu izliyor (döner + kayar); false = yön kilitli
    }

    public class KurtBeyni
    {
        readonly KurtDavranisDegerleri v; readonly SaldiriSirasi sira; readonly int id;
        public KurtDurumu Durum { get; private set; } = KurtDurumu.Bekle;
        public int SonSaldiriNo { get; private set; } = 1;
        float t, darbe, vazgecme, sersem, denge, dengeSayac, kararli, sayimSayac; int sendelemeSayisi; bool vurdu, yeniSersem;
        /// Denge sistemi kapalı (yalnız ölçüm testleri için).
        public bool DengeKapali { get; set; }
        public bool KararlilikKapali { get; set; }
        public int BagisiklikSayisiOlcum { get; set; }   // > 0 ise veri yerine bu (yalnız ölçüm testleri için)
        public float Denge => denge;
        /// Sersemliğin kalan süresi (sn).
        public float SersemKalan => sersem;
        public float KararliKalan => kararli;   // > 0 iken denge kırılmaz, sersemlemez

        public KurtBeyni(KurtDavranisDegerleri degerler, SaldiriSirasi sira, int id) { v = degerler; this.sira = sira; this.id = id; }

        public void Vuruldu()
        {
            if (Durum == KurtDurumu.Olu || Durum == KurtDurumu.Saldir || Durum == KurtDurumu.Toparlan) return;   // saldırı bölünmez
            darbe = v.DarbeDuraksama;
        }

        public void Oldu() { Gec(KurtDurumu.Olu); sira.Birak(id); sersem = 0f; }

        /// Katananın ağır vuruşu. Başlamış saldırı vuruş anından önceyse iptal
        /// (toparlanmaya geçer, vurmaz); sersemlik boyunca kurt durur, yeni saldırı başlatmaz.
        /// Vuruş dengeyi kırar; sınıra ulaşınca sendeler (başlamış saldırı vuruş anından önceyse iptal).
        public void DengeKir(float m)
        {
            if (Durum == KurtDurumu.Olu || DengeKapali || v.DengeSiniri <= 0f || m <= 0f || kararli > 0f) return;
            denge += m; dengeSayac = v.DengeBekleme;
            if (denge >= v.DengeSiniri - 1e-4f) { denge = 0f; Sersemlet(v.DengeSendeleme); }
        }

        public void Sersemlet(float s)
        {
            if (Durum == KurtDurumu.Olu || s <= 0f || kararli > 0f) return;
            sersem = System.Math.Max(sersem, s); yeniSersem = true;
            if (!DengeKapali && !KararlilikKapali && v.DengeKararlilik > 0f)   // N. sendelemede kararlı
            {
                sendelemeSayisi++; sayimSayac = v.DengeSayimSuresi;
                if (sendelemeSayisi >= System.Math.Max(1, BagisiklikSayisiOlcum > 0 ? BagisiklikSayisiOlcum : v.DengeBagisiklikSayisi)) { kararli = sersem + v.DengeKararlilik; sendelemeSayisi = 0; sayimSayac = 0f; }
            }
            if (Durum == KurtDurumu.Saldir && !vurdu) { vurdu = true; Gec(KurtDurumu.Toparlan); }
            else if (Durum == KurtDurumu.Atilim) { sira.Birak(id); Gec(KurtDurumu.Yaklas); }
        }

        /// Hedef seçimi: üs varsa üs; üsse giderken oyuncu IlgiMesafesi içine girerse oyuncu,
        /// oyuncu IlgiBirakma'dan uzaklaşınca yine üs. Oyuncu yoksa (ölü) üs; üs yoksa oyuncu.
        public static KurtHedefi HedefSec(KurtHedefi simdi, bool oyuncuVar, float oyuncuMesafe, bool usVar, KurtDavranisDegerleri v)
        {
            if (!usVar) return KurtHedefi.Oyuncu;
            if (!oyuncuVar) return KurtHedefi.Us;
            return oyuncuMesafe <= (simdi == KurtHedefi.Oyuncu ? v.IlgiBirakma : v.IlgiMesafesi) ? KurtHedefi.Oyuncu : KurtHedefi.Us;
        }

        /// Hedef değişti: atılım / kuşatma yeni hedefe göre baştan (hak bırakılır); başlamış saldırı bölünmez.
        public void HedefDegisti()
        {
            if (Durum == KurtDurumu.Atilim || Durum == KurtDurumu.Kusat) { sira.Birak(id); Gec(KurtDurumu.Yaklas); }
        }

        void Gec(KurtDurumu d) { Durum = d; t = 0f; }

        public BeyinCiktisi Guncelle(float dt, float mesafe, bool hedefVar)
        {
            var c = new BeyinCiktisi();
            t += dt; if (darbe > 0f) darbe -= dt; if (vazgecme > 0f) vazgecme -= dt;
            if (dengeSayac > 0f) { dengeSayac -= dt; if (dengeSayac <= 0f) denge = 0f; }
            if (kararli > 0f) kararli = System.Math.Max(0f, kararli - dt);
            if (sayimSayac > 0f) { sayimSayac -= dt; if (sayimSayac <= 0f) sendelemeSayisi = 0; }   // son vuruştan DengeBekleme sonra denge dolar
            if (Durum == KurtDurumu.Olu) { c.Durum = Durum; return c; }
            if (sersem > 0f)
            {
                sersem = System.Math.Max(0f, sersem - dt); c.Sersem = yeniSersem; yeniSersem = false;
                c.Hiz = 0f; c.Durum = Durum; return c;   // durur; toparlanma süresi işlemeye devam eder
            }
            if (!hedefVar) { if (Durum != KurtDurumu.Bekle) { sira.Birak(id); Gec(KurtDurumu.Bekle); } c.Durum = Durum; return c; }

            switch (Durum)
            {
                case KurtDurumu.Bekle:
                    Gec(KurtDurumu.Yaklas); c.Hiz = v.YaklasmaHizi; break;

                case KurtDurumu.Yaklas:
                    if (mesafe <= v.AtilimMesafesi && vazgecme <= 0f) { if (sira.Iste(id)) Gec(KurtDurumu.Atilim); else Gec(KurtDurumu.Kusat); }
                    else c.Hiz = v.YaklasmaHizi;   // vazgeçtikten sonra durmaz, yaklaşmayı sürdürür
                    break;

                case KurtDurumu.Kusat:
                    if (mesafe > v.BeklemeMesafesi + v.KusatPayi) { sira.Birak(id); Gec(KurtDurumu.Yaklas); c.Hiz = v.YaklasmaHizi; break; }
                    if (vazgecme <= 0f && sira.Iste(id)) { Gec(KurtDurumu.Atilim); c.Hiz = v.AtilimHizi; break; }
                    c.Hiz = mesafe > v.BeklemeMesafesi ? v.YurumeHizi : 0f;
                    break;

                case KurtDurumu.Atilim:
                    if (mesafe <= v.SaldiriMenzili)
                    {
                        Gec(KurtDurumu.Saldir); vurdu = false;
                        SonSaldiriNo = 1 - SonSaldiriNo; c.SaldiriBasladi = true; c.SaldiriNo = SonSaldiriNo;
                        break;
                    }
                    if (mesafe > v.AtilimMesafesi + v.VazgecmeFarki) { sira.Birak(id); Gec(KurtDurumu.Yaklas); c.Hiz = v.YaklasmaHizi; break; }
                    if (t > v.AtilimEnUzunSure) { sira.Birak(id); vazgecme = v.VazgecinceBekleme; Gec(KurtDurumu.Yaklas); c.Hiz = v.YaklasmaHizi; break; }   // önü kapalı / oyuncu kaçıyor: yürüyerek sürdürür
                    c.Hiz = v.AtilimHizi;
                    break;

                case KurtDurumu.Saldir:
                    c.SaldiriNo = SonSaldiriNo;
                    c.Takip = t < v.VurusAni - v.TakipBirakma;
                    if (c.Takip && mesafe > v.TakipYakinlik) c.Hiz = v.TakipHizi;
                    if (!vurdu && t >= v.VurusAni) { vurdu = true; c.Vurus = true; c.VurusIsabet = mesafe <= v.VurusMenzili; c.Hasar = c.VurusIsabet ? v.Hasar : 0f; }
                    if (t >= v.SaldiriSuresi) Gec(KurtDurumu.Toparlan);
                    break;

                case KurtDurumu.Toparlan:
                    if (t >= v.ToparlanmaSuresi)
                    {
                        sira.Birak(id);   // sırada bekleyen varsa hak ona geçer (SaldiriSirasi)
                        if (mesafe <= v.AtilimMesafesi && sira.Iste(id)) Gec(KurtDurumu.Atilim);
                        else Gec(mesafe <= v.BeklemeMesafesi + v.KusatPayi ? KurtDurumu.Kusat : KurtDurumu.Yaklas);
                    }
                    break;
            }
            if (darbe > 0f) c.Hiz = 0f;
            c.Durum = Durum;
            return c;
        }
    }
}
