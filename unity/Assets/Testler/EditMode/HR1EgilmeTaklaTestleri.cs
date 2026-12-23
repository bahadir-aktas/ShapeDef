// Eğilme (Ctrl) + takla (C) motor çekirdeği (saf C#).
// Değerler: takla ≈ 0,98 sn, ~4 m, ilk 0,35 sn dokunulmaz, 1,5 sn bekleme; eğik 0,76 m/s = yürüme × 0,5.
using NUnit.Framework;
using UnityEngine;
using Oyun.Karakter;

namespace Oyun.Testler
{
    public class HR1EgilmeTaklaTestleri
    {
        const float DT = 1f / 60f;

        static HareketDegerleri Ninja() => new HareketDegerleri { YurumeVarsayilan = true };

        static (Vector3 konum, HareketDurumu d) Sur(HareketMotoru m, HareketDurumu d, HareketGirdisi g, float sure, bool yerde = true)
        {
            var p = Vector3.zero;
            for (float t = 0; t < sure - 1e-6f; t += DT)
            {
                d = m.Adim(d, g, yerde, DT);
                p += new Vector3(d.Hiz.x, 0, d.Hiz.z) * DT;
            }
            return (p, d);
        }

        /// Bir kare C basar, sonra bırakır; takla bitene kadar sürer. Dönüş: yol, süre, son durum.
        static (Vector3 yol, float sure, HareketDurumu d) TaklaAt(HareketMotoru m, HareketDurumu d, HareketGirdisi g)
        {
            var p = Vector3.zero; float t = 0f;
            g.Takla = true;
            d = m.Adim(d, g, true, DT); p += new Vector3(d.Hiz.x, 0, d.Hiz.z) * DT; t += DT;
            g.Takla = false;
            while (d.TaklaAktif && t < 5f)
            {
                d = m.Adim(d, g, true, DT); p += new Vector3(d.Hiz.x, 0, d.Hiz.z) * DT; t += DT;
            }
            return (p, t, d);
        }

        static float YatayHiz(HareketDurumu d) => new Vector2(d.Hiz.x, d.Hiz.z).magnitude;

