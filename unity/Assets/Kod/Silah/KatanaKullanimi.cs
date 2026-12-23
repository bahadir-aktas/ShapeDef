// Katana vuruş serisi oyunda: sol tık → KatanaSeri → animatörde klip.
// - Hareket: savuruş sürerken girdi hızı kısılır; hareketliyken vuruş üst gövde katmanında (gövde + kollar + kafa), dururken tam vücut
//   (iki katman aynı klibi oynar, ağırlıklar yumuşak geçer). Takla vuruşu keser.
// - İsabet: vuruş penceresinde (değme anı −0,15 / +0,1 sn) bıçaktaki 6 nokta her kare önceki konumdan şimdikine süpürülür
//   (kapsül, yarıçap = değme payı); yoldaki her düşman o savuruşta bir kez vurulur (sınır yok). Kafa: bıçak kafa bölgesine 0,12 m.
// - Dururken vuruş başında hedefe ≤1 m kaydırma. İkinci vuruşun gövde telafisi yalnız tam vücutta (taban = vuruş dışı son duruş).
// Geri bildirim tabancadakiyle aynı yoldan: VurusGeriBildirimi.Bildir, OyuncuSkoru.IsabetIsle(r, "Katana"), Saglik.Vuruldu (kurt sarsılması).
using System;
using System.Collections.Generic;
using UnityEngine;
using Oyun.Karakter;
using Oyun.Savas;

namespace Oyun.Silah
{
    [RequireComponent(typeof(SilahSecici))]
    public class KatanaKullanimi : MonoBehaviour
    {
        public KatanaSeriAyari Seri = KatanaSeriAyari.Ayakta();
        public YakinIsabetAyari Isabet = new YakinIsabetAyari();
        [Tooltip("Bıçağın geçtiği yere bu kadar yakın düşman vurulur (m); görüntüden uzak durmasın")] public float DegmePayi = 0.55f;
        [Tooltip("Kafa sayılması için bıçağın kafa bölgesine en çok uzaklığı (m)")] public float KafaPayi = 0.12f;
        [Tooltip("Vuruş penceresi: değme anından önce / sonra (sn)")] public float PencereOnce = 0.15f, PencereSonra = 0.1f;
        [Range(0f, 1f), Tooltip("Savuruş sürerken hareket hızı çarpanı")] public float VururkenHiz = 0.8f;
        [Tooltip("Katana elindeyken ileri yürüme hızı (m/s). Geri / yan aynı oranda; Shift koşu değişmez")] public float YurumeHizi = 3.2f;
        [Tooltip("Ağır (son) vuruşun sersemletme süresi (sn)")] public float SersemSuresi = 0.6f;
        [Tooltip("Bu yatay hızın üstünde vuruş üst gövdede (m/s)")] public float HareketEsigi = 0.4f;
        [Range(0f, 1f), Tooltip("Hareketliyken tam vücut vuruşun bacak / kalçaya katılımı (0 = kapalı, yalnız üst gövde). Denemelerde yürüyüşü bozduğu için kapalı")]
        public float HareketliGovdeKatilimi = 0f;
        [Tooltip("Vuruş katmanına giriş (sn)")] public float Gecis = 0.08f;
        [Tooltip("Seri bitince kılıç duruşuna (Dinlen) dönüş + katmandan çıkış (sn); çok kısa olursa (0,08) kılıç ucu bir karede 137 cm sıçrar")] public float CikisGecisi = 0.25f;
        [Tooltip("Gövde telafisinin açılıp kapanma hızı (°/sn)")] public float TelafiHizi = 480f;

        [Tooltip("Vuruş hissi: isabette kılıcın ve vurulan düşmanın durma süresi (sn). Ayaklar durmaz; savuruş başına bir kez. 0 = kapalı")] public float Duraksama = 0.055f;
        [Tooltip("Ağır (son) vuruşta durma süresi (sn)")] public float DuraksamaAgir = 0.1f;
        /// Kılıcın takılı kalacağı süre (sn).
        public float DuraksamaKalan { get; private set; }
        bool durakladi, vurusHiziVar;
        static readonly int VurusHiziHash = Animator.StringToHash("VurusHizi");

