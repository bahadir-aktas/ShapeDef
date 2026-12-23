// Kemiğe bağlı isabet kutusu (Isabet katmanı): hangi bölge, hangi sağlık.
using UnityEngine;

namespace Oyun.Savas
{
    public class IsabetBolgesi : MonoBehaviour
    {
        public Oyun.Silah.Bolge Bolge;
        public Saglik Saglik;
        public HumanBodyBones Kemik = HumanBodyBones.Chest;   // bağlı olduğu kemik
    }
}
