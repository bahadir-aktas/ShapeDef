// Yakın dövüş isabeti (saf hesap, birim testli). Önde ±60° yay, 2,4 m (yatay), birden çok hedef.
// Kılıç gözle de değsin diye vuruşun başında hedefe en çok 1 m kaydırma (motion warping); hedef durma mesafesindeyse yok.
// Kılıcın görünen yolu (kabza → uç süpürmesi) bu süzgecin üstüne KatanaKullanimi'nde eklenir.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oyun.Silah
{
    [Serializable]
    public class YakinIsabetAyari
    {
        [Tooltip("Önde yarım açı (°)")] public float Yay = 60f;
        [Tooltip("Yatay erişim (m)")] public float Menzil = 2.4f;
        [Tooltip("Vuruş başında hedefe en çok kaydırma (m)")] public float EnCokKaydirma = 1f;
        [Tooltip("Hedefe bundan fazla yaklaşma (m)")] public float DurmaMesafesi = 1.3f;
    }

    public static class YakinIsabet
    {
        static Vector3 Duz(Vector3 v) { v.y = 0f; return v; }

        static bool Yayda(Vector3 ileri, Vector3 hedefe, float yay)
        {
            if (hedefe.sqrMagnitude < 1e-6f) return true;
            var f = Duz(ileri); if (f.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(f, hedefe) <= yay;
        }

        /// Hedef (merkez + yarıçap) yayda ve menzilde mi.
        public static bool Icinde(Vector3 saldiran, Vector3 ileri, Vector3 hedef, YakinIsabetAyari a, float yaricap = 0f)
        {
            var d = Duz(hedef - saldiran);
            return d.magnitude - yaricap <= a.Menzil && Yayda(ileri, d, a.Yay);
        }

        /// Vuruş başında kaydırılacak hedefin sırası: yayda, menzil + en çok kaydırma içinde, en yakın. Yoksa −1.
        public static int KaydirmaHedefi(Vector3 saldiran, Vector3 ileri, IReadOnlyList<Vector3> hedefler, YakinIsabetAyari a)
        {
            int en = -1; float enD = float.MaxValue;
            for (int i = 0; i < hedefler.Count; i++)
            {
                var d = Duz(hedefler[i] - saldiran); float m = d.magnitude;
                if (m > a.Menzil + a.EnCokKaydirma || !Yayda(ileri, d, a.Yay)) continue;
                if (m < enD) { enD = m; en = i; }
            }
            return en;
        }

        /// Hedefe doğru kaydırma (yatay; durma mesafesine kadar, en çok EnCokKaydirma). Yay / erişim dışıysa sıfır.
        public static Vector3 Kaydirma(Vector3 saldiran, Vector3 ileri, Vector3 hedef, YakinIsabetAyari a)
        {
            var d = Duz(hedef - saldiran); float m = d.magnitude;
            if (m > a.Menzil + a.EnCokKaydirma || m <= a.DurmaMesafesi || !Yayda(ileri, d, a.Yay)) return Vector3.zero;
            return d / m * Mathf.Min(m - a.DurmaMesafesi, a.EnCokKaydirma);
        }
    }
}
