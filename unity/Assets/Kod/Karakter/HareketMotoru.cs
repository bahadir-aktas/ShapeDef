// Ortak hareket motoru. Saf C#: Unity sahnesi/fizik gerekmez → testlenir.
// Yürüme / koşu (Shift), zıplama, eğilme (Ctrl; yürüme × EgikHizCarpani), takla ve yönlü kaçınma (C), koşarken kayma (Ctrl).
// Karakteri kim sürerse sürsün (oyuncu, yapay zekâ, ağ, test) aynı motor; değerler karakter başına (HareketDegerleri).
// Stamina yok: YurumeVarsayilan açıksa varsayılan yürüme, Kos (Shift) ile koşu.
using System;
using UnityEngine;

namespace Oyun.Karakter
{
    /// Karakterin yüzünü ne belirler.
    public enum YonModu
    {
        /// Oyuncu: yüz her zaman fare/kamera yönünde; WASD kameraya göre ileri/geri/yana kayma (TPS nişan düzeni).
        Fare,
        /// Yüz gidiş yönüne döner (yapay zekâ ile yürüyen karakterler için).
        GidisYonu,
    }

    /// Karakter tipine özgü hareket ayarları (ninja, kurt tipleri…). Birim: metre, saniye, derece.
    [Serializable]
    public class HareketDegerleri
    {
        [Tooltip("Yüzü fare mi verir, gidiş yönü mü (oyuncu = Fare).")]
        public YonModu YonModu = YonModu.Fare;
        [Tooltip("İleri hareket hızı (m/s).")]
        public float Hiz = 5.0f;
        [Tooltip("Geri hareket hızı (m/s); geri koşu animasyonu 2,95 m/s.")]
        public float GeriHiz = 3.0f;
        [Tooltip("Yana hareket hızı (m/s); yan koşu animasyonu 2,4 m/s.")]
        public float YanHiz = 3.5f;
        [Header("Yürüme (tabanca elde varsayılan yürüme, Shift basılıyken koşu = Hiz/GeriHiz/YanHiz)")]
        [Tooltip("Açıksa Kos girdisi yokken yürüme hızları kullanılır (ninja + tabanca). Kapalıysa eski tek hız (kurtlar).")]
        public bool YurumeVarsayilan = false;
        [Tooltip("İleri yürüme (m/s); tabancalı yürüme klibinin ayaktan ölçülen hızı 1,52.")]
        public float YuruHiz = 1.52f;
        [Tooltip("Geri yürüme (m/s) — ölçüm 0,98.")]
        public float YuruGeriHiz = 0.98f;
        [Tooltip("Yana yürüme (m/s) — ölçüm sağ 1,30 / sol 1,23 → 1,26.")]
        public float YuruYanHiz = 1.26f;
        [Tooltip("Hızlanma / yavaşlama (m/s²). Büyük = daha keskin, kaymasız.")]
        public float Ivme = 40f;
        [Tooltip("Havadayken kontrol oranı (0 = hiç, 1 = yerdeki kadar).")]
        [Range(0, 1)] public float HavaKontrolu = 0.75f;
        [Tooltip("Gidiş yönüne dönme hızı (derece/sn).")]
        public float DonusHizi = 720f;
        [Tooltip("Zıplama tepe yüksekliği (m).")]
        public float ZiplamaYuksekligi = 1.2f;
        [Tooltip("Yerçekimi (m/s², pozitif).")]
        public float Yercekimi = 15f;
        [Tooltip("En büyük düşüş hızı (m/s).")]
        public float EnBuyukDususHizi = 25f;
        [Tooltip("İki zıplama arası en az süre (sn).")]
        public float ZiplamaBeklemesi = 0.25f;
        [Tooltip("Yerdeyken zemine bastırma hızı (m/s) — rampadan inerken havaya kalkmasın.")]
        public float ZemineBastirma = 2f;

