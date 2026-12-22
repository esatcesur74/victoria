# Yüzyıllık siyasi denge raporu (POL-20)

Komut: `dotnet run --project src/Sim.Cli -c Release -- politics --seed 1 --seeds 5 --output reports`
Çıktı: `politics.csv` (her başlangıç için açık ve kapalı birer satır), `politics-resume.csv`.

## Yöntem

- Aynı beş başlangıç (tohum 1–5), bölgesel bot (`regional`), 1600–1700.
- **Açık:** POL-02–19 katmanı açık. Basit bir diplomatik yanıtlayıcı kabul edilebilir her teklifi kabul eder. Olay zincirleri, dilekçeler ve yerel krizler varsayılanla kapanır (bot yanıt vermez).
- **Kapalı:** `PoliticalLayer.Disable`: şehir zümreleri, Amsterdam/Venedik meclisleri, elçiler, dilekçeler ve olay zincirleri yok. Eski kayıtla aynı durum. Çekirdek yönetim (itibar, değerlendirme, azil) iki kipte de aynı.

## Sonuçlar

| Tohum | Kip | Sonuç | Hazine | Ort. destek | En düşük destek | Kriz | Antlaşma | Antlaşma haftası | İptal | Amsterdam reddi | Venedik reddi |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | açık | 1700 | 562524 | 55,21 | 40,04 | 0 | 29 | 3008 | 3 | 347 | 4 |
| 2 | açık | 1700 | 1312468 | 55,20 | 40,04 | 0 | 29 | 3016 | 4 | 347 | 6 |
| 3 | açık | 1700 | 284974 | 55,20 | 40,37 | 0 | 29 | 3016 | 2 | 347 | 2 |
| 4 | açık | 1700 | 258350 | 55,20 | 40,04 | 0 | 29 | 3016 | 1 | 347 | 0 |
| 5 | açık | 1700 | 136475 | 55,20 | 40,04 | 0 | 29 | 3016 | 2 | 347 | 2 |
| 1 | kapalı | 1700 | 19665 | 62,96 | 47,56 | – | – | – | – | – | – |
| 2 | kapalı | azil 1676 | 2364 | 62,86 | 47,54 | – | – | – | – | – | – |
| 3 | kapalı | 1700 | 2738 | 62,97 | 47,94 | – | – | – | – | – | – |
| 4 | kapalı | 1700 | 519538 | 62,96 | 47,94 | – | – | – | – | – | – |
| 5 | kapalı | 1700 | 54131 | 62,96 | 47,56 | – | – | – | – | – | – |

Olay zincirleri açık kipte beş koşuda da tamamlandı (2/2). Yerel ayaklanma haftası her koşuda 0.

**Tekrarlanan kararlar:** iki kipte de en sık komut botun her hafta verdiği `warehouse_sell:state_granary:barley` (5200 kez). Arka arkaya aynı komut zinciri en çok 1; döngüye giren siyasi karar yok. Amsterdam her 13 haftalık oturumda reddediyor (347 kez), çünkü güveni 25'in altında kalıyor.

**Kayıttan devam:** 1. tohum açık kipte 1650'de kaydedilip yüklendi ve 1700'e sürdürüldü. Sonuç kesintisiz koşuyla JSON olarak birebir aynı (hazine 562524). Ayrıca 2 yıllık bir test aynı denetimi her test koşusunda yapıyor.

## Sorunlar

1. **Amsterdam ilişkisi bot oyununda ölü.** Bölgesel bot Amsterdam'a pamuk göndermiyor, güven 25'in altına düşüyor ve Amsterdam 1612'den sonra hep reddediyor. Bütün antlaşmalar Venedik'ten geliyor.
2. **Yerel krizler hiç açılmıyor.** Destek en düşük 40'ta kalıyor; 13 hafta 15'in altı eşiğine bot oyununda hiç ulaşılmıyor. Kriz ancak oyuncu hatasıyla görünür. Eşik ya da tepkiler yeniden ayarlanmalı mı, karar gerekiyor.
3. **Siyaset açıkken destek ~8 puan düşük** (55 / 63). Zümreler şehirleri zorlaştırıyor; amaçlanan etki bu, ama ölçek oyuncu testinde doğrulanmalı.
4. **Antlaşma gelirleri büyük.** Açık kipte hazine 2–50 kat yüksek; 2 numara açıkken azilden kurtuluyor. Kaynak, tahıl ruhsatı resmi ile iskele kirası ve buna bağlı ticaret. Ruhsat resmi (2 akçe/birim) ve kira (150 akçe/çeyrek) muhtemelen fazla cömert.
5. **Tohumlar arası fark çok az.** Antlaşma haftası 4 koşuda aynı (3016): diplomasi katmanı rastgelelik kullanmıyor ve botun tahıl akışı tohumdan az etkileniyor. Karşı taraf kararları tekrarlanabilir olsun diye bu bilinçli, ama oyunda çeşitlilik düşük.
6. **Yanıtlayıcı basit.** Her teklifi kabul etmesi çatışma ve yeniden müzakere yollarını hiç sınamıyor; bunlar yalnız birim testlerinde var.

