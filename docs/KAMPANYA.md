# Tek kayıt için 10–35 saatlik kampanya

13 Aralık 2026 · Tasarım hedefi ve geliştirme sırası

**Hedef** — Normal bir oyuncu tek bir kayıtla yaklaşık 18–22 saatte dönemi tamamlayabilsin. Hızlı ve ayrıntıcı oyun tarzları için ortak hedef aralığı 10–35 aktif saat. Oyuncu bundan daha hızlı bitirebilir veya süresiz serbest oynayabilir. Süreyi tutturmak için bekleme kilidi koymayacağız.

[Mevcut sürüm](../SPEC.md) İzmir'de 1600–1700 arasında çalışıyor. 1600–1850, her dönemi ayrı sınanacak tasarım önerisi. Önce İzmir'de 1600–1610 bölümünü sınayacağız. Bu belge mevcut kayıtların bitiş yılını değiştirmiyor.

## Oyuncunun ilk kararı

Hasat zayıf. İstanbul'a söz verilen buğdayın son teslim tarihi yaklaşıyor. Şehrin fırıncıları aynı buğdayı istiyor. Bir finansör, bir sonraki hasat gelirine karşılık ambar iyileştirmesini finanse etmeyi teklif ediyor.

| Tercih | İlk sonuç | Oyuncunun daha sonra takip edeceği sonuç |
|---|---|---|
| Önce ekmek | Yerel arz artar | Eksik teslim riski, merkezle ilişkiler, bir sonraki izin |
| Önce sevkiyat | İstanbul stoklarına mal ulaşır | Mahallede ekmek fiyatı, kuyruklar ve lonca tepkisi |
| Kefilli finansman | Depolama kaybı azalır, borç doğar | Vade, kefilin nüfuzu ve mali bağımsızlık |

Kredi bugün buğday yaratamaz. Depo yatırımı yalnız tamamlanma tarihinden sonraki kayıpları azaltır. Oyuncu bir seçimin ilk etkisini o hafta, siyasi ve mali sonucunu takip eden hasatta görebilmeli. Bu, önerilen bir deneme senaryosudur. Tarihsel bir hadise iddiası taşımaz.

## Tempo hesabı

52 hafta/yıl ile 250 yıl 13.000 haftadır. Mevcut bir saniyelik haftada 1× kesintisiz akış 3 sa 36 dk 40 sn eder. İlk denemede hafta başına 6 saniyeyi mevcut 1 saniyelik kontrol grubuyla karşılaştır. Ekonominin zaman adımını değiştirme.

| Tarz | Hız | 250 yıl akış | Yıl başına aktif duraklama varsayımı | Toplam |
|---|---|---|---|---|
| Hızlı | 4× | 5 sa 25 dk | 66 sn | 10 sa |
| Normal | 2× | 10 sa 50 dk | 120 sn | 19 sa 10 dk |
| Ayrıntılı | 1× | 21 sa 40 dk | 180 sn | 34 sa 10 dk |

Hesap yalnızca planlama içindir. Oyun akarken yapılan işlemler iki kere sayılmaz. 2× hızda ilk 10 yılın karşılığı 26 dakika akış ve 20 dakika inceleme. Oyuncunun her yıl iki dakika menüde kalması gerekmez. Hız değiştirme serbesttir.

**Prototip kararı** — 10 yıllık bir bölüm için 40–55 dakika ve 10–20 anlamlı seçim fırsatı dene. Önemli seçim, maliyet veya siyasi sonuçları farklı en az iki uygulanabilir yol sunar. Bir işlemi teyit etmek, art arda aynı izni reddetmek veya sıradan stok emri vermek ayrı seçim sayılmaz.

### İlk ölçüm

13 Aralık'taki yerel denemede `full`, `caretaker`, tohum 1 ile 520 hafta tamamlandı. Son nüfus 2.582, hazine 578.833 akçe. Kayıttaki otomatik komutlar arasında 1.885 izin kararı (1.883 ret), 1.560 ambar satış emri ve 9 olay seçimi vardı. Bu yalnız bir otomatik denemedir. Oyuncunun tıklama sayısını veya gerçek oynama süresini ölçmez.