        // ---------- Eğilme ----------
        [Test]
        public void Egik_Hiz076_YurumeninYarisi()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Egil = true }, 1f);
            Assert.IsTrue(d.Egik);
            Assert.AreEqual(0.76f, YatayHiz(d), 0.01f, "eğik ileri 0,76 m/s");
        }

        [Test]
        public void Egik_ShiftKosmaz()
        {
            var m = new HareketMotoru(Ninja());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Egil = true, Kos = true }, 1f);
            Assert.AreEqual(0.76f, YatayHiz(d), 0.01f, "eğikken Shift koşu yok");
        }

        [Test]
        public void Egik_GeriVeYanDaYarisi()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, dg) = Sur(m, default, new HareketGirdisi { Yon = Vector2.down, Egil = true }, 1f);
            Assert.AreEqual(deg.YuruGeriHiz * 0.5f, YatayHiz(dg), 0.01f);
            var (_, dy) = Sur(m, default, new HareketGirdisi { Yon = Vector2.right, Egil = true }, 1f);
            Assert.AreEqual(deg.YuruYanHiz * 0.5f, YatayHiz(dy), 0.01f);
        }

        [Test]
        public void Egik_BirakincaNormalHiz()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Egil = true }, 0.5f);
            (_, d) = Sur(m, d, new HareketGirdisi { Yon = Vector2.up }, 0.5f);
            Assert.IsFalse(d.Egik);
            Assert.AreEqual(deg.YuruHiz, YatayHiz(d), 0.01f);
        }

        [Test]
        public void Egik_HavadaEgikSayilmaz()
        {
            var m = new HareketMotoru(Ninja());
            var d = m.Adim(default, new HareketGirdisi { Egil = true }, false, DT);
            Assert.IsFalse(d.Egik, "havada eğilme yok");
        }

        // ---------- Takla ----------
        [Test]
        public void Takla_Mesafe4m_Sure098()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (yol, sure, _) = TaklaAt(m, default, new HareketGirdisi());
            Assert.AreEqual(deg.TaklaMesafe, yol.magnitude, 0.1f, "~4 m");
            Assert.AreEqual(deg.TaklaSure, sure, 2 * DT, "~0,98 sn (×1,5)");
        }

        [Test]
        public void Takla_YonBasiliTusa_Kameraya_Gore()
        {
            var m = new HareketMotoru(Ninja());
            var (yol, _, _) = TaklaAt(m, default, new HareketGirdisi { Yon = Vector2.right, KameraYaw = 0f });
            Assert.Greater(yol.x, 3.8f, "D basılı → sağa");
            Assert.AreEqual(0f, yol.z, 0.05f);
            var (yol2, _, _) = TaklaAt(m, default, new HareketGirdisi { Yon = Vector2.up, KameraYaw = 90f });
            Assert.Greater(yol2.x, 3.8f, "kamera 90° + W → +X");
        }

        [Test]
        public void Takla_TusYoksa_YuzYonune()
        {
            var m = new HareketMotoru(Ninja());
            var (yol, _, _) = TaklaAt(m, default, new HareketGirdisi { KameraYaw = 180f });
            Assert.Less(yol.z, -3.8f, "tuş yok → yüzün baktığı yöne (kamera 180° → −Z)");
        }

        [Test]
        public void Takla_SirasindaYuzTaklaYonunde()
        {
            var m = new HareketMotoru(Ninja());
            var g = new HareketGirdisi { Yon = Vector2.right, KameraYaw = 0f, Takla = true };
            var d = m.Adim(default, g, true, DT);
            g.Takla = false;
            (_, d) = Sur(m, d, g, 0.3f);
            Assert.IsTrue(d.TaklaAktif);
            Assert.AreEqual(90f, Mathf.Repeat(d.Yaw, 360f), 1f, "sağa taklada gövde sağa döner (ileri yuvarlanma klibi)");
            (_, d) = Sur(m, d, g, 1f);
            Assert.IsFalse(d.TaklaAktif);
            Assert.AreEqual(0f, Mathf.DeltaAngle(d.Yaw, 0f), 1f, "bitince yine kamera yönü (Fare modu)");
        }

        [Test]
        public void Takla_Dokunulmazlik_Ilk035sn()
        {
            var m = new HareketMotoru(Ninja());
            var g = new HareketGirdisi { Takla = true };
            var d = m.Adim(default, g, true, DT);
            g.Takla = false;
            Assert.IsTrue(d.Dokunulmaz);
            (_, d) = Sur(m, d, g, 0.25f);
            Assert.IsTrue(d.Dokunulmaz, "0,27 sn: dokunulmaz");
            (_, d) = Sur(m, d, g, 0.15f);
            Assert.IsFalse(d.Dokunulmaz, "0,42 sn: dokunulmazlık bitti");
            Assert.IsTrue(d.TaklaAktif);
        }

        [Test]
        public void Takla_Bekleme15sn_SonraTekrar()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, _, d) = TaklaAt(m, default, new HareketGirdisi());
            var (_, _, d2) = TaklaAt(m, d, new HareketGirdisi());
            Assert.IsFalse(d2.TaklaAktif);
            Assert.Less(YatayHiz(d2), 1f, "bekleme bitmeden ikinci takla yok");
            (_, d) = Sur(m, d, new HareketGirdisi(), deg.TaklaBeklemesi + 0.05f);
            var (yol, _, _) = TaklaAt(m, d, new HareketGirdisi());
            Assert.AreEqual(deg.TaklaMesafe, yol.magnitude, 0.15f, "1,5 sn sonra yeniden takla");
        }

        [Test]
        public void Takla_BasiliTutmakTekrarlamaz()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Takla = true }, deg.TaklaSure + deg.TaklaBeklemesi + 0.5f);
            Assert.IsFalse(d.TaklaAktif, "C basılı tutulursa ikinci takla başlamaz (yeni basış gerekir)");
        }

        [Test]
        public void Takla_HavadaOlmaz()
        {
            var m = new HareketMotoru(Ninja());
            var d = m.Adim(default, new HareketGirdisi { Takla = true }, false, DT);
            Assert.IsFalse(d.TaklaAktif);
        }

        [Test]
        public void Takla_SirasindaZiplamaYok()
        {
            var m = new HareketMotoru(Ninja());
            var d = m.Adim(default, new HareketGirdisi { Takla = true }, true, DT);
            (_, d) = Sur(m, d, new HareketGirdisi { Zipla = true }, 0.2f);
            Assert.LessOrEqual(d.Hiz.y, 0f, "takla sırasında zıplanmaz");
        }

        [Test]
        public void Takla_EgikkenOlur_BitinceEgikDevam()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Egil = true }, 0.2f);
            var (yol, _, d2) = TaklaAt(m, d, new HareketGirdisi { Egil = true });
            Assert.AreEqual(deg.TaklaMesafe, yol.magnitude, 0.1f, "eğikken de takla");
            (_, d2) = Sur(m, d2, new HareketGirdisi { Egil = true, Yon = Vector2.up }, 0.5f);
            Assert.IsTrue(d2.Egik, "Ctrl hâlâ basılı → eğik devam");
            Assert.AreEqual(0.76f, YatayHiz(d2), 0.02f);
        }

        // ---------- Kayma: koşarken Ctrl ----------
        /// Shift + W ile 1 sn koşar, sonra Ctrl'ye basar (basılı tutar) ve kayma bitene kadar sürer.
        static (Vector3 yol, float sure, HareketDurumu d) Kay(HareketMotoru m, HareketGirdisi sonra, bool kosarak = true)
        {
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Kos = kosarak }, 1f);
            var p = Vector3.zero; float t = 0f;
            d = m.Adim(d, sonra, true, DT); p += new Vector3(d.Hiz.x, 0, d.Hiz.z) * DT; t += DT;
            while (d.KaymaAktif && t < 5f) { d = m.Adim(d, sonra, true, DT); p += new Vector3(d.Hiz.x, 0, d.Hiz.z) * DT; t += DT; }
            return (p, t, d);
        }

        [Test]
        public void Kayma_KosarkenCtrl_Baslar_Mesafe35_Sure12()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (yol, sure, _) = Kay(m, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true });
            Assert.AreEqual(deg.KaymaSure, sure, 2 * DT, "~1,2 sn");
            Assert.AreEqual(3.5f, yol.z, 0.3f, "~3,5 m ileri");
        }

        [Test]
        public void Kayma_YururkenCtrl_NormalEgilme()
        {
            var m = new HareketMotoru(Ninja());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up }, 1f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Egil = true }, true, DT);
            Assert.IsFalse(d.KaymaAktif, "yürürken Ctrl = eğilme");
            Assert.IsTrue(d.Egik);
        }

        [Test]
        public void Kayma_DururkenShiftCtrl_KaymaYok()
        {
            var m = new HareketMotoru(Ninja());
            var d = m.Adim(default, new HareketGirdisi { Kos = true, Egil = true }, true, DT);
            Assert.IsFalse(d.KaymaAktif, "hız eşiğin altında → kayma yok");
        }

        [Test]
        public void Kayma_BitinceCtrlBasiliysa_Egik_DegilseAyakta()
        {
            var m = new HareketMotoru(Ninja());
            var (_, _, d) = Kay(m, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true });
            Assert.IsFalse(d.KaymaAktif);
            Assert.IsTrue(d.Egik, "Ctrl basılı → eğik devam");
            // Ctrl basıp hemen bırakmak da kaydırır; bitince ayakta
            var m2 = new HareketMotoru(Ninja());
            var (_, d2) = Sur(m2, default, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 1f);
            d2 = m2.Adim(d2, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, true, DT);
            Assert.IsTrue(d2.KaymaAktif, "bir kare Ctrl yeter");
            (_, d2) = Sur(m2, d2, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 1.5f);
            Assert.IsFalse(d2.KaymaAktif || d2.Egik, "bırakılmış → ayakta");
        }

        [Test]
        public void Kayma_YonKilitli()
        {
            var m = new HareketMotoru(Ninja());
            var (yol, _, _) = Kay(m, new HareketGirdisi { Yon = Vector2.right, Kos = true, Egil = true });
            Assert.AreEqual(0f, yol.x, 0.05f, "kayarken D basılsa da yön değişmez");
            Assert.Greater(yol.z, 3f);
        }

        [Test]
        public void Kayma_SirasindaGovdeKaymaYonunde()
        {
            var m = new HareketMotoru(Ninja());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 1f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, true, DT);
            (_, d) = Sur(m, d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true, KameraYaw = 90f }, 0.3f);
            Assert.IsTrue(d.KaymaAktif);
            Assert.AreEqual(0f, Mathf.DeltaAngle(d.Yaw, 0f), 1f, "fare dönse de gövde kayma yönünde");
        }

        [Test]
        public void Kayma_Bekleme1sn()
        {
            var deg = Ninja(); var m = new HareketMotoru(deg);
            var (_, _, d) = Kay(m, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true });
            // hemen yeniden koş + Ctrl bas → bekleme yüzünden kayma yok
            (_, d) = Sur(m, d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 0.4f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, true, DT);
            Assert.IsFalse(d.KaymaAktif, "bekleme bitmedi");
            (_, d) = Sur(m, d, new HareketGirdisi { Yon = Vector2.up, Kos = true }, deg.KaymaBeklemesi);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, true, DT);
            Assert.IsTrue(d.KaymaAktif, "1 sn sonra yeniden");
        }

        [Test]
        public void Kayma_SirasindaTaklaVeZiplamaYok()
        {
            var m = new HareketMotoru(Ninja());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 1f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, true, DT);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true, Takla = true, Zipla = true }, true, DT);
            Assert.IsTrue(d.KaymaAktif);
            Assert.IsFalse(d.TaklaAktif, "kayarken takla yok");
            Assert.LessOrEqual(d.Hiz.y, 0f, "kayarken zıplama yok");
        }

        [Test]
        public void Kayma_HavadaYok()
        {
            var m = new HareketMotoru(Ninja());
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up, Kos = true }, 1f);
            d = m.Adim(d, new HareketGirdisi { Yon = Vector2.up, Kos = true, Egil = true }, false, DT);
            Assert.IsFalse(d.KaymaAktif);
        }

        [Test]
        public void Takla_KurtGirdisizEtkilenmez()
        {
            // YurumeVarsayilan kapalı karakter (kurtlar) Egil / Takla göndermez → davranışı aynı kalır
            var deg = new HareketDegerleri(); var m = new HareketMotoru(deg);
            var (_, d) = Sur(m, default, new HareketGirdisi { Yon = Vector2.up }, 1f);
            Assert.AreEqual(deg.Hiz, YatayHiz(d), 0.01f);
            Assert.IsFalse(d.Egik || d.TaklaAktif || d.Dokunulmaz);
        }
    
        // Karakter takla sonunda bir anda öne ışınlanmasın: Fare modunda taklanın son
        // TaklaDonusSure'sinde gövde takla yönünden kamera yönüne yumuşak döner; bitişte tam kamera yönü, karede sıçrama yok.
        [Test]
        public void Takla_SonundaKameraYonuneYumusakDoner()
        {
            var m = new HareketMotoru(Ninja()); var deg = m.Degerler;
            var g = new HareketGirdisi { Yon = Vector2.down, KameraYaw = 0f, Takla = true };
            var d = m.Adim(default, g, true, DT); g.Takla = false;
            float onceki = d.Yaw, enBuyuk = 0f, t = DT;
            while (d.TaklaAktif && t < 3f)
            {
                d = m.Adim(d, g, true, DT); t += DT;
                enBuyuk = Mathf.Max(enBuyuk, Mathf.Abs(Mathf.DeltaAngle(onceki, d.Yaw))); onceki = d.Yaw;
                if (t < deg.TaklaSure - deg.TaklaDonusSure - 2 * DT) Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, d.Yaw)), 1f, $"{t:F2} sn: dönüş başlamadan gövde takla yönünde");
            }
            d = m.Adim(d, g, true, DT);
            enBuyuk = Mathf.Max(enBuyuk, Mathf.Abs(Mathf.DeltaAngle(onceki, d.Yaw)));
            Assert.AreEqual(0f, Mathf.DeltaAngle(d.Yaw, 0f), 1f, "bitince kamera yönü");
            Assert.Less(enBuyuk, 25f, "son kısımda karede en çok ~20° (önce bitişte 180° tek karede)");
            Assert.Greater(deg.TaklaDonusSure, 0.15f);
        }

        // ---------- Yönlü kaçınma ----------
        // Fare modunda: ileri / tuşsuz → takla (4 m, gövde yöne döner); geri / sol / sağ → kaçınma (gövde dönmez, klibin kendi yolu:
        // geri 2,1 m / 1,0 sn (klibin toparlanması kesilir), yan 1,87 m / 0,97 sn).
        static HareketDegerleri NinjaKacinma() => new HareketDegerleri { YurumeVarsayilan = true, YonluKacinma = true };

        [Test]
        public void Kacinma_Geri_GovdeDonmez_KisaYol()
        {
            var m = new HareketMotoru(NinjaKacinma()); var deg = m.Degerler;
            var g = new HareketGirdisi { Yon = Vector2.down, KameraYaw = 0f, Takla = true };
            var d = m.Adim(default, g, true, DT);
            Assert.AreEqual(KacisTuru.Geri, d.TaklaTuru);
            g.Takla = false;
            (_, d) = Sur(m, d, g, 0.3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(d.Yaw, 0f), 1f, "geri kaçınmada gövde öne bakar");
            var (yol, sure, _) = TaklaAt(new HareketMotoru(NinjaKacinma()), default, new HareketGirdisi { Yon = Vector2.down, KameraYaw = 0f });
            Assert.AreEqual(-deg.KacinmaGeriMesafe, yol.z, 0.1f, "~2,1 m geri");
            Assert.AreEqual(deg.KacinmaGeriSure, sure, 2 * DT, "~1,0 sn");
        }

        [Test]
        public void Kacinma_SagSol_KameraYonuneGore()
        {
            var deg = NinjaKacinma();
            var (sag, sure, d) = TaklaAt(new HareketMotoru(deg), default, new HareketGirdisi { Yon = Vector2.right, KameraYaw = 0f });
            Assert.AreEqual(deg.KacinmaYanMesafe, sag.x, 0.1f, "D → sağa 1,87 m");
            Assert.AreEqual(deg.KacinmaYanSure, sure, 2 * DT);
            var (sol, _, _) = TaklaAt(new HareketMotoru(deg), default, new HareketGirdisi { Yon = Vector2.left, KameraYaw = 90f });
            Assert.AreEqual(deg.KacinmaYanMesafe, sol.z, 0.1f, "kamera 90° (+X'e bakar) + A → sol = +Z");
        }

        [Test]
        public void Kacinma_IleriVeTussuz_Takla_CaprazdaBaskinEksen()
        {
            var deg = NinjaKacinma();
            var m = new HareketMotoru(deg);
            Assert.AreEqual(KacisTuru.Takla, m.Adim(default, new HareketGirdisi { Yon = Vector2.up, Takla = true }, true, DT).TaklaTuru, "ileri → takla");
            Assert.AreEqual(KacisTuru.Takla, m.Adim(default, new HareketGirdisi { Takla = true }, true, DT).TaklaTuru, "tuşsuz → takla");
            Assert.AreEqual(KacisTuru.Takla, m.Adim(default, new HareketGirdisi { Yon = new Vector2(0.7f, 0.71f), Takla = true }, true, DT).TaklaTuru, "ileri-sağ → takla");
            Assert.AreEqual(KacisTuru.Geri, m.Adim(default, new HareketGirdisi { Yon = new Vector2(0.6f, -0.8f), Takla = true }, true, DT).TaklaTuru, "geri-sağ (geri baskın) → geri");
            Assert.AreEqual(KacisTuru.Sag, m.Adim(default, new HareketGirdisi { Yon = new Vector2(0.8f, -0.6f), Takla = true }, true, DT).TaklaTuru, "sağ-geri (sağ baskın) → sağ");
            var (yol, _, _) = TaklaAt(new HareketMotoru(deg), default, new HareketGirdisi { Yon = Vector2.up });
            Assert.AreEqual(deg.TaklaMesafe, yol.z, 0.1f, "ileri takla yine 4 m");
        }

        [Test]
        public void Kacinma_Dokunulmaz_VeKapaliysaHepTakla()
        {
            var m = new HareketMotoru(NinjaKacinma());
            var d = m.Adim(default, new HareketGirdisi { Yon = Vector2.down, Takla = true }, true, DT);
            Assert.IsTrue(d.Dokunulmaz, "kaçınmanın başı dokunulmaz");
            var k = new HareketMotoru(Ninja());   // YonluKacinma kapalı
            Assert.AreEqual(KacisTuru.Takla, k.Adim(default, new HareketGirdisi { Yon = Vector2.down, Takla = true }, true, DT).TaklaTuru);
            var gy = new HareketDegerleri { YurumeVarsayilan = true, YonluKacinma = true, YonModu = YonModu.GidisYonu };
            Assert.AreEqual(KacisTuru.Takla, new HareketMotoru(gy).Adim(default, new HareketGirdisi { Yon = Vector2.down, Takla = true }, true, DT).TaklaTuru, "gidiş yönü modunda yüz zaten gidişte → takla");
        }
    }
}
