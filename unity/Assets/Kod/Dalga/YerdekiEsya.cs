// Ölen düşmandan düşen şırınga / cephane paketi: yerde döner + iner çıkar, 20 sn kalır (son 5 sn yanıp söner),
// oyuncu 1,2 m'ye gelince yuvası boşsa alınır (1'er taşınır; doluysa yerde kalır). Basit ilkel şekil + ışıyan malzeme.
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Dalga
{
    public class YerdekiEsya : MonoBehaviour
    {
        public UrunTuru Tur; public float Omur = 20f; public float AlmaYaricap = 1.2f;
        float t; Vector3 taban; Transform govde; OyuncuEnvanter env; float uyariSayac;

        public static YerdekiEsya Olustur(UrunTuru tur, Vector3 konum, float omur, Material malzeme = null)
        {
            var g = new GameObject(tur == UrunTuru.Siringa ? "Dusen_Siringa" : "Dusen_Paket");
            g.transform.position = konum;
            var e = g.AddComponent<YerdekiEsya>(); e.Tur = tur; e.Omur = omur;
            var sekil = GameObject.CreatePrimitive(tur == UrunTuru.Siringa ? PrimitiveType.Capsule : PrimitiveType.Cube);
            Object.Destroy(sekil.GetComponent<Collider>());
            sekil.transform.SetParent(g.transform, false);
            // Büyük şekil + hazır malzeme: küçük şırınga görünmüyor, çalışırken kurulan malzeme yanlış renk veriyor
            sekil.transform.localScale = tur == UrunTuru.Siringa ? new Vector3(0.2f, 0.26f, 0.2f) : new Vector3(0.46f, 0.32f, 0.34f);
            var r = sekil.GetComponent<Renderer>();
            if (malzeme != null) r.sharedMaterial = malzeme;
            e.govde = sekil.transform;
            return e;
        }

        void Start() { taban = transform.position; var o = FindFirstObjectByType<OyuncuEnvanter>(); env = o; }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= Omur) { Destroy(gameObject); return; }
            if (govde != null)
            {
                govde.localPosition = new Vector3(0, 0.45f + 0.08f * Mathf.Sin(t * 3f), 0);
                govde.localRotation = Quaternion.Euler(Tur == UrunTuru.Siringa ? 60f : 0f, t * 120f, 0f);
                govde.gameObject.SetActive(!(Omur - t < 5f && Mathf.Repeat(t * 4f, 1f) < 0.35f));
            }
            if (uyariSayac > 0f) uyariSayac -= Time.deltaTime;
            if (env == null) return;
            var d = env.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > AlmaYaricap) return;
            bool dolu = Tur == UrunTuru.Siringa ? env.Siringa : env.Paket;
            if (dolu) { if (uyariSayac <= 0f) { env.Bildir((Tur == UrunTuru.Siringa ? "Şırınga" : "Cephane paketi") + ": zaten 1 tane var"); uyariSayac = 3f; } return; }
            if (Tur == UrunTuru.Siringa) env.Siringa = true; else env.Paket = true;
            env.Bildir((Tur == UrunTuru.Siringa ? "Şırınga" : "Cephane paketi") + " alındı");
            Destroy(gameObject);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var c = Camera.main; if (c == null) return;
            var p = c.WorldToScreenPoint(transform.position + Vector3.up * 0.85f);
            if (p.z <= 0f || p.z > 25f) return;
            float u = Oyun.Arayuz.Hud.U, h = Screen.height;
            Oyun.Arayuz.Hud.Yazi(new Rect(p.x - 120 * u, h - p.y - 16 * u, 240 * u, 32 * u), Tur == UrunTuru.Siringa ? "Şırınga" : "Cephane paketi", 20,
                Tur == UrunTuru.Siringa ? Oyun.Arayuz.Hud.T.Iyi : Oyun.Arayuz.Hud.T.Para, TextAnchor.MiddleCenter);
        }
    }
}
