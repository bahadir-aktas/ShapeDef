// Can hesabı (saf C#): hasar al, 0'da öl (bir kez), ölüye hasar yok.
using System;
using UnityEngine;

namespace Oyun.Savas
{
    public class CanHesap
    {
        public float EnCok { get; }
        public float Can { get; private set; }
        public bool Olu { get; private set; }
        public event Action<float> Vuruldu;
        public event Action Oldu;

        public CanHesap(float enCok) { EnCok = enCok; Can = enCok; }

        /// Bedelli tekrar: tam canla diril.
        public void Dirilt() { Olu = false; Can = EnCok; }

        /// Şırınga / üs tamiri: eksik kadar iyileştirir, iyileşen miktarı döner (ölü iyileşmez).
        public float Iyiles(float miktar)
        {
            if (Olu || miktar <= 0f) return 0f;
            float once = Can; Can = Mathf.Min(EnCok, Can + miktar); return Can - once;
        }

        /// Uygulanan hasarı döner (ölüyse 0).
        public float HasarAl(float miktar)
        {
            if (Olu || miktar <= 0f) return 0f;
            float once = Can;
            Can = Mathf.Max(0f, Can - miktar);
            Vuruldu?.Invoke(once - Can);
            if (Can <= 0f) { Olu = true; Oldu?.Invoke(); }
            return miktar;
        }
    }

    public struct HasarBilgisi
    {
        public float Miktar;
        public Oyun.Silah.Bolge Bolge;
        public Vector3 Nokta, Yon;
        public HumanBodyBones Kemik;   // vurulan kemik (bölgesel tepki)
    }

    /// Katmanlar (ProjectSettings/TagManager: 8 Isabet, 9 Oyuncu, 10 Dusman). Mermi yalnız dünya (Default) + isabet bölgelerine çarpar.
    public static class Katmanlar
    {
        public const int Isabet = 8, Oyuncu = 9, Dusman = 10;
        public const int MermiMaskesi = (1 << 0) | (1 << Isabet);
    }
}
