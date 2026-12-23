// Sağlık bileşeni (düşman, oyuncu, üs): CanHesap'ı taşır, olayları dışarı verir.
using System;
using UnityEngine;

namespace Oyun.Savas
{
    public class Saglik : MonoBehaviour
    {
        [Tooltip("En çok can (temel kurt 400)")] public float EnCok = 400f;
        [Tooltip("Hasar tablosundaki düşman türü (SilahVerisi.Tablo)")] public string Tur = "temel_kurt";

        CanHesap c;
        public CanHesap Hesap => c ??= Olustur();
        public float Can => Hesap.Can;
        public bool Olu => Hesap.Olu;
        public event Action<HasarBilgisi> Vuruldu;
        public event Action Oldu;

        CanHesap Olustur()
        {
            var h = new CanHesap(EnCok);
            h.Oldu += () => Oldu?.Invoke();
            return h;
        }

        [Tooltip("Alınan hasar çarpanı (üs zırhı 0,75)")] public float AlinanHasarCarpani = 1f;
        public float Iyiles(float m) => Hesap.Iyiles(m);
        public void Dirilt() => Hesap.Dirilt();

        Oyun.Karakter.KarakterHareket hareket; bool hareketArandi;
        /// Takla dokunulmazlık penceresinde hasar alınmaz (olay da çıkmaz).
        public bool Dokunulmaz
        {
            get
            {
                if (!hareketArandi) { hareket = GetComponent<Oyun.Karakter.KarakterHareket>(); hareketArandi = true; }
                return hareket != null && hareket.Durum.Dokunulmaz;
            }
        }

        public float HasarAl(HasarBilgisi b)
        {
            if (Olu || Dokunulmaz) return 0f;
            b.Miktar *= AlinanHasarCarpani;
            float u = Hesap.HasarAl(b.Miktar);
            if (u > 0f) Vuruldu?.Invoke(b);
            return u;
        }
    }
}
