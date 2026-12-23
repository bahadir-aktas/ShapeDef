// Atış olayını dinler: isabet çarpısı (ekran ortası), hasar sayıları
// (vurulan noktada, yukarı süzülür), isabet sesi (hafif; ağırlık silahın ateş sesinde). Sesler şimdilik yer tutucu.
using UnityEngine;
using Oyun.Savas;

namespace Oyun.Silah
{
    [RequireComponent(typeof(SilahKullanimi))]
    public class VurusGeriBildirimi : MonoBehaviour
    {
        public AudioClip IsabetSesi, KafaSesi, OldurmeSesi;
        [Tooltip("İsabet sesi; silah sesini bastırdığı için varsayılan KAPALI")] public bool SesAcik = false;
        [Range(0f, 1f), Tooltip("İsabet seslerinin düzeyi (hafif)")] public float SesDuzeyi = 0.35f;
        [Tooltip("Hasar sayıları (varsayılan açık)")] public bool SayilarAcik = true;
        [Tooltip("Çarpı kolu uzunluğu (ekran yüksekliğinin oranı)")] public float KolBoyu = 0.014f;
        [Tooltip("Çarpının merkezden açıklığı (ekran yüksekliğinin oranı)")] public float Aciklik = 0.012f;

        public IsabetIsareti Isaret { get; } = new();
        public HasarSayilari Sayilar { get; } = new();
        SilahKullanimi s; AudioSource kaynak; GUIStyle yazi; Texture2D cizgi;

        void Awake()
        {
            s = GetComponent<SilahKullanimi>();
            kaynak = gameObject.AddComponent<AudioSource>(); kaynak.playOnAwake = false; kaynak.spatialBlend = 0f;   // isabet sesi oyuncunun kulağında
        }
        void OnEnable() { if (s != null) s.AtesEdildi += Atildi; }
        void OnDisable() { if (s != null) s.AtesEdildi -= Atildi; }

        void Atildi(IsabetSonucu r, Vector3 kaynakNokta, Vector3 yon) => Bildir(r);

        public void Bildir(IsabetSonucu r)
        {
            Isaret.Bildir(r);
            Sayilar.Acik = SayilarAcik;
            Sayilar.Ekle(r, r.Nokta, Random.Range(-0.12f, 0.12f));
            var t = IsabetIsareti.TurBul(r);
            var klip = t == IsaretTuru.Oldurme ? OldurmeSesi : t == IsaretTuru.Kafa ? KafaSesi : t == IsaretTuru.Normal ? IsabetSesi : null;
            if (SesAcik && klip != null && kaynak != null) kaynak.PlayOneShot(klip, SesDuzeyi);
        }

        void Update() { Isaret.Guncelle(Time.deltaTime); Sayilar.Guncelle(Time.deltaTime); }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (cizgi == null) { cizgi = new Texture2D(1, 1); cizgi.SetPixel(0, 0, Color.white); cizgi.Apply(); }
            var eski = GUI.color; var eskiM = GUI.matrix;
            float h = Screen.height; var orta = new Vector2(Screen.width / 2f, h / 2f);
            if (Isaret.Gorunur)
            {
                float boy = IsabetIsareti.Boy(Isaret.Tur) * Isaret.Olcek;
                float kol = h * KolBoyu * boy, ac = h * Aciklik * boy, kalin = Mathf.Max(2f, h / 360f);
                var renk = IsabetIsareti.Renk(Isaret.Tur);
                for (int i = 0; i < 4; i++)
                {
                    float aci = 45f + 90f * i;
                    GUI.matrix = eskiM; GUIUtility.RotateAroundPivot(aci, orta);
                    var r = new Rect(orta.x + ac, orta.y - kalin / 2f, kol, kalin);
                    GUI.color = new Color(0f, 0f, 0f, 0.6f * Isaret.Saydamlik); GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), cizgi);
                    GUI.color = new Color(renk.r, renk.g, renk.b, Isaret.Saydamlik); GUI.DrawTexture(r, cizgi);
                }
                GUI.matrix = eskiM;
            }
            var kam = Camera.main;
            if (kam != null && Sayilar.Liste.Count > 0)
            {
                yazi ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                foreach (var n in Sayilar.Liste)
                {
                    var d = n.Nokta + Vector3.up * n.Yukselme + kam.transform.right * n.Kayma;
                    var e = kam.WorldToScreenPoint(d); if (e.z <= 0f) continue;
                    int fs = Mathf.RoundToInt(h / 34f * n.Olcek * (n.Kafa ? 1.2f : 1f));
                    yazi.fontSize = fs;
                    // sayı tam isabet noktasında çarpıyı örter → ekranda sağ üste (çarpının dışına)
                    float ox = h * 0.06f, oy = h * 0.045f;
                    var r = new Rect(e.x + ox - 80, h - e.y - oy - fs, 160, fs * 2);
                    var renk = n.Kafa ? IsabetIsareti.Renk(IsaretTuru.Kafa) : Color.white;
                    GUI.color = new Color(0, 0, 0, 0.7f * n.Saydamlik); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), n.Deger.ToString(), yazi);
                    GUI.color = new Color(renk.r, renk.g, renk.b, n.Saydamlik); GUI.Label(r, n.Deger.ToString(), yazi);
                }
            }
            GUI.color = eski;
        }
    }
}
