// Karakter tipi başına hareket ayarı dosyası (ninja, kurt tipleri…).
// Oluşturmak için: Project penceresi → sağ tık → Create → Oyun → Hareket Ayarı.
using UnityEngine;

namespace Oyun.Karakter
{
    [CreateAssetMenu(menuName = "Oyun/Hareket Ayarı", fileName = "hareket_ayari")]
    public class HareketAyari : ScriptableObject
    {
        public HareketDegerleri Degerler = new HareketDegerleri();
    }
}
