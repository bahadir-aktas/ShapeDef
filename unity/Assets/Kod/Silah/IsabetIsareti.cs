// İsabet çarpısı (hitmarker) + hasar sayıları, saf C# (test edilebilir).
// Gövde/kol-bacak beyaz, kafa sarı + büyük, öldürme kırmızı + en büyük; hasar sayıları varsayılan açık.
// Fark hem renkle hem boyla verilir: renk ayırt edemeyen oyuncu da okuyabilsin.
using System.Collections.Generic;
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Silah
{
    public enum IsaretTuru { Yok, Normal, Kafa, Oldurme }

    public class IsabetIsareti
    {
        public IsaretTuru Tur { get; private set; }
        float yas, sure;

        public static IsaretTuru TurBul(IsabetSonucu s) =>
            !s.Isabet ? IsaretTuru.Yok : s.Oldurdu ? IsaretTuru.Oldurme : s.Bolge == Bolge.Kafa ? IsaretTuru.Kafa : IsaretTuru.Normal;

        public static Color Renk(IsaretTuru t) => t switch
        {
            IsaretTuru.Kafa => new Color(1f, 0.82f, 0.25f),
            IsaretTuru.Oldurme => new Color(1f, 0.23f, 0.23f),
            _ => Color.white,
        };
        public static float Boy(IsaretTuru t) => t == IsaretTuru.Oldurme ? 1.5f : t == IsaretTuru.Kafa ? 1.35f : 1f;
        public static float Sure(IsaretTuru t) => t == IsaretTuru.Oldurme ? 0.38f : 0.24f;

        public bool Gorunur => Tur != IsaretTuru.Yok && yas < sure;
        /// 1 → 0: ilk %25 tam görünür, sonra söner.
        public float Saydamlik => !Gorunur ? 0f : yas < sure * 0.25f ? 1f : 1f - (yas - sure * 0.25f) / (sure * 0.75f);
        /// İlk ~0,06 sn 1,25'ten 1'e oturur ("vurdu" darbesi), sonra 1.
        public float Olcek => !Gorunur ? 1f : yas < 0.06f ? Mathf.Lerp(1.25f, 1f, yas / 0.06f) : 1f;

        public void Bildir(IsabetSonucu s)
        {
            var t = TurBul(s);
            if (t == IsaretTuru.Yok) return;
            Tur = t; yas = 0f; sure = Sure(t);
        }

        public void Guncelle(float dt) { if (Tur != IsaretTuru.Yok) yas += dt; }
    }

    public class HasarSayilari
    {
        public const float Omur = 0.8f, EnYukselme = 0.45f;   // sn, m (dünyada)
        public class Sayi { public int Deger; public bool Kafa; public Vector3 Nokta; public float Yas, Kayma; public float Yukselme => EnYukselme * (1f - (1f - Yas / Omur) * (1f - Yas / Omur)); public float Saydamlik => Yas < Omur * 0.6f ? 1f : 1f - (Yas - Omur * 0.6f) / (Omur * 0.4f); public float Olcek => Yas < 0.1f ? Mathf.Lerp(0.6f, 1.15f, Yas / 0.1f) : Yas < 0.2f ? Mathf.Lerp(1.15f, 1f, (Yas - 0.1f) / 0.1f) : 1f; }
        public bool Acik = true;
        public readonly List<Sayi> Liste = new();

        public void Ekle(IsabetSonucu s, Vector3 nokta, float kayma = 0f)
        {
            if (!Acik || !s.Isabet) return;
            Liste.Add(new Sayi { Deger = Mathf.RoundToInt(s.Hasar), Kafa = s.Bolge == Bolge.Kafa, Nokta = nokta, Kayma = kayma });
        }

        public void Guncelle(float dt)
        {
            for (int i = Liste.Count - 1; i >= 0; i--) { Liste[i].Yas += dt; if (Liste[i].Yas >= Omur) Liste.RemoveAt(i); }
        }
    }
}
