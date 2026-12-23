// Sırttan katana çekme / kına koyma. Katana kınından çıkar, yay çizer ve hiç dönmeden son tutuşuna gelir;
// kına koyma aynı yolun tersi.
// Hesap:
//  · animasyon: iki parçalı büyük kılıç çekme klibi (KatanaCekme katmanı, üst gövde maskeli → yürürken bacaklar yürür), parçalar arası 0,3 sn geçiş;
//    kına koyma aynı kliplerin tersi (hız parametresi negatif)
//  · el: kavramaya yaklaşırken IK ile kabzaya (klipte el kabzaya en çok 30 cm yaklaşıyor), bilek katananın kınındaki duruşunu tutacak açıya
//  · katana kavramada ele geçer (yerel sıfır, sonra hep aynı tutuş); kavramadan sonra bilek ~0,35 sn'de animasyona döner → bıçak yay çizer
//  · keskin taraf baştan sona son duruştaki yönde: her karede bıçak ekseni etrafında düzeltme (klip yayda bileği çeviriyor: 159–312°)
using System;
using UnityEngine;

namespace Oyun.Silah
{
    public class KatanaCekme : MonoBehaviour
    {
        [Tooltip("Çekme süresi (sn)")] public float Sure = 1.0f;
        [Tooltip("İlk çekme klibinde elin kabzayı kavradığı an (klip sn; kurulum ölçer)")] public float Tutma = 0.27f;
        [Tooltip("İlk / ikinci çekme klibinin uzunluğu (sn)")] public float C1Uzunluk = 0.5f, C2Uzunluk = 0.8f;
        [Tooltip("İlk klipten ikinciye geçiş süresi (sn)")] public float C12Gecis = 0.3f;
        [Tooltip("Kavramadan sonra bileğin animasyona dönme süresi (klip sn): bıçağın yay çizdiği süre")] public float YayDonus = 0.45f;
        [Tooltip("IK penceresi: kavramadan önce / sonra (klip sn)")] public float IkOnce = 0.2f, IkSonra = 0.2f;
        [Tooltip("Son duruşta katananın keskin yönü (karakter uzayında; kurulum ölçer)")] public Vector3 SonKeskinYerel = new Vector3(0.76f, -0.53f, -0.37f);
        [Tooltip("Katman sönme süresi (sn)")] public float Sonme = 0.25f;
        [Tooltip("Katman açılma süresi (sn)")] public float Acilma = 0.12f;
        [Tooltip("Kına koyma sesi, katana kına girmeden bu kadar önce (sn); ses dosyasında 'tak' 0,61 sn'de")]
        public float KinaSesiErken = 0.25f;

        public bool Suruyor { get; private set; }
        /// +1 çekme, −1 kına koyma.
        public int Yon { get; private set; }
        public event Action Kavradi, KinaGirdi, KinaSesi, Bitti;

        static readonly int HizId = Animator.StringToHash("CekmeHiz");
        SilahSecici sec; Animator an; int katman = -1; Transform omuz, dirsek, el;
        float tc, agirlik, kavramaAcisi; bool elde, ikinciGecti, sonmeBasladi, aciSecildi, kinaSesiCaldi; Vector3 sonHedefK = Vector3.up;

        float Toplam => C1Uzunluk + C2Uzunluk;
        float Hiz => Toplam / Mathf.Max(0.1f, Sure);

        void Awake()
        {
            sec = GetComponent<SilahSecici>(); an = GetComponentInChildren<Animator>();
            if (an != null)
            {
                katman = an.GetLayerIndex("KatanaCekme");
                if (an.isHuman) { omuz = an.GetBoneTransform(HumanBodyBones.RightUpperArm); dirsek = an.GetBoneTransform(HumanBodyBones.RightLowerArm); el = an.GetBoneTransform(HumanBodyBones.RightHand); }
            }
        }

        public bool Hazir => enabled && katman >= 0 && el != null && sec != null && sec.KatanaSirt != null && sec.KatanaEl != null;

        /// Çekmeyi (+1) ya da kına koymayı (−1) başlatır. Katananın yerini SilahSecici tutar (Kavradi / KinaGirdi olaylarında taşır).
        public void Basla(int yon)
        {
            if (!Hazir) return;
            Yon = yon; Suruyor = true; ikinciGecti = false; sonmeBasladi = false; aciSecildi = false; kinaSesiCaldi = false;
            elde = yon < 0;
            tc = yon > 0 ? 0f : Toplam;
            an.SetFloat(HizId, yon * Hiz);
            if (yon > 0) an.Play("C1", katman, 0f);
            else an.Play("C2", katman, 1f);
            agirlik = 0f;   // katman 0,12 sn'de açılır (anında açılırsa önceki duruştan çekme pozuna sıçrar)
            Debug.Log($"KATANA_CEKME basla yon={yon} hiz={Hiz:F2} tutma={Tutma:F2}");
        }

