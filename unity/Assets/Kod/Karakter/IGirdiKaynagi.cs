// Karakteri kim sürerse sürsün tek kapı.
// Oyuncu (klavye/fare), yapay zekâ (kurtlar), ağ (arkadaşın karakteri), test — hepsi HareketGirdisi üretir.
namespace Oyun.Karakter
{
    public interface IGirdiKaynagi
    {
        HareketGirdisi Oku();
    }
}
