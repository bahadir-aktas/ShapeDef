// İki kemikli IK (omuz → dirsek → el), animasyon pozunun ÜSTÜNE (LateUpdate / örnekleme sonrası) uygulanır.
// Sırttan çekme: hazır klipte el bizim kabzaya en çok 30 cm yaklaşıyor → tutma anına doğru el kabzaya yönlendirilir.
// Dirsek, animasyonun kendi bükülme yönünde kalır (kutup = animasyondaki dirsek); el dönüşü korunur (dönüşü çağıran ayrıca karıştırır).
using UnityEngine;

namespace Oyun.Silah
{
    public static class IkiKemikIK
    {
        /// a = üst kol kökü (omuz), b = dirsek, c = el. Ağırlık 0..1: el, animasyondaki yeri ile hedef arasında.
        public static void Uygula(Transform a, Transform b, Transform c, Vector3 hedef, float agirlik)
        {
            if (agirlik <= 0f) return;
            var elDonus = c.rotation;
            Vector3 h = Vector3.Lerp(c.position, hedef, Mathf.Clamp01(agirlik));
            float la = (b.position - a.position).magnitude, lb = (c.position - b.position).magnitude;
            Vector3 ah = h - a.position; float d = ah.magnitude;
            if (d < 1e-5f) return;
            Vector3 yon = ah / d;
            d = Mathf.Clamp(d, Mathf.Abs(la - lb) + 1e-4f, la + lb - 1e-4f);
            // kutup: animasyondaki dirseğin omuz–el çizgisine dik bileşeni
            Vector3 ab = b.position - a.position, ac = c.position - a.position;
            Vector3 kutup = ab - Vector3.Project(ab, ac.sqrMagnitude > 1e-8f ? ac : yon);
            if (kutup.sqrMagnitude < 1e-8f) kutup = Vector3.Cross(yon, Vector3.up).sqrMagnitude > 1e-6f ? Vector3.Cross(yon, Vector3.up) : Vector3.right;
            Vector3 eksen = Vector3.Cross(yon, kutup).normalized;
            float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
            Vector3 dirsek = a.position + (Quaternion.AngleAxis(Mathf.Acos(cosA) * Mathf.Rad2Deg, eksen) * yon) * la;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, dirsek - a.position) * a.rotation;
            Vector3 elHedef = a.position + yon * d;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, elHedef - b.position) * b.rotation;
            c.rotation = elDonus;
        }

        /// Tutma anına yaklaşırken 0 → 1 (önce penceresi), sonra 1 → 0 (sonra penceresi); yumuşak (smoothstep).
        public static float Agirlik(float t, float tutma, float once, float sonra)
        {
            if (t <= tutma) { float u = once > 0f ? Mathf.Clamp01((t - (tutma - once)) / once) : 1f; return u * u * (3f - 2f * u); }
            float v = sonra > 0f ? Mathf.Clamp01(1f - (t - tutma) / sonra) : 0f; return v * v * (3f - 2f * v);
        }
    }
}
