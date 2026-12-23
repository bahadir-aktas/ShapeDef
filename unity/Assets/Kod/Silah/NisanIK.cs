// Tabanca tutuşu (IK).
// Gerçek atış duruşları örnek alındı: silah göze kalkar (baş silaha inmez).
//  Nisan       = Modern İkizkenar: gez-arpacık (nisan_noktasi) sağ gözün önünde, göz → nişangâh noktası çizgisinde; iki el kabzada;
//                sağ dirsek hafif bükük (uzaklık buna göre bulunur), dirsekler aşağı-dışa; gövde hafif öne.
//  YuksekHazir = yüksek sıkıştırılmış hazır: silah göğüs önünde, iki el, namlu ileri (yatay).
//  Kapali      = animasyon (koşu, şarjör).
// Geçişler yumuşak (EtkinAgirlik, NisanT); ateşte geri tepme (Tepme). Karaktere özel sayılar TutusProfili'nde.
// IK hedefi (goal) dönüşü kemik dönüşünden sabit farklı → Kalibre (kurulumda ölçülür);
// el goal konumu = bilek kemiği; kollar kısa olabilir → sabit uzaklık değil dirsek açısı.
using UnityEngine;

namespace Oyun.Silah
{
    public enum TutusModu { Kapali, Nisan, YuksekHazir }

    [ExecuteAlways]
    [RequireComponent(typeof(Animator))]
    public class NisanIK : MonoBehaviour
    {
        public TutusProfili Profil;
        public TutusModu Mod = TutusModu.Kapali;
        [Range(0, 1)] public float Agirlik = 1f;
        [Tooltip("Bakış yönü (dünya), HedefNokta yoksa. Sıfırsa karakterin önü.")] public Vector3 BakisYonu;
        /// Nişangâhın gösterdiği dünya noktası (SilahKullanimi her kare verir). Varsa namlu göz → bu nokta çizgisine.
        public Vector3? HedefNokta { get; set; }

        [Tooltip("Ağırlık geçiş hızı (1/sn)")] public float AgirlikHizi = 8f;
        [Tooltip("Hazır ↔ nişan geçiş hızı (1/sn)")] public float NisanHizi = 9f;

        public Transform Silah, NisanNoktasi, SolElHedefi;

        [Header("Goal ↔ kemik farkı (avatar sabiti; kurulumda IK'sız bir karede ölçülür)")]
        public bool Kalibre; public Quaternion SagFarkQ = Quaternion.identity; public Vector3 SolFarkP;
        [Tooltip("Bir sonraki IK karesinde (IK uygulamadan) farkı ölç. Kemikler o karenin IK'sız pozunda olmalı.")] public bool KalibreIste;

        public float EtkinAgirlik { get; private set; }
        /// Teşhis: OnAnimatorIK çağrı / uygulama sayısı.
        public int IKCagri { get; private set; }
        public int IKUygulama { get; private set; }
        public float NisanT { get; private set; }
        public float TepmeMiktari { get; private set; }
        public float Uzaklik { get; private set; }
        public Vector3 GozNoktasi { get; private set; }
        public Vector3 HedefNisan { get; private set; }

        Animator an; TutusProfili varsayilan;
        public Animator Animator => an != null ? an : (an = GetComponent<Animator>());
        TutusProfili P => Profil != null ? Profil : (varsayilan != null ? varsayilan : (varsayilan = ScriptableObject.CreateInstance<TutusProfili>()));

        public void Bul()
        {
            var el = Animator.GetBoneTransform(HumanBodyBones.RightHand);
            var soket = el != null ? el.Find("Silah_Soketi") : null;
            if (soket == null || soket.childCount == 0) return;
            Silah = soket.GetChild(0);
            foreach (var t in soket.GetComponentsInChildren<Transform>())
            {
                if (t.name == "nisan_noktasi") NisanNoktasi = t;
                if (t.name == "SolEl_Hedefi") SolElHedefi = t;
            }
        }

        /// Göz (öne eğim öncesi pozda).
        public Vector3 Goz()
        {
            var k = transform; var p = P;
            var bas = Animator.GetBoneTransform(HumanBodyBones.Head);
            return bas.position + k.up * p.GozYukari + k.forward * p.GozIleri + k.right * p.GozSag;
        }

        /// Ateş: silah kısa kalkar ve geri gelir.
        public void Tepme() => TepmeMiktari = 1f;

        void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            EtkinAgirlik = Mathf.MoveTowards(EtkinAgirlik, Mod == TutusModu.Kapali ? 0f : Agirlik, AgirlikHizi * dt);
            if (Mod != TutusModu.Kapali) NisanT = Mathf.MoveTowards(NisanT, Mod == TutusModu.Nisan ? 1f : 0f, NisanHizi * dt);
            TepmeMiktari = Mathf.Max(0f, TepmeMiktari - dt / Mathf.Max(0.01f, P.TepmeSure));
        }