        public ISilahGirdisi Girdi { get; set; }
        public KatanaSeri Cekirdek { get; private set; }
        /// Değme anına ulaşan savuruş sayısı (ıska dahil).
        public int VurusSayisi { get; private set; }
        /// Savuruş penceresi kapanınca: (vuruş sırası, isabetler). Vuruş hissi efektleri buna bağlanır.
        public event Action<int, List<IsabetSonucu>> Vurdu;
        public event Action<int> VurusBasladi;
        /// Bıçak noktaları (0..1 boyunca) — test / efekt.
        public Vector3 BicakNokta(float t) => bicakAg != null ? bicakAg.transform.TransformPoint(new Vector3(0f, Mathf.Lerp(bicakAlt, bicakUst, t), 0f)) : transform.position + Vector3.up + transform.forward * t;

        const int Nokta = 6;
        SilahSecici sec; KarakterHareket kh; CharacterController cc; Animator an; Transform model, kalca; OyuncuDurumu durum;
        VurusGeriBildirimi geri; OyuncuSkoru skor; KatanaCekme cek;
        int katTam = -1, katUst = -1; float agirlik, hedefAgirlik, ustOran;
        Vector3 kaydirmaKalan; float kaydirmaSure;
        float telafiTaban, telafi, telafiFark; bool telafiAcikti, telafiCikis;
        static readonly int DinlenHash = Animator.StringToHash("Dinlen");
        MeshFilter bicakAg; float bicakAlt, bicakUst;
        readonly Vector3[] onceki = new Vector3[Nokta]; bool oncekiVar;
        readonly HashSet<Saglik> vurulan = new(); readonly List<IsabetSonucu> sonuc = new();
        bool pencereAcik;

        void Awake()
        {
            sec = GetComponent<SilahSecici>(); kh = GetComponent<KarakterHareket>(); cc = GetComponent<CharacterController>();
            an = GetComponentInChildren<Animator>(); model = an != null ? an.transform : transform;
            kalca = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (an != null) { katTam = an.GetLayerIndex("KatanaVurus"); katUst = an.GetLayerIndex("KatanaVurusUst"); }
            if (an != null) foreach (var p in an.parameters) if (p.nameHash == VurusHiziHash) vurusHiziVar = true;
            geri = GetComponent<VurusGeriBildirimi>(); skor = GetComponent<OyuncuSkoru>(); durum = GetComponent<OyuncuDurumu>(); cek = GetComponent<KatanaCekme>();
            Cekirdek = new KatanaSeri(Seri);
            if (sec.Katana != null)
            {
                bicakAg = sec.Katana.GetComponentInChildren<MeshFilter>(true);
                if (bicakAg != null) { var b = bicakAg.sharedMesh.bounds; bicakAlt = b.min.y; bicakUst = b.max.y; }   // en uzun eksen y
            }
        }

        void Start() { if (Girdi == null) Girdi = GetComponent<OyuncuGirdisi>(); }

        bool Etkin => sec.Etkin == SilahTuru.Katana && (durum == null || !durum.Olu) && (cek == null || !cek.Suruyor);   // çekerken vuruş yok
        bool Hareketli => kh != null && kh.YatayHiz > HareketEsigi;

