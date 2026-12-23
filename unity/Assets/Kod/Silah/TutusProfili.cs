// Karakter başına tutuş ayarları (bütün karakterler aynı sistemi kullanır).
// Karaktere özel olan yalnız bunlar: göz yeri (baş kemiğine göre), dirsek açıları, öne eğim, dirsek ipuçları, yüksek hazır yüksekliği.
// Animasyonlar, IK, kalibrasyon ve uzaklık hesabı karakterden bağımsız (NisanIK). Yeni karakter: profil kopyala → göz yerini gözle ayarla.
using UnityEngine;

namespace Oyun.Silah
{
    [CreateAssetMenu(menuName = "Oyun/Tutuş profili", fileName = "tutus_profili")]
    public class TutusProfili : ScriptableObject
    {
        [Header("Göz (baş kemiğine göre, karakter ekseninde, m)")]
        public float GozYukari = 0.09f, GozIleri = 0.09f, GozSag = 0.032f;

        [Header("Nişan — Modern İkizkenar")]
        [Tooltip("Sağ dirsek açısı (180 = düz); uzaklık buna göre bulunur")] public float DirsekAcisi = 165f;
        [Tooltip("Gövde öne eğimi (derece)")] public float OneEgim = 8f;

        [Header("Yüksek hazır")]
        [Tooltip("Gez-arpacık gözün bu kadar altında (m)")] public float HazirAsagi = 0.33f;
        public float HazirDirsekAcisi = 95f;

        [Header("Dirsek ipuçları (omuza göre: dış, aşağı, ileri; m)")]
        public Vector3 DirsekIpucu = new Vector3(0.30f, -0.40f, 0.15f);

        [Header("Geri tepme (ateş)")]
        [Tooltip("Namlunun kalkışı (derece)")] public float TepmeDerece = 7f;
        [Tooltip("Silahın geri gelişi (m)")] public float TepmeGeri = 0.025f;
        [Tooltip("Toparlanma süresi (sn)")] public float TepmeSure = 0.16f;
    }
}
