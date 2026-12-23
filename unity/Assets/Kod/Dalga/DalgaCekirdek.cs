// Dalga çekirdeği (saf C#, Unity'siz, birim testli):
// hazırlık (erken başlatılabilir) → dalga (sırayla, aralıklı doğma; sahada en çok N, ölüldükçe yedekten) → dalga sonu → ... → kazanma.
// Tablo: 5+2 · 7+4 · 10+5 · 6+3 (nefes) · 14+7 (zirve) kurt + tavuk.
using System;
using System.Collections.Generic;

namespace Oyun.Dalga
{
    public enum DusmanTuru { Kurt, Tavuk }
    public enum DalgaEvresi { Hazirlik, Dalga, Kazanildi }

    [Serializable] public class DalgaSatiri { public int Kurt; public int Tavuk; public string Not; }

    [Serializable]
    public class DalgaAyari
    {
        public List<DalgaSatiri> Dalgalar = new()
        {
            new DalgaSatiri { Kurt = 5, Tavuk = 2, Not = "ısınma" },
            new DalgaSatiri { Kurt = 7, Tavuk = 4 },
            new DalgaSatiri { Kurt = 10, Tavuk = 5 },
            new DalgaSatiri { Kurt = 6, Tavuk = 3, Not = "nefes" },
            new DalgaSatiri { Kurt = 14, Tavuk = 7, Not = "zirve" },
        };
        public float HazirlikSuresi = 20f;   // sn (erken başlatılabilir)
        public int SahadaEnCok = 12;         // kalanlar ölüldükçe doğar
        public float DogmaAraligi = 0.6f;    // sn — aynı anda yığılmasın

        public List<string> Dogrula()
        {
            var h = new List<string>();
            if (Dalgalar == null || Dalgalar.Count == 0) h.Add("en az bir dalga");
            if (SahadaEnCok < 1) h.Add("SahadaEnCok ≥ 1");
            if (HazirlikSuresi < 0f || DogmaAraligi < 0f) h.Add("süreler ≥ 0");
            return h;
        }
    }

    public class DalgaCekirdek
    {
        readonly DalgaAyari a;
        readonly Queue<DusmanTuru> kuyruk = new();
        float dogmaSayac;
        public DalgaEvresi Evre { get; private set; } = DalgaEvresi.Hazirlik;
        public int DalgaNo { get; private set; } = 1;          // şu anki / sıradaki dalga (1'den)
        public int DalgaSayisi => a.Dalgalar.Count;
        public float HazirlikKalan { get; private set; }
        public int Sahada { get; private set; }
        public int DogacakKalan => kuyruk.Count;
        public int DalgaToplam { get; private set; }
        public event Action<int> DalgaBasladi, DalgaBitti;
        /// Bedelli tekrar: bu dalgada kaç kez ölündü; her ölüm dalgayı %10 küçültür, en çok %30. Dalga geçilince 0.
        public int OlumBuDalga { get; private set; }
        public float Kolaylasma => Math.Max(0.7f, 1f - 0.1f * OlumBuDalga);

        /// Oyuncu öldü: aynı dalga baştan (hazırlıkla), sahadakiler / doğacaklar sıfırlanır (sahne yöneticisi düşmanları kaldırır).
        public void DalgayiTekrarla(float hazirlik)
        {
            if (Evre == DalgaEvresi.Kazanildi) return;
            OlumBuDalga++; kuyruk.Clear(); Sahada = 0; DalgaToplam = 0;
            Evre = DalgaEvresi.Hazirlik; HazirlikKalan = hazirlik;
        }

        static int Olcekle(int n, float f) => n <= 0 ? 0 : Math.Max(1, (int)Math.Round(n * f, MidpointRounding.AwayFromZero));
        public event Action Kazanildi;

        public DalgaCekirdek(DalgaAyari ayar) { a = ayar; HazirlikKalan = a.HazirlikSuresi; }

        public void ErkenBaslat() { if (Evre == DalgaEvresi.Hazirlik) HazirlikKalan = 0f; }
        public void Oldu() { if (Sahada > 0) Sahada--; }

        /// Kurt ve tavuk karışık: tavuklar sıraya eşit aralıkla serpilir (ör. 14+7 → her 3'te bir tavuk).
        public static List<DusmanTuru> Sira(DalgaSatiri s)
        {
            int n = s.Kurt + s.Tavuk; var l = new List<DusmanTuru>(n); int konan = 0;
            for (int i = 0; i < n; i++)
            {
                int hedef = s.Tavuk == 0 ? 0 : (int)Math.Floor((i + 1) * (double)s.Tavuk / n + 0.5);
                if (konan < hedef && konan < s.Tavuk) { l.Add(DusmanTuru.Tavuk); konan++; } else l.Add(DusmanTuru.Kurt);
            }
            return l;
        }

        public List<DusmanTuru> Guncelle(float dt)
        {
            var c = new List<DusmanTuru>();
            switch (Evre)
            {
                case DalgaEvresi.Hazirlik:
                    HazirlikKalan -= dt;
                    if (HazirlikKalan > 0f) break;
                    HazirlikKalan = 0f; Evre = DalgaEvresi.Dalga; dogmaSayac = 0f;
                    var sat = a.Dalgalar[DalgaNo - 1];
                    var olc = new DalgaSatiri { Kurt = Olcekle(sat.Kurt, Kolaylasma), Tavuk = Olcekle(sat.Tavuk, Kolaylasma) };
                    kuyruk.Clear(); foreach (var t in Sira(olc)) kuyruk.Enqueue(t);
                    DalgaToplam = kuyruk.Count;
                    DalgaBasladi?.Invoke(DalgaNo);
                    goto case DalgaEvresi.Dalga;
                case DalgaEvresi.Dalga:
                    if (dogmaSayac > 0f) dogmaSayac -= dt;
                    if (kuyruk.Count > 0 && Sahada < a.SahadaEnCok && dogmaSayac <= 0f)
                    {
                        c.Add(kuyruk.Dequeue()); Sahada++; dogmaSayac = a.DogmaAraligi;
                    }
                    if (kuyruk.Count == 0 && Sahada == 0 && c.Count == 0)
                    {
                        OlumBuDalga = 0;
                        DalgaBitti?.Invoke(DalgaNo);
                        if (DalgaNo >= a.Dalgalar.Count) { Evre = DalgaEvresi.Kazanildi; Kazanildi?.Invoke(); }
                        else { DalgaNo++; Evre = DalgaEvresi.Hazirlik; HazirlikKalan = a.HazirlikSuresi; }
                    }
                    break;
            }
            return c;
        }
    }
}
