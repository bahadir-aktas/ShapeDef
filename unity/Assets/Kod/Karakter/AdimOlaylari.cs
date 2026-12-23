// Hareket kliplerindeki olayları karşılar.
// Hazır yürüme/koşu klipleri ayak yere bastığında "OnFootstep", inişte "OnLand" olayı gönderir.
// Karşılayan betik yoksa Unity hata yazar. Şimdilik yalnız sayar; adım sesi / toz efekti ileride buraya.
using UnityEngine;

namespace Oyun.Karakter
{
    public class AdimOlaylari : MonoBehaviour
    {
        public int AdimSayisi { get; private set; }
        public int InisSayisi { get; private set; }

        // Klip olayı en az bu ağırlıkla oynuyorsa sayılır (karışımda zayıf kliplerin olayları yok sayılır).
        const float EnAzAgirlik = 0.5f;

        void OnFootstep(AnimationEvent olay)
        {
            if (olay.animatorClipInfo.weight >= EnAzAgirlik) AdimSayisi++;
        }

        void OnLand(AnimationEvent olay)
        {
            if (olay.animatorClipInfo.weight >= EnAzAgirlik) InisSayisi++;
        }
    }
}