        void OnAnimatorIK(int katman)
        {
            var a = Animator; IKCagri++;
            if (KalibreIste)
            {
                var e = a.GetBoneTransform(HumanBodyBones.RightHand); var s = a.GetBoneTransform(HumanBodyBones.LeftHand);
                var lr0 = a.GetIKRotation(AvatarIKGoal.LeftHand);
                SagFarkQ = Quaternion.Inverse(a.GetIKRotation(AvatarIKGoal.RightHand)) * e.rotation;
                SolFarkP = Vector3.zero;   // el goal konumu = bilek (sağdaki gibi); ayrıca fark eklenirse sol el kabzadan 8,5 cm uzakta kalır
                Kalibre = true; KalibreIste = false;
                return;
            }
            if (!Application.isPlaying)   // editör ölçümü / vitrin: geçişsiz
            {
                EtkinAgirlik = Mod == TutusModu.Kapali ? 0f : Agirlik;
                if (Mod != TutusModu.Kapali) NisanT = Mod == TutusModu.Nisan ? 1f : 0f;
            }
            float w = EtkinAgirlik;
            if (w <= 0f || !Kalibre) return;
            if (Silah == null || NisanNoktasi == null) Bul();
            if (Silah == null || NisanNoktasi == null) return;
            var k = transform; var p = P; float t = NisanT; IKUygulama++;
            var el = a.GetBoneTransform(HumanBodyBones.RightHand);

            // öne eğim (nişanda): göğüs döner → göz ve omuzlar da kayar; hedefler eğilmiş pozdan
            var gogus = a.GetBoneTransform(HumanBodyBones.Chest) ?? a.GetBoneTransform(HumanBodyBones.Spine);
            float egim = p.OneEgim * t * w;
            var R = Quaternion.AngleAxis(egim, k.right);
            Vector3 Egik(Vector3 x) => gogus.position + R * (x - gogus.position);
            if (egim != 0f) a.SetBoneLocalRotation(HumanBodyBones.Chest, Quaternion.Inverse(gogus.parent.rotation) * (R * gogus.rotation));

            var goz = Egik(Goz()); GozNoktasi = goz;
            var so = Egik(a.GetBoneTransform(HumanBodyBones.RightUpperArm).position);
            var sl = Egik(a.GetBoneTransform(HumanBodyBones.LeftUpperArm).position);
            float Kol(HumanBodyBones o, HumanBodyBones d, HumanBodyBones b) =>
                Vector3.Distance(a.GetBoneTransform(o).position, a.GetBoneTransform(d).position) + Vector3.Distance(a.GetBoneTransform(d).position, a.GetBoneTransform(b).position);
            float kolR = Kol(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            float kolL = Kol(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);

            // yönler: nişan = göz → nişangâh noktası; hazır = yatay ileri
            Vector3 nisanYon = HedefNokta.HasValue ? (HedefNokta.Value - goz).normalized
                             : (BakisYonu.sqrMagnitude > 1e-6f ? BakisYonu.normalized : k.forward);
            var yatay = Vector3.ProjectOnPlane(nisanYon, k.up); yatay = yatay.sqrMagnitude > 1e-6f ? yatay.normalized : k.forward;
            var isin = Vector3.Slerp(yatay, nisanYon, t).normalized;
            var taban = goz - k.up * (p.HazirAsagi * (1f - t));
            var tepmeR = Quaternion.AngleAxis(-p.TepmeDerece * TepmeMiktari, k.right);
            var silahYon = tepmeR * isin;
            var ust = Vector3.ProjectOnPlane(k.up, silahYon).normalized;

            var rg = Quaternion.LookRotation(silahYon, ust);
            var elSilah = Quaternion.Inverse(el.rotation) * Silah.rotation;
            var rh = rg * Quaternion.Inverse(elSilah);
            var vNisan = Quaternion.Inverse(el.rotation) * (NisanNoktasi.position - el.position);
            var vSol = SolElHedefi != null ? Quaternion.Inverse(el.rotation) * (SolElHedefi.position - el.position) : Vector3.zero;

            // uzaklık: sağ dirsek hedef açıda olacak kadar ileri (sol kol da yetişsin); ikiye bölme
            float hedefR = UzanmaR(kolR, Mathf.Lerp(p.HazirDirsekAcisi, p.DirsekAcisi, t));
            float hedefL = UzanmaR(kolL, 178f);
            float lo = 0.05f, hi = 0.9f;
            for (int it = 0; it < 24; it++)
            {
                float m = (lo + hi) * 0.5f;
                var pr = taban + isin * m - rh * vNisan;
                bool asti = Vector3.Distance(so, pr) > hedefR || (SolElHedefi != null && Vector3.Distance(sl, pr + rh * vSol) > hedefL);
                if (asti) hi = m; else lo = m;
            }
            Uzaklik = lo;
            var nisan = taban + isin * (lo - p.TepmeGeri * TepmeMiktari); HedefNisan = nisan;
            var ph = nisan - rh * vNisan;

            var hedefGr = rh * Quaternion.Inverse(SagFarkQ);   // el goal konumu = bilek; dönüşü sabit farkla
            a.SetIKPositionWeight(AvatarIKGoal.RightHand, w); a.SetIKRotationWeight(AvatarIKGoal.RightHand, w);
            a.SetIKPosition(AvatarIKGoal.RightHand, ph); a.SetIKRotation(AvatarIKGoal.RightHand, hedefGr);
            if (SolElHedefi != null)
            {
                var lr = a.GetIKRotation(AvatarIKGoal.LeftHand);
                a.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
                a.SetIKPosition(AvatarIKGoal.LeftHand, ph + rh * vSol - lr * SolFarkP);
            }
            var ip = p.DirsekIpucu;
            a.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w); a.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, w);
            a.SetIKHintPosition(AvatarIKHint.RightElbow, so + k.right * ip.x + k.up * ip.y + k.forward * ip.z);
            a.SetIKHintPosition(AvatarIKHint.LeftElbow, sl - k.right * ip.x + k.up * ip.y + k.forward * ip.z);
        }

        /// İki eşit parçalı kolda dirsek açısı θ iken omuz–bilek uzaklığı.
        static float UzanmaR(float kol, float dirsekDer) => kol * 0.5f * Mathf.Sqrt(2f - 2f * Mathf.Cos(dirsekDer * Mathf.Deg2Rad));
    }
}
