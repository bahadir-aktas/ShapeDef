// Efektler: tür seçimi (kurt → kan, duvar → kıvılcım, ıska → yok), iz ucu, halka sınırı,
// kurulum (ninjada AtisEfektleri + malzemeler, namlu_ucu, URP Decal açık).
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Oyun.Savas;
using Oyun.Silah;

namespace Oyun.Testler
{
    public class EfektTestleri
    {
        [Test] public void Tur_KurtKan_DuvarKivilcim_IskaYok()
        {
            Assert.AreEqual(EfektTuru.Kan, EfektHesap.Tur(new IsabetSonucu { Isabet = true, Carpti = true }));
            Assert.AreEqual(EfektTuru.Kivilcim, EfektHesap.Tur(new IsabetSonucu { Carpti = true }));
            Assert.AreEqual(EfektTuru.Yok, EfektHesap.Tur(new IsabetSonucu()));
        }

        [Test] public void IzSonu_CarptiysaNokta_YoksaMenzil()
        {
            Assert.AreEqual(new Vector3(1, 2, 3), EfektHesap.IzSonu(new IsabetSonucu { Carpti = true, Nokta = new Vector3(1, 2, 3) }, Vector3.zero, Vector3.forward, 60f));
            Assert.AreEqual(new Vector3(0, 0, 60), EfektHesap.IzSonu(new IsabetSonucu(), Vector3.zero, Vector3.forward * 2f, 60f));
        }

        [Test] public void Halka_Dolunca_EnEskisiniVerir()
        {
            var h = new Halka<string>(3);
            Assert.IsNull(h.Ekle("a")); Assert.IsNull(h.Ekle("b")); Assert.IsNull(h.Ekle("c"));
            Assert.AreEqual("a", h.Ekle("d")); Assert.AreEqual(3, h.Sayi);
        }

        [Test] public void Sonum_BirdenSifira()
        {
            Assert.AreEqual(1f, EfektHesap.Sonum(0f, 0.05f), 1e-5f);
            Assert.AreEqual(0.5f, EfektHesap.Sonum(0.025f, 0.05f), 1e-5f);
            Assert.AreEqual(0f, EfektHesap.Sonum(0.2f, 0.05f), 1e-5f);
        }

        [Test] public void Kurulum_NinjadaEfektler_MalzemelerVeNamlu()
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Karakterler/Ninja/Ninja_Oyuncu.prefab");
            var e = p.GetComponent<AtisEfektleri>();
            Assert.IsNotNull(e, "ninjada AtisEfektleri");
            Assert.IsNotNull(e.ParcacikEkle); Assert.IsNotNull(e.ParcacikKarisim); Assert.IsNotNull(e.IzMalzeme);
            Assert.IsNotNull(e.DelikMalzeme, "mermi deliği"); Assert.IsNotNull(e.KanLekeMalzeme, "kan lekesi");
            Assert.IsTrue(p.GetComponentsInChildren<Transform>(true).Any(t => t.name == "namlu_ucu"), "namlu_ucu soketi");
        }

        [Test] public void Kurulum_URPDecalAcik()
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            Assert.IsTrue(rd.rendererFeatures.Any(f => f is DecalRendererFeature && f.isActive), "PC_Renderer'da Decal");
        }
    }
}
