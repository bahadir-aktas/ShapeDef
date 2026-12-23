// Kurt bedeni: KurtBeyni'nin çıktısını NavMesh ajanı + Animator'a uygular.
// Ajan hızı = beyin hızı (yürüme 1,146 / koşu 2,549 = klip ayak hızları → ayak kaymaz), dönüş elle (giderken gidiş yönüne,
// dururken/saldırırken hedefe). NavMesh yoksa (sabit deneme hedefleri) ajan eklenmez, kurt yerinde kalır.
// UsseGider → hedef üs (KorunanNesne); yakından geçen oyuncuya döner (ilgi 6 / bırakma 10 m),
// üssün çevresindeki yuvalara dağılır (sarma), üsse vurur. UsseGider = false → yalnız oyuncu.
// Saldırı sırası oyuncu başına ortak (varsayılan: sınır yok).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Oyun.Savas;
using Oyun.Dalga;

namespace Oyun.Dusman
{
    [RequireComponent(typeof(Saglik))]
    public class KurtBedeni : MonoBehaviour
    {
        public KurtDavranisVerisi Veri;
        [Tooltip("Boşsa sahnedeki oyuncu (KarakterHareket)")] public Transform Hedef;
        [Tooltip("Boşsa sahnedeki korunan nesne")] public KorunanNesne Us;
        [Tooltip("Üsse gider; kapalıysa yalnız oyuncuyu kovalar")] public bool UsseGider = true;
        [Tooltip("Dönüş hızı (°/sn)")] public float DonusHizi = 300f;
        [Tooltip("Yol yenileme aralığı (sn)")] public float YolAraligi = 0.2f;
        [Tooltip("Üs yuvalarının yüzeyden uzaklığı (m)")] public float YuvaPayi = 1f;
        [Tooltip("Yuvalar arası (m)")] public float YuvaAraligi = 1f;
        public const int VarsayilanHak = 99;   // sınır yok, hepsi saldırır

        static readonly Dictionary<Transform, SaldiriSirasi> siralar = new();
        static readonly Dictionary<KorunanNesne, CevreYuvalari> yuvalar = new();
        static int sonId;
        public static SaldiriSirasi Sira(Transform hedef)
        {
            if (!siralar.TryGetValue(hedef, out var s)) siralar[hedef] = s = new SaldiriSirasi(VarsayilanHak);
            return s;
        }
        CevreYuvalari Yuvalar()
        {
            if (!yuvalar.TryGetValue(Us, out var y)) yuvalar[Us] = y = new CevreYuvalari(CevreYuvalari.Sayi(Us.Yaricap, YuvaPayi, YuvaAraligi));
            return y;
        }
        public static void SiralariSifirla() { siralar.Clear(); yuvalar.Clear(); sonId = 0; }

        public KurtBeyni Beyin { get; private set; }
        public NavMeshAgent Ajan { get; private set; }
        public Animator Anim { get; private set; }
        public bool Aktif { get; private set; }
        public KurtHedefi HedefTuru { get; private set; } = KurtHedefi.Oyuncu;
        public event Action<BeyinCiktisi> Vurdu;

        Saglik sg, hedefCan; float yolSayac, animHiz; int id, yuva = -1; Vector3 yuvaNokta;

