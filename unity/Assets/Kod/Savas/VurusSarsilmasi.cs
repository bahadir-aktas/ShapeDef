// Her mermide ek sarsılma (prosedürel, animasyonun üstüne kemik döndürme).
// Öldürmeyen mermi vurulan yere göre sendeletir.
// Bacak klibi yok → bacak/kol/kafa/gövde aynı yöntemle; tam darbe klibi DusmanTepki'de (aralıklı).
using System.Collections.Generic;
using UnityEngine;

namespace Oyun.Savas
{
    public enum TepkiBolgesi { Kafa, Govde, SolBacak, SagBacak, SolKol, SagKol }

    public class SarsilmaHesap
    {
        public const float Tepe = 0.04f, Sonum = 0.09f, Omur = 0.6f, EnCokGenlik = 1.6f;
        public static float Egri(float t) => t < 0f ? 0f : t < Tepe ? t / Tepe : Mathf.Exp(-(t - Tepe) / Sonum);

        public static TepkiBolgesi BolgeBul(HumanBodyBones k) => k switch
        {
            HumanBodyBones.Head or HumanBodyBones.Neck or HumanBodyBones.Jaw or HumanBodyBones.LeftEye or HumanBodyBones.RightEye => TepkiBolgesi.Kafa,
            HumanBodyBones.LeftUpperLeg or HumanBodyBones.LeftLowerLeg or HumanBodyBones.LeftFoot or HumanBodyBones.LeftToes => TepkiBolgesi.SolBacak,
            HumanBodyBones.RightUpperLeg or HumanBodyBones.RightLowerLeg or HumanBodyBones.RightFoot or HumanBodyBones.RightToes => TepkiBolgesi.SagBacak,
            HumanBodyBones.LeftShoulder or HumanBodyBones.LeftUpperArm or HumanBodyBones.LeftLowerArm or HumanBodyBones.LeftHand => TepkiBolgesi.SolKol,
            HumanBodyBones.RightShoulder or HumanBodyBones.RightUpperArm or HumanBodyBones.RightLowerArm or HumanBodyBones.RightHand => TepkiBolgesi.SagKol,
            _ => TepkiBolgesi.Govde,
        };

        /// (kemik, derece, merminin yönüne mi) — false: karakterin sağ ekseni (bacakta diz kırılması: uyluk öne, baldır geri).
        public static (HumanBodyBones kemik, float derece, bool mermiYonu)[] Kemikler(TepkiBolgesi b) => b switch
        {
            TepkiBolgesi.Kafa => new[] { (HumanBodyBones.UpperChest, 3f, true), (HumanBodyBones.Neck, 14f, true), (HumanBodyBones.Head, 16f, true) },
            // gövdeye isabette düşman bütünüyle geri gider: omurga daha güçlü + kalça geri itilir (KokItme)
            TepkiBolgesi.Govde => new[] { (HumanBodyBones.Spine, 6f, true), (HumanBodyBones.Chest, 8f, true), (HumanBodyBones.UpperChest, 6f, true) },
            // bacak: klip yok → daha güçlü diz kırılması + gövde hafif o yana çöker (daha küçük açılar seçilmiyor)
            TepkiBolgesi.SolBacak => new[] { (HumanBodyBones.LeftUpperLeg, -24f, false), (HumanBodyBones.LeftLowerLeg, 34f, false), (HumanBodyBones.Spine, 4f, true) },
            TepkiBolgesi.SagBacak => new[] { (HumanBodyBones.RightUpperLeg, -24f, false), (HumanBodyBones.RightLowerLeg, 34f, false), (HumanBodyBones.Spine, 4f, true) },
            // kola isabette yalnız kol oynar: klip yok, kol daha güçlü
            TepkiBolgesi.SolKol => new[] { (HumanBodyBones.LeftShoulder, 6f, true), (HumanBodyBones.LeftUpperArm, 24f, true), (HumanBodyBones.LeftLowerArm, 20f, true) },
            _ => new[] { (HumanBodyBones.RightShoulder, 6f, true), (HumanBodyBones.RightUpperArm, 24f, true), (HumanBodyBones.RightLowerArm, 20f, true) },
        };

        /// Kalçanın mermi yönüne itilme miktarı (m, genlik 1 iken): yalnız gövde.
        public static float KokItme(TepkiBolgesi b) => b == TepkiBolgesi.Govde ? 0.07f : 0f;

        class Darbe { public TepkiBolgesi B; public Vector3 Yon; public float Yas; }
        readonly List<Darbe> liste = new();
        public int EtkinSayisi => liste.Count;

        public void Ekle(TepkiBolgesi b, Vector3 yon) => liste.Add(new Darbe { B = b, Yon = yon });
        public void Guncelle(float dt) { for (int i = liste.Count - 1; i >= 0; i--) { liste[i].Yas += dt; if (liste[i].Yas > Omur) liste.RemoveAt(i); } }
        public float Genlik(TepkiBolgesi b)
        {
            float a = 0f; foreach (var d in liste) if (d.B == b) a += Egri(d.Yas);
            return Mathf.Min(EnCokGenlik, a);
        }
        /// Bölgenin son mermi yönü (yatay).
        public Vector3 Yon(TepkiBolgesi b)
        {
            for (int i = liste.Count - 1; i >= 0; i--) if (liste[i].B == b) return liste[i].Yon;
            return Vector3.zero;
        }
    }

    [RequireComponent(typeof(Saglik))]
    public class VurusSarsilmasi : MonoBehaviour
    {
        [Range(0f, 2f), Tooltip("Tüm sarsılmaların çarpanı (gözle ayar)")] public float Guc = 1f;
        public SarsilmaHesap Hesap { get; } = new();
        Saglik s; Animator an;
        static readonly TepkiBolgesi[] Bolgeler = (TepkiBolgesi[])System.Enum.GetValues(typeof(TepkiBolgesi));

        void Awake() { s = GetComponent<Saglik>(); an = GetComponentInChildren<Animator>(); s.Vuruldu += Vuruldu; }
        void OnDestroy() { if (s != null) s.Vuruldu -= Vuruldu; }

        void Vuruldu(HasarBilgisi b)
        {
            if (s.Olu) return;
            Hesap.Ekle(SarsilmaHesap.BolgeBul(b.Kemik), b.Yon);
        }

        void LateUpdate()
        {
            Hesap.Guncelle(Time.deltaTime);
            if (an == null || s.Olu || Hesap.EtkinSayisi == 0) return;
            foreach (var bolge in Bolgeler)
            {
                float a = Hesap.Genlik(bolge) * Guc; if (a <= 0f) continue;
                var yon = Vector3.ProjectOnPlane(Hesap.Yon(bolge), Vector3.up);
                var mermiEkseni = yon.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, yon.normalized) : transform.right;   // dik kemiği mermi yönüne iter
                float it = SarsilmaHesap.KokItme(bolge);
                if (it > 0f && yon.sqrMagnitude > 1e-6f) { var kalca = an.GetBoneTransform(HumanBodyBones.Hips); if (kalca != null) kalca.position += yon.normalized * it * a; }
                foreach (var (kemik, derece, mermiYonu) in SarsilmaHesap.Kemikler(bolge))
                {
                    var t = an.GetBoneTransform(kemik); if (t == null) continue;
                    t.rotation = Quaternion.AngleAxis(derece * a, mermiYonu ? mermiEkseni : transform.right) * t.rotation;
                }
            }
        }
    }
}
