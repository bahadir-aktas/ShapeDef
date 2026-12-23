// Kurt beyni (saf C# durum makinesi): Bekle → Yaklaş → (sıra yoksa Kuşat) → Atılım → Saldır
// → Toparlan → tekrar; darbede kısa duraksama; ölüm. Saldırıdan kaçılabilir (vuruş anında menzil kontrolü).
// Kurt vuruşu 12, aynı anda saldıran sayısı sınırlanabilir (saldırı sırası). Sayılar veride (KurtDavranisDegerleri).
using NUnit.Framework;
using Oyun.Dusman;

namespace Oyun.Testler
{
    public class KurtBeyniTestleri
    {
        const float DT = 1f / 60f;
        static KurtDavranisDegerleri V() => new KurtDavranisDegerleri();
        static KurtBeyni Beyin(SaldiriSirasi s = null, int no = 1) => new KurtBeyni(V(), s ?? new SaldiriSirasi(4), no);

        // mesafe sabitken süre kadar ilerlet; son çıktıyı döndür; isabetli/ıskalı vuruşları say
        static BeyinCiktisi Sur(KurtBeyni b, float sure, float mesafe, ref int isabet, ref int iska, bool hedef = true)
        {
            var c = default(BeyinCiktisi);
            for (float t = 0; t < sure; t += DT)
            {
                c = b.Guncelle(DT, mesafe, hedef);
                if (c.Vurus) { if (c.VurusIsabet) isabet++; else iska++; }
            }
            return c;
        }
        static BeyinCiktisi Sur(KurtBeyni b, float sure, float mesafe, bool hedef = true) { int a = 0, k = 0; return Sur(b, sure, mesafe, ref a, ref k, hedef); }

        [Test] public void Degerler_VarsayilanVeGecerli()
        {
            var v = V();
            Assert.AreEqual(12f, v.Hasar, "kurt vuruşu 12");
            Assert.AreEqual(1.146f, v.YurumeHizi, 1e-3f, "yürüme klibi 1,146 m/s");
            Assert.AreEqual(2.549f, v.AtilimHizi, 1e-3f, "koşu klibi 2,549 m/s");
            Assert.AreEqual(2.5f, v.SaldiriSuresi + v.ToparlanmaSuresi, 0.01f, "~2,5 sn'de bir vuruş");
            CollectionAssert.IsEmpty(v.Dogrula());
            var bozuk = V(); bozuk.VurusMenzili = bozuk.SaldiriMenzili - 0.1f; bozuk.VurusAni = bozuk.SaldiriSuresi + 0.1f;
            Assert.AreEqual(2, bozuk.Dogrula().Count, "vuruş menzili ≥ saldırı menzili, vuruş anı saldırı içinde");
        }

        // Saldırıdan kaçılabilsin ama yürüyerek değil → takip eden saldırı:
        // hazırlıkta oyuncuya döner + öne kayar, vuruştan TakipBirakma önce bırakır (kaçış penceresi).
        [Test] public void Saldiri_Hazirlikta_Takip_VurustanOnceBirakir()
        {
            var v = V(); var b = Beyin(); Sur(b, 0.1f, 3f);
            var c = b.Guncelle(DT, 1.7f, true); Assert.AreEqual(KurtDurumu.Saldir, c.Durum);
            c = Sur(b, 0.3f, 1.7f);
            Assert.IsTrue(c.Takip, "hazırlıkta takip"); Assert.AreEqual(v.TakipHizi, c.Hiz, 1e-4f, "öne kayar");
            c = Sur(b, v.VurusAni - v.TakipBirakma - 0.3f + 0.05f, 1.7f);
            Assert.IsFalse(c.Takip, "vuruştan hemen önce takibi bırakır"); Assert.AreEqual(0f, c.Hiz, "yönü kilitli, durur");
        }

