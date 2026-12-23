// Anlık ışın (hitscan): menzil içinde ilk çarpan (dünya ya da isabet kutusu) →
// isabet kutusuysa hasar = silah tablosu (bölge × düşman türü) × mesafe oranı → sağlığa uygulanır.
using UnityEngine;
using Oyun.Silah;

namespace Oyun.Savas
{
    public struct IsabetSonucu
    {
        public bool Isabet;        // bir isabet kutusuna (canlı düşmana) değdi
        public bool Carpti;        // herhangi bir şeye çarptı (duvar dahil) — iz / kıvılcım için
        public bool Oldurdu;       // bu mermi öldürdü (kırmızı çarpı)
        public Bolge Bolge;
        public float Hasar, Mesafe;
        public Vector3 Nokta, Normal;
        public string Nesne;
        public Saglik Hedef;
    }

    public static class IsabetCozucu
    {
        public static bool Vur(Vector3 kaynak, Vector3 yon, SilahVerisi veri, out IsabetSonucu s, int maske = Katmanlar.MermiMaskesi, float carpan = 1f)   // carpan: marketteki hasar geliştirmesi
        {
            s = default;
            var d = veri.Degerler;
            if (!Physics.Raycast(kaynak, yon.normalized, out var h, d.Menzil, maske, QueryTriggerInteraction.Collide)) return false;
            s.Carpti = true; s.Nokta = h.point; s.Normal = h.normal; s.Mesafe = h.distance; s.Nesne = h.collider.name;
            var b = h.collider.GetComponent<IsabetBolgesi>();
            if (b == null || b.Saglik == null || b.Saglik.Olu) return true;
            s.Isabet = true; s.Bolge = b.Bolge; s.Hedef = b.Saglik;
            s.Hasar = veri.Hasar(b.Bolge, b.Saglik.Tur) * d.MesafeOrani(h.distance) * carpan;
            b.Saglik.HasarAl(new HasarBilgisi { Miktar = s.Hasar, Bolge = b.Bolge, Nokta = h.point, Yon = yon, Kemik = b.Kemik });
            s.Oldurdu = b.Saglik.Olu;
            return true;
        }
    }
}