        [Header("Kontrollü bunny hop")]
        [Tooltip("İnişten bu kadar önce basılan zıplama inişte uygulanır (sn).")]
        public float ZiplamaTamponu = 0.12f;
        [Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre (sn).")]
        public float KenarToleransi = 0.10f;
        [Tooltip("Havada yan kayma ile hız kazanılsın mı (deneme: F5). Üçüncü şahısta iyi hissettirmediği için varsayılan kapalı.")]
        public bool HavaKazanci = false;
        [Tooltip("Havada ulaşılabilecek en yüksek hız = Hiz × bu (kontrollü: 1,2).")]
        public float HavaHizTavani = 1.2f;
        [Tooltip("Yan kayma (A/D + fare) ile hız kazanma ivmesi (m/s²).")]
        public float HavaKazancIvmesi = 1.0f;
        [Tooltip("Havada hız yönünü çevirme hızı (derece/sn; HavaKontrolu ile çarpılır).")]
        public float HavaDonusHizi = 360f;

        [Header("Gövde (CharacterController)")]
        [Tooltip("Kapsül yüksekliği (m). Kök = ayak tabanı.")]
        public float KapsulYukseklik = 1.8f;
        [Tooltip("Kapsül yarıçapı (m). İri kurtlarda büyür.")]
        public float KapsulYaricap = 0.3f;
        [Tooltip("Çıkılabilecek en dik eğim (derece). 20° çıkılır, 40° çıkılmaz.")]
        public float EgimSiniri = 35f;
        [Tooltip("Takılmadan çıkılan basamak yüksekliği (m).")]
        public float BasamakYuksekligi = 0.35f;

        [Header("Eğilme (Ctrl basılı)")]
        [Tooltip("Eğikken hız = yürüme hızları × bu (Shift koşu yok). 1,52 × 0,5 = 0,76 m/s.")]
        public float EgikHizCarpani = 0.5f;
        [Tooltip("Eğikken kapsül yüksekliği (m).")]
        public float EgikKapsulYukseklik = 1.2f;

        [Header("Takla (C)")]
        [Tooltip("Takla mesafesi (m).")]
        public float TaklaMesafe = 4f;
        [Tooltip("Takla süresi (sn) — Roll klibi 1,47 sn / 1,5.")]
        public float TaklaSure = 0.98f;
        [Tooltip("Taklanın ilk bu kadar saniyesi dokunulmaz.")]
        public float TaklaDokunulmaz = 0.35f;
        [Tooltip("Takla bittikten sonra yenisi için bekleme (sn).")]
        public float TaklaBeklemesi = 1.5f;
        [Tooltip("Fare modunda taklanın son bu kadar saniyesinde gövde takla yönünden kamera yönüne yumuşak döner. 0 = bitişte anında döner.")]
        public float TaklaDonusSure = 0.25f;

        [Header("Yönlü kaçınma (C geri / sol / sağ)")]
        [Tooltip("Açıkken (Fare modu) geri / sol / sağ basılıyken C = kaçınma (gövde dönmez); ileri / tuşsuz = takla. Ninja: açık.")]
        public bool YonluKacinma;
        [Tooltip("Geri kaçınma yolu (m) / süresi (sn): klip 1,63 sn, 2,03 m'ye 0,9 sn'de varır → toparlanma kesildi.")]
        public float KacinmaGeriMesafe = 2.1f, KacinmaGeriSure = 1.0f;
        [Tooltip("Sol / sağ kaçınma yolu (m) / süresi (sn): klip 0,97 sn, 1,87 m.")]
        public float KacinmaYanMesafe = 1.87f, KacinmaYanSure = 0.97f;

        [Header("Kayma (koşarken Ctrl)")]
        [Tooltip("Kayma bu hızın üstünde koşarken başlar (m/s) — yürüme 1,52 ile koşu 5 arası.")]
        public float KaymaEsikHiz = 3.5f;
        [Tooltip("Kayma süresi (sn); hız başlangıçtan eğik hızına doğrusal söner (~3,5 m).")]
        public float KaymaSure = 1.2f;
        [Tooltip("Kayma bittikten sonra yenisi için bekleme (sn).")]
        public float KaymaBeklemesi = 1f;
    }

    /// Motor girdisi: Yon = (x: sağ/sol, y: ileri/geri) −1..1; KameraYaw = kameranın yatay açısı (derece).
    public struct HareketGirdisi
    {
        public Vector2 Yon;
        public float KameraYaw;
        public bool Zipla;
        /// Shift basılı = koşu (YurumeVarsayilan açık karakterlerde).
        public bool Kos;
        /// Ctrl basılı = eğilme.
        public bool Egil;
        /// C = takla (yeni basışta).
        public bool Takla;
        /// Yürüme hızları çarpanı (0 = 1). Katana elindeyken ileri 3,2 m/s; Shift koşuyu değiştirmez.
        public float YurumeCarpani;
    }

