# Geliştirme günlüğü

ShapeDef'in tasarımdan bugünkü prototipe kadar geçtiği başlıca aşamalar, oyunu biçimlendiren kararlar ve yolda karşılaşılan sorunlar.

- [Aşamalar](#aşamalar): ne zaman ne eklendi. En yeni aşama en üstte.
- [Tasarım kararları](#tasarım-kararları): oyun neden böyle.
- [Karşılaşılan sorunlar](#karşılaşılan-sorunlar): ne ters gitti, nedeni neydi, nasıl çözüldü.

## Aşamalar

### Aralık 2026

- **23 Aralık: Kodun paylaşıma hazırlanması.** Oyunun Unity gerektirmeyen kuralları (dalga sistemi, düşman kararları, skor) ayrı bir çekirdek hâline getirildi. Bu bölümün 49 testi, Unity kurmadan tek komutla çalışıyor.
- **23 Aralık: Vuruş ağırlığı.** Kılıç isabet ettiğinde kılıç ve vurulan düşman çok kısa bir an duruyor: normal vuruşta 0,055, serinin son vuruşunda 0,1 saniye.
- **1 Aralık: Akıcı geçişler.** Katana serisindeki her vuruşun geçiş süresi ayrı ayrı ayarlandı (0,10 ile 0,20 saniye arası). Takla yönü ve kamera düzeltildi.

### Kasım 2026

- **22 Kasım: Kın ve kılıcı çekme.** Katana sırttaki kından bir saniyede çekiliyor. Hazır animasyonda el kabzaya ulaşmıyordu; aradaki 30 santimetreyi, kolun duruşunu oyun sırasında hesaplayan ters kinematik (IK) kapatıyor.
- **22 Kasım: Katana serisi.** Dört vuruşluk seri ve son vuruşta sersemletme eklendi. İsabet, kılıcın havada izlediği gerçek yoldan hesaplanıyor.
- **21 Kasım: Dalga sonu ve sesler.** Dalganın bittiğini bildiren gösterge ve sesi, hızlı düşmanın adım ve vuruş sesleri eklendi.
- **20 Kasım: Hareket.** Eğilme, takla ve koşarken kayma, animasyonlarıyla birlikte oyuna girdi.
- **19 Kasım: Baştan sona oynanabilen ilk sürüm.** Hazırlık, dalga, alışveriş ve sonuç ekranı ilk kez bir araya geldi. Katana da aynı gün karakterin eline verildi.
- **19 Kasım: Para ve market.** Öldürme ve dalga ödülleri, beş ürünlü market, skor tablosu ve ölünce bedelini ödeyerek dalgayı tekrarlama eklendi.
- **19 Kasım: Düşman ve dalgalar.** Üsse yürüyen, yakından geçen oyuncuya dönen ve saldırısından kaçılabilen ilk düşman; oyuncuyu kovalayan hızlı ikinci düşman; beş dalgalık sistem.
- **19 Kasım: Silah sesleri.** Tabancanın sesi, gerçek bir 9 mm tabanca kaydından hazırlandı. Kaydın tiz ve bas uçları kesildi, yankısı kısaltıldı; ortaya susturuculu bir silahın bastırılmış sesi çıktı.
- **19 Kasım: Vuruş hissi.** İsabet işareti, hasar sayıları, düşmanın vurulduğu yere göre tepkisi, namlu alevi ve mermi izi eklendi.
- **18 Kasım: Tabanca.** Nişan alma, ateş etme, şarjör değiştirme ve bölgeye göre hasar; karakterin silahı iki elle doğru tutması.
- **17 Kasım: İlk düşman modeli.** Kurt, 1,5 milyon üçgenlik kaynak modelden 20 bin üçgene indirildi; yüzey ortalama yarım milimetre kadar değişti. Işıyan gözler ve saldırırken ağzı açan bir çene kemiği eklendi.
- **15 Kasım: Unity 6'da ilk karakter.** Karakter modeli oyuna aktarıldı. Koşma, zıplama ve omuz üstü kamera için kendi hareket kodu yazıldı.
- **15 Kasım: Modelleri oyuna hazırlama.** Her modelin geçtiği ortak bir yol kuruldu: ölçek, hafifletme, ayrıntıların dokuya aktarılması, iskelet, deneme yürüyüşü. Dokular 4K'dan 2K'ya küçültülünce karakterin bellekteki yeri 53 MB'tan 13 MB'a indi, oyun mesafesinde fark görülmedi.
- **15 Kasım: Oyun motoru.** Godot, Unity ve Unreal karşılaştırıldı. Unity 6, hazır insan animasyonlarını farklı karakterlere uygulayabildiği ve efekt, kaynak, performans dengesi iyi olduğu için seçildi.
- **14 Kasım: İlk model denemesi.** Bir kurt karakteri Blender'da kodla üretildi; kasları, duruşu ve kürkü bölge bölge kuruldu. Yöntem istenen kaliteye ulaşamadığı için ertesi gün, görselden üretilen modellere geçildi.
- **13 Kasım: Tasarım.** Oyun döngüsü, karakterler, düşmanlar, ekonomi ve arayüz için özellik listesi çıkarıldı; ilk sürüme girecekler seçildi.

## Tasarım kararları

Oyunun bugünkü hâlini belirleyen seçimler ve nedenleri. Parantez içindeki tarih, kararın alındığı gündür.

### Oyunun çerçevesi

- **Savunulacak bir üs var** (13 Kasım). Korunacak bir yer olmayınca oyun, düşmandan uzaklaşıp ateş etmeye dönüşüyor. Üs, oyuncuya yalnız kaçarak çözemeyeceği bir hedef veriyor.
- **Zorluk yalnız düşmanın hasarıyla artmıyor** (13 Kasım). Yalnız hasar artsaydı oyuncu bir şey öğrenmeden daha çabuk ölür, marketten aldıkları da anlamını yitirirdi. Bu yüzden dalgalar düşman sayısı ve tür karışımıyla büyüyor; en zor dalgadan önce bilerek daha hafif bir dalga geliyor.
- **Ölmek oyunu bitirmiyor ama bedeli var** (13 Kasım). Oyuncu dalganın başına dönüyor ve parasının dörtte birini kaybediyor. Aynı zorlukta büyük olasılıkla yine öleceği için dalga her ölümde biraz hafifliyor; para kaybı da bilerek ölmeyi kârsız kılıyor.

### Hareket ve kamera

- **Hareket kodu hazır paketten gelmiyor** (15 Kasım). Oyuna birbirinden farklı yapıda karakterler girecek ve hepsine uyan hazır bir paket yok. Bu yüzden ortak bir hareket kodu yazıldı; her karakter kendi hız ve zıplama değerlerini ayrı bir ayar dosyasından alıyor. Kod sahneye bağlı olmadığı için otomatik testlerle denenebiliyor.
- **Kamera karaktere yakın** (15 Kasım). Yakın ve uzak iki açı yan yana karşılaştırıldı. Ekrana daha az nesne girdiği için yakın olan seçildi: kamera, karakterin üç metre arkasında ve omuz üstünde duruyor.
- **Dayanıklılık çubuğu yok** (15 Kasım). Hareket klasik ve sade tutuldu. Koşmak bir kaynağı tüketmiyor; takla ve kaymayı yalnız kısa bir bekleme süresi sınırlıyor.

### Market ve para

- **Market her zaman açık, oyun durmuyor** (13 Kasım). Dalga sürerken alışverişe gitmek bir risk; son anda yetişen bir alım ise dalgayı kurtarabiliyor.
- **Tabanca bilerek düşük hasarla başlıyor** (19 Kasım). Güçlenme oyunun başında hazır verilmesin, oyun içinde kazanılsın istendi. Hasar marketten üç kademede artıyor.
- **Katanayla öldürmek daha çok kazandırıyor** (22 Kasım). Yakın dövüşte risk daha yüksek, ödülü de öyle: bir kurt katanayla 110, tabancayla en çok 100 para getiriyor.

### Düşmanlar

- **İki düşman, iki ayrı baskı** (19 Kasım). Kurt üsse yürüyor, yakınından geçen oyuncuya dönüyor. Boksör tavuk ise üsse bakmadan oyuncuyu kovalıyor; sürekli geri çekilerek ateş etmek tek başına yetmesin diye eklendi.
- **Düşmanlar saldırmak için sıra beklemiyor** (19 Kasım). İlk taslakta aynı anda saldırabilen kurt sayısı sınırlıydı, ama bekleyen kurtlar doğal durmuyordu. Sınır kalktı; onun yerine her kurt saldırısından kaçılabilecek bir an bırakıldı. Geri yürümek yetmiyor, koşarak uzaklaşmak gerekiyor.

### Dövüş

- **Vururken hareket edilebiliyor** (22 Kasım). İlk denemede savuruş oyuncuyu yerine kilitliyordu ve tek kurda karşı bile hasar almamak çok zordu. Şimdi vururken yavaşlayarak yürünebiliyor. Sonradan eklenen vuruş duraksamasında da ayaklar durmuyor; vurup geri çekilme bozulmasın.
- **Düşman sınırsız sersemletilemiyor** (22 Kasım). Üst üste vurarak düşmana hiç saldırı fırsatı vermemek mümkündü. Sersemletmeyi kaldırmak yerine sınır kondu: kısa sürede üçüncü kez sendeleyen düşman, bir süre vurulsa da saldırısını sürdürüyor. İlk ayar daha katıydı ve dövüşü gereğinden zorlaştırdığı için gevşetildi.
- **Silah sesleri bilerek kısık** (19 Kasım). Art arda ateş ederken ses oyuncuyu yormasın istendi. Ateş sesi yarı düzeyde çalıyor, şarjör sesi onun da belirgin biçimde altında.

### Vazgeçilenler

- **Yürürken ayrı kılıç vuruşları** (1 Aralık). Birkaç animasyon seti denendi, görüntüyü iyileştirmediği için var olan seri korundu.
- **Dört ayaklı hızlı düşman** (19 Kasım). Geri çekilerek ateş eden oyuncuyu zorlayacak düşman, önce dört ayaklı bir kurt olarak düşünülmüştü. Bu görevi, iki ayak üstünde koşan boksör tavuk üstlendi.
- **İsabet sesi** (19 Kasım). Her isabette çalan ses, silahın kendi sesini bastırıyordu. Kaldırıldı; isabeti ekrandaki işaret ve hasar sayısı bildiriyor.
- **Tabancada seri atış** (18 Kasım). İlk tarifte vardı, bu silah için gerekli görülmedi. Tabanca yalnız tek tek ateş ediyor.
- **Zıplayarak hızlanma** (15 Kasım). Art arda zıplayarak hız kazanma denendi; üçüncü şahıs kamerayla iyi hissettirmediği için kapatıldı.
- **Süreli güçlendirmeler** (13 Kasım). Kalıcı geliştirmelerin yanında kısa süreli bir güç tercih edilmeyecekti; daha tasarım aşamasında çıkarıldı.

## Karşılaşılan sorunlar

Oynarken, ölçerken ve test ederken ortaya çıkan dört sorun ve onlardan çıkan dersler.

### Kafaya değmeyen mermi kafa vuruşu sayılıyordu (19 Kasım)

- **Sorun:** Kurdun başının yanından geçen mermiler de bazen kafa isabeti veriyordu.
- **Neden:** Mermi, modelin kendisine değil onu temsil eden görünmez kutulara çarpar. Kafa kutusu tek parçaydı ve bilerek büyütülmüştü; ölçülünce %49'unun boşluk olduğu görüldü.
- **Çözüm:** Büyütme kaldırıldı, kafa iki kutuya bölündü: kafatası ve burun. Boşluk %19'a indi.
- **Ders:** İsabet alanı göz kararıyla değil, ölçülerek ayarlanmalı. Bu ölçüm artık tam projedeki otomatik testlerden biri.

### Tavuğun yüzüne atılan mermi gövdeye sayılıyordu (19 Kasım)

- **Sorun:** Boksör tavuğu kafasından vurmak çok zordu; yüzüne gelen mermi gövde hasarı veriyordu.
- **Neden:** Kafa kutusu yalnız 11 × 13 santimetreydi, boyun kutusu da yüzün önüne taşıyordu.
- **Çözüm:** Kafa kutusu modelin kendi yüzeyinden ölçülerek yeniden kuruldu (33 × 31 × 34 santimetre), yüzü örten parça kaldırıldı.
- **Ders:** Bir karakterde doğru çalışan ayar, vücut oranları farklı bir karaktere olduğu gibi taşınamıyor.

### Tavuk saniyede 17 kez yere basıyordu (21 Kasım)

- **Sorun:** Adım sesi ayağın yere değdiği ana bağlanacaktı. Ölçülünce saniyede 17 basış çıktı; hepsine ses vermek adımları kesintisiz bir gürültüye çevirirdi.
- **Neden:** Tavuk küçük ama çok hızlı. Koşu animasyonu, hızına yetişsin diye yaklaşık 5,7 kat hızlı oynatılıyor.
- **Çözüm:** Ses her üç basışta bir çalıyor, saniyede altıdan az. Yine gerçek bir basışa denk geldiği için koşuyla uyumlu kalıyor.
- **Ders:** Gerçeğe birebir uyan ses, her zaman kulağa doğru gelen ses olmuyor.

### Yarım kalan takla, dirilince devam ediyordu (20 Kasım)

- **Sorun:** Takla ya da kayma sırasında ölen oyuncu, dirildiğinde aynı hareketi ve hızı sürdürüyordu.
- **Neden:** Ölünce hareket kodu duruyor, dirilince kaldığı yerden yeniden başlıyordu. Yarım kalan hareketi kimse silmiyordu.
- **Çözüm:** Dirilirken takla, kayma, eğilme ve hız sıfırlanıyor. Hata geri gelirse yakalayacak iki test eklendi.
- **Ders:** Özellikler tek tek çalışırken birleştikleri yerde bozulabiliyor. Bu hata oynarken değil, hareket sistemi bittikten sonra yapılan ayrıntılı kontrolde bulundu.
