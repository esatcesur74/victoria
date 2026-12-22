# Ortak dal · Entegrasyon devri

Entegrasyon sorumlusu Claude. Ortak hedef `balance/fixes-v1`. Bu devir sırasında yalnız pano ve notlar değişti. INT-01 kısmi, INT-19 açık. Yeni 30 görev ilk birleşimi bekletmez.

## Birleşim için kontrol noktaları

1. Başlamadan önce Coordination.ps1 -Refresh ile dal uçlarını yenile ve feature/ui ucunu ayrıca kontrol et. Aşağıdaki commitler son incelemenin referanslarıdır. Daha yeni değişiklikleri koru.
2. INT-22 için ekonomi `4cf2688` (473 test) ve siyaset `980cfec` (devir notunda 642 test) farklarını incele. İki dalda da Program, CommandHandler, SimState, CityEconomy, TaxSystem, AmsterdamMarket ve TradeSystem değişmiş. Ortak kimlik kaynağı CityIdentity.cs iki dalda aynı içerikle kalmalı. Yerel görsel dosyaları koruyarak temiz bir alanda çalış.
3. INT-01 kapsamında önce siyaset ve ekonomiyi birleştir. INT-19 için FiscalRecords olaylarını siyasi tepkiye tek borç kimliğiyle ilet. Cizye, hamaliye, kefalet ve maaş önceliğini kontrol et. QA-07 ile azil ve hazine ölçümlerini tekrarla. Ayrı dalların test sayıları birleşik test sonucu değildir.
4. INT-23 kapsamında arayüzü en son bağla. Son görülen feature/ui ucu `cfb4aa6`. INT-10 ve INT-24 için yerel ekonomi komutları ile vali seçimlerini doğrula. ECO-43 karşılaştırması kontrollü senaryodur. INT-20 ve INT-21 için gerçek kampanyalar, yabancı saray kararları, bölge ilişkileri ve kayıt dönüşleri ayrıca sınanır.
5. Ortak sürümde test edilen commitleri, test sonuçlarını ve kalan riskleri buraya kaydet. Yalnız doğrulanan satırları Bitti yap.

## Yeni görevlerin devri

- Ekonomi dalı ECO-44–55 ile ilerler. İlk iş mevduat güveni. Bağımsız finans ve ticaret hesapları kendi dalında kalır.
- Siyaset dalı POL-59–70 ile ilerler. İlk iş siyasi aileler. Zümre, olay ve karar sonuçlarını para hareketlerinden ayrı tut.
- Claude ortak dalda INT-32–37 bağlantılarını koordine eder. Her görev için panoda belirtilen ECO ve POL önkoşullarını doğrula. Ortak kayıt alanları için önce tek sorumlu belirle. Eski kayıt, aynı tohumla tekrar ve çift tahsilat kontrollerini birlikte çalıştır.
- Her görev sonunda ilgili dalın devir notunu ve ortak pano satırını [devir akışına](../HANDOFF.md) göre güncelle. Görevlerin tek güncel listesi [ortak pano](../TASKS.md).

## INT-02 · Şehir kimlikleri

Yönetim ve pazar eşlemesi src/Sim/Data/CityIdentity.cs içinde. src/Sim.Tests/CityIdentityTests.cs ile mevcut İzmir verisi ve dört yeni başlangıcın yönetim, bölge, öz pazar ve geçersiz kimlik kontrolleri sınandı. dotnet test src/Sim.Tests --filter FullyQualifiedName~CityIdentityTests 5/5. Kayıt veya yükleyici davranışı değişmedi.

## İzmir bağımlılıkları

- Core/CommandHandler, Core/SimState, Data/Definitions ve Save/SaveGame başlangıç, mahalle, varsayılan veri ve eski kayıt koşullarını içeriyor.
- Economy/CityEconomy, ConsumptionSystem, MillingPractice ve Textiles bölgesel şehirleri, ekmek dağıtımını, değirmeni ve dokuma yatırımını sınırlıyor.
- Events/EventEngine ve GranaryRelief ile Population/Districts ve WorkforceTransitions yerel yardım ve işgücü kurallarını taşıyor.
- Politics/CityCompact, DistrictRelief, RevenueBook, Stewardship ve TermCredit yerel idare, bütçe ve senetlere bağlı.
- Trade/AmsterdamMarket, CityNetwork, ClothOrder ve PortCharter dış pazar, göç ve imtiyaz varsayımlarını kullanıyor.
- Tekrar tarama için `git grep -n izmir_1600 src/Sim` çalıştır. INT-03 ve INT-26 sırasında yeni kuralların ve rota dosyalarının kimliklerini denetle. POL tarafında yalnız ottoman yetki tablosu hazır. Yeni ülke ve bölge anahtarları proje içi öneridir. persia ve india bölgesel pazar olarak ayrıldı. Kampanya verisi gelene kadar bu doğrulama yeni şehirleri oyuna açmaz.