        void Update()
        {
            float dt = Time.deltaTime;
            bool takla = kh != null && kh.Durum.TaklaAktif;
            // takılırken vuruşun zamanı ve animasyonu birlikte durur (yarım kare de aynı oranda); hareket, kamera, girdi sürer
            float durma = Etkin && !takla ? Mathf.Min(DuraksamaKalan, dt) : 0f, vurusDt = dt - durma;
            DuraksamaKalan = Etkin && !takla ? DuraksamaKalan - durma : 0f;
            if (vurusHiziVar) an.SetFloat(VurusHiziHash, dt > 0f ? vurusDt / dt : 1f);
            if (!Etkin || takla) { if (Cekirdek.Vuruyor) Bitir(); Cekirdek.Kes(); }   // takla vuruşu keser (dodge-cancel)
            else
            {
                var g = Girdi != null ? Girdi.Oku() : default;
                if (g.AtesYeni) Cekirdek.Tikla();
                foreach (var o in Cekirdek.Guncelle(vurusDt))
                    switch (o.Tur)
                    {
                        case SeriOlayTuru.Basladi: Basla(o.Sira); break;
                        case SeriOlayTuru.Degdi: VurusSayisi++; break;
                        case SeriOlayTuru.Bitti: Bitir(); break;
                    }
            }
            if (kaydirmaSure > 0f && cc != null && cc.enabled)
            {
                float pay = Mathf.Min(1f, dt / kaydirmaSure); var adim = kaydirmaKalan * pay;
                cc.Move(adim); kaydirmaKalan -= adim; kaydirmaSure -= dt;
            }
            agirlik = Mathf.MoveTowards(agirlik, hedefAgirlik, dt / Mathf.Max(0.01f, hedefAgirlik > agirlik ? Gecis : CikisGecisi));
            ustOran = Mathf.MoveTowards(ustOran, Hareketli ? 1f : 0f, dt / 0.1f);
            if (an != null)
            {
                if (katTam >= 0) an.SetLayerWeight(katTam, agirlik * Mathf.Lerp(1f, HareketliGovdeKatilimi, ustOran));
                if (katUst >= 0) an.SetLayerWeight(katUst, agirlik * ustOran);
            }
            if (kh != null)
            {
                kh.HizCarpani = Cekirdek.Vuruyor ? VururkenHiz : 1f;
                kh.YurumeCarpani = Etkin && kh.Degerler.YuruHiz > 0.01f ? YurumeHizi / kh.Degerler.YuruHiz : 1f;
            }
        }

        void Basla(int sira)
        {
            var v = Seri.Vuruslar[sira];
            telafiCikis = sira > 0 && Seri.Vuruslar[sira - 1].GovdeTelafisi && !v.GovdeTelafisi;
            if (an != null)
                foreach (var k in new[] { katTam, katUst }) if (k >= 0) an.CrossFadeInFixedTime(v.Klip, agirlik > 0.01f ? v.GirisGecisi : 0f, k, v.KlipBasi);
            hedefAgirlik = 1f;
            vurulan.Clear(); sonuc.Clear(); oncekiVar = false; pencereAcik = false; durakladi = false; DuraksamaKalan = 0f;
            kaydirmaKalan = Vector3.zero; kaydirmaSure = 0f;
            if (!Hareketli)   // dururken hedefe ≤1 m (hareket ederken oyuncu kendisi yaklaşır / uzaklaşır)
            {
                var hedefler = Hedefler(Isabet.Menzil + Isabet.EnCokKaydirma + 1f);
                var konum = new List<Vector3>(); foreach (var s in hedefler) konum.Add(s.transform.position);
                int h = YakinIsabet.KaydirmaHedefi(transform.position, transform.forward, konum, Isabet);
                if (h >= 0) { kaydirmaKalan = YakinIsabet.Kaydirma(transform.position, transform.forward, konum[h], Isabet); kaydirmaSure = Mathf.Max(0.05f, v.DegmeAni * 0.8f); }
            }
            VurusBasladi?.Invoke(sira);
        }

        void Bitir()
        {
            PencereKapat();
            if (an != null && hedefAgirlik > 0f)   // klibin geri kalanı oynamasın; kılıç duruşuna karışarak dön
                foreach (var k in new[] { katTam, katUst })
                    if (k >= 0 && an.HasState(k, DinlenHash)) an.CrossFadeInFixedTime(DinlenHash, CikisGecisi, k);
            hedefAgirlik = 0f; kaydirmaSure = 0f; kaydirmaKalan = Vector3.zero; DuraksamaKalan = 0f;
            if (kh != null) kh.HizCarpani = 1f;
        }

        void OnDestroy() { if (kh != null) { kh.HizCarpani = 1f; kh.YurumeCarpani = 1f; } }

        void OnDisable()
        {
            // Seri de kesilir: yoksa vuruş ortasında tabancaya geçip geri dönünce yarım vuruş
            // animasyonsuz sürüp süpürme penceresi açılabilir; telafi / omurga yönü durumları da sıfırlanır.
            Bitir(); Cekirdek?.Kes(); agirlik = 0f; if (kh != null) kh.YurumeCarpani = 1f;
            telafi = telafiFark = govdeYonu = 0f; telafiAcikti = telafiCikis = false; UygulananGovdeYonu = 0f;
            if (an != null) { if (katTam >= 0) an.SetLayerWeight(katTam, 0f); if (katUst >= 0) an.SetLayerWeight(katUst, 0f); }
            if (model != null && model != transform) model.localRotation = Quaternion.identity;
        }

