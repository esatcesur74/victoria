# Amsterdam naip meclisi (POL-05)

Amsterdam, POL-04'teki **tüccar naipleri** (`cumhuriyet`) biçimiyle yönetilir. Zümreler: naipler (`regentler`) 0,40 · tüccarlar 0,35 · loncalar 0,25. Bu bir oyun varsayımı. Tarihsel dayanak olarak Amsterdam naip yönetimi ve 1625'te kurulan Levant ticaret müdürlüğü araştırılmalı; sayılar ölçüm değildir.

## Karar

Meclis her 13 haftada bir pamuk alımına tutum seçer. Yalnız Amsterdam'ın görebildiği bilgiyi kullanır: kendi pamuk açığı (`Shortfall`) ve İzmir teslimleriyle oluşan güven (`Trust`). Oyuncunun gizli bilgisi kullanılmaz.

| Tutum | Teklif çarpanı | Ne zaman |
|---|---|---|
| Olağan (`open`) | 1,00 | Arz yeterli |
| Prim (`premium`) | 1,10 | Uzun açık, güven yerinde: loncalar baskın |
| Yönelme (`diversify`) | 0,85 | Uzun açık ve düşük güven: tüccarlar başka tedarikçi ister |

Açık haftaları her eksik haftada 1 artar, her dolu haftada 1 azalır (en çok 26).

## Mal ve para

Meclis pamuk stoğunu, hazineyi veya nakdi değiştirmez; yalnız `AmsterdamMarket.PolicyFactor` ile teklif fiyatını çarpar. Pamuk ve para yine yalnız `TradeSystem` üzerinden bir kez hareket eder (test `CouncilNeverMovesCottonOrMoney`).

## Kayıt

`SimState.Dutch` yeni alan. Eski kayıtta boş kalır, teklif sabit (çarpan 1). Yeni oyunda `SimState.Create` kurar.

## Ölçüm

- 376/376 test (7 yeni `AmsterdamCouncilTests`).
- Bölgesel 100 yıllık koşu 4/5, POL-04 ile aynı geçiş/azil. 4 numara: nüfus 2.239 → 2.255, kasa 711.037 → 706.277. Diğerleri değişmedi.
