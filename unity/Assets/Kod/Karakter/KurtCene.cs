// Düşman kurt çene açma (ağız kapalı, saldırıda açılır).
// Hazır klipler çeneyi oynatmaz (Jaw kası 0 = dinlenme = kapalı ağız). LateUpdate'te, animasyondan SONRA Jaw kemiği karakterin
// sağ ekseni etrafında döndürülür (Unity'de + açı = ağız ucu aşağı). Açı: "Saldiri" etiketli durumda klibin ortasında açık, başta/sonda kapanır.
using UnityEngine;

namespace Oyun.Karakter
{
    public class KurtCene : MonoBehaviour
    {
        [Tooltip("Saldırıda en çok açılma (derece)")] public float EnCokAci = 25f;
        [Tooltip("Kükremede açılma (derece)")] public float KukremeAci = 30f;
        [Tooltip("Açılma/kapanma yumuşatma süresi (sn)")] public float Yumusatma = 0.08f;
        public float Aci { get; private set; }

        Animator an;
        Transform cene;
        float hiz;

        void Awake()
        {
            an = GetComponent<Animator>();
            cene = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Jaw) : null;
            if (cene == null) cene = BulAd(transform, "Jaw");
        }

        static Transform BulAd(Transform t, string ad)
        {
            if (t.name == ad) return t;
            foreach (Transform c in t) { var b = BulAd(c, ad); if (b != null) return b; }
            return null;
        }

        /// Durum etiketine ve klipteki ilerlemeye (0–1) göre hedef açı: saldırıda %15–%30 açılır, %30–%60 açık, %60–%80 kapanır.
        public static float HedefAci(string etiket, float t, float enCok, float kukreme)
        {
            float tepe = etiket == "Saldiri" ? enCok : etiket == "Kukreme" ? kukreme : etiket == "Olum" ? enCok * 0.6f : 0f;
            if (tepe <= 0f) return 0f;
            t = Mathf.Repeat(t, 1f);
            if (etiket == "Olum") return tepe * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, t));   // ölünce ağız aralık kalır
            float ac = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.30f, t));
            float kapa = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.80f, t));
            return tepe * Mathf.Min(ac, kapa);
        }

        public static string Etiket(AnimatorStateInfo s) =>
            s.IsTag("Saldiri") ? "Saldiri" : s.IsTag("Kukreme") ? "Kukreme" : s.IsTag("Olum") ? "Olum" : "";

        /// Editörde (LateUpdate çalışmazken) elle çağrılabilir.
        public void Uygula(float dt)
        {
            if (an == null || cene == null) Awake();
            if (cene == null) return;
            // saldırı/kükreme üst katmanlarda (SaldiriUst, SaldiriKol) → etiketi olan ilk katman
            float hedef = 0f;
            for (int i = 0; i < an.layerCount; i++)
            {
                var s = an.GetCurrentAnimatorStateInfo(i);
                string e = Etiket(s);
                if (e.Length > 0) { hedef = HedefAci(e, s.normalizedTime, EnCokAci, KukremeAci); break; }
            }
            Aci = dt <= 0f ? hedef : Mathf.SmoothDamp(Aci, hedef, ref hiz, Yumusatma, Mathf.Infinity, dt);
            if (Mathf.Abs(Aci) > 0.01f) cene.rotation = Quaternion.AngleAxis(Aci, transform.right) * cene.rotation;
        }

        void LateUpdate() => Uygula(Time.deltaTime);
    }
}