        readonly List<Saglik> hedefTampon = new();
        List<Saglik> Hedefler(float yaricap)
        {
            hedefTampon.Clear();
            foreach (var col in Physics.OverlapSphere(transform.position + Vector3.up, yaricap, 1 << Katmanlar.Isabet, QueryTriggerInteraction.Collide))
            {
                var b = col.GetComponent<IsabetBolgesi>();
                if (b == null || b.Saglik == null || b.Saglik.Olu || b.Saglik.gameObject == gameObject || hedefTampon.Contains(b.Saglik)) continue;
                hedefTampon.Add(b.Saglik);
            }
            return hedefTampon;
        }

        float KalcaYaw()
        {
            if (kalca == null) return 0f;
            var r = model.InverseTransformDirection(kalca.right); return Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg;
        }

        /// Şu anki vuruşun omurgaya uygulanan yön düzeltmesi (°; test / kayıt).
        public float UygulananGovdeYonu { get; private set; }
        float govdeYonu;

        void LateUpdate()
        {
            // Kesiği karşıya çevir: omurga zincirine (Spine / Chest / UpperChest) eşit paylı yaw, katman ağırlığıyla
            float hedefYon = Cekirdek.Vuruyor ? Cekirdek.Simdiki.GovdeYonu : 0f;
            govdeYonu = Mathf.MoveTowards(govdeYonu, hedefYon, 600f * Time.deltaTime);
            UygulananGovdeYonu = govdeYonu * agirlik;
            if (an != null && an.isHuman && Mathf.Abs(UygulananGovdeYonu) > 0.01f)
            {
                var zincir = new[] { an.GetBoneTransform(HumanBodyBones.Spine), an.GetBoneTransform(HumanBodyBones.Chest), an.GetBoneTransform(HumanBodyBones.UpperChest) };
                int n = 0; foreach (var b in zincir) if (b != null) n++;
                foreach (var b in zincir) if (b != null) b.rotation = Quaternion.AngleAxis(UygulananGovdeYonu / n, transform.up) * b.rotation;
            }
            // Gövde telafisi: yalnız tam vücutta (üst gövdede kalça dönmüyor). Taban = vuruş dışındaki son duruş
            // (vuruşun başında alınırsa önceki vuruşun 137° dönmüş bitişi taban olur, vuruş yamuk çıkar).
            if (model != null && model != transform)
            {
                if (!Cekirdek.Vuruyor && agirlik < 0.01f) telafiTaban = KalcaYaw();
                // Telafili vuruştan çıkış karışması sürerken telafi klibi izlemeye devam eder → gövde yerinde kalır
                // (yoksa kalça 2 karede 120° + 95° döner). Açılışta aradaki fark (önceki vuruşun ~137° dönmüş bitişi) TelafiHizi ile erir.
                if (telafiCikis && !(katTam >= 0 && an.IsInTransition(katTam))) telafiCikis = false;
                // Yürürken tam vücut katmanı kısmen karışırsa kliplerin gövde
                // dönüşü (~137° ve ~167°) de karışıp kalça kurttan 95–159° döner → yürürken her vuruşta dönüş geri alınır
                // (çömelme / eğilme kalır, dönme gitmez).
                bool hareketliKatilim = ustOran > 0.01f && HareketliGovdeKatilimi > 0f;
                bool ac = (Cekirdek.Vuruyor && (Cekirdek.Simdiki.GovdeTelafisi || telafiCikis)) || (hareketliKatilim && agirlik > 0.01f);   // yürürken katman sönene dek
                float hedef = ac ? -Mathf.DeltaAngle(telafiTaban, KalcaYaw()) : 0f;
                if (ac && !telafiAcikti) telafiFark = Mathf.DeltaAngle(telafi, hedef);
                if (ac) { telafiFark = Mathf.MoveTowards(telafiFark, 0f, TelafiHizi * Time.deltaTime); telafi = hedef - telafiFark; }
                else telafi = Mathf.MoveTowardsAngle(telafi, 0f, TelafiHizi * Time.deltaTime);
                telafiAcikti = ac;
                model.localRotation = Quaternion.Euler(0f, telafi * agirlik * (hareketliKatilim ? 1f : 1f - ustOran), 0f);
            }
            if (!Cekirdek.Vuruyor) return;
            var v = Cekirdek.Simdiki; float z = Cekirdek.Zaman;
            bool icinde = z >= v.DegmeAni - PencereOnce && z <= v.DegmeAni + PencereSonra;
            if (icinde) { pencereAcik = true; Supur(); }
            else if (pencereAcik) PencereKapat();
        }