        /// Yarıda kes (anında geçiş): katman söner, olay yok.
        public void Kes()
        {
            if (!Suruyor) return;
            Suruyor = false; sonmeBasladi = true;
            Debug.Log($"KATANA_CEKME kesildi yon={Yon} tc={tc:F2}");
        }

        void Update()
        {
            if (katman < 0) return;
            if (Suruyor)
            {
                tc += Yon * Hiz * Time.deltaTime;
                float yarim = C12Gecis * 0.5f * Hiz;
                if (Yon > 0 && !ikinciGecti && tc >= C1Uzunluk - yarim) { an.CrossFadeInFixedTime("C2", C12Gecis, katman); ikinciGecti = true; }
                if (Yon < 0 && !ikinciGecti && tc <= C1Uzunluk + yarim) { an.CrossFadeInFixedTime("C1", C12Gecis, katman, C1Uzunluk - 0.001f); ikinciGecti = true; }
                if (Yon > 0 && !elde && tc >= Tutma) { elde = true; Kavradi?.Invoke(); }
                if (Yon < 0 && !kinaSesiCaldi && tc <= Tutma + KinaSesiErken * Hiz) { kinaSesiCaldi = true; KinaSesi?.Invoke(); }
                if (Yon < 0 && elde && tc <= Tutma) { elde = false; KinaGirdi?.Invoke(); }
                if (Yon > 0 && tc >= Toplam - Sonme * Hiz * 0.5f) { Suruyor = false; sonmeBasladi = true; Bitti?.Invoke(); }
                if (Yon < 0 && tc <= 0f) { Suruyor = false; sonmeBasladi = true; Bitti?.Invoke(); }
                agirlik = Mathf.MoveTowards(agirlik, 1f, Time.deltaTime / Acilma);
            }
            if (sonmeBasladi) { agirlik = Mathf.MoveTowards(agirlik, 0f, Time.deltaTime / Sonme); if (agirlik <= 0f) sonmeBasladi = false; }
            an.SetLayerWeight(katman, agirlik);
        }

        void LateUpdate()
        {
            if (!Suruyor || el == null) return;
            var sirt = sec.KatanaSirt; var elYuva = sec.KatanaEl; var katana = sec.Katana;
            var sonKeskin = transform.TransformDirection(SonKeskinYerel);
            float wKonum = tc <= C1Uzunluk ? Agirlik(tc, Tutma, IkOnce, IkSonra) : 0f;
            float wDonus = Agirlik(tc, Tutma, IkOnce, YayDonus);
            if (wDonus > 0f || wKonum > 0f)
            {
                if (!aciSecildi)
                {   // kavrama açısı: keskin son duruş yönüne bakacak şekilde (kavramada katana kınında; fark edilmez)
                    var h = Vector3.ProjectOnPlane(sonKeskin, sirt.forward);
                    kavramaAcisi = h.sqrMagnitude > 1e-4f ? Vector3.SignedAngle(sirt.up, h, sirt.forward) : 0f; aciSecildi = true;
                }
                var tutusDonus = sirt.rotation * Quaternion.AngleAxis(kavramaAcisi, Vector3.forward) * Quaternion.Inverse(elYuva.localRotation);
                el.rotation = Quaternion.Slerp(el.rotation, tutusDonus, wDonus);
                if (wKonum > 0f) IkiKemikIK.Uygula(omuz, dirsek, el, sirt.position - (elYuva.position - el.position), wKonum);
            }
            if (elde && katana.parent == elYuva)
            {   // keskin taraf son duruş yönünde: bıçak ekseni etrafında, katana kökü sabit kalacak şekilde el döner
                var d = katana.forward; var hk = Vector3.ProjectOnPlane(sonKeskin, d);
                if (hk.sqrMagnitude > 0.05f) sonHedefK = hk.normalized;
                float th = Vector3.SignedAngle(Vector3.ProjectOnPlane(katana.up, d), sonHedefK, d);
                var q = Quaternion.AngleAxis(th, d); var pivot = elYuva.position;
                el.rotation = q * el.rotation; el.position = pivot + q * (el.position - pivot);
            }
        }

        static float Agirlik(float t, float tutma, float once, float sonra) => IkiKemikIK.Agirlik(t, tutma, once, sonra);
    }
}