    /// Motor durumu (her karede bir öncekinden hesaplanır). Hiz dünya ekseninde (m/s), Yaw karakterin yüz açısı (derece).
    public struct HareketDurumu
    {
        public Vector3 Hiz;
        public float Yaw;
        public float ZiplamaBekleme;
        // zıplama tamponu (kalan sn), kenar toleransı (kalan sn), önceki karede Zipla basılı mıydı (yeni basış ayrımı)
        public float Tampon;
        public float Kenar;
        public bool OncekiZipla;
        // eğilme + takla
        public bool Egik;
        public bool TaklaAktif;
        public float TaklaGecen;
        public Vector3 TaklaYon;
        /// Takla mı, yönlü kaçınma mı (animasyon durumu + yol / süre).
        public KacisTuru TaklaTuru;
        public float TaklaBekleme;
        public bool OncekiTakla;
        /// Taklanın dokunulmazlık penceresinde mi (Saglik buna bakar).
        public bool Dokunulmaz;
        // koşarken Ctrl → kayma
        public bool KaymaAktif;
        public float KaymaGecen;
        public Vector3 KaymaYon;
        public float KaymaBaslangicHiz;
        public float KaymaBekleme;
        public bool OncekiEgil;
    }

    /// C ile kaçış türü: ileri yuvarlanma ya da yüz öne dönük kaçınma.
    public enum KacisTuru { Takla, Geri, Sol, Sag }

    public class HareketMotoru
    {
        /// Fare modunda girdiye göre kaçış türü: ileri / tuşsuz → takla; geri baskınsa geri; değilse sol / sağ (eşitlikte geri / takla).
        public static KacisTuru KacisTuruBul(Vector2 yon)
        {
            if (yon.sqrMagnitude < 1e-4f || yon.y >= Mathf.Abs(yon.x)) return KacisTuru.Takla;
            if (-yon.y >= Mathf.Abs(yon.x)) return KacisTuru.Geri;
            return yon.x < 0f ? KacisTuru.Sol : KacisTuru.Sag;
        }

        public (float mesafe, float sure) KacisOlcusu(KacisTuru t) => t switch
        {
            KacisTuru.Geri => (Degerler.KacinmaGeriMesafe, Degerler.KacinmaGeriSure),
            KacisTuru.Sol or KacisTuru.Sag => (Degerler.KacinmaYanMesafe, Degerler.KacinmaYanSure),
            _ => (Degerler.TaklaMesafe, Degerler.TaklaSure),
        };

        public HareketDegerleri Degerler { get; }

        public HareketMotoru(HareketDegerleri degerler) { Degerler = degerler ?? new HareketDegerleri(); }

