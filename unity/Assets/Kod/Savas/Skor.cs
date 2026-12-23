// Maç içi para ve istatistik (saf C#, birim testli):
// para = öldürme (kafadan fazla) + dalga bonusu;
// öldürme akışı = öldüren – silah simgesi – ölen, kısa ömürlü sıra (sağ üstte).
using System;
using System.Collections.Generic;

namespace Oyun.Savas
{
    [Serializable] public class DusmanSatiri { public string Tur; public string Ad; public int Para; public int KafaEk; public int YakinPara; }   // YakinPara = yakın dövüş (katana) öldürmesi, sabit

    [Serializable]
    public class EkonomiAyari
    {
        public List<DusmanSatiri> Dusmanlar = new()
        {
            new DusmanSatiri { Tur = "temel_kurt", Ad = "Temel Kurt", Para = 60, KafaEk = 40, YakinPara = 110 },
            new DusmanSatiri { Tur = "tavuk", Ad = "Boksör Tavuk", Para = 40, KafaEk = 20, YakinPara = 80 },
        };
        public int VarsayilanPara = 30;
        public int DalgaBonusTaban = 150, DalgaBonusArtis = 50;

        DusmanSatiri Bul(string tur) { foreach (var d in Dusmanlar) if (d.Tur == tur) return d; return null; }
        public int OldurmeParasi(string tur, bool kafa) => OldurmeParasi(tur, kafa, false);
        /// Yakın dövüş öldürmesi sabit YakinPara (kafa / gövde ayrımı yok). Risk yüksek olduğu için ödül de yüksek: 5 dalgada tabancadan ~%30 fazla.
        /// YakinPara girilmemişse (0) uzak kuralı kullanılır.
        public int OldurmeParasi(string tur, bool kafa, bool yakin)
        {
            var d = Bul(tur); if (d == null) return VarsayilanPara;
            if (yakin && d.YakinPara > 0) return d.YakinPara;
            return d.Para + (kafa ? d.KafaEk : 0);
        }
        public int DalgaBonusu(int dalga) => DalgaBonusTaban + DalgaBonusArtis * dalga;
        public string DusmanAdi(string tur) => Bul(tur)?.Ad ?? tur;
    }

    public class Cuzdan
    {
        public int Para { get; private set; }
        public int ToplamKazanc { get; private set; }
        public event Action<int> Degisti;   // değişim miktarı (+ kazanç / − harcama)
        public void Ekle(int m) { if (m <= 0) return; Para += m; ToplamKazanc += m; Degisti?.Invoke(m); }
        public bool Harca(int m) { if (m < 0 || m > Para) return false; Para -= m; Degisti?.Invoke(-m); return true; }
        /// Oranla kayıp (bedelli tekrar: %25); kaybedilen miktarı döndürür.
        public int Kaybet(float oran) { int k = (int)Math.Floor(Para * oran); if (k > 0) { Para -= k; Degisti?.Invoke(-k); } return k; }
    }

    public class OyuncuIstatistik
    {
        readonly Dictionary<string, int> oldurme = new();
        public int AtisSayisi { get; private set; }
        public int IsabetSayisi { get; private set; }
        public float VerilenHasar { get; private set; }
        public int KafaVurusu { get; private set; }
        public int OlumSayisi { get; private set; }
        public int ToplamOldurme { get; private set; }
        public float IsabetYuzdesi => AtisSayisi == 0 ? 0f : 100f * IsabetSayisi / AtisSayisi;
        public int OldurmeSayisi(string tur) => oldurme.TryGetValue(tur, out var n) ? n : 0;
        public void Atis() => AtisSayisi++;
        public void Isabet(float hasar) { IsabetSayisi++; VerilenHasar += hasar; }
        public void Oldurme(string tur, bool kafa) { oldurme[tur] = OldurmeSayisi(tur) + 1; ToplamOldurme++; if (kafa) KafaVurusu++; }
        public void Olum() => OlumSayisi++;
    }

    public class OldurmeAkisi
    {
        public class Satir { public string Oldiren, Silah, Kurban; public bool Kafa; public float Yas; public float Saydamlik; }
        public int EnCok = 5; public float Omur = 6f, Solma = 1f;
        readonly List<Satir> satirlar = new();
        public IReadOnlyList<Satir> Satirlar => satirlar;   // [0] = en yeni
        public void Ekle(string oldiren, string silah, string kurban, bool kafa)
        {
            satirlar.Insert(0, new Satir { Oldiren = oldiren, Silah = silah, Kurban = kurban, Kafa = kafa, Saydamlik = 1f });
            while (satirlar.Count > EnCok) satirlar.RemoveAt(satirlar.Count - 1);
        }
        public void Guncelle(float dt)
        {
            for (int i = satirlar.Count - 1; i >= 0; i--)
            {
                var s = satirlar[i]; s.Yas += dt;
                if (s.Yas >= Omur) { satirlar.RemoveAt(i); continue; }
                s.Saydamlik = s.Yas <= Omur - Solma ? 1f : Math.Max(0f, (Omur - s.Yas) / Solma);
            }
        }
    }
}
