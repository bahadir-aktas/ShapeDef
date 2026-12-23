// Oyuncunun taşıdıkları (şırınga 1 + cephane paketi 1, kendiliğinden kullanılmaz) ve
// hasar kademesi. H = şırınga (canı doldurur), T = cephane paketi (yedeği tamamen doldurur). Sol altta, can çubuğunun üstünde yazar.
using UnityEngine;
using UnityEngine.InputSystem;
using Oyun.Silah;

namespace Oyun.Savas
{
    [RequireComponent(typeof(Saglik))]
    public class OyuncuEnvanter : MonoBehaviour
    {
        public bool Siringa, Paket;
        public int HasarKademesi { get; private set; }
        Saglik s; SilahKullanimi silah; float mesajSayac; string mesaj = "";

        void Awake() { s = GetComponent<Saglik>(); silah = GetComponent<SilahKullanimi>(); }

        public void HasarKademeArtir(float carpan) { HasarKademesi++; if (silah != null) silah.HasarCarpani = carpan; }

        public bool SiringaKullan()
        {
            if (!Siringa || s.Olu) return false;
            if (s.Can >= s.EnCok) { Mesaj("Can zaten dolu"); return false; }
            s.Iyiles(s.EnCok); Siringa = false; Mesaj("Şırınga kullanıldı"); return true;
        }

        public bool PaketKullan()
        {
            if (!Paket || silah == null) return false;
            if (silah.Cekirdek.Yedekte >= silah.Veri.Degerler.Yedek) { Mesaj("Yedek zaten dolu"); return false; }
            silah.CephanePaketi(); Paket = false; Mesaj("Cephane paketi kullanıldı"); return true;
        }

        public void Bildir(string m) { mesaj = m; mesajSayac = 1.8f; }
        void Mesaj(string m) => Bildir(m);

        void Update()
        {
            if (mesajSayac > 0f) mesajSayac -= Time.deltaTime;
            var k = Keyboard.current; if (k == null || s.Olu) return;
            if (k.hKey.wasPressedThisFrame) SiringaKullan();
            if (k.tKey.wasPressedThisFrame) PaketKullan();
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Oyun.Arayuz.Hud.Esya(Siringa, Paket, HasarKademesi, mesaj, Mathf.Clamp01(mesajSayac));
        }
    }
}
