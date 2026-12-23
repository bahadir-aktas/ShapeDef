// Adım sayacı (saf C#, birim testli). Döngülü klibin evresi (Animator normalizedTime:
// tam kısmı tur, ondalığı klip içi) verilen ayak değme evrelerini (0..1) geçtikçe adım sayar. Geri giderse (durum yeniden başladı)
// yeniden başlar; tek karede bir turdan fazla atlarsa en çok bir turun adımları sayılır.
using System;

namespace Oyun.Dusman
{
    public class AdimSayaci
    {
        readonly float[] evreler;
        float onceki = float.NaN;

        public AdimSayaci(float[] adimEvreleri) { evreler = adimEvreleri ?? new float[0]; }

        public void Sifirla() => onceki = float.NaN;

        /// Bu örnekle önceki arasında kaç ayak değmesi oldu.
        public int Gec(float evre)
        {
            if (float.IsNaN(onceki) || evre < onceki) { onceki = evre; return 0; }
            float a = onceki; onceki = evre;
            if (evre - a >= 1f) return evreler.Length;   // bir turdan fazla atlandı (kare takılması)
            int n = 0;
            for (int tur = (int)Math.Floor(a); tur <= (int)Math.Floor(evre); tur++)
                foreach (var e in evreler) { float t = tur + e; if (t > a && t <= evre) n++; }
            return Math.Min(n, evreler.Length);
        }
    }
}
