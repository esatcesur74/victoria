# Siyaset devri

Görev listesi: `origin/balance/fixes-v1:docs/TASKS.md` (POL-03–20). Bu dal o commiti içermiyor; otomatik birleştirme yapılmadı.

## Durum

| Görev | Durum | Commit |
|---|---|---|
| POL-01 | Tamam. Kullanıcı A önerisini seçti. | – |
| POL-02 | Tamam. [Yerel zümreler](../politics/YEREL_ZUMRELER.md), himaye, ayaklanma. | 74ec644–7d9aeef |
| POL-03 | Tamam. Yerel kriz karar olayı. | bu commit |
| POL-04 | Sıradaki: yönetim biçimleri. | – |

## POL-03 · Yerel kriz

- 13 hafta ağır küskünlük artık doğrudan ceza değil, 4 haftalık bir karar açar (`LocalCrisis.cs`, komut `city_crisis`).
- Seçenekler: **taviz** (200 + 600 × ağırlık akçe, zümre 45'e çıkar, rakibi −5), **bastır** (150 akçe; garnizon güçlüyse itibar −1, destek −5, isyancı zümre ağırlığı −0,05; zayıfsa itibar −3 ve merkez payı 26 hafta yarıda), **bekle** (merkez payı 13 hafta yarıda). Karar verilmezse bekle uygulanır.
- Bastırma için yeniçeri ağırlığı en az 0,30 ve memnuniyeti en az 40 olmalı. Aynı bastırma Selanik'te başarılı, Bursa'da başarısız (test).
- Açık kriz varken ikinci kriz açılmaz ve ceza yazılmaz. Kriz bir kez kapanır; süre dolunca tek bir 13 haftalık direniş uygulanır (test).
- Açık kriz kayda girer; kayıttan sonra aynı seçim aynı sonucu verir (test).

## Değişen yollar (POL-02/03)

- Siyaset: `src/Sim/Politics/LocalEstates.cs`, `LocalCrisis.cs`, `ProvincialCouncil.cs`, `src/Sim.Tests/LocalEstateTests.cs`, `docs/politics/`.
- Ortak / ekonomi dosyaları, entegrasyonda onay gerekir:
  - `src/Sim/Core/CommandHandler.cs`: `city_patron`, `city_crisis` case'leri.
  - `src/Sim/Economy/CityEconomy.cs`: `Estates` alanı, `Step` içinde `Estates?.Step`, `SettleTaxes` siyasi terimi, `EnsureCities` atama.
  - `src/Sim.Tests/CouncilEconomyTests.cs`: `ChangingTheShareCannotRepricePreviousWeeks` son satırı.

## Doğrulama

- `dotnet test src/Sim.Tests -c Release -m:1` → 365/365.
- `balance --scenario full --years 100 --seed 1 --seeds 5 --policy regional` → 4/5, POL-02 ile aynı (kriz bot koşularında tetiklenmedi).

## Açık riskler

- Ekonomi dalı (4662ddd) ile 7d9aeef birleşik denemesi 393/393 ve regional 5/5 verdi; POL-03 sonrası tekrar denenmeli.
- Godot arayüzü zümreleri, himayeyi ve kriz seçeneklerini göstermiyor. `LocalCrisis.Options` arayüz için hazır.
- Ağırlıklar kodda; `data/` altına taşınırsa parmak izi ve `SaveGame` geçişi gerekir.
