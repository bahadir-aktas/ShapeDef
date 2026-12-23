// Düşman kurt katman ağırlıkları hıza göre:
// yürüyüşte kollar sade 0,8; koşuda kollar 0,5.
// Ağırlıklar Animator değerlendirmesinden ÖNCE (Update) ayarlanır; editör vitrini Uygula()'yı elle çağırır.
using UnityEngine;

namespace Oyun.Karakter
{
    public class KurtKatman : MonoBehaviour
    {
        public float YuruHiz = 1.146f, KosuHiz = 2.549f;   // klip hızları (kurulumda ölçülür)
        [Range(0, 1)] public float YuruKol = 0.8f;
        [Range(0, 1)] public float KosuKol = 0.5f;

        Animator an;
        int kolL = -1;

        /// Kol sadeliği: yürüme hızına kadar yuruKol, koşu hızına doğru kosuKol'a iner.
        public static float KolAgirligi(float hiz, float yuruHiz, float kosuHiz, float yuruKol, float kosuKol)
        {
            float t = Mathf.Clamp01(Mathf.InverseLerp(yuruHiz, kosuHiz, hiz));
            return hiz <= yuruHiz ? yuruKol : Mathf.Lerp(yuruKol, kosuKol, t);
        }

        void Bul()
        {
            an = GetComponent<Animator>();
            for (int i = 0; i < an.layerCount; i++)
            {
                if (an.GetLayerName(i) == "KolSade") kolL = i;
            }
        }

        public void Uygula()
        {
            if (an == null) Bul();
            if (an == null || an.runtimeAnimatorController == null) return;
            if (kolL >= 0) an.SetLayerWeight(kolL, KolAgirligi(an.GetFloat("Hiz"), YuruHiz, KosuHiz, YuruKol, KosuKol));
        }

        void Update() => Uygula();
    }
}
