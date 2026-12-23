// Düşman vurulunca sendeler (Darbe), ölünce Ol; isabet kutuları + kapsül kapanır,
// ceset CesetSuresi sonra kaldırılır.
using UnityEngine;

namespace Oyun.Savas
{
    [RequireComponent(typeof(Saglik))]
    public class DusmanTepki : MonoBehaviour
    {
        [Tooltip("Ölümden sonra cesedin kalma süresi (sn)")] public float CesetSuresi = 9f;
        [Tooltip("İki darbe tepkisi arası en az süre (sn) — art arda vuruşta sürekli sendelemesin")] public float DarbeAraligi = 0.35f;

        Saglik s; Animator an; float sonDarbe = -10f;

        void Awake()
        {
            s = GetComponent<Saglik>();
            an = GetComponentInChildren<Animator>();
            s.Vuruldu += Vuruldu;
            s.Oldu += Oldu;
        }

        void OnDestroy() { if (s != null) { s.Vuruldu -= Vuruldu; s.Oldu -= Oldu; } }

        void Vuruldu(HasarBilgisi b)
        {
            if (s.Olu || an == null || Time.time - sonDarbe < DarbeAraligi) return;
            // bacak vuruşunda göğüs klibi diz kırılmasını örtüyor → bacakta yalnız ek sarsılma (VurusSarsilmasi)
            var tb = SarsilmaHesap.BolgeBul(b.Kemik);
            if (tb != TepkiBolgesi.Kafa && tb != TepkiBolgesi.Govde) return;   // kolda da yalnız kol oynar (klip yok)
            sonDarbe = Time.time;
            an.SetTrigger(b.Bolge == Oyun.Silah.Bolge.Kafa ? "DarbeKafa" : "Darbe");   // kafaya kafa darbesi
        }

        void Oldu()
        {
            if (an != null) { an.ResetTrigger("Darbe"); an.ResetTrigger("DarbeKafa"); an.SetTrigger("Ol"); }
            foreach (var b in GetComponentsInChildren<IsabetBolgesi>()) { var c = b.GetComponent<Collider>(); if (c) c.enabled = false; }
            var kok = GetComponent<Collider>(); if (kok) kok.enabled = false;
            Destroy(gameObject, CesetSuresi);
        }
    }
}