        /// Bir adım: yerde = zemine değiyor mu (dışarıdan: CharacterController / test). dt saniye.
        public HareketDurumu Adim(HareketDurumu d, HareketGirdisi g, bool yerde, float dt)
        {
            var D = Degerler;

            // 1) istenen yatay yön: kameraya göre, uzunluk en çok 1 (çaprazda hız artmaz)
            var yon = Vector2.ClampMagnitude(g.Yon, 1f);
            var kam = Quaternion.Euler(0, g.KameraYaw, 0);
            var dunya = kam * new Vector3(yon.x, 0, yon.y);
            // Fare modunda yöne göre hız — ileri Hiz, geri GeriHiz, yan YanHiz (çaprazda bileşen bileşen)
            // YurumeVarsayilan açıksa Kos yokken yürüme hızları
            bool yuru = D.YurumeVarsayilan && !g.Kos;
            float yc = yuru && g.YurumeCarpani > 0f ? g.YurumeCarpani : 1f;
            float ileriH = yuru ? D.YuruHiz * yc : D.Hiz, geriH = yuru ? D.YuruGeriHiz * yc : D.GeriHiz, yanH = yuru ? D.YuruYanHiz * yc : D.YanHiz;
            // koşarken (Shift, hız ≥ eşik) Ctrl'nin yeni basışı → kayma; yön ve başlangıç hızı o anki gidişten
            bool yeniEgil = g.Egil && !d.OncekiEgil;
            bool kaymaAktif = d.KaymaAktif;
            float kaymaGecen = d.KaymaGecen, kaymaBekleme = d.KaymaBekleme, kaymaV0 = d.KaymaBaslangicHiz;
            var kaymaYon = d.KaymaYon;
            if (!kaymaAktif)
            {
                kaymaBekleme = Mathf.Max(0f, kaymaBekleme - dt);
                var simdiki = new Vector3(d.Hiz.x, 0, d.Hiz.z);
                if (yeniEgil && g.Kos && yerde && !d.TaklaAktif && kaymaBekleme <= 0f && simdiki.magnitude >= D.KaymaEsikHiz)
                {
                    kaymaAktif = true; kaymaGecen = 0f; kaymaYon = simdiki.normalized; kaymaV0 = simdiki.magnitude;
                }
            }

            // eğikken yürüme hızları × EgikHizCarpani, Shift koşu yok (yürüme hızı olmayan karakterde Hiz tabanı)
            bool egik = g.Egil && yerde;
            if (egik)
            {
                float c = D.EgikHizCarpani;
                ileriH = (D.YurumeVarsayilan ? D.YuruHiz : D.Hiz) * c;
                geriH = (D.YurumeVarsayilan ? D.YuruGeriHiz : D.GeriHiz) * c;
                yanH = (D.YurumeVarsayilan ? D.YuruYanHiz : D.YanHiz) * c;
            }

            // takla — yeni C basışı, yerde, bekleme bitmişse; yön = basılı tuş (kameraya göre), yoksa yüz yönü
            bool yeniTakla = g.Takla && !d.OncekiTakla;
            bool taklaAktif = d.TaklaAktif;
            float taklaGecen = d.TaklaGecen, taklaBekleme = d.TaklaBekleme;
            var taklaYon = d.TaklaYon; var taklaTuru = d.TaklaTuru;
            float oncekiGecen = taklaGecen;
            if (!taklaAktif)
            {
                taklaBekleme = Mathf.Max(0f, taklaBekleme - dt);
                if (yeniTakla && yerde && taklaBekleme <= 0f && !kaymaAktif)
                {
                    taklaAktif = true; taklaGecen = 0f; oncekiGecen = 0f;
                    taklaTuru = D.YonluKacinma && D.YonModu == YonModu.Fare ? KacisTuruBul(g.Yon) : KacisTuru.Takla;
                    if (dunya.sqrMagnitude > 1e-6f) taklaYon = dunya.normalized;
                    else
                    {
                        float yuz = D.YonModu == YonModu.Fare ? g.KameraYaw : d.Yaw;
                        taklaYon = Quaternion.Euler(0, yuz, 0) * Vector3.forward;
                    }
                }
            }
            var hedef = D.YonModu == YonModu.Fare
                ? kam * new Vector3(yon.x * yanH, 0, yon.y * (yon.y >= 0f ? ileriH : geriH))
                : dunya * ileriH;

            // 2) zıplama kararı ÖNCE (inişte aynı karede zıplayınca yer sürtünmesi uygulanmasın — bhop)
            bool yeniBasis = g.Zipla && !d.OncekiZipla;                       // basılı tutmak otomatik zıplatmaz
            float tampon = yeniBasis ? D.ZiplamaTamponu : Mathf.Max(0f, d.Tampon - dt);
            float kenar = yerde ? D.KenarToleransi : Mathf.Max(0f, d.Kenar - dt);
            float bekleme = Mathf.Max(0f, d.ZiplamaBekleme - dt);
            bool ziplar = (yerde || kenar > 0f) && tampon > 0f && bekleme <= 0f && !taklaAktif && !kaymaAktif;   // takla / kayma sırasında zıplama yok

            // 3) yatay hız
            var yatay = new Vector3(d.Hiz.x, 0, d.Hiz.z);
            bool dokunulmaz = false;
            if (taklaAktif)
            {
                // Yol eğrisi f(u) = 1 − (1 − u)²: hızlı başlar, sona doğru yavaşlar (bitişte hız ~0 → sarsıntısız devam).
                // Kare başına hız = (f(u1) − f(u0)) · mesafe / dt → toplam yol her FPS'de tam TaklaMesafe.
                // Kaçınma: klipteki gibi yavaş-hızlı-yavaş, yolun tamamı sürenin %90'ında (kalça ölçümü: geri 2,03 m / 0,9 sn).
                taklaGecen += dt;
                var (mesafe, sure) = KacisOlcusu(taklaTuru);
                float T = Mathf.Max(1e-3f, sure);
                float u0 = Mathf.Clamp01(oncekiGecen / T), u1 = Mathf.Clamp01(taklaGecen / T);
                float adim = (taklaTuru == KacisTuru.Takla
                    ? (1f - (1f - u1) * (1f - u1)) - (1f - (1f - u0) * (1f - u0))
                    : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u1 / 0.9f)) - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u0 / 0.9f))) * mesafe;
                yatay = taklaYon * (adim / dt);
                dokunulmaz = taklaGecen <= D.TaklaDokunulmaz;
                if (taklaGecen >= T - 1e-5f) { taklaAktif = false; taklaBekleme = D.TaklaBeklemesi; }
            }
            else if (kaymaAktif)
            {
                // Hız başlangıçtan eğik ileri hızına doğrusal söner: yol ≈ (v0 + v1) / 2 · süre (5 → 0,76 m/s, 1,2 sn ≈ 3,5 m)
                kaymaGecen += dt;
                float T = Mathf.Max(1e-3f, D.KaymaSure);
                float v1 = (D.YurumeVarsayilan ? D.YuruHiz : D.Hiz) * D.EgikHizCarpani;
                float u = Mathf.Clamp01(kaymaGecen / T);
                yatay = kaymaYon * Mathf.Lerp(kaymaV0, v1, u);
                if (kaymaGecen >= T - 1e-5f) { kaymaAktif = false; kaymaBekleme = D.KaymaBeklemesi; }
            }
            else if (yerde && !ziplar)
                yatay = Vector3.MoveTowards(yatay, hedef, D.Ivme * dt);       // yerde: keskin, fazla hız da sönümlenir
            else
            {
                // havada Shift hız kazandırmaz: tavan = yürüme hedefi ya da zaten olan hız
                float havaHedef = hedef.magnitude;
                if (D.YurumeVarsayilan && g.Kos)
                {
                    var yuruHedef = D.YonModu == YonModu.Fare
                        ? new Vector3(yon.x * D.YuruYanHiz, 0, yon.y * (yon.y >= 0f ? D.YuruHiz : D.YuruGeriHiz))
                        : new Vector3(yon.x, 0, yon.y) * D.YuruHiz;
                    havaHedef = Mathf.Min(havaHedef, Mathf.Max(yuruHedef.magnitude, yatay.magnitude));
                }
                yatay = Havada(yatay, dunya, havaHedef, dt);
            }

            // 4) yüz — Fare modu: her zaman kamera yönü (dururken de); GidisYonu modu: yalnız hareket istenirken gidiş yönüne
            float yaw = d.Yaw;
            if (kaymaAktif)
            {
                yaw = Mathf.Atan2(kaymaYon.x, kaymaYon.z) * Mathf.Rad2Deg;   // gövde kayma yönünde (kayma klipleri ileri)
            }
            else if (taklaAktif && taklaTuru == KacisTuru.Takla)
            {
                yaw = Mathf.Atan2(taklaYon.x, taklaYon.z) * Mathf.Rad2Deg;   // ileri yuvarlanma klibi → gövde takla yönüne
                // sonda (kalkarken) kamera yönüne yumuşak dönüş; bitişte Fare dalı zaten kamera yönü → kesintisiz
                if (D.YonModu == YonModu.Fare && D.TaklaDonusSure > 0f)
                {
                    float kalan = KacisOlcusu(taklaTuru).sure - taklaGecen;
                    float p = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(kalan / D.TaklaDonusSure));
                    yaw += Mathf.DeltaAngle(yaw, g.KameraYaw) * p;
                }
            }
            else if (D.YonModu == YonModu.Fare)
            {
                yaw = g.KameraYaw;
            }
            else if (dunya.sqrMagnitude > 1e-6f)
            {
                float hedefYaw = Mathf.Atan2(dunya.x, dunya.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, hedefYaw, D.DonusHizi * dt);
            }

            // 5) dikey: zıplama / zemine bastırma / yerçekimi
            float vy = d.Hiz.y;
            if (ziplar)
            {
                tampon = 0f; kenar = 0f;   // harcandı (havada ikinci zıplama yok)
                // Kare kare toplamda tepe = v0²/2g + v0·dt/2 (ilk karede yerçekimi uygulanmaz). Tepe her FPS'de
                // ZiplamaYuksekligi olsun diye v0 bu denklemden çözülür (düz √(2gh) 60 FPS'de 1,25 m verir).
                float yarim = D.Yercekimi * dt * 0.5f;
                vy = -yarim + Mathf.Sqrt(yarim * yarim + 2f * D.Yercekimi * D.ZiplamaYuksekligi);
                bekleme = D.ZiplamaBeklemesi;
            }
            else if (yerde && vy <= 0f)
            {
                vy = -D.ZemineBastirma;
            }
            else
            {
                vy = Mathf.Max(vy - D.Yercekimi * dt, -D.EnBuyukDususHizi);
            }

            return new HareketDurumu
            {
                Hiz = new Vector3(yatay.x, vy, yatay.z), Yaw = yaw, ZiplamaBekleme = bekleme,
                Tampon = tampon, Kenar = kenar, OncekiZipla = g.Zipla,
                Egik = egik, TaklaAktif = taklaAktif, TaklaGecen = taklaGecen, TaklaYon = taklaYon, TaklaTuru = taklaTuru,
                TaklaBekleme = taklaBekleme, OncekiTakla = g.Takla, Dokunulmaz = dokunulmaz,
                KaymaAktif = kaymaAktif, KaymaGecen = kaymaGecen, KaymaYon = kaymaYon, KaymaBaslangicHiz = kaymaV0,
                KaymaBekleme = kaymaBekleme, OncekiEgil = g.Egil,
            };
        }

        /// Havada yatay hız (kendi modelimiz: Quake'in hava ivmesi havada yön kontrolümüzle çatışıyor):
        /// · yön tuşa doğru döner (hız korunur), · Hiz'in altındaysa ileri bileşenle hızlanır,
        /// · A/D yana basılı + fare o yöne dönerken (yan bileşen) hız kazanılır → tavan Hiz × HavaHizTavani,
        /// · ters yöne basınca dönmez, yavaşlar. Tuşa basılmıyorsa hız korunur (hava sürtünmesi yok).
        Vector3 Havada(Vector3 v, Vector3 w, float yonHiz, float dt)
        {
            // "Hiz altındaysa hızlan" sınırı yöne göre hız (geriye zıplayınca 5'e çıkmasın); tavan ileri hıza göre
            var D = Degerler;
            float tavan = D.Hiz * (D.HavaKazanci ? D.HavaHizTavani : 1f);
            if (w.sqrMagnitude < 1e-6f) return Vector3.ClampMagnitude(v, Mathf.Max(tavan, D.Hiz));
            float s = v.magnitude;
            if (s < 1e-3f) return w * Mathf.Min(D.Ivme * D.HavaKontrolu * dt, yonHiz);
            var vdir = v / s;
            float ileri = Vector3.Dot(vdir, w);
            if (ileri < -0.5f)
                return vdir * Mathf.Max(0f, s - D.Ivme * D.HavaKontrolu * dt);
            var yeniYon = Vector3.RotateTowards(vdir, w, D.HavaDonusHizi * D.HavaKontrolu * Mathf.Deg2Rad * dt, 0f);
            if (s < yonHiz) s = Mathf.Min(yonHiz, s + D.Ivme * D.HavaKontrolu * Mathf.Max(0f, ileri) * dt);
            if (D.HavaKazanci)
            {
                float yan = Mathf.Abs(Vector3.Cross(vdir, w).y);
                s = Mathf.Min(tavan, s + D.HavaKazancIvmesi * yan * dt);
            }
            return yeniYon * Mathf.Min(s, Mathf.Max(tavan, D.Hiz));
        }
    }
}