        [Test] public void Takip_CokYakindaKaymaz_AmaDoner()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f); b.Guncelle(DT, 0.9f, true);
            var c = Sur(b, 0.2f, V().TakipYakinlik - 0.1f);
            Assert.IsTrue(c.Takip); Assert.AreEqual(0f, c.Hiz, "oyuncunun içine girmez");
        }

        [Test] public void Degerler_TakipliSaldiri()
        {
            var v = V();
            Assert.AreEqual(2.2f, v.VurusMenzili, 1e-4f, "koşan kaçar (2,41 m), yürüyen kaçamaz (~1,9 m)");
            Assert.That(v.VurusAni, Is.InRange(0.6f, 0.75f), "hazırlık 0,88 → ~0,7 sn");
            Assert.Greater(v.TakipHizi, 1.6f, "geri yürüyen oyuncudan (≈1,5 m/s) hızlı");
            Assert.AreEqual(60f, v.VurusYayi, 1e-4f, "pençe önündeki ±60°'ye iner: yana kaçan kurtulur");
        }

        [Test] public void HedefYok_Bekler()
        {
            var c = Sur(Beyin(), 0.5f, 10f, hedef: false);
            Assert.AreEqual(KurtDurumu.Bekle, c.Durum); Assert.AreEqual(0f, c.Hiz);
        }

        [Test] public void Uzakta_KosarakYaklasir()
        {
            var c = Sur(Beyin(), 0.5f, 20f);
            Assert.AreEqual(KurtDurumu.Yaklas, c.Durum); Assert.AreEqual(V().YaklasmaHizi, c.Hiz, 1e-4f);
        }

        [Test] public void AtilimMesafesinde_SiraVarsa_Atilir()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s);
            var c = Sur(b, 0.1f, V().AtilimMesafesi - 0.2f);
            Assert.AreEqual(KurtDurumu.Atilim, c.Durum); Assert.AreEqual(V().AtilimHizi, c.Hiz, 1e-4f);
            Assert.AreEqual(1, s.Tutan, "saldırı hakkını aldı");
        }

        [Test] public void SiraDoluysa_Kusatir_BosalincaAtilir()
        {
            var s = new SaldiriSirasi(1); s.Iste(99);
            var b = Beyin(s);
            var c = Sur(b, 0.3f, V().AtilimMesafesi - 0.5f);
            Assert.AreEqual(KurtDurumu.Kusat, c.Durum, "hak yok → bekler (üstüne yığılmasın)");
            Assert.AreEqual(0f, c.Hiz, "bekleme mesafesinin içinde durur");
            c = Sur(b, 0.1f, V().BeklemeMesafesi + 2f);
            Assert.AreEqual(KurtDurumu.Kusat, c.Durum); Assert.AreEqual(V().YurumeHizi, c.Hiz, 1e-4f, "çemberin dışındaysa yaklaşır");
            s.Birak(99);
            c = Sur(b, 0.1f, V().AtilimMesafesi - 0.5f);
            Assert.AreEqual(KurtDurumu.Atilim, c.Durum);
        }

        [Test] public void SaldiriMenzilinde_Saldirir_TetikBirKez()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f);
            var c = b.Guncelle(DT, V().SaldiriMenzili - 0.1f, true);
            Assert.AreEqual(KurtDurumu.Saldir, c.Durum); Assert.IsTrue(c.SaldiriBasladi); Assert.AreEqual(0f, c.Hiz);
            c = b.Guncelle(DT, V().SaldiriMenzili - 0.1f, true);
            Assert.IsFalse(c.SaldiriBasladi, "tetik tek kare");
        }

        [Test] public void VurusAninda_MenzildeyseIsabet()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f);
            int isabet = 0, iska = 0;
            Sur(b, V().SaldiriSuresi, 1.2f, ref isabet, ref iska);
            Assert.AreEqual(1, isabet, "tek vuruş"); Assert.AreEqual(0, iska);
        }

        [Test] public void GeriCekilirse_Kacar()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f);
            b.Guncelle(DT, 1.2f, true);                      // saldırı başladı
            int isabet = 0, iska = 0;
            Sur(b, V().SaldiriSuresi, V().VurusMenzili + 0.3f, ref isabet, ref iska);   // oyuncu geri çekildi
            Assert.AreEqual(0, isabet, "kaçtı → hasar yok"); Assert.AreEqual(1, iska, "pençe boşa iner");
        }

        [Test] public void SaldiriSonrasi_Toparlanir_SonraTekrar()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s); Sur(b, 0.1f, 3f);
            var c = Sur(b, V().SaldiriSuresi + 0.05f, 1.2f);
            Assert.AreEqual(KurtDurumu.Toparlan, c.Durum); Assert.AreEqual(0f, c.Hiz);
            c = Sur(b, V().ToparlanmaSuresi + 0.05f, 1.2f);
            Assert.AreEqual(KurtDurumu.Saldir, c.Durum, "hâlâ yakındaysa yeniden saldırır");
            Assert.LessOrEqual(s.Tutan, 1);
        }

        [Test] public void Toparlaninca_HakkiBirakir_BaskasiSaldirabilir()
        {
            var s = new SaldiriSirasi(1); var a = Beyin(s, 1); var b = Beyin(s, 2);
            Sur(a, 0.1f, 3f); Assert.AreEqual(1, s.Tutan);
            Assert.AreEqual(KurtDurumu.Kusat, Sur(b, 0.1f, 3f).Durum);
            Sur(a, V().SaldiriSuresi + V().ToparlanmaSuresi + 0.1f, 1.2f);   // a saldırdı, toparlandı, hakkı bıraktı
            Assert.AreEqual(KurtDurumu.Atilim, Sur(b, 0.1f, 3f).Durum, "sıra b'ye geçti");
        }

        [Test] public void SaldiriNo_Donusumlu()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f);
            b.Guncelle(DT, 1.2f, true); int ilk = b.SonSaldiriNo;
            Sur(b, V().SaldiriSuresi + V().ToparlanmaSuresi + 0.1f, 1.2f);
            Assert.AreEqual(KurtDurumu.Saldir, b.Durum);
            Assert.AreNotEqual(ilk, b.SonSaldiriNo, "pençe / kılıç dönüşümlü");
        }

        [Test] public void Atilim_UzarsaVazgecer_HakkiBirakir()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s);
            Sur(b, 0.1f, 3f); Assert.AreEqual(KurtDurumu.Atilim, b.Durum);
            var c = Sur(b, V().AtilimEnUzunSure + 0.1f, 3.5f);   // oyuncu kaçıyor, menzile giremiyor
            Assert.AreNotEqual(KurtDurumu.Atilim, c.Durum);
            Assert.AreEqual(0, s.Tutan, "vazgeçince hakkı bırakır");
        }

        [Test] public void OyuncuUzaklasinca_AtilimdanYaklasmaya()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s); Sur(b, 0.1f, 3f);
            var c = Sur(b, 0.1f, V().AtilimMesafesi + V().VazgecmeFarki + 0.5f);
            Assert.AreEqual(KurtDurumu.Yaklas, c.Durum); Assert.AreEqual(0, s.Tutan);
        }

        [Test] public void Vurulunca_KisaDuraklar_SonraDevam()
        {
            var b = Beyin(); Sur(b, 0.2f, 20f);
            b.Vuruldu();
            Assert.AreEqual(0f, b.Guncelle(DT, 20f, true).Hiz, "darbede durur");
            var c = Sur(b, V().DarbeDuraksama + 0.05f, 20f);
            Assert.AreEqual(V().YaklasmaHizi, c.Hiz, 1e-4f, "sonra yaklaşmayı sürdürür");
        }

        [Test] public void SaldirirkenVurulunca_SaldiriSurer()
        {
            var b = Beyin(); Sur(b, 0.1f, 3f); b.Guncelle(DT, 1.2f, true);
            b.Vuruldu();
            int isabet = 0, iska = 0; Sur(b, V().SaldiriSuresi, 1.2f, ref isabet, ref iska);
            Assert.AreEqual(1, isabet, "hasar saldırıyı bölmez");
        }

        [Test] public void Olunce_Durur_HakkiBirakir_BirdahaVurmaz()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s); Sur(b, 0.1f, 3f); b.Guncelle(DT, 1.2f, true);
            b.Oldu();
            int isabet = 0, iska = 0; var c = Sur(b, 3f, 1.2f, ref isabet, ref iska);
            Assert.AreEqual(KurtDurumu.Olu, c.Durum); Assert.AreEqual(0f, c.Hiz);
            Assert.AreEqual(0, isabet + iska); Assert.AreEqual(0, s.Tutan);
            b.Vuruldu(); Assert.AreEqual(KurtDurumu.Olu, b.Durum);
        }

        [Test] public void HedefKaybolursa_Bekle_HakBirakilir()
        {
            var s = new SaldiriSirasi(4); var b = Beyin(s); Sur(b, 0.1f, 3f);
            var c = Sur(b, 0.1f, 3f, hedef: false);
            Assert.AreEqual(KurtDurumu.Bekle, c.Durum); Assert.AreEqual(0, s.Tutan);
        }

        [Test] public void Sira_HakSiniri()
        {
            var s = new SaldiriSirasi(4);
            for (int i = 1; i <= 4; i++) Assert.IsTrue(s.Iste(i));
            Assert.IsFalse(s.Iste(5), "5. kurt bekler (sınır 4)");
            Assert.IsTrue(s.Iste(2), "zaten tutan yine evet, çift sayılmaz"); Assert.AreEqual(4, s.Tutan);
            s.Birak(3); Assert.IsTrue(s.Iste(5)); s.Birak(77); Assert.AreEqual(4, s.Tutan);
            s.HakSayisi = 6; Assert.IsTrue(s.Iste(6), "dalga ilerleyince sınır artar");
        }

        // Katananın 4. vuruşu kurdu sersemletir — başlamış saldırı (vuruş anından önce)
        // iptal olur, sersemlik boyunca kurt durur ve yeni saldırı başlatmaz.
        [Test] public void Sersem_SaldiriyiKeser_Durdurur()
        {
            var b = Beyin(); float dt = 1f / 60f; BeyinCiktisi c = default;
            for (int i = 0; i < 600 && b.Durum != KurtDurumu.Saldir; i++) c = b.Guncelle(dt, 1.5f, true);
            Assert.AreEqual(KurtDurumu.Saldir, b.Durum, "kurt saldırıya geçti");
            for (int i = 0; i < 10; i++) b.Guncelle(dt, 1.5f, true);   // 0,17 sn: vuruş anı (0,71) gelmedi
            b.Sersemlet(0.6f);
            Assert.Greater(b.SersemKalan, 0.5f);
            int vurus = 0; bool sersemOlayi = false;
            for (int i = 0; i < 36; i++)   // 0,6 sn
            {
                c = b.Guncelle(dt, 1.5f, true);
                if (c.Vurus) vurus++; if (c.Sersem) sersemOlayi = true;
                Assert.AreEqual(0f, c.Hiz, 1e-4f, "sersemken durur");
                Assert.AreNotEqual(KurtDurumu.Saldir, b.Durum, "sersemken saldırmaz");
            }
            Assert.AreEqual(0, vurus, "kesilen saldırı vurmaz");
            Assert.IsTrue(sersemOlayi, "bir kez sersem olayı (animasyon için)");
            Assert.AreEqual(0f, b.SersemKalan, 1e-3f);
            b.Oldu(); b.Sersemlet(1f); Assert.AreEqual(0f, b.SersemKalan, 1e-4f, "ölü sersemlemez");
        }

        // Denge (poise) — vuruş dengeyi kırar, sınıra ulaşınca
        // kurt sendeler (Sersemlet), başlamış saldırı vuruş anından önceyse iptal. Denge zamanla geri gelir. Kapalıyken (ölçüm) etkisiz.
        [Test] public void Denge_IkiVurus_SaldiriyiKeser_ZamanlaDoler()
        {
            Assert.AreEqual(1f, V().DengeSiniri, 1e-4f, "sıradan kurt: her isabet sendeletir (düello 678)"); Assert.AreEqual(0.5f, V().DengeSendeleme, 1e-4f);
            var v = V(); v.DengeSiniri = 2f;   // eşik mantığı 2 ile sınanır (dayanıklı düşman)
            var b = new KurtBeyni(v, new SaldiriSirasi(4), 1); float dt = 1f / 60f;
            for (int i = 0; i < 600 && b.Durum != KurtDurumu.Saldir; i++) b.Guncelle(dt, 1.5f, true);
            Assert.AreEqual(KurtDurumu.Saldir, b.Durum);
            b.DengeKir(1f); Assert.AreEqual(0f, b.SersemKalan, 1e-4f, "tek vuruş sendeletmez");
            for (int i = 0; i < 6; i++) b.Guncelle(dt, 1.5f, true);
            b.DengeKir(1f); Assert.Greater(b.SersemKalan, 0.4f, "ikinci vuruş sendeletir");
            int vurus = 0; for (int i = 0; i < 60; i++) if (b.Guncelle(dt, 1.5f, true).Vurus) vurus++;
            Assert.AreEqual(0, vurus, "saldırı iptal");
            // denge geri dolar: vuruştan 2 sn sonra tek vuruş yine sendeletmez
            var v2 = V(); v2.DengeSiniri = 2f; var b2 = new KurtBeyni(v2, new SaldiriSirasi(4), 2);
            b2.DengeKir(1f); for (int i = 0; i < 120; i++) b2.Guncelle(dt, 9f, true);
            b2.DengeKir(1f); Assert.AreEqual(0f, b2.SersemKalan, 1e-4f, "denge zamanla doldu");
            var b3 = new KurtBeyni(V(), new SaldiriSirasi(4), 3) { DengeKapali = true };
            b3.DengeKir(5f); Assert.AreEqual(0f, b3.SersemKalan, 1e-4f, "kapalıyken etkisiz");
        }

        // Kurt art arda vurularak sonsuza dek sersem tutulamasın:
        // sendeleme sonrası kararlılık.
        // DengeSayimSuresi içinde DengeBagisiklikSayisi. sendelemede kararlı olur; ilk sendelemeler saldırıyı keser.
        [Test] public void Kararlilik_UcuncuSendelemeden_Sonra()
        {
            var v0 = V(); Assert.AreEqual(1.5f, v0.DengeKararlilik, 1e-4f); Assert.AreEqual(3, v0.DengeBagisiklikSayisi); Assert.AreEqual(4f, v0.DengeSayimSuresi, 1e-4f);
            float dt = 1f / 60f;
            var b = new KurtBeyni(V(), new SaldiriSirasi(4), 1);
            for (int n = 1; n <= 3; n++)
            {
                b.DengeKir(1f); Assert.Greater(b.SersemKalan, 0.4f, $"{n}. vuruş keser");
                if (n < 3) Assert.AreEqual(0f, b.KararliKalan, 1e-4f, $"{n}. sendelemeden sonra kararlı değil");
                for (int i = 0; i < 40; i++) b.Guncelle(dt, 9f, true);   // sendeleme biter
            }
            Assert.Greater(b.KararliKalan, 0.5f, "3. sendelemeden sonra kararlı");
            b.DengeKir(1f); b.Sersemlet(0.6f); Assert.AreEqual(0f, b.SersemKalan, 1e-4f, "kararlıyken kesilmez");
            for (int i = 0; i < 120; i++) b.Guncelle(dt, 9f, true);
            Assert.AreEqual(0f, b.KararliKalan, 1e-4f, "kararlılık biter");
            b.DengeKir(1f); Assert.Greater(b.SersemKalan, 0.4f, "sonra sayım baştan: yine keser");
            Assert.AreEqual(0f, b.KararliKalan, 1e-4f);
            // sayım süresi: sendelemeler seyrekse (4 sn'den uzun aralık) bağışıklık birikmez
            var b2 = new KurtBeyni(V(), new SaldiriSirasi(4), 2);
            for (int n = 0; n < 4; n++) { b2.DengeKir(1f); Assert.AreEqual(0f, b2.KararliKalan, 1e-4f, "seyrek: kararlı olmaz"); for (int i = 0; i < 270; i++) b2.Guncelle(dt, 9f, true); }
            // kararlılıkta kurt saldırısını bitirir (spam)
            var b3 = new KurtBeyni(V(), new SaldiriSirasi(4), 3); int vurus = 0, kesilme = 0;
            for (int i = 0; i < 600; i++)
            {
                if (i % 6 == 0 && b3.SersemKalan <= 0f) { float once = b3.SersemKalan; b3.DengeKir(1f); if (b3.SersemKalan > once) kesilme++; }
                if (b3.Guncelle(dt, 1.5f, true).Vurus) vurus++;
            }
            Assert.GreaterOrEqual(kesilme, 3, "spamda da birkaç kez keser");
            Assert.GreaterOrEqual(vurus, 1, "spam sürerse kurt vurur");
            var v4 = V(); v4.DengeKararlilik = 0f; var b4 = new KurtBeyni(v4, new SaldiriSirasi(4), 4);
            for (int n = 0; n < 5; n++) { b4.DengeKir(1f); Assert.Greater(b4.SersemKalan, 0.4f, "0 = kapalı (eski davranış)"); for (int i = 0; i < 40; i++) b4.Guncelle(dt, 9f, true); }
        }
    }
}
