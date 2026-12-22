# Venedik Senatosu ve tahıl ruhsatı (POL-15)

Sayılar ve zümre tepkileri oyun dengesi varsayımıdır. Tarihsel bağlam: Venedik 17. yüzyılda Levant tahılına bağımlıydı, Osmanlı tahıl ihracatını yasak mallar (memnu meta) arasında tutuyordu ve Venedik hattı Girit Savaşı yıllarında (1645–1669) verilerde kapalıdır. Buradaki "ruhsat" bunların birebir modeli değildir.

## Amsterdam'dan farkı

| | Amsterdam | Venedik |
|---|---|---|
| Yönetim | Naip meclisi (regentler, tüccarlar, loncalar) | Senato (patrizi .45, mercanti .35, arsenale .20) |
| İzlediği açık | Pamuk | Tahıl (venedik hattında buğday + arpa, haftalık ihtiyaç 6) |
| Talep | İskele önceliği (`dutch_berth`) | Tahıl ihraç ruhsatı (`grain_license`) |
| İzmir'in kazancı | Pamuğa %8 ek fiyat | Ruhsatlı tahıl başına 2 akçe ruhsat resmi, hazineye |
| Çeyrek taahhüdü | 78 birim pamuk | 52 birim tahıl |
| İzmir'deki bedel | Lonca pamuk önceliği verilemez | Ulema −4, köylüler +3, Frenk konsoloslukları +4; tahıl şehirden çıkar |

## Akış

1. **Senato talebi.** Venedik hattı açıkken Senato her 13 haftada bakar. En az 8 hafta tahıl açığı varsa ve zümre puanı olumluysa ruhsat ister. Yanıt `diplomacy` komutuyla (`accept`/`reject`), 8 hafta.
2. **İzmir'in teklifi.** Yeni seçim `diplomacy` hedef `venice` veya `amsterdam`, seçim `offer:grain_license`. Karşı tarafın kendi zümreleri karar verir: puan olumluysa antlaşma hemen başlar, değilse 26 hafta yeni teklif dinlenmez.
3. **Ruhsat.** 104 hafta boyunca yalnız Venedik hattında buğday ve arpa yasak mal sayılmaz; kaçak payı kesintisi kalkar. Diğer hatlar ve diğer mallar değişmez.
4. **Taahhüt ve yaptırım.** POL-07 düzeni aynen işler: tutulan çeyrek +3 nüfuz, eksik çeyrek −8, ikinci ihlal iptal ve 26 hafta `route:venice` ×0,5.
5. **Girit Savaşı.** Hat kapanınca ruhsat ihlalsiz askıya alınır; hat kapalıyken teklif yapılamaz.

## Aynı teklif, iki yanıt

`offer:grain_license` Amsterdam'da her güven düzeyinde reddedilir: Amsterdam Baltık tahılıyla beslendiği için zümrelerinin hiçbiri kazanç görmez. Venedik'te nüfuz 50 iken kabul edilir. Nüfuz 25'e düşerse tüccarlar ve tersane karşı çıkar, reddedilir. Aynı düşük nüfuzda 14 hafta tahıl açığı çeken Senato yine kabul eder (testler).

## Gümrük istisnası korunur

Frenk milletinin `customs_rate_override` değeri (%3) değişmez. Ruhsatlı tahıl da %3 öder, ruhsat resmi ayrı yazılır. Liman imtiyazı (`PortCharter`) kullanılmaz, böylece Hollanda ayrıcalığıyla çakışmaz. Test: ruhsattan önce ve 8 hafta sonra `CustomsRate(venice)` = 0,03.

## Ölçüm

- 421/421 test.
- Bölgesel koşu (`balance … --seeds 5 --policy regional`): bütün CSV dosyaları POL-14 ile birebir aynı. Bot diplomasiye yanıt vermiyor, Senato teklifleri düşüyor.

## Teslim haftası (POL-45)

Senato, bağlantı açıkken (`ArrivalFeed`) tahılın İzmir'den çıktığı haftaya değil Venedik'e vardığı haftaya bakar. Yoldaki yük kıtlık sayacını düşürmez; vardığı hafta düşürür. Bağlantı INT-18'de; o zamana kadar eski davranış (haftalık sevkiyat) sürer.
