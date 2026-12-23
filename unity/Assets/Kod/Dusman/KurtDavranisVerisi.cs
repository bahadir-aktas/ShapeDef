// Kurt davranış veri dosyası (ScriptableObject): KurtDavranisDegerleri'ni taşır.
// Türe göre ayrı dosya (temel kurt, tavuk…). Saldırı süreleri kurulumda klipten ölçülür.
using UnityEngine;

namespace Oyun.Dusman
{
    [CreateAssetMenu(menuName = "Oyun/Kurt Davranış Verisi", fileName = "kurt_davranis")]
    public class KurtDavranisVerisi : ScriptableObject
    {
        public KurtDavranisDegerleri Degerler = new KurtDavranisDegerleri();
    }
}
