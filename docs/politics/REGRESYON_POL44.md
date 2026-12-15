# Siyasi regresyon raporu (POL-44)

Koşu: `politics --seed 1 --seeds 5`, POL-39–47 sonrası (f47073e üstü). Karşılaştırma: POL-38 (52 hafta) / POL-39 (104 hafta) / şimdi.

| Mod | Azil | Kriz ort. | Arabuluculuk ort. | Puan ort. |
|---|---|---|---|---|
| on | 1 / 0 / 0 | 15.2 / 15.4 / 15.4 | 0 / 0 / 0 | 24 481 / 27 099 / 27 099 |
| off | 1 / 1 / 1 | 0 / 0 / 0 | — | 24 892 (aynı) |
| active | 2 / 1 / 1 | 4.0 / 8.2 / 8.2 | 112 / 81 / 81 | 22 291 / 25 089 / 25 089 |
| liman | 1 / 0 / 0 | 17.6 / 17.0 / 17.0 | 199 / 119 / 119 | 29 823 / 33 362 / 33 362 |
| iaşe | 3 / 3 / 3 | 4.2 / 8.4 / 8.4 | 108 / 77 / 77 | 24 840 / 25 230 / 25 230 |
| lonca | 3 / 3 / 3 | 1.2 / 7.2 / 7.2 | 137 / 93 / 93 | 23 587 / 23 286 / 23 286 |

- POL-40–47 koşu sonuçlarını hiç değiştirmedi (30 satırın 30'u POL-39 ile aynı). Beklenen: mali, işgücü ve teslim girdileri henüz bir üretici tarafından beslenmiyor; POL-41 yalnız yaptırım + güçlü Sakız kesişiminde, POL-42 yalnız bitişte devreye giriyor.
- Kayıt-devam kontrolleri (düz ve liman, 1650) birebir aynı.

## INT için sorun listesi

| # | Sorun | Dosya | Test |
|---|---|---|---|
| 1 | Mali olaylar defterden beslenmiyor | `src/Sim/Politics/FiscalReactions.cs` ← `TermCredit.Pay`, `CreditHistory.Default`, ECO borç defteri | `FiscalReactionTests`, `FiscalStageTests`, `DebtTrustTests` |
| 2 | Venedik teslim haftası beslenmiyor (`ArrivalFeed` kapalı) | `src/Sim/Politics/VeniceSenate.cs` ← ticaret sevkiyatı (INT-18) | `VeniceArrivalTests` |
| 3 | İşgücü olayları beslenmiyor | `src/Sim/Politics/WorkforceReactions.cs` ← ECO `WorkforceTransitions`, `CityNetwork.Migrate` | `WorkforceReactionTests` |
| 4 | Lonca/iaşe azilleri 1688–1699 hazine erimesinden | ECO bölgesel hazine; `docs/politics/HAZINE_SAPMA.md` | `PoliticsReportTests.SeedFourFirstDivergesWhenTheVeniceLicenceArrives` |
| 5 | Dokuma yatırım zamanlaması bölgesel hazineyi kaotik yapıyor (t4 718 bin ↔ 1,4 milyon) | ECO `InvestmentSystem`, `Textiles.cs` | bölgesel `balance` koşusu |
| 6 | Başlangıç şehri seçimi | INT-17, `SimState.Create`, `FocusTree.Trees` | `FocusTree` şehir testleri |
| 7 | `CityNetwork.Moves` 8 kayıt sınırı (şimdilik kayıp yok) | `src/Sim/Trade/CityNetwork.cs` | `LocalRepresentationTests` |

Ekonomi kodu birleştirilmedi.
