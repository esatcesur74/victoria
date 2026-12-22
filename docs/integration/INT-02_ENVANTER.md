# INT-02 Sabit İzmir varsayımları envanteri

Tarama 2026-12-22. Kapsanan dallar: `balance/fixes-v1` (4fa313b), `feature/politics` (980cfec), `feature/economy`. Aranan ifadeler `izmir_1600` ve `"İzmir`; testler hariç. Üç dalda toplam 31–36 yer var.

## 1. Veri kimliği

| Varsayım | Yer | Sorun | Öneri |
|---|---|---|---|
| Varsayılan şehir `izmir_1600` | `Definitions.Load`, `Program.cs` `--city`, `PoliticsReport` | Başka şehir açılırken unutulursa sessizce İzmir yüklenir | Varsayılan kalsın, `--city` her raporda geçsin |
| Tek zümre listesi | `data/zumre.json` | Osmanlı zümreleri her şehre yüklenir | `data/cities/<şehir>/zumre.json` varsa onu oku; siyaset dalı öneriyi `CityProfiles.Estates` içinde tutuyor |
| Hukuk | `city.json` `jurisdiction`, `data/rules/ottoman` | Yalnız Osmanlı kuralları var | Venedik, Hollanda, Safevi, Babür klasörleri ya da kural dışı başlangıç |
| Pazar kimliği | `city.json` rotaları: venice, amsterdam, persia, india… | Venedik başlangıcında `venice` rotası kendi pazarına sefer olur (INT-26) | `CityDef.Market` alanı ekle, kendi pazarına rota yüklemede reddedilsin |
| Bağlı şehirler | `CityEconomy.EnsureCities` | İstanbul ve Bursa yalnız İzmir'e bağlanır | Bağlı şehir listesi şehir verisine taşınsın (INT-18, INT-26) |
| Para birimi | 25 metin "akçe" | Avrupa ve Asya'da yanlış ad | Görünen ad şehir verisinden (dukat, gulden, abbasi, rupi) |

## 2. Sistem kapıları

**Siyaset (siyaset dalında şehir kimliğine bağlandı):** FocusTree, WarYears, RivalPort, EventChains, Petitions. Bunlar `CityProfiles`'tan dört şehri tanıyor.

**Ekonomi (Codex):** CityEconomy, ConsumptionSystem (2), MillingPractice, Textiles (2), StorageSystems (ekim haftası). Bu kapılar ECO-37..40 ile şehre göre açılmalı.

**Ortak, İzmir'e özel kalsın ya da şehir verisi istesin:**

| Dosya | Ne yapıyor | Karar önerisi |
|---|---|---|
| `Population/Districts.cs`, `WorkforceTransitions`, `EventEngine`, `SimState` (`EnsureResidence`) | Liman/iç mahalle ayrımı | Şehir verisinde iki mahalle tanımı varsa genel çalışsın |
| `DistrictRelief`, `GranaryRelief`, `CityCompact` | Mahalle iaşesi, ambar, şehir sözleşmesi | Mahalle tanımına bağla |
| `Stewardship`, `TermCredit`, `RevenueBook` | İzmir zümre ve sahip kimlikleri (`tuccarlar`, `loncalar`, `vakif`, `merchant`) | Şehir başına patron ve borç veren listesi |
| `AmsterdamMarket`, `CityNetwork` (3), `ClothOrder`, `PortCharter` | İzmir merkezli ticaret ağı | Ağın merkezi `s.CityId` olsun, kendi pazarı hariç |
| `ForeignCourts` | Dört saray İzmir'den görünür | Başka şehirde karşı saraylar (INT-27..30) |
| `CommandHandler` (`port/inland/equal`), `HeadlessPolicy` | Mahalle komutu ve bot | Mahalle tanımına bağla |
| `SaveGame` | İzmir kaydında ikamet yenilemesi | Mahalle tanımına bağla; eski kayıt değişmesin |

## 3. Görünen metin

`Governor` ("İzmir Valisi"), `ProvincialCouncil` (yol bildirimleri), `Counterparts`, `Stewardship.Favors` anahtarı, `CityNetwork` hazine ve varış metinleri, `ForeignCourts` Surat teklifi, `HarvestComparison`. Bunlar `s.Defs.City.Name` ile değiştirilmeli. `Favors` anahtarı kayıtta durduğu için eski kayıtlarda `İzmir:` öneki korunmalı.

## 4. Sıra önerisi

1. `CityDef.Market` alanı ve kendi pazarına rota yasağı, veri doğrulamasıyla (INT-05 ile birlikte).
2. Şehre özel zümre dosyası okuma, yoksa `zumre.json`.
3. Görünen metinlerde şehir adı.
4. Mahalle tanımı (iki mahalleli şehir), sonra mahalle kapıları.
5. Ekonomi kapıları Codex'te (ECO-37..40).
