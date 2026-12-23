// Katana sesleri (Freesound kayıtlarından işlendi):
// çekme = 445915 (CC-BY 4.0 SkullkSound) · savuruş = 403235 gerçek katana (CC0) · isabet = 215033 (CC-BY 4.0 Taira Komori), ağırda kalın (perde 0,75)
// · kına koyma = 120057 (CC-BY 3.0 kklab5050). Tabancadaki gibi oyuncunun kulağında (2B), art arda aynı savuruş gelmez.
using System.Collections.Generic;
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Silah
{
    [RequireComponent(typeof(KatanaKullanimi))]
    public class KatanaSesi : MonoBehaviour
    {
        public AudioClip[] Savuruslar = new AudioClip[0];
        public AudioClip Isabet, Cekme, KinaKoyma;
        [Range(0f, 1f)] public float SavurusDuzeyi = 0.17f, IsabetDuzeyi = 0.19f, CekmeDuzeyi = 0.15f, KinaDuzeyi = 0.15f;   // tabancayla yakın düzey (ölçüm: tabanca ateşi −29,6 dB)
        [Tooltip("Ağır (son) vuruşun isabet perdesi (düşük = daha kalın)")] public float AgirPerde = 0.75f;
        [Tooltip("Ağır vuruşun savuruş perdesi")] public float AgirSavurusPerde = 0.85f;
        [Tooltip("Savuruşun en gür anı dosyanın başından (sn; 403235 4·5·6 ölçümü ort. 0,045) → değme anından bu kadar önce çalar")] public float SavurusOnu = 0.045f;
        [Range(0f, 0.1f)] public float PerdeOynama = 0.03f;

        public int SavurusSayisi { get; private set; }
        public int IsabetSayisi { get; private set; }
        public int CekmeSayisi { get; private set; }
        public int KinaSayisi { get; private set; }

        KatanaKullanimi kk; SilahSecici sec; KatanaCekme cek; AudioSource kaynak, isabetKaynak, silahKaynak; SesSecici secici;
        bool bekleyen, hazir; int bekleyenSira; SilahTuru onceki;

        AudioSource Kaynak() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; return a; }

        void Awake()
        {
            kk = GetComponent<KatanaKullanimi>(); sec = GetComponent<SilahSecici>(); cek = GetComponent<KatanaCekme>();
            kaynak = Kaynak(); isabetKaynak = Kaynak(); silahKaynak = Kaynak();
            secici = new SesSecici(Mathf.Max(1, Savuruslar.Length), System.Environment.TickCount);
        }
        void OnEnable() { kk.VurusBasladi += Basladi; kk.Vurdu += Vurdu; if (sec != null) sec.Degisti += Degisti; if (cek != null) { cek.Kavradi += CekmeSesi; cek.KinaSesi += KinaSesi; } }
        void OnDisable() { kk.VurusBasladi -= Basladi; kk.Vurdu -= Vurdu; if (sec != null) sec.Degisti -= Degisti; if (cek != null) { cek.Kavradi -= CekmeSesi; cek.KinaSesi -= KinaSesi; } }
        // çekme animasyonu varken ses tuşta değil, kavramada / kına girmede (anında geçişlerde Degisti çalar)
        void CekmeSesi() { CekmeSayisi++; if (Cekme != null) silahKaynak.PlayOneShot(Cekme, CekmeDuzeyi); }
        void KinaSesi() { KinaSayisi++; if (KinaKoyma != null) silahKaynak.PlayOneShot(KinaKoyma, KinaDuzeyi); }

        void Basladi(int sira) { bekleyen = true; bekleyenSira = sira; }

        void Update()
        {
            if (!hazir) { hazir = true; onceki = sec != null ? sec.Etkin : SilahTuru.Katana; }   // oyun başındaki ilk seçim ses çalmasın
            var c = kk.Cekirdek; if (!bekleyen || c == null) return;
            if (!c.Vuruyor || c.Sira != bekleyenSira) { bekleyen = false; return; }   // iptal (takla / ölüm)
            if (c.Zaman < c.Simdiki.DegmeAni - SavurusOnu) return;
            bekleyen = false; SavurusSayisi++;
            if (Savuruslar.Length == 0) return;
            var k = Savuruslar[secici.Sonraki() % Savuruslar.Length]; if (k == null) return;
            bool agir = bekleyenSira == c.Ayar.Vuruslar.Count - 1;
            kaynak.pitch = (agir ? AgirSavurusPerde : 1f) * secici.Perde(PerdeOynama); kaynak.PlayOneShot(k, SavurusDuzeyi);
        }

        void Vurdu(int sira, List<IsabetSonucu> l)
        {
            if (l == null || l.Count == 0) return;
            IsabetSayisi++;
            if (Isabet == null) return;
            bool agir = kk.Cekirdek != null && sira == kk.Cekirdek.Ayar.Vuruslar.Count - 1;
            isabetKaynak.pitch = (agir ? AgirPerde : 1f) * secici.Perde(PerdeOynama); isabetKaynak.PlayOneShot(Isabet, IsabetDuzeyi);
        }

        void Degisti(SilahTuru t)
        {
            if (!hazir) return;
            if (t == onceki) return;   // market kapanışı / diriliş yenilemesi
            if (cek != null && cek.Suruyor) { onceki = t; return; }   // animasyonlu geçiş — ses olay anında
            if (t == SilahTuru.Katana) { CekmeSayisi++; if (Cekme != null) silahKaynak.PlayOneShot(Cekme, CekmeDuzeyi); }
            else if (onceki == SilahTuru.Katana) { KinaSayisi++; if (KinaKoyma != null) silahKaynak.PlayOneShot(KinaKoyma, KinaDuzeyi); }
            onceki = t;
        }
    }
}
