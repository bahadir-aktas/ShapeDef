// Kurt doğma noktası işareti; dalga yöneticisi bunları kullanır.
using UnityEngine;

namespace Oyun.Dalga
{
    public class DogmaNoktasi : MonoBehaviour
    {
        [Tooltip("Kurtların bu noktada dağılacağı yarıçap (m) — üst üste doğmasınlar")] public float Yaricap = 2f;
        void OnDrawGizmos() { Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f); Gizmos.DrawWireSphere(transform.position, Yaricap); Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 3f); }
    }
}