İlk sadeleştirme adayı tekrarlanan izinlerdir. Aynı yatırımcı, yapı, arsa ve koşullara sahip başvuruları grupla. İş gücü, fiyat, finansman veya siyasi etki anlamlı ölçüde değişince yeniden göster. Oyuncu isterse her başvuruyu inceleyebilsin. Ambar için bir sonraki hasada kadar geçerli, iptal edilebilir bir satış kuralı sun. Yalnızca geri döndürülemez acil konularda zorunlu duraklama kullan.

## Beş dönemde değişen kararlar

Her dönemin kendi oynanabilir örneği ve ölçümü gerekir. Bir sonraki tarih aralığı içerik ve denge testini geçmeden varsayılan kampanyayı uzatma.

| Dönem | Oyuncunun büyük kararı | Bir sonraki döneme devreden sonuç |
|---|---|---|
| 1600–1650 | Yerel gıda arzı mı, merkez kotası mı? | Güven, borç, ambar kapasitesi ve mahalle fiyatları |
| 1650–1700 | Vergi gelirini şimdi mi almalı, denetimi elde mi tutmalı? | Kefillerin gücü, kamu geliri, tüccar bağımlılığı |
| 1700–1750 | Hangi ödeme ağını ve hangi kurumu desteklemeli? | Kredi maliyeti, ortaklar ve bulaşıcı ödeme riski |
| 1750–1800 | Yerel ustalara mı, su gücüne mi, ithal makineye mi yatırım yapmalı? | Üretim maliyeti, teknik bilgi, göç ve lonca desteği |
| 1800–1850 | İhracat, mekanizasyon ve konut arasında kaynakları nasıl bölmeli? | İstihdam, konut baskısı, dışa bağımlılık ve mali dayanıklılık |

### Ortak kurallar

- **Coğrafya ve maliyet.** Yerel girdi, ücret, yakıt, taşıma ve vergiyi ayrı göster. Yerel zeytin zaten ucuzsa aynı nedenle ikinci bir maliyet indirimi verme. Ağır makineler geldiğinde kömürün, su gücünün ve ulaşımın değeri talep üzerinden değişsin.
- **Siyasi yetki.** Şehir yöneticisi karar, dilekçe ve itiraz arasından yetkisine göre seçim yapar. Devletin yönetim biçimi, yerel kurumlar ve siyasi destek seçenekleri etkiler. Her bonusun ve maliyetin kaynağı görünür olsun. Devlet değiştiğinde coğrafya kalır, kamu yetkileri yeniden hesaplanır.
- **Yenilik.** Bir gelişmenin dünyada ortaya çıkması, haberinin ulaşması, yerel deneme ve yaygınlaşma ayrı aşamalardır. Öncü şehir yüksek yatırım riskine karşı erken kazanç elde eder. Geç benimseyen, bilgi ve kurulum maliyetinden tasarruf edebilir. Yeni bir yöntem hiçbir şehirde otomatik olarak en kârlı seçenek sayılmaz.
- **Finans.** Yerel hukuk, kurum türü, vade, borçlu, alacaklı ve kefil kayda girer. Tüm ülkelere aynı banka modeli verilmez. Geri ödenmeyen borcun kaybı birinin bilançosuna yansır. Bir kentteki ödeme sorununu başka bir limanın kredi maliyetine kadar izleyebilmeliyiz.
- **Tarihsel kapsam.** Yeni kurum, teknoloji ve sözleşme için bölge, dönem, tarihsel kaynak ve oyun varsayımı ayrı kaydedilir. Alternatif tarih modunda bile gerekli bilgi, enerji ve sermaye koşulları korunur.

## Geliştirme sırası