        /// Pençe kurdun önündeki ±yay derecelik dilime iner (yana kaçan kurtulur).
        public static bool YaydaMi(Vector3 ileri, Vector3 hedefe, float yay)
        {
            ileri.y = 0; hedefe.y = 0;
            if (hedefe.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(ileri, hedefe) <= yay;
        }

        void Start()
        {
            sg = GetComponent<Saglik>();
            Anim = GetComponentInChildren<Animator>();
            // Ekran dışındaki düşmanın animatörü kemikleri güncellemezse (CullUpdateTransforms)
            // VurusSarsilmasi'nın kalça itmesi her kare birikir (gövde kökten ~1,3 m kayar), isabet kutuları donuk kalır → katana (arkayı da
            // süpürür) değmez. Fiziksel yakın dövüş için düşman pozu her zaman güncel olmalı (en çok ~21 düşman).
            if (Anim != null) Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (Veri == null) { Debug.LogWarning(name + ": KurtDavranisVerisi yok"); return; }
            if (Hedef == null) { var o = FindFirstObjectByType<Oyun.Karakter.KarakterHareket>(); if (o != null) Hedef = o.transform; }
            if (Hedef != null) hedefCan = Hedef.GetComponent<Saglik>();
            if (UsseGider && Us == null) Us = FindFirstObjectByType<KorunanNesne>();
            if (!UsseGider) Us = null;
            if (!NavMesh.SamplePosition(transform.position, out var h, 1f, NavMesh.AllAreas)) return;   // NavMesh yok → hareketsiz hedef
            transform.position = h.position;
            Ajan = gameObject.AddComponent<NavMeshAgent>();
            Ajan.radius = 0.45f; Ajan.height = 2f; Ajan.acceleration = 12f; Ajan.angularSpeed = 0f; Ajan.updateRotation = false;
            Ajan.stoppingDistance = 0f; Ajan.autoBraking = false; Ajan.speed = 0f;
            Ajan.obstacleAvoidanceType = ObstacleAvoidanceType.GoodQualityObstacleAvoidance;
            Ajan.avoidancePriority = 40 + (sonId % 20);
            id = ++sonId;
            Beyin = new KurtBeyni(Veri.Degerler, Hedef != null ? Sira(Hedef) : new SaldiriSirasi(VarsayilanHak), id);
            HedefTuru = Us != null ? KurtHedefi.Us : KurtHedefi.Oyuncu;
            if (HedefTuru == KurtHedefi.Us) YuvaAl();
            sg.Vuruldu += Vuruldu; sg.Oldu += Oldu;
            Aktif = true;
        }

        void OnDestroy()
        {
            if (sg != null) { sg.Vuruldu -= Vuruldu; sg.Oldu -= Oldu; }
            if (Beyin != null && Beyin.Durum != KurtDurumu.Olu) Beyin.Oldu();
            YuvaBirak();
        }

        void Vuruldu(HasarBilgisi b) => Beyin?.Vuruldu();
        /// Katananın ağır vuruşu sersemletir (beyin yoksa — donuk deneme kurdu — etkisiz).
        public void Sersemlet(float sure) => Beyin?.Sersemlet(sure);
        /// Sersemlik animasyondan zor ayırt edilir:
        /// sersemken başın üstünde küçük SERSEMLEDİ yazısı. Kararlıyken yazı yok → oyuncu "şimdi vurabilir" diye okur.
        public bool SersemYazisiAcik => Beyin != null && Beyin.SersemKalan > 0f && !(sg != null && sg.Olu);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !SersemYazisiAcik) return;
            var c = Camera.main; if (c == null) return;
            var bas = Anim != null && Anim.isHuman ? Anim.GetBoneTransform(HumanBodyBones.Head) : null;
            var p = c.WorldToScreenPoint((bas != null ? bas.position : transform.position + Vector3.up * 1.8f) + Vector3.up * 0.45f);
            if (p.z <= 0f || p.z > 30f) return;
            float u = Oyun.Arayuz.Hud.U, h = Screen.height;
            Oyun.Arayuz.Hud.Yazi(new Rect(p.x - 100 * u, h - p.y - 14 * u, 200 * u, 28 * u), "SERSEMLEDİ", 18, Oyun.Arayuz.Hud.T.Para, TextAnchor.MiddleCenter);
        }
        /// Vuruş hissi: katana değince kurt kısa süre donar (animasyon, yürüyüş, beyin birlikte), sonra kaldığı yerden sürer.
        public float DonmaKalan { get; private set; }
        public void Dondur(float sure)
        {
            if (!Aktif || !isActiveAndEnabled || sure <= 0f || Beyin.Durum == KurtDurumu.Olu) return;
            DonmaKalan = Mathf.Max(DonmaKalan, sure); if (Anim != null) Anim.speed = 0f;
        }
        void DonmaBitir() { DonmaKalan = 0f; if (Anim != null) Anim.speed = 1f; }
        void OnDisable() { if (DonmaKalan > 0f) DonmaBitir(); }
        /// Denge hasarı (katana vuruşu 1, ağır 2).
        public void DengeKir(float m) => Beyin?.DengeKir(m);
        void Oldu()
        {
            Beyin?.Oldu(); YuvaBirak(); if (DonmaKalan > 0f) DonmaBitir();
            if (Ajan != null) { Ajan.isStopped = true; Ajan.velocity = Vector3.zero; Ajan.enabled = false; }
            if (Anim != null) Anim.SetFloat("Hiz", 0f);
        }

