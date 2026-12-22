# Arabuluculuk sıklığı: 52 ve 104 hafta (POL-39)

Koşu: `politics --seed 1 --seeds 5`, aynı kod ve bot (`PoliticsReport.Decide`); yalnız `GuildMediation.Cooldown` farklı. Seçilen değer 104 hafta (f47073e) korunuyor.

| Mod | Arabuluculuk / yüzyıl | Kriz | Huzursuz hafta | Azil | Puan ort. |
|---|---|---|---|---|---|
| on (pasif) | 0 → 0 | 15.2 → 15.4 | 329 → 313 | 1 → 0 | 24 481 → 27 099 |
| active | 112 → 81 | 4.0 → 8.2 | 106 → 140 | 2 → 1 | 22 291 → 25 089 |
| liman | 199 → 119 | 17.6 → 17.0 | 303 → 277 | 1 → 0 | 29 823 → 33 362 |
| iaşe | 108 → 77 | 4.2 → 8.4 | 105 → 147 | 3 → 3 | 24 840 → 25 230 |
| lonca | 137 → 93 | 1.2 → 7.2 | 78 → 191 | 3 → 3 | 23 587 → 23 286 |
| off | — | aynı | aynı | aynı | aynı |

Toplam azil 10 → 7. Kayıt-devam kontrolleri (düz ve liman) birebir aynı.

## Okuma

- Karar sıklığı yaklaşık üçte bir azaldı (şehir başına ~3 yılda bir). Hedef buydu.
- Bedeli: arabuluculukla bastırılan krizlerin bir kısmı geri geldi (lonca 1 → 7, iaşe 4 → 8). Kriz sayısı hâlâ politikasız/pasif düzeyin (15) altında.
- Pasif oyuncu kazandı: yanıtsız anlaşmazlık (−4/−4) daha seyrek düşüyor, azil 1 → 0.
- Lonca stratejisi narh'a dayandığı için arabuluculuk aralığı uzayınca huzursuzluk arttı; strateji dengesi için ayrı ayar gerekmiyor, aziller hazineyle ilgili (POL-38).
