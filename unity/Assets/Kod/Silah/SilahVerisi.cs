// Silah veri dosyası (ScriptableObject): değerler + hasar tablosu (silah × bölge × düşman türü).
// Tabloda düşmana özel satır varsa o, yoksa bölgenin temel hasarı (denge, kod değişmeden ayarlanır).
using System.Collections.Generic;
using UnityEngine;

namespace Oyun.Silah
{
    [System.Serializable]
    public class HasarSatiri
    {
        [Tooltip("Düşman türü kimliği (ör. temel_kurt, tank_kurt)")] public string Dusman;
        public Bolge Bolge;
        public float Hasar;
    }

    [CreateAssetMenu(menuName = "Oyun/Silah Verisi", fileName = "silah_verisi")]
    public class SilahVerisi : ScriptableObject
    {
        public SilahDegerleri Degerler = new SilahDegerleri();
        [Tooltip("Öldürme akışında görünen ad")] public string Ad = "Kuzgun";
        [Tooltip("Öldürme akışı simgesi: beyaz siluet, namlu sağa")] public Texture2D Simge;
        public List<HasarSatiri> Tablo = new List<HasarSatiri>();

        public float Hasar(Bolge b, string dusman)
        {
            foreach (var s in Tablo)
                if (s.Bolge == b && s.Dusman == dusman) return s.Hasar;
            return Degerler.BolgeHasari(b);
        }
    }
}