        /// Bıçaktaki noktaları önceki kareden bu kareye kapsülle süpür; yoldaki her düşman savuruşta bir kez.
        void Supur()
        {
            var simdi = new Vector3[Nokta];
            for (int i = 0; i < Nokta; i++) simdi[i] = BicakNokta(0.3f + 0.7f * i / (Nokta - 1));
            if (!oncekiVar) { Array.Copy(simdi, onceki, Nokta); oncekiVar = true; }
            int sira = Cekirdek.Sira;
            for (int i = 0; i < Nokta; i++)
            {
                var cl = Physics.OverlapCapsule(onceki[i], simdi[i], DegmePayi, 1 << Katmanlar.Isabet, QueryTriggerInteraction.Collide);
                foreach (var col in cl)
                {
                    var b = col.GetComponent<IsabetBolgesi>();
                    if (b == null || b.Saglik == null || b.Saglik.Olu || b.Saglik.gameObject == gameObject || vurulan.Contains(b.Saglik)) continue;
                    var s = b.Saglik; vurulan.Add(s);
                    bool kafa = KafaMi(s, onceki[i], simdi[i]);
                    var nokta = col.ClosestPoint(simdi[i]);
                    var yon = simdi[i] - onceki[i]; yon.y *= 0.3f; if (yon.sqrMagnitude < 1e-6f) yon = transform.forward; yon.Normalize();
                    var bolge = kafa ? Bolge.Kafa : b.Bolge == Bolge.Kafa ? Bolge.Govde : b.Bolge;
                    var kemik = kafa || b.Bolge != Bolge.Kafa ? b.Kemik : HumanBodyBones.Chest;
                    float hasar = Seri.HasarHesapla(sira, kafa);
                    s.HasarAl(new HasarBilgisi { Miktar = hasar, Bolge = bolge, Nokta = nokta, Yon = yon, Kemik = kemik });
                    bool agir = sira == Seri.Vuruslar.Count - 1; float dur = agir ? DuraksamaAgir : Duraksama;
                    if (!durakladi) { durakladi = true; DuraksamaKalan = dur; }   // çok kurtta birikmez
                    if (!s.Olu)
                    {
                        var kb = s.GetComponent<Oyun.Dusman.KurtBedeni>();
                        if (kb != null)
                        {
                            kb.Dondur(dur);
                            kb.DengeKir(agir ? 2f : 1f);              // denge (sınıra ulaşınca sendeleme, saldırı iptal)
                            if (agir) kb.Sersemlet(SersemSuresi);     // ağır vuruş ayrıca sersemletir
                        }
                    }
                    var r = new IsabetSonucu { Isabet = true, Carpti = true, Bolge = bolge, Hasar = hasar, Nokta = nokta, Hedef = s, Oldurdu = s.Olu, Mesafe = Vector3.Distance(transform.position, s.transform.position), Nesne = s.name };
                    sonuc.Add(r);
                    if (geri != null) geri.Bildir(r);
                    if (skor != null) skor.IsabetIsle(r, "Katana", true);   // yakın öldürme parası
                }
            }
            Array.Copy(simdi, onceki, Nokta);
        }

        bool KafaMi(Saglik s, Vector3 a, Vector3 b)
        {
            foreach (var col in Physics.OverlapCapsule(a, b, KafaPayi, 1 << Katmanlar.Isabet, QueryTriggerInteraction.Collide))
            {
                var bb = col.GetComponent<IsabetBolgesi>();
                if (bb != null && bb.Saglik == s && bb.Bolge == Bolge.Kafa) return true;
            }
            return false;
        }

        void PencereKapat()
        {
            if (!pencereAcik) return;
            pencereAcik = false;
            Vurdu?.Invoke(Cekirdek.Sira, new List<IsabetSonucu>(sonuc));
        }
    }
}
