// Atış çekirdeği (saf C#; Unity sahnesi gerekmez, EditMode testli).
// Tetik → atış aralığı → şarjör / doldurma durum makinesi: boş tetik (yedek varsa kendiliğinden doldurma), doldururken ve koşarken
// ateş yok, iptal. Sapma: duruşa göre taban + atış başına birikim (sınırlı), zamanla tabana döner; nişanda çarpan.
// Geri tepme: atışta dikey + rastgele yatay, zamanla sıfıra döner. Işın yönü: sapma konisi içinde düzgün dağılım.
// Cephane paketi yedeği tamamen doldurur. Tekli atışta basılı tutmak ateş etmez.
using UnityEngine;

namespace Oyun.Silah
{
    public enum Durus { Durma, Yurume, Kosu, Havada }
    public enum AtisSonucu { Yok, Atildi, Bekliyor, Bos, Dolduruyor, Engelli }

    public class AtisCekirdegi
    {
        public readonly SilahDegerleri D;
        readonly System.Random rnd;
        float bekleme, birikim, doldurmaKalan;

        public int Sarjordaki { get; private set; }
        public int Yedekte { get; private set; }
        public bool Dolduruyor { get; private set; }
        /// Son atışın sapma açısı (derece) — ışın bu koni içinde gider.
        public float SonAtisSapmasi { get; private set; }
        /// Duruş çarpanı — eğikken 0,7 (sapma −%30); SilahKullanimi her kare ayarlar.
        public float SapmaCarpani { get; set; } = 1f;
        /// Görüş geri tepmesi (derece): x = yukarı, y = yana. Kamera bunu ekler.
        public Vector2 GeriTepme { get; private set; }
        public float DoldurmaIlerleme => Dolduruyor ? 1f - doldurmaKalan / Mathf.Max(D.DoldurmaSuresi, 1e-4f) : 0f;

        public AtisCekirdegi(SilahDegerleri d, System.Random r = null)
        {
            D = d; rnd = r ?? new System.Random();
            Sarjordaki = d.Sarjor; Yedekte = d.Yedek;
        }

        float Taban(Durus durus) => durus == Durus.Durma ? D.SapmaDurma : durus == Durus.Havada ? D.SapmaHavada : D.SapmaYurume;

        public float Sapma(Durus durus, bool nisan) =>
            Mathf.Min(Taban(durus) + birikim, D.EnBuyukSapma) * (nisan ? D.NisanCarpani : 1f) * SapmaCarpani;

        /// yeniBasis: tetiğe bu kare basıldı; false: basılı tutuluyor (yalnız seri atışlı silahta sürer).
        public AtisSonucu Tetik(bool yeniBasis, Durus durus, bool nisan)
        {
            if (Dolduruyor) return AtisSonucu.Dolduruyor;
            if (durus == Durus.Kosu) return AtisSonucu.Engelli;
            if (!yeniBasis && !D.SeriAtisVar) return AtisSonucu.Yok;
            if (bekleme > 1e-4f) return AtisSonucu.Bekliyor;
            if (Sarjordaki <= 0)
            {
                if (!yeniBasis) return AtisSonucu.Yok;
                if (Yedekte > 0) Doldur();
                return AtisSonucu.Bos;
            }
            Sarjordaki--;
            SonAtisSapmasi = Sapma(durus, nisan);   // ilk mermi: birikim yok → taban
            birikim += D.AtisBasinaSapma;
            float yatay = (float)(rnd.NextDouble() * 2.0 - 1.0) * D.GeriTepmeYatay;
            GeriTepme += new Vector2(D.GeriTepmeDikey, yatay);
            bekleme = D.SeriAtisVar ? D.SeriAralik : D.TekliAralik;
            return AtisSonucu.Atildi;
        }

        public void Guncelle(float dt, Durus durus, bool nisan)
        {
            bekleme -= dt;
            birikim = Mathf.Max(0f, birikim - D.SapmaToparlanma * dt);
            float a = D.GeriTepmeToparlanma * dt;
            GeriTepme = new Vector2(Mathf.MoveTowards(GeriTepme.x, 0f, a), Mathf.MoveTowards(GeriTepme.y, 0f, a));
            if (Dolduruyor)
            {
                doldurmaKalan -= dt;
                if (doldurmaKalan <= 0f)
                {
                    int koy = Mathf.Min(D.Sarjor - Sarjordaki, Yedekte);
                    Sarjordaki += koy; Yedekte -= koy; Dolduruyor = false;
                }
            }
        }

        public bool Doldur()
        {
            if (Dolduruyor || Sarjordaki >= D.Sarjor || Yedekte <= 0) return false;
            Dolduruyor = true; doldurmaKalan = D.DoldurmaSuresi;
            return true;
        }

        public void DoldurmaIptal() { Dolduruyor = false; doldurmaKalan = 0f; }

        /// Cephane paketi yedeği tamamen doldurur (şarjöre dokunmaz).
        public void CephanePaketi() { Yedekte = D.Yedek; }
        /// Dalga başındaki cephaneye dön (bedelli tekrar).
        public void CephaneAyarla(int sarjor, int yedek) { Sarjordaki = sarjor; Yedekte = yedek; }

        /// Testler için: atış aralığı beklemesini atlar.
        public void AraligiSifirla() { bekleme = 0f; }

        /// Sapma konisi (derece) içinde düzgün dağılımlı yön.
        public static Vector3 SapmaliYon(Vector3 ileri, Vector3 yukari, float derece, System.Random r)
        {
            ileri = ileri.normalized;
            if (derece <= 0f) return ileri;
            var sag = Vector3.Cross(yukari, ileri).normalized;
            if (sag.sqrMagnitude < 1e-6f) sag = Vector3.Cross(Vector3.right, ileri).normalized;
            var ust = Vector3.Cross(ileri, sag);
            float aci = derece * Mathf.Sqrt((float)r.NextDouble());
            float th = (float)(r.NextDouble() * 2.0 * System.Math.PI);
            var eksen = Mathf.Cos(th) * sag + Mathf.Sin(th) * ust;
            return Quaternion.AngleAxis(aci, eksen) * ileri;
        }

        public static Durus DurusBul(float yatayHiz, bool yerde, bool kosuyor)
        {
            if (!yerde) return Durus.Havada;
            if (kosuyor) return Durus.Kosu;
            return yatayHiz > 0.2f ? Durus.Yurume : Durus.Durma;
        }
    }
}
