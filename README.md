# ShapeDef

[![Testler](https://github.com/bahadir-aktas/ShapeDef/actions/workflows/testler.yml/badge.svg)](https://github.com/bahadir-aktas/ShapeDef/actions/workflows/testler.yml)

Dalga dalga gelen düşmanlara karşı üs savunmaya dayanan, karakter ve build çeşitliliğini merkeze alan bir aksiyon oyunu. Unity 6 ve C# ile geliştiriliyor; şu anda tek kişilik, oynanabilir bir prototip.

![Oynanış: ninja kurtlarla önce tabanca, sonra katanayla dövüşüyor, geri çekiliyor ve dalga bitince marketten alışveriş yapıyor](gorseller/oynanis.gif)

## Oyun

Oyuncu, haritadaki üssü art arda gelen düşman dalgalarına karşı savunur. Öldürülen düşmanlar ve tamamlanan dalgalar para kazandırır; bu para marketten karakteri güçlendirmek, üssü onarmak ve savunmayı geliştirmek için harcanır. Üs yıkılırsa oyun kaybedilir.

## Strateji

İyi dövüşmek tek başına yetmez; dalgalar büyüdükçe doğru kararlar belirleyici olur.

- **Konum alma.** Düşmanların bir bölümü üsse yürür, bir bölümü doğrudan oyuncunun peşine düşer. Oyuncu, üssün önünü kesebileceği ama kuşatılmayacağı yeri seçmelidir.
- **Hedef önceliği.** Üsse saldıran düşman ile peşindeki düşman arasında hangisinin önce durdurulacağı, dalganın sonucunu değiştirir.
- **Doğru zamanda doğru harcama.** Para sınırlıdır: güçlenmek, üssü onarmak ya da zor bir an için hazırlık yapmak arasında seçim gerekir. İlk dalgalardaki tercihler, sonraki dalgalara hangi güçle girileceğini belirler.
- **Risk yönetimi.** Market dalga sırasında da açıktır ancak oyun durmaz; alışverişe gitmek, üssü bir süre savunmasız bırakmaktır. Ölmek de eldeki paranın bir bölümünü kaybettirir.

## Tasarım hedefleri

- **Farklı oynanan karakterler.** Her karakter ayrı bir oyun tarzı sunar. Yeni bir karakter "daha güçlü" değil, "farklı" demektir.
- **Build çeşitliliği.** Geliştirmeler sabit bir sırayla dayatılmaz. Oyuncu kendi dizilişini kurar; birbirini tamamlayan seçimler ödüllendirilir.
- **Karaktere özel market.** Üs onarımı ve can gibi genel ürünlerin yanında her karakterin kendi tarzına uygun ürünleri bulunur.
- **Tek doğru yolun olmaması.** Farklı dizilişlerle kazanılabilir. Kötü seçimlerin bedeli vardır, ancak hiçbir seçim oyunu tek başına çözmez.
- **Anlamlı zorluk.** Zorluk yalnız düşmanın canı ve hasarıyla değil; düşman sayısı, tür karışımı, geliş yönü ve dalga temposuyla artar.
- **Birlikte oynanış.** Asıl hedef, arkadaşların aynı üssü birlikte savunduğu çok oyunculu moddur.

## Durum

| Oynanabilir | Planlanan |
|---|---|
| 5 dalga, 2 düşman türü | Yeni harita ve daha fazla dalga |
| Bir karakter: katana serisi ve tabanca | Yeni karakterler ve düşmanlar |
| Eğilme, takla, kayma | Karaktere özel market ve build'ler |
| Üs, para, 5 ürünlü market | Çok oyunculu ortak oyun |

## Geliştirme süreci

Oyunun tasarımı, özellik kararları ve oynanış denemeleri bana ait. Kod, bu kararlara göre Claude Code ile yazılıyor; otomatik testlerle ve oynanarak doğrulanıyor.

Karakterler de yapay zekâ desteğiyle hazırlandı:

1. Tasarım fikri, ChatGPT ile iki boyutlu görsele dönüştürüldü.
2. Görselden Hunyuan3D ile üç boyutlu model üretildi.
3. Model Blender'da oyun için hafifletildi, ölçeklendi ve iskelete bağlandı.
4. Unity'ye aktarılıp animasyonlarla birleştirildi.

Silahlar da benzer biçimde hazırlandı. Katana ve kını Hunyuan3D ile üretildi. Tabancanın tasarımı kendi çizimimle başladı; son hâli, verdiğim tarife göre Claude'un Blender'da hazırladığı seçenekler arasından seçildi.

Projenin başlıca aşamaları ve tasarım kararları [geliştirme günlüğünde](GELISTIRME_GUNLUGU.md).

## Bu repoda ne var?

- `unity/Assets/Kod`: oyunun C# kodu
- `unity/Assets/Testler`: otomatik testler
- `cekirdek`: Unity kurmadan çalıştırılabilen bölüm (dalga sistemi, düşman davranışı ve skor)

Üç boyutlu modeller ve animasyonlar bu repoda yer almaz. Animasyonların bir kısmı dosya olarak paylaşılmasına izin verilmeyen kaynaklardan geldiği için oyun bu repodan doğrudan oynanamaz.

## Testler

Çekirdek testleri için yalnız [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir. Reponun ana klasöründe:

```
dotnet test cekirdek
```

Diğer testler Unity 6 (6000.6.5f1) ister. Bir bölümü bu repoda bulunmayan sahne ve modelleri denetler; bunlar yalnız tam projede geçer, burada başarısız olur.

## Lisans

Kod incelenmesi için paylaşılıyor; tüm hakları saklıdır.
