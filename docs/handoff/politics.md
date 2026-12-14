# Siyaset devri

- Durum: POL-01 sunuldu, kullanıcı A önerisini (şehre özgü zümreler) seçti. POL-02 ilk sürümü hazır. Ayrıntı: [yerel zümreler](../politics/YEREL_ZUMRELER.md).
- Ek: `city_patron` himaye komutu (`CommandHandler.cs` içinde tek case, ortak dosya; entegrasyonda onay gerekir).
- Ek: ağır küskün zümre 13 hafta sonra ayaklanır, merkez payı 13 hafta yarıya düşer.
- Değişen yollar: `src/Sim/Politics/LocalEstates.cs` (yeni), `src/Sim/Politics/ProvincialCouncil.cs` (veto, itiraz bildirimi), `src/Sim.Tests/LocalEstateTests.cs` (yeni).
- Ekonomi koluna ait dosyalarda yapılan asgari değişiklik (entegrasyonda onay gerekir):
  - `src/Sim/Economy/CityEconomy.cs`: `Estates` alanı, `Step` içinde `Estates?.Step` çağrısı, `SettleTaxes` hedefinde siyasi terim `Estates?.Target()`; `EnsureCities` yeni şehirlere zümre atar. Zümresiz şehirde davranış aynı.
  - `src/Sim.Tests/CouncilEconomyTests.cs`: `ChangingTheShareCannotRepricePreviousWeeks` son satırı yeni kurala göre güncellendi (Bursa'da %30 pay desteği düşürür).
- Test: `dotnet test src/Sim.Tests -c Release -m:1` → 362/362 geçti.
- Riskler:
  - Bölgesel koşuda Selanik ortalama desteği 69,6 → 52,3. Neden `HeadlessPolicy` satır 167 (Selanik'e `relief`). Ekonomi kolu bota `LocalEstates.Preview` ile karar verdirmeyi değerlendirmeli. ECO-01'in 2 numaralı koşu analizi bu değişiklikten etkilenir: azil 1676 → 1675 (üç yıllık değerlendirme).
  - Ağırlıklar kodda; `data/` altına taşınırsa içerik parmak izi ve `SaveGame` geçiş listesi güncellenmeli.
  - Godot arayüzü şehir zümrelerini henüz göstermiyor. `LocalEstates.Members`, `Preview` ve `Veto` arayüz için hazır.
- Sonraki iş: arayüzde gösterim (ortak dosya, sorumlu atanmalı), olayların yerel zümrelere bağlanması, Amsterdam gibi farklı devlet için ayrı zümre seti.
