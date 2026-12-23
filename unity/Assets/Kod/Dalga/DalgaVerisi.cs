// Dalga tablosu ve süreler tek veri dosyasında (kod değişmeden ayarlanır).
using UnityEngine;

namespace Oyun.Dalga
{
    [CreateAssetMenu(menuName = "Oyun/Dalga Verisi")]
    public class DalgaVerisi : ScriptableObject
    {
        public DalgaAyari Ayar = new DalgaAyari();
    }
}
