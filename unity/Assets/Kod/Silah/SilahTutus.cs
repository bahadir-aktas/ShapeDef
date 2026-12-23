// Sol el tabancanın üstünde kalsın (insansı IK, yalnız konum).
// Sağ el tabancayı Silah_Soketi ile taşır; sol bilek hedefi (SolEl_Hedefi) Quaternius düz nişan duruşunda ölçülüp sokete bağlanır.
// Koşu / şarjör değiştirme gibi iki elin ayrıldığı durumlarda Agirlik = 0 (kod ya da animatör katmanı belirler).
// Not: IK için animatör katmanında "IK Pass" açık olmalı.
using UnityEngine;

namespace Oyun.Silah
{
    [ExecuteAlways]   // editör vitrini/testinde de IK çalışsın
    [RequireComponent(typeof(Animator))]
    public class SilahTutus : MonoBehaviour
    {
        public Transform SolElHedefi;
        [Range(0, 1)] public float Agirlik = 1f;

        Animator an;

        void Awake() { an = GetComponent<Animator>(); }

        /// Editör vitrini/testi için: Awake çağrılmadan da çalışsın.
        public Animator Animator => an != null ? an : (an = GetComponent<Animator>());

        void OnAnimatorIK(int katman)
        {
            if (SolElHedefi == null) return;
            var a = Animator;
            a.SetIKPositionWeight(AvatarIKGoal.LeftHand, Agirlik);
            if (Agirlik > 0f) a.SetIKPosition(AvatarIKGoal.LeftHand, SolElHedefi.position);
        }
    }
}
