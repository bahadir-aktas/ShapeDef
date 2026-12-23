// Deneme sahnesinin hedef kurtları.
// F6 = ölen hedefleri yerinde tam canla canlandır.
// (OtomatikYenile açılırsa: ceset kalkınca Bekleme sonra kendiliğinden.)
// Yalnız deneme sahnesinde (oyunun dalga sistemi ayrı).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Oyun.Savas
{
    public class HedefYenileyici : MonoBehaviour
    {
        public GameObject Kalip;
        [Tooltip("Açıksa ölen kendiliğinden çıkar (varsayılan kapalı: F6 ile)")] public bool OtomatikYenile = false;
        [Tooltip("Ceset kalktıktan sonra yeniden çıkma beklemesi (sn), yalnız otomatikte")] public float Bekleme = 1f;
        [Tooltip("Deneme için ceset süresi (sn) — oyundaki 9 sn yerine kısa")] public float CesetSuresi = 2f;

        [System.Serializable] public class Yer { public string Ad; public Vector3 Konum; public Quaternion Donus; public GameObject Ornek; public float Sayac; public GameObject Kalip; }   // Kalip boşsa ortak kalıp (tavuk + kurt birlikte olabilsin)
        public List<Yer> Yerler = new();

        public GameObject Ekle(string ad, Vector3 konum, Quaternion donus)
        {
            var y = new Yer { Ad = ad, Konum = konum, Donus = donus };
            Yerler.Add(y); return Olustur(y);
        }

        GameObject Olustur(Yer y)
        {
            var kp = y.Kalip != null ? y.Kalip : Kalip;
            if (kp == null) return null;
            y.Ornek = Instantiate(kp, y.Konum, y.Donus);
            y.Ornek.name = y.Ad; y.Sayac = 0f;
            var t = y.Ornek.GetComponent<DusmanTepki>(); if (t != null) t.CesetSuresi = CesetSuresi;
            return y.Ornek;
        }

        void Start()
        {
            // sahneye elle konmuş hedefler (editörde kurulmuş): bu listeye bağlanır
            foreach (var y in Yerler) if (y.Ornek != null) { var t = y.Ornek.GetComponent<DusmanTepki>(); if (t != null) t.CesetSuresi = CesetSuresi; }
        }

        /// Ölen (ya da cesedi kalkmış) hedefleri yerinde tam canla yeniden çıkarır; kaç tane çıktığını döndürür.
        public int Canlandir()
        {
            int n = 0;
            foreach (var y in Yerler)
            {
                var sg = y.Ornek != null ? y.Ornek.GetComponent<Saglik>() : null;
                bool olu = y.Ornek == null || (sg != null && sg.Olu);
                if (!olu) continue;
                if (y.Ornek != null) Destroy(y.Ornek);
                Olustur(y); n++;
            }
            return n;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f6Key.wasPressedThisFrame) Canlandir();
            if (!OtomatikYenile) return;
            foreach (var y in Yerler)
            {
                if (y.Ornek != null) continue;
                y.Sayac += Time.deltaTime;
                if (y.Sayac >= Bekleme) Olustur(y);
            }
        }
    }
}
