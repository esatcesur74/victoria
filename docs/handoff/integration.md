# Ortak dal · INT-02

Yönetim ve pazar eşlemesi src/Sim/Data/CityIdentity.cs içinde. src/Sim.Tests/CityIdentityTests.cs ile mevcut İzmir verisi ve dört yeni başlangıcın yönetim, bölge, öz pazar ve geçersiz kimlik kontrolleri sınandı. dotnet test src/Sim.Tests --filter FullyQualifiedName~CityIdentityTests 5/5. Kayıt veya yükleyici davranışı değişmedi.

## İzmir bağımlılıkları

- Core/CommandHandler, Core/SimState, Data/Definitions ve Save/SaveGame başlangıç, mahalle, varsayılan veri ve eski kayıt koşullarını içeriyor.
- Economy/CityEconomy, ConsumptionSystem, MillingPractice ve Textiles bölgesel şehirleri, ekmek dağıtımını, değirmeni ve dokuma yatırımını sınırlıyor.
- Events/EventEngine ve GranaryRelief ile Population/Districts ve WorkforceTransitions yerel yardım ve işgücü kurallarını taşıyor.
- Politics/CityCompact, DistrictRelief, RevenueBook, Stewardship ve TermCredit yerel idare, bütçe ve senetlere bağlı.
- Trade/AmsterdamMarket, CityNetwork, ClothOrder ve PortCharter dış pazar, göç ve imtiyaz varsayımlarını kullanıyor.
- Tekrar tarama için `git grep -n izmir_1600 src/Sim` çalıştır. INT-03 ve INT-26 sırasında yeni kuralların ve rota dosyalarının kimliklerini denetle. POL tarafında yalnız ottoman yetki tablosu hazır. Yeni ülke ve bölge anahtarları proje içi öneridir. persia ve india bölgesel pazar olarak ayrıldı. Kampanya verisi gelene kadar bu doğrulama yeni şehirleri oyuna açmaz.
