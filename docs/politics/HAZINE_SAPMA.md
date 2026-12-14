# Hazinedeki sapma: tohum 4 (POL-27)

POL-20 raporunda tohum 4'te hazine siyaset açıkken 1 054 207, kapalıyken 519 538 akçeyle bitiyordu. Aynı başlangıç, aynı bölgesel bot, iki koşu haftalık olarak yan yana yürütüldü.

## İlk ayrışan hafta

- **Hafta 21 (1600):** Venedik tahıl ruhsatı yürürlüğe giriyor (`Diplomacy` elçi teslimi). Ruhsatlı tahıl gümrük ödüyor; gümrük 53'e 52, fark +16 akçe/hafta. Rastgele dizi iki koşuda aynı kalıyor. Test: `PoliticsReportTests.SeedFourFirstDivergesWhenTheVeniceLicenceArrives`.
- 1660'a kadar fark küçük kalıyor (en çok ±25 bin).

## Büyük farkın kalemleri (1660–1690, sistem başına hazine değişimi)

| Kalem | Açık | Kapalı | Fark |
|---|---|---|---|
| Vergi tahsilatı (`RevenueBook.Collect`) | 3 453 165 | 2 665 636 | **+787 529** |
| · lonca resmi | 483 867 | 52 349 | +431 518 |
| · gümrük | 290 458 | 94 858 | +195 600 |
| · öşür | 2 605 948 | 2 445 229 | +160 719 |
| Yıl kapanışı (merkez payı) | −448 826 | −356 024 | −92 802 |
| Settlement | 159 666 | 196 156 | −36 490 |
| İstatistik/yönetim | −153 032 | −176 946 | +23 914 |

## Neden

Farkın çoğu tek bir özel yatırımın zamanlamasından geliyor. Ermeni tüccarın ilk dokuma tezgâhı (`weaver`) açık koşuda **1666**'da (hafta 3444), kapalı koşuda **1683**'te (hafta 4364) kuruluyor. Tezgâh kurulunca:

- bir seviyelik dokuma tezgâhının yasal hasılatı haftada ~23–30 bin akçe; şehirdeki diğer tüm binaların toplamına yakın;
- bez fiyatı 300'den 525'e sıçrıyor ve orada kalıyor;
- lonca resmi yılda ~200'den ~20 000'e çıkıyor (oran %2 değişmeden).

Siyaset katmanı tezgâhı kendisi kurmuyor. Hafta 21'den başlayan küçük nakit farkları yatırımcının eşik hesabını 17 yıl öne çekiyor. Sonuç, yatırım eşiğindeki kaotik duyarlılık ile tek tezgâhın orantısız hasılatının birleşimi.

## ECO için kanıt (katsayıyla örtülmedi)

1. Tek dokuma tezgâhının haftalık hasılatı (~24 bin) ve bez fiyatının 300 → 525 sıçraması ekonomi tarafında incelenmeli. Tohum 4, `HeadlessPolicy("regional")`, siyaset açık/kapalı; tezgâh haftaları 3444 ve 4364.
2. Yatırım kararı küçük nakit farklarına aşırı duyarlı; aynı tezgâh 17 yıl kayabiliyor.
3. Siyaset kolunda değişiklik yapılmadı; ruhsat geliri doğru ve tek yoldan geliyor.
