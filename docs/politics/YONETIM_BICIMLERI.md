# Yönetim biçimleri (POL-04)

Sayılar oyun dengesi varsayımıdır. Tarihsel karşılıkları ayrıca araştırılmalı; isimler dönem havası için seçildi.

| Biçim | Avantaj | Dezavantaj | Kim seçebilir |
|---|---|---|---|
| Eyalet idaresi (`eyalet`, varsayılan) | Dengeli, ek bedel yok | Bastırma için yeniçeri ≥ 0,30 ağırlık ve ≥ 40 memnuniyet gerekir | Osmanlı şehirleri |
| Muhafız idaresi (`muhafiz`) | Bastırma her zaman tutar, yeniçeri +5 | Tüccarlar −8, himaye ve taviz %50 pahalı | Osmanlı şehirleri |
| Tüccar naipleri (`cumhuriyet`) | Tüccar ve lonca vergi tepkisi yarıya iner, tüccarlar +5, himaye ve taviz %30 ucuz | Garnizon yok, bastırma kapalı | Başka devletler (POL-05 Amsterdam) |

Değişiklik komutu `city_governance` (şehir, biçim): 800 akçe yerel hazine, 156 hafta kilit. Açık kriz varken değişmez. Naip yönetimi Osmanlı şehirlerine seçilemez.

## Aynı kararın karşılaştırması (Bursa, başlangıç)

| Karar | Eyalet | Muhafız | Naipler |
|---|---|---|---|
| Tüccar himayesi | 285 akçe | 428 akçe | 200 akçe |
| Ağır vergi, uzun vadeli siyasi hedef | eyaletten düşük değil, referans | daha düşük | daha yüksek |
| Lonca ayaklanmasını bastırma | başarısız (itibar −3) | başarılı (itibar −1) | seçilemez |

## Kayıt uyumluluğu

`LocalEstates.Governance` ve `GovernanceLockedUntil` yeni alan. Alanı olmayan kayıt `eyalet` ile açılır ve POL-03 davranışını aynen korur (test: `SavesWithoutAFormKeepTheProvincialRules`). Bölgesel koşunun `balance.csv` çıktısı POL-03 ile birebir aynı.