## Açık simülasyon ihtiyaçları

- ECO-18/ECO-19: Amsterdam pamuk ve Venedik tahıl piyasası bağlanırsa güven ve ihtiyaç ölçüleri gerçek arzdan gelmeli.
- QA: diplomasi kararları veren ikinci bir bot (reddeden, yeniden müzakere eden) ile karşılaştırma.
- INT: `Program.cs` içindeki `politics` alt komutu ve `TradeSystem` memnu meta koşulu ortak dosya değişikliği; onay gerekir.
- Veri: Kutsal İttifak yıllarında (1684–1699) Venedik hattı veride açık.
- Denge: kriz eşiği, ruhsat resmi ve kira değerleri oyuncu testinden sonra ayarlanmalı.

## Denge ayarı ve etkin bot (POL-20 sonrası, 2026-12-14)

Kullanıcı onayıyla rapordaki sorunlara göre ayar yapıldı (oyun varsayımı):

| Ayar | Önce | Sonra | Neden |
|---|---|---|---|
| Yerel ayaklanma eşiği | 15 | 27 (13 hafta) | Kriz hiç açılmıyordu; bot oyununda zümre memnuniyeti en düşük ~23–25. |
| Tahıl ruhsatı | sınırsız | haftada mal başına 4 birim | Ruhsat ihracatı serbest bırakıp hazineyi şişiriyordu. Kaçak akış kotayı aşıyorsa ruhsat bir şey değiştirmez. |
| Ruhsat çeyrek taahhüdü | 52 | 26 | Kotayla 52'ye ulaşılamıyor, her ruhsat iptal oluyordu. |
| Venedik iskele kirası | 150 | 100 / çeyrek | Gelir cömertti. |
| Düşük teslimat güveni | reddet | bekle | Amsterdam pamuk gelmediği için 347 kez "görüşmeyi kesiyordu". Yaptırım ve düşük nüfuz hâlâ reddettirir. |

Rapor üç kip koşuyor: `on` (teklifleri kabul eder), `active` (yeni test botu: kabul eder, krizlerde taviz ya da bastırma seçer, olay zincirlerinde ilk seçeneği alır, Venedik açken ruhsat elçisi gönderir), `off`.

| Tohum | on hazine | active hazine | off hazine | Kriz (on/active) | İptal (on/active) |
|---|---|---|---|---|---|
| 1 | 54681 | 84725 | 19665 | 20 / 19 | 1 / 1 |
| 2 | azil 1680 | azil 1681 | azil 1676 | 20 / 19 | 5 / 6 |
| 3 | 173646 | 180907 | 2738 | 12 / 10 | 1 / 1 |
| 4 | 1054207 | 1211318 | 519538 | 20 / 19 | 6 / 5 |
| 5 | 49706 | 48912 | 54131 | 20 / 19 | 1 / 1 |

- Amsterdam reddi 347'den 2'ye indi; Venedik reddi 0–10.
- Kriz yüzyılda üç kasabada ~20 (beş yılda bir karar). Destek açıkken 55, kapalıyken 63.
- 2 numara üç kipte de azilde bitiyor; siyaset açıkken 4–5 yıl geç.
- 1650 kaydından devam hâlâ birebir aynı. Bölgesel `balance` koşusu POL-19 ile aynı (4/5).
- Kalan sorun: 4 numaranın hazinesi açıkken iki katı. Kaynağı ayrıca incelenmeli.