| Adım | Parçalar ve çalışma alanı | Bittiğini nasıl anlarız? |
|---|---|---|
| 0 · Temel ölçüm | Oyun saati, kayıt sürümü, komut sayımı, 100 yıllık karşılaştırma | Aynı komutlar her hızda aynı sonuca ulaşır. Eski kayıtlar açılır. |
| 1 · İzmir–İstanbul | İzmir için iki mahalle, İstanbul için sınırlı buğday stoğu, bir sevkiyat ve bir kredi | Aynı kötü hasat üç ayrı sonuç üretir. Borç veya yük iki kez hesaba geçmez. |
| 2 · Ülke ve ağ | Yetkiler, kaynak haritası, yönetim etkileri, kentler arası maliyetler | İkinci devlet ve ticaret ortağı eklenince tek bir ürünün fiyat farkı açıklanır. Yeni şehir eklemek eski kaydı bozmaz. |
| 3 · Siyaset ve finans | Tüccar haneleri, himaye, kefalet, atamalar, dönemsel finans kurumları | Finansör değişince siyasi destek ve kredi şartları değişir. İflas zinciri izlenebilir. |
| 4 · Bilgi ve üretim | Bölgesel yenilik, uzman hareketi, atölye, su gücü ve buhar | Erken yatırımın hem kazandığı hem maliyet yüzünden kaybettiği senaryolar vardır. |
| 5 · Tam dönem | 1700 sonrasına içerik, 13.000 hafta, kent büyümesi, 1850 değerlendirmesi | Her dönemde karar yoğunluğu ve uzun vadeli denge doğrulanır. Oyun süresi gerçek oyuncularla ölçülür. |

İlk sürümde yalnız İzmir ayrıntılı 3D şehir olarak kalır. İstanbul'u önce sınırlı bir karşı pazar olarak simüle et. Ardından karşılaştırma için farklı bir devlet ve ticaret düzeni olan Amsterdam'ı ekle. Yeni yönetim biçimlerini doğrulamadan bütün şehirleri aynı kapsama taşıma. İlk test aşamasında arayüzün sanat yönü ve ikinci sanayileşme dalgası kapsam dışında.

## Oynanış testi ve karar kuralları

1. Aynı başlangıç koşuluyla 1600–1610'u dene. İlk turda altı oyuncu, her tempo için üç kişi. Sıra ve öğrenme etkisini azaltmak için ikinci turda eşdeğer farklı bir hasat senaryosuyla hızları değiştir. İlk önemli seçime kadar geçen zamanı, en uzun amaçsız beklemeyi ve tekrarlı işleri not al.
2. İçerik hazır olduğunda 1700 ve 1825 için hazırlanmış durumlarla 10'ar yıllık bölümleri sına. Her bölümde oyuncunun son kararının kazananını, kaybedenini ve maliyetini anlatabildiğini kontrol et. Erken dönem ortalamasını 25 ile çarparak sonuç açıklama.
3. Nihai testte farklı oyun tarzlarından en az 20 bağımsız tamamlanmış kayıt hedefle. Tam kayıtların en az %80'i 10–35 aktif saat, medyan 18–22 saat olsun. Başlatılan, terk edilen, erken azille biten ve hızlı tamamlanan kayıtları ayrı raporla. Erken terkleri saklama. Bunlar ilk ürün eşikleridir.
4. Süre hesabı yerel tutulur. Yükleme, pencere arka plandayken geçen zaman ve hareketsiz uzun molalar ayrı sayılır. Okuma sırasında yanlışlıkla düşülen zamanı test notuyla düzelt. Aynı kaydın birden fazla oturumunu birleştir. Geri yükleme sonrası tekrar oynanan dakikaları bir kez say ve ayrıca işaretle.
5. Süre kısa ve oyun boşsa yeni siyasi veya finansal sonuçlar ekle. Süre uzunsa önce rutinleri azalt. Sıkıcı geçen 50 yılı gerekirse kampanyadan çıkar. Yalnız 1850'ye ulaşmak için 35 saatlik üst hedefi büyütme.

## Tekrar üretim

Depo kökünde .NET 8 ile çalıştır.

```powershell
dotnet test src/Sim.Tests/Sim.Tests.csproj -c Release -m:1
dotnet build game/Victoria.csproj
.\Izmir-1600.cmd --smoke-test
dotnet run --project src/Sim.Cli -c Release -- run --scenario full --years 10 --policy caretaker --seed 1 --output reports/tempo/demo --save reports/tempo/demo-state.json
```

Bu komutlar bugünkü oyunu denetler. Önerilen yeni sistemleri, insan kararlarını veya 250 yıllık içerik kapsamını doğrulamaz.
