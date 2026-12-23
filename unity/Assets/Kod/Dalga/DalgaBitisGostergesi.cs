// Dalga bitti göstergesi (saf C#, Unity'siz, birim testli).
// Giriş 0,25 sn (saydamlaşarak + büyükten oturarak; sesin 2. notası da 0,22 sn'de) → kalış 2,5 sn → çıkış 0,75 sn. Son dalgada yok ("Kazandın!" çıkar).
using System;

namespace Oyun.Dalga
{
    public class DalgaBitisGostergesi
    {
        public float Giris = 0.25f, Kalis = 2.5f, Cikis = 0.75f;
        public float Toplam => Giris + Kalis + Cikis;
        public bool Etkin { get; private set; }
        public string Baslik { get; private set; } = "";
        public string Alt { get; private set; } = "";
        float t;

        /// Dalga `no` bitti (1'den). Son dalgaysa ya da girdi tuhafsa gösterge açılmaz → false.
        public bool Baslat(int no, int dalgaSayisi)
        {
            if (no < 1 || dalgaSayisi < 1 || no >= dalgaSayisi) { Etkin = false; return false; }
            Baslik = "DALGA " + no + " BİTTİ";
            Alt = "sıradaki dalga " + (no + 1) + " / " + dalgaSayisi + "  ·  hazırlan";
            t = 0f; Etkin = true; return true;
        }

        public void Iptal() { Etkin = false; t = 0f; }

        public void Guncelle(float dt)
        {
            if (!Etkin || dt <= 0f) return;
            t += dt;
            if (t >= Toplam) Iptal();
        }

        float GirisOrani => Giris <= 0f ? 1f : Math.Min(1f, t / Giris);
        static float YumusakCikis(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

        /// 0..1 (girişte artar, kalışta 1, çıkışta azalır).
        public float Saydamlik
        {
            get
            {
                if (!Etkin) return 0f;
                if (t < Giris) return YumusakCikis(GirisOrani);
                float c = t - Giris - Kalis;
                return c <= 0f ? 1f : Math.Max(0f, 1f - c / Math.Max(1e-4f, Cikis));
            }
        }

        /// 1,35'ten 1,0'a oturur.
        public float Olcek => 1f + 0.35f * (1f - YumusakCikis(GirisOrani));
    }
}
