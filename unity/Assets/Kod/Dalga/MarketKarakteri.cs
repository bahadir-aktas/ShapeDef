// Köstebek market karakteri. İskeletsiz sabit model:
// yavaş nefes (dikey ölçek), hafif sallanma, oyuncu yakındaysa ona döner; menü açılınca kısa sevinç zıplaması.
using UnityEngine;

namespace Oyun.Dalga
{
    public class MarketKarakteri : MonoBehaviour
    {
        [Tooltip("Oyuncu bu mesafedeyse ona döner (m)")] public float DonmeMesafesi = 8f;
        [Tooltip("Dönüş hızı (°/sn)")] public float DonusHizi = 120f;
        public float NefesGenligi = 0.012f, NefesHizi = 0.28f, Sallanma = 1.5f;
        Transform oyuncu; MarketNoktasi m; Vector3 olcek; float t, ziplama; bool oncekiAcik;
        public float OyuncuyaAci => oyuncu == null ? 180f : Vector3.Angle(Duz(transform.forward), Duz(oyuncu.position - transform.position));
        static Vector3 Duz(Vector3 v) { v.y = 0; return v; }

        void Start()
        {
            var o = FindFirstObjectByType<Oyun.Karakter.KarakterHareket>(); if (o != null) oyuncu = o.transform;
            m = GetComponentInParent<MarketNoktasi>(); olcek = transform.localScale;
        }

        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            if (m != null && m.Acik && !oncekiAcik) ziplama = 0.35f;
            oncekiAcik = m != null && m.Acik;
            if (ziplama > 0f) ziplama -= dt;
            float nefes = 1f + NefesGenligi * Mathf.Sin(t * NefesHizi * 2f * Mathf.PI);
            float zip = ziplama > 0f ? Mathf.Sin((0.35f - ziplama) / 0.35f * Mathf.PI) * 0.06f : 0f;
            transform.localScale = new Vector3(olcek.x, olcek.y * nefes, olcek.z);
            transform.localPosition = new Vector3(0f, zip, 0f);
            if (oyuncu != null && Duz(oyuncu.position - transform.position).magnitude <= DonmeMesafesi)
            {
                var hedef = Quaternion.LookRotation(Duz(oyuncu.position - transform.position));
                var r = Quaternion.RotateTowards(transform.rotation, hedef, DonusHizi * dt);
                transform.rotation = r;
            }
            var e = transform.localEulerAngles; e.z = Sallanma * Mathf.Sin(t * 0.5f * Mathf.PI); transform.localEulerAngles = e;
        }
    }
}
