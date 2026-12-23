// Ağır yürüme: kalça biraz çöker, ayaklar animasyonun bastığı yerde kalır
// → dizler bükülür, uyluk öne yatar, adım "sağlam basar" (duruş ölçüsü: uyluk ~13°, baldır ~24°).
// Unity'nin OnAnimatorIK'sı arka plan görüntü çekiminde çalışmıyor → Animator'dan
// sonra (LateUpdate) kendi analitik 2 kemik IK'mız: her yerde aynı çalışır, test edilebilir. Kemik boyları değişmez.
// Gövdesi geniş karakterde iki ayak arası = kalça eklemleri arası olunca ayaklar içe basıyor görünür
// → her ayak AyakAcikligi kadar dışa basar + ucu AyakDisaAci kadar dışa döner.
// Ölçüler model ölçeğiyle çarpılır (oyunda model ×1,15).
using UnityEngine;

namespace Oyun.Karakter
{
    [RequireComponent(typeof(Animator))]
    public class AgirYurume : MonoBehaviour
    {
        [Tooltip("Kalça çökmesi (m). Büyüdükçe diz daha bükük, uyluk daha öne yatık.")] [Range(0f, 0.2f)] public float Cokme = 0.06f;
        // çökme: 0 = yok; 0,06 = uyluk ~13,6° öne yatar
        [Tooltip("Her ayak dışa (m).")] [Range(0f, 0.2f)] public float AyakAcikligi = 0.08f;
        [Tooltip("Ayak ucu dışa dönüş (derece).")] [Range(0f, 20f)] public float AyakDisaAci = 8f;

        Animator an;
        Transform kalca, solU, solA, solF, sagU, sagA, sagF;

        void Bul()
        {
            an = GetComponent<Animator>();
            if (an == null || !an.isHuman) return;
            kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            solU = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); solA = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            solF = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            sagU = an.GetBoneTransform(HumanBodyBones.RightUpperLeg); sagA = an.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            sagF = an.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        void LateUpdate() => Uygula();

        /// Animator güncellemesinden sonra (oyunda LateUpdate; arka plan çekiminde elle).
        public void Uygula()
        {
            if (kalca == null) Bul();
            if (kalca == null || (Cokme <= 0f && AyakAcikligi <= 0f && AyakDisaAci <= 0f)) return;
            float o = transform.lossyScale.y;
            var sag = transform.right; var yukari = transform.up;
            Vector3 lp = solF.position - sag * AyakAcikligi * o, rp = sagF.position + sag * AyakAcikligi * o;
            Quaternion lr = Quaternion.AngleAxis(-AyakDisaAci, yukari) * solF.rotation;
            Quaternion rr = Quaternion.AngleAxis(AyakDisaAci, yukari) * sagF.rotation;
            kalca.position -= yukari * Cokme * o;
            Coz(solU, solA, solF, lp, transform.forward); solF.rotation = lr;
            Coz(sagU, sagA, sagF, rp, transform.forward); sagF.rotation = rr;
        }

        /// Analitik 2 kemik IK (kosinüs kuralı): diz noktası hesaplanır, kemikler o noktalara çevrilir (FromToRotation);
        /// bükülme yönü mevcut diz (öne ise) ya da "on". Kemik boyları değişmez.
        public static void Coz(Transform ust, Transform alt, Transform uc, Vector3 hedef, Vector3 on)
        {
            Vector3 a = ust.position, b = alt.position, c = uc.position;
            float lab = (b - a).magnitude, lcb = (c - b).magnitude;
            var d = hedef - a;
            float lat = Mathf.Clamp(d.magnitude, Mathf.Abs(lab - lcb) + 0.001f, lab + lcb - 0.001f);
            var yon = d.normalized;
            var diz = (b - a) - Vector3.Project(b - a, c - a);
            if (diz.sqrMagnitude < 1e-6f || Vector3.Dot(diz, on) < 0f) diz = on;
            var dik = diz - Vector3.Project(diz, yon);
            if (dik.sqrMagnitude < 1e-8f) dik = Vector3.Cross(yon, Vector3.Cross(on, yon));
            dik.Normalize();
            float cosA = Mathf.Clamp((lab * lab + lat * lat - lcb * lcb) / (2f * lab * lat), -1f, 1f);
            var dizHedef = a + yon * (lab * cosA) + dik * (lab * Mathf.Sqrt(1f - cosA * cosA));
            ust.rotation = Quaternion.FromToRotation(b - a, dizHedef - a) * ust.rotation;
            var b2 = alt.position; var c2 = uc.position;
            alt.rotation = Quaternion.FromToRotation(c2 - b2, (a + yon * lat) - b2) * alt.rotation;
        }
    }
}
