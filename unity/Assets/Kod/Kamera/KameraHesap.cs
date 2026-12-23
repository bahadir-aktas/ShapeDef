// 3. şahıs kamera hesabı (saf; testlenir).
using UnityEngine;

namespace Oyun.Kamera
{
    public static class KameraHesap
    {
        /// Pivot (karakterin göğüs/baş hizası) çevresinde yaw/pitch ile dönen, `mesafe` gerideki, `omuz` kadar sağa kaymış konum.
        public static Vector3 IstenenKonum(Vector3 pivot, float yaw, float pitch, float mesafe, float omuz)
        {
            var don = Quaternion.Euler(pitch, yaw, 0f);
            return pivot + don * new Vector3(omuz, 0f, -mesafe);
        }

        /// Fare hareketi → yeni yaw/pitch. Sağa = yaw artar; yukarı = pitch azalır (yukarı bakar). Pitch sınırlı, yaw 0–360.
        public static (float yaw, float pitch) Dondur(float yaw, float pitch, Vector2 fare, float hassasiyet, float pitchMin, float pitchMax)
        {
            yaw = Mathf.Repeat(yaw + fare.x * hassasiyet, 360f);
            pitch = Mathf.Clamp(pitch - fare.y * hassasiyet, pitchMin, pitchMax);
            return (yaw, pitch);
        }

        /// Serbest bakış: tuş basılıyken kamera karakterden bağımsız döner; tuş bırakılınca
        /// kamera yaw'ı karakterin yönüne en kısa yoldan, `hiz` derece/sn ile geri döner.
        public static float GeriDon(float yaw, float hedef, float hiz, float dt) => Mathf.MoveTowardsAngle(yaw, hedef, hiz * dt);
    }
}