        void YuvaAl()
        {
            var d = transform.position - Us.transform.position;
            var y = Yuvalar(); yuva = y.Al(id, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            float a = y.Aci(yuva) * Mathf.Deg2Rad;
            yuvaNokta = Us.transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (Us.Yaricap + YuvaPayi);
            yolSayac = 0f;
        }
        void YuvaBirak() { if (yuva >= 0 && Us != null && yuvalar.TryGetValue(Us, out var y)) y.Birak(id); yuva = -1; }

        public static float YatayMesafe(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        void Update()
        {
            if (!Aktif || Beyin.Durum == KurtDurumu.Olu) return;
            float dt = Time.deltaTime;
            if (DonmaKalan > 0f)
            {
                DonmaKalan -= dt;
                if (DonmaKalan > 0f) { Ajan.isStopped = true; Ajan.velocity = Vector3.zero; return; }
                DonmaBitir();
            }
            bool oyuncuVar = Hedef != null && Hedef.gameObject.activeInHierarchy && (hedefCan == null || !hedefCan.Olu);
            bool usVar = Us != null && !Us.Dustu;
            bool oyunBitti = Us != null && Us.Dustu;
            float oyuncuMes = oyuncuVar ? YatayMesafe(transform.position, Hedef.position) : 999f;

            // hedef seçimi (başlamış saldırı bölünmez)
            if (Us != null && Beyin.Durum != KurtDurumu.Saldir && Beyin.Durum != KurtDurumu.Toparlan)
            {
                var yeni = KurtBeyni.HedefSec(HedefTuru, oyuncuVar, oyuncuMes, usVar, Veri.Degerler);
                if (yeni != HedefTuru)
                {
                    HedefTuru = yeni; Beyin.HedefDegisti(); yolSayac = 0f;
                    if (yeni == KurtHedefi.Us) YuvaAl(); else YuvaBirak();
                }
            }

            bool usaGider = HedefTuru == KurtHedefi.Us && Us != null;
            bool hedefVar = !oyunBitti && (usaGider ? usVar : oyuncuVar);
            Vector3 hedefMerkez = usaGider ? Us.transform.position : (Hedef != null ? Hedef.position : transform.position);
            Vector3 varis = usaGider ? yuvaNokta : hedefMerkez;
            // üsse mesafe = kendi yuvasına uzaklık + yuva payı (yuvadayken = yüzeye uzaklık)
            float mesafe = !hedefVar ? 0f : usaGider ? YatayMesafe(transform.position, yuvaNokta) + YuvaPayi : oyuncuMes;
            var c = Beyin.Guncelle(dt, mesafe, hedefVar);

            if (c.Hiz > 0f && hedefVar)
            {
                Ajan.isStopped = false; Ajan.speed = c.Hiz;
                yolSayac -= dt;
                if (yolSayac <= 0f || !Ajan.hasPath) { Ajan.SetDestination(varis); yolSayac = YolAraligi; }
            }
            else if (!Ajan.isStopped) { Ajan.isStopped = true; Ajan.velocity = Vector3.zero; }

            // dönüş: giderken gidiş yönüne, dururken / saldırı hazırlığında hedefe; pençe inerken yön kilitli (kaçış penceresi)
            bool kilitli = c.Durum == KurtDurumu.Saldir && !c.Takip;
            Vector3 yon = (c.Takip || Ajan.isStopped || Ajan.velocity.sqrMagnitude < 0.04f) ? (hedefVar ? hedefMerkez - transform.position : transform.forward) : Ajan.velocity;
            yon.y = 0f;
            if (!kilitli && yon.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(yon), DonusHizi * dt);

            if (Anim != null)
            {
                float v = Ajan.isStopped ? 0f : Ajan.velocity.magnitude;
                animHiz = Mathf.MoveTowards(animHiz, v, 8f * dt);
                Anim.SetFloat("Hiz", animHiz);
                if (c.SaldiriBasladi) { Anim.SetInteger("SaldiriNo", c.SaldiriNo); Anim.SetTrigger("Saldir"); }
                if (c.Sersem)   // katananın ağır vuruşu: darbe tepkisi, saldırı katmanları boşalır (kesilen pençe havada kalmasın)
                {
                    Anim.ResetTrigger("Saldir"); Anim.SetTrigger("Darbe");
                    foreach (var k in new[] { "SaldiriUst", "SaldiriKol" }) { int i = Anim.GetLayerIndex(k); if (i >= 0) Anim.CrossFadeInFixedTime("Bos", 0.1f, i); }
                }
            }
            if (c.Vurus)
            {
                if (c.VurusIsabet && hedefVar && !YaydaMi(transform.forward, hedefMerkez - transform.position, Veri.Degerler.VurusYayi)) { c.VurusIsabet = false; c.Hasar = 0f; }
                var vurulan = usaGider ? Us.Can : hedefCan;
                if (c.VurusIsabet && vurulan != null)
                    vurulan.HasarAl(new HasarBilgisi { Miktar = c.Hasar, Nokta = transform.position + Vector3.up * 1.2f, Yon = (hedefMerkez - transform.position).normalized });
                Vurdu?.Invoke(c);
            }
        }
    }
}
