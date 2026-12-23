// Eğilme pozu düzeltmeleri (animasyondan sonra, LateUpdate; IK geçişine bağlı değil,
// arka plan çekiminde de çalışır):
// 1) Yön bükme (orientation warping): eğilme klibi yalnız ileri (UAL Crouch_Fwd_Loop) → yana / çapraza giderken kalça gidiş yönüne
//    döner (en çok 75°), omurga zinciri aynı açıyla geri döner → göğüs, kollar, nişan değişmez (net dönüş 0). Geri = ters oynatma.
// 2) Kafa: klipte kafa yere eğik → eğikken boyun + baş yukarı (30°) + kameranın eğimine göre.
using UnityEngine;

namespace Oyun.Karakter
{
    public static class HareketPozuHesap
    {
        /// UAL Crouch_Fwd_Loop'un kendi hızı (m/s; ayaktan ölçüldü).
        public const float EgikKlipHizi = 0.477f;
        public const float EnBuyukBukme = 75f;
        public const float KafaYukari = 30f;
        public const float KafaEnCok = 60f;
        /// Kamera her 1° yukarı baktıkça kafa bu kadar daha yukarı.
        public const float KafaKameraOrani = 0.6f;

        /// Yerel hız (x sağ, y ileri; m/s) → (kalça bükme açısı °, işaretli klip hızı: + ileri klip, − ters oynatma).
        public static (float buk, float ileri) YonBuk(Vector2 yerel)
        {
            float v = yerel.magnitude;
            if (v < 0.05f) return (0f, 0f);
            float aci = Mathf.Atan2(yerel.x, yerel.y) * Mathf.Rad2Deg;   // 0 ileri, +90 sağ, ±180 geri
            if (Mathf.Abs(aci) <= 90f + 1e-3f) return (Mathf.Clamp(aci, -EnBuyukBukme, EnBuyukBukme), v);
            float ters = aci - 180f * Mathf.Sign(aci);                     // 135 → −45, −135 → 45, 180 → 0
            return (Mathf.Clamp(ters, -EnBuyukBukme, EnBuyukBukme), -v);
        }

        /// Eğikken kafa yukarı açısı (°): taban 30° + kamera yukarı baktıkça artar (kamera pitch: aşağı +).
        public static float KafaAcisi(float kameraPitch) =>
            Mathf.Clamp(KafaYukari - kameraPitch * KafaKameraOrani, 0f, KafaEnCok);

        /// Eğilme karışımının oynatma hızı (ayak kaymasın): hız / klip hızı.
        public static float EgikAnimHiz(float hiz) => hiz < 0.05f ? 1f : hiz / EgikKlipHizi;
    }

    [DefaultExecutionOrder(100)]   // diğer LateUpdate'lerden (kamera hariç önemli değil) sonra; Animator + IK bitmiş olur
    public class HareketPozu : MonoBehaviour
    {
        [Tooltip("Bükme / kafa geçiş süresi (sn).")] public float Yumusatma = 0.12f;
        public float SonBukme { get; private set; }
        public float SonKafaAcisi { get; private set; }

        KarakterHareket kh; Animator an;
        Transform kalca, boyun, bas; Transform[] omurga;
        float bukHiz, kafaAgirlik;

        void Awake()
        {
            kh = GetComponent<KarakterHareket>();
            an = GetComponentInChildren<Animator>();
            if (an == null || !an.isHuman) { enabled = false; return; }
            kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            boyun = an.GetBoneTransform(HumanBodyBones.Neck);
            bas = an.GetBoneTransform(HumanBodyBones.Head);
            omurga = System.Array.FindAll(new[] { an.GetBoneTransform(HumanBodyBones.Spine), an.GetBoneTransform(HumanBodyBones.Chest),
                                                  an.GetBoneTransform(HumanBodyBones.UpperChest) }, t => t != null);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || kh == null) return;
            var d = kh.Durum;
            bool egik = d.Egik && !d.KaymaAktif && !d.TaklaAktif && kh.Yerde;

            // 1) yön bükme
            float hedef = 0f;
            if (egik)
            {
                var yerel = Quaternion.Inverse(transform.rotation) * new Vector3(d.Hiz.x, 0f, d.Hiz.z);
                hedef = HareketPozuHesap.YonBuk(new Vector2(yerel.x, yerel.z)).buk;
            }
            SonBukme = Mathf.SmoothDampAngle(SonBukme, hedef, ref bukHiz, Yumusatma, Mathf.Infinity, dt);
            if (Mathf.Abs(SonBukme) > 0.01f && kalca != null)
            {
                var up = Vector3.up;
                kalca.rotation = Quaternion.AngleAxis(SonBukme, up) * kalca.rotation;          // bacaklar gidiş yönüne
                float pay = -SonBukme / Mathf.Max(1, omurga.Length);
                foreach (var o in omurga) o.rotation = Quaternion.AngleAxis(pay, up) * o.rotation;   // göğüs geri: net 0
            }

            // 2) kafa yukarı (eğikken)
            kafaAgirlik = Mathf.MoveTowards(kafaAgirlik, egik ? 1f : 0f, dt / Mathf.Max(1e-3f, Yumusatma));
            var kam = Camera.main;
            float pitch = kam != null ? Mathf.DeltaAngle(0f, kam.transform.eulerAngles.x) : 0f;
            SonKafaAcisi = HareketPozuHesap.KafaAcisi(pitch) * kafaAgirlik;
            if (SonKafaAcisi > 0.01f)
            {
                var sag = transform.right;
                if (boyun != null) boyun.rotation = Quaternion.AngleAxis(-SonKafaAcisi * 0.5f, sag) * boyun.rotation;
                if (bas != null) bas.rotation = Quaternion.AngleAxis(-SonKafaAcisi * (boyun != null ? 0.5f : 1f), sag) * bas.rotation;
            }
        }
    }
}
