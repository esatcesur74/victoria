# Ekonomi devri

## ECO-01 tamamlandı

`src/Sim.Cli/AnalysisTrace.cs` ve `ReputationTrace.cs` haftalık kayıpları gözlüyor. `src/Sim.Tests/RegionalRunTests.cs` eşzamanlı yaptırımları denetliyor. Simülasyon kuralları değişmedi.

```powershell
dotnet run -c Release --project src/Sim.Cli -- balance --years 100 --scenario full --policy regional --seed 1 --seeds 5 --trace true --output reports/eco01
```

fa2482e tabanında 1, 3, 4, 5 tamamlandı. 2 numaralı koşu 3952. haftada azille kapandı. Rapor eklenmeden önceki ve sonraki balance.csv aynı. 1 ve 3 için aşağıdaki dört yılın her biri 100 itibarda başlayıp bitti.

| 2 numaralı koşu, yıl kapanışı | Başlangıç | Merkez | Köylü şikâyeti | Üç yıllık inceleme | Diğer net | Son |
|---|---:|---:|---:|---:|---:|---:|
| 1673 | 100 | −15 | −4 | 0 | +1 | 82 |
| 1674 | 82 | −15 | −4 | 0 | 0 | 63 |
| 1675 | 63 | −15 | −6 | −10 | 0 | 32 |
| 1676 | 32 | −15 | −8 | 0 | 0 | 9 |

`trace-reputation-2.csv` çeyrek kapanışlarını ve ara değişimleri içerir. Kesintiler nominaldir. Diğer net sütunu telafileri, sınırları ve ayrıştırılmamış etkileri kapsar. Son hafta kasada 2.364, ertelenen ödeme 8.241 ve maaş borcu 23.335 akçeydi. İaşe oranı 1,001. Hasat haftası gelen nakit bekleyen maaşlar ödenmeden harcanabiliyor.

## ECO-02 tamamlandı

`src/Sim.Cli/RegionalBudget.cs` ve `HeadlessPolicy.cs` sadece regional yöneticisinin kararlarını etkiler. Oyuncu komutları aynı kaldı. Maaş borcu, kamu yükümlülükleri, sıradaki taksit ve açık alımlar nakitten düşülür. En az 500 akçe kamu borcu veya aksayan merkez ödemesi varsa yönetici çeyrek başında öşrü %10'dan %12'ye çıkarabilir. Ekmek fiyatı tabanın %125'ini aşarsa, iltizam veya sınır sözü varsa artış yapılmaz.

| Koşu | İlk kapanış | Yeni kapanış | İlk kasa | Yeni kasa |
|---|---:|---:|---:|---:|
| 1 | 1700 | 1700 | 19.665 | 18.761 |
| 2 | 1676 | 1696 | 2.364 | 37.385 |
| 3 | 1700 | 1700 | 2.738 | 18.089 |
| 4 | 1700 | 1700 | 519.538 | 519.538 |
| 5 | 1700 | 1700 | 54.131 | 54.131 |

2ff432b ile beş koşunun dördü tamamlandı. 2 numarada maaş rezervi tek başına 1678'e, geçici öşürle beraber 1696'ya ulaştı. Azil bu kez üç yıllık itibar incelemesinde gerçekleşti. Ek kısmi ödeme deneyinde aynı yılda kasa eksi ertelenen borç −14.158 akçeden −14.166 akçeye indi, itibar bir puan geriledi. Otomatik kısmi ödeme tutulmadı. Farklı bitiş yıllarındaki kasalar doğrudan performans karşılaştırması değildir.

Açık riskler arasında uzun süreli nakit açığı ve oyuncu süresinin henüz ölçülmemiş olması var. Kesirli akçe incelemesi aşağıda tamamlandı.

## Finans ve siyasetle uyum · 4662ddd

- Özel ambar, gümrük, ithalat ve ihracat kesirlerini `StorageSystems`, `TradeSystem` ve `RevenueBook` üzerinden izliyoruz. `BillBook` yalnız tam akçeyi devrediyor. Alacağın kesri tahsilatta ilk ihracatçıya ödeniyor. Eski bloke kayıtlarında kesir bilinmediği için sıfır kabul ediliyor.
- `CreditHistory` haftalık faiz yuvarlama farkını bir sonraki haftaya taşıyor. `TaxSystem` ve `FiscalObligations` eksik faizi kamu yükümlülüklerine kaydedip vakfa aktarıyor. Anapara kapansa da eksik faiz silinmiyor.
- `TermCredit.Investable` kefilin açık yükümlülüğünü senet, iltizam, aşevi ve ortak proje tekliflerinde düşüyor. Bu hesap yeni taahhütler içindir. Ticari kayıplar hâlâ kefilin ödeme gücünü azaltabilir.
- Bloke senetler ilgili finansörün güven indirimini azaltır. Mevcut sözleşme yeniden fiyatlanmaz. `FinancingExposureTests`, `SettlementPrecisionTests` ve `FoundationInterestTests` ilgili uç durumları kapsar.

### Karşılaştırma

```powershell
dotnet test src/Sim.Tests -c Release -m:1
dotnet run -c Release --project src/Sim.Cli -- balance --scenario full --years 100 --seed 1 --seeds 5 --policy regional --output reports/regional-check
dotnet run -c Release --project src/Sim.Cli -- balance --scenario full --years 100 --seed 1 --seeds 5 --policy finance --output reports/finance-check
```

`FinancePolicy` gerçek ihracat senetlerine avans yetkisi verir. İki hatta yeterli tahsilat ve serbest bütçe sağlanınca sicil açar. `FinanceReport` her çeyrekte finansör başına bir satır yazar. `registry`, `cleared_routes` ve `collected` ortak defteri gösterir, satırlar arasında toplanmaz. `annual_rate` yıllık oran, `term_claim` finansörün kalan alacağıdır.

- Ekonomi dalı 381/381 test geçti. İki politika da 4/5 tamamlandı. İkinci koşu 1696'da azille bittiği için iki deneme komutu da 1 döndürdü. Finans politikasında beş koşunun hepsinde sicil ilk defa 65. haftanın raporunda göründü. Çeyrek sonlarında blokaj gözlenmedi. Blokaj testleri kontrollü koşullara dayanıyor.
- 4662ddd ve siyaset dalındaki 7d9aeef geçici bir kopyada beraber sınandı. 393/393 test, regional 5/5 tamamlandı. Dallar ayrı duruyor. İlk koşuda Selanik için önceki sabit vergi indirimiyle ölçülen 52,3 ortalama destek 57,0 oldu. İlk kapasite artışı 715. haftadan 377. haftaya geldi. Yönetici vergi indirimini hizmet borcunda kilit biter bitmez, düşük destekte bir mevsim döngüsünden sonra gözden geçiriyor.
- Entegrasyon sorumlusuna öneri: Ortak dala almadan önce yeni siyaset commitleri varsa denemeyi güncelle. Godot'ta kefalet rezervi ve faiz borcunun ayrı gösterimini ortak arayüz görevine ekle. Aynı birleşik kopyada finance politikasının beş koşusu da 1700'e ulaştı. Dördüncü koşu 6.953 akçeyle kapandı. Daha geniş bir örnekte nakit sıkışıklığını yeniden kontrol et. Yerel grafik dosyalarına dokunulmadı.

## ECO-08 · İran hattı ve kefalet

`dotnet test src/Sim.Tests -c Release --filter FullyQualifiedName~FinanceStressTests` geçti. Yeni dosya `src/Sim.Tests/FinanceStressTests.cs`. Kontrollü defter deneyi seçili haftalara atlar, arada başka gelir veya gider işletmez. İki kayıt kopyası üzerinden devam eder.

Vakıftan alınan 5.000 akçe harcanır. Tüccarın ihracatçıya 972 ödediği 1.000 akçelik senet 156. haftada bloke olur. 157. haftada tüccar 2.500 kefalet öder, nakdi 1.528'e düşer. Vakfın kalan alacağı 2.875, kefilinki 2.500. 676. haftada hat açılınca bir defa 1.000 tahsil edilir. Ayrı 5.375 gelirle borç kapanınca vakıf +375, tüccar +28, ihracatçı +972, şehir finansman maliyeti 375 akçe. Blokaj kalıcı zarar yaratmadı. Sırada ECO-09.

## ECO-09 · Kötü hasattan sonraki 52 hafta

`src/Sim.Cli/HarvestComparison.cs` ve `src/Sim.Tests/HarvestComparisonTests.cs`. `dotnet test src/Sim.Tests -c Release --filter FullyQualifiedName~HarvestComparisonTests --logger "console;verbosity=detailed"` geçti. ECO-08 sonrası tam paket de 382/382 geçti. Tohum 42, İzmir açılış durumu 30. haftaya ayarlı, aynı olayı bekleyen üç kopya. Sonraki olaylarda ilk seçenek. İkinci çalıştırmada 156 satır birebir aynı. İstanbul teslimi stok farkı artı gerçek tüketimdir.

| Tercih | Yerel ekmek açığı | İstanbul teslimi | İstanbul açığı | Son hazine | Son borç |
|---|---:|---:|---:|---:|---:|
| Kota ve ambardan yerel satış | 18257,42 | 31,01 | 968,99 | 462539 | 0 |
| İstanbul ve alım desteği | 19269,86 | 1095,21 | 52,37 | 585054 | 0 |
| Kefilli ambar yatırımı | 18959,04 | 1097,70 | 49,63 | 582933 | 0 |

İlk hafta yerel ekmek açığı üçünde de sıfır. İstanbul'a sırasıyla 0,53 / 46,28 / 46,28 ulaştı. 5375 akçelik kefilli borç yıl içinde kapandı. Tek başlangıçtan çıkan sonuçlar genellenmemeli. Bankacılık önceliğiyle ECO-22, kaynak zincirinde ECO-10 sırada.

## ECO-22 · Vadeli kredi piyasası

`src/Sim/Politics/TermCredit.cs`, `src/Sim/Core/CommandHandler.cs` (yalnız term_credit), `src/Sim.Tests/CreditMarketTests.cs`. INT birleştirmesinde siyasi komutları koru. Yeni sözleşme komutunda Value 26 veya 52 haftadır, sıfır eski vadeyi seçer. Choice limited, standard veya extended sırasıyla 1250, 2500 veya 3750 akçe kefalet ister. Boş seçim eski standarttır. Fiyat farkı +1, 0 veya −1 yıllık yüzde puanı, senaryo varsayımıdır. Vakfın sıkı uygulaması ve yerel sınırlar önceliklidir. Kefalet tutarı vade ve bedelle birlikte saklanır. Eski kayıtta 2500 varsayılır. Godot seçimleri henüz bağlanmadı.

Release test filtresi `FullyQualifiedName~Credit|FullyQualifiedName~Financ|FullyQualifiedName~Bill|FullyQualifiedName~Granary|FullyQualifiedName~HarvestComparison` 43/43 geçti. Aynı güven seviyesinde 52 haftalık vakıf bedelleri 675/625/575. Kayıt dönüşü ve temerrütte tek ödeme doğrulandı. Sırada ECO-10.

## ECO-10 · Bölgesel hammadde kaynakları

`data/cities/izmir_1600/city.json`, `src/Sim/Data/Definitions.cs`, `src/Sim/Economy/CityEconomy.cs`, `src/Sim/Save/SaveGame.cs`, `src/Sim.Tests/RegionalResourceTests.cs`. İstanbul buğdayı ve Selanik yünü yerel, Bursa ipeğinin %40'ı İran hattından. Bunlar mevcut senaryo değerleri. Yeni kaynak profili mevcut stok ve fiyatların üzerine yazılmaz. İthalat hattı ilgili malı taşımalı.

Tam koşuda dört eski içerik testi imza değişiminden etkilendi. INT için yalnız bilinen önceki katalogdan yeni imzaya geçiş eklendi, son katalogda fiyat düzeltmesi yok. Debug filtresi RegionalResource, PreviousContentSave, CityEconomy, CityNetwork, HarvestComparison ve CreditMarket 25/25 geçti. Tanımsız katalog reddi sürüyor. INT birleştirmesinde veri tekrar değişirse imzayı doğrula. Sırada ECO-11.

## ECO-11 · Teslim teklifinin maliyet dökümü

`src/Sim/Trade/DeliveryCost.cs`, `src/Sim/Economy/CityEconomy.cs`, `src/Sim.Tests/DeliveryCostTests.cs`. DeliveryCost.Estimate mevcut bölgesel alım teklifini çözümler. Girdi yerel piyasa fiyatından, vergi şehrin ciro oranından gelir. İşçilik, birim-hafta navlunu ve komisyon analiz varsayımlarıdır. Tahmini marj eksi olabilir. İkinci ödeme veya vergi tahakkuku yoktur.

Bursa ile aynı ürünlü deneysel şehirde 20 birim ipekli, toplam 2000. Girdi 1200, ücret 200, vergi 100, aracı 60. İki haftalık navlun 80 ve marj 360. Üç haftalık navlun 120 ve marj 320. Yol iyileşince fark sıfırlandı. `dotnet test src/Sim.Tests -c Release --no-restore` 393/393 geçti. Bu sonuç ekonomi dalına aittir.

INT notu: CityEconomy.EnsureCities içinde yeni şehir başına siyasi katman açıksa LocalEstates.ForCity(id) atamasını yeni döngüye taşı. Kayıttan gelen şehirleri yeniden kurma. CommandHandler içinde term_credit vade ve kefalet seçeneklerini koru. Program.cs ve TradeSystem.cs farklarını ayrıca incele. POL-27 bulgusu docs/politics/HAZINE_SAPMA.md içinde. ECO-15 sırasında tohum 4 için dokuma tezgâhı gelir ve fiyat sıçramasını araştır. Sıradaki açık görev ECO-12.

## ECO-12 · Hasat ve stok testleri 26/26 geçti. Kıtlıkta çeyrek tarla ayrıldı.

src/Sim/Core/Entities.cs src/Sim/Economy/StorageSystems.cs src/Sim.Tests/SeasonalCropTests.cs

Release filtresi SeasonalCrop, Settlement, Granary. İzmir'de 12. haftada diğer tahılın arzı talebinin %75 altındaysa, bir haftalık stoku yoksa ve asıl tahıl yeterliyse alanın dörtte biri alternatif ürüne gider. 25. haftada 2080 buğday yerine 1560 buğday ve 650 arpa. Haftalık %0,2 kayıp üretici lotlarına da yansıyor. Oranlar senaryo varsayımı. Kayıt kopyası ve sonraki yıl doğrulandı. ECO-13 sırada.

## ECO-13 · Çıraklık, işgücü ve ücret testleri 27/27 geçti.

src/Sim/Population/WorkforceTransitions.cs src/Sim.Tests/ApprenticePayrollTests.cs

Release filtresi ApprenticePayroll, Training, GuildGate, District, Workforce, Wages. İki atölyede 103. hafta sıfır üretim, 104. hafta tek usta ile toplam 10 bez ve 30 akçe ücret ölçüldü. Grupların bağımsız yuvarlanmasıyla oluşan hayali işçiyi önlemek için yalnız kaynak ve hedefte aynı işçi sayısını aktaran gruplar mezun olur. 104 kişi ve %32 çalışan oranı regresyonu eklendi. Sırada ECO-14.

## ECO-14 · 23/23 geçti. Kira, boş iş, konut, gıda ve grup bütünlüğü doğrulandı.

src/Sim/Population/Districts.cs src/Sim/Population/PopulationSystem.cs src/Sim.Tests/HousingTests.cs

Release filtresi Housing, District, BreadDistribution, Migration, Population. İzmir'de 13 hafta düşük memnuniyette olan bir grup çeyrek sonunda tüm çalışanlarına yerel iş ve herkese konut varsa daha düşük kira endeksine taşınabilir. Kira doluluk endeksidir, haneden ikinci kez para çekilmez. Mevcut nüfus grubu adres değiştirir. Senaryo varsayımı liman, balıkçı, halat ve yelken işleri kıyıda. Sırada ECO-15.

## ECO-15 · 49/49 geçti. Altı tekstil tarifinde yarım girdi, istihdam ve fiyat etkisi sınandı.

src/Sim/Economy/Textiles.cs src/Sim/Economy/ProductionSystem.cs src/Sim.Tests/TextileSupplyTests.cs

Release filtresi Textile, Production, ApprenticePayroll, PathPolicy, Settlement. Textiles.Consume her malı en kıt girdi oranında çeker, kalan stok gelecek haftaya kalır. Sipariş planlanan kapasitede, ücret gerçekleşen vardiyada. Eski stoksuz atölyeler ilk hafta girdi siparişi verir. POL-27 için kontrollü tek tezgâh 80 iplikten 70 bez sattı. Fiyat üst sınırında 70 × 525 = 36.750 brüt akçe, çift tahsilat yok. 300 taban fiyatı docs/BALANCE_PATHS.md içindeki geçici kalibrasyondur. Tohum 4 birleşik karşılaştırması INT sırasında tekrarlanmalı. Sırada ECO-16.

## ECO-16 · 30/30 geçti. 35 birim aktarma sınırı, öncelik ve ücret tekilliği doğrulandı.

src/Sim/Trade/CityNetwork.cs src/Sim.Tests/TransferQueueTests.cs

Release filtresi TransferQueue, NetworkEconomy, CouncilEconomy, DeliveryCost, PortNetwork. Yolun etkisi mevcut yolculuk süresi ve sevkiyat boyu üzerinden gider. Bölgesel aktarmada haftada 35 birim. Depo veya nakit engeli olan yük bekler. Teslimde her 10 birim için geçen hafta başına 1 akçe, en çok sevkiyat bedeli. Ödeyemeyen alıcı teslim alamaz. İki 20 birimlik yükte kayıt dönüşü dahil toplam 4 akçe. ECO-17 sırada.

## ECO-17 · 32/32 geçti. Kapalı hattan aktarma, nakit, kapasite ve tek satış doğrulandı.

src/Sim/Core/Entities.cs src/Sim/Core/CommandHandler.cs src/Sim/Trade/TradeSystem.cs src/Sim/Trade/ImportDiversion.cs src/Sim.Tests/DiversionTests.cs

Release filtresi Diversion, Trade, Bill, Istanbul, NetworkEconomy. reroute_import hedefi kapalı kaynak, Choice geçiş hattı, Value teklif bedeli. Gerçek ithalat yükü ve mülkiyet korunur, ilk hattın gümrüğü uygulanır. İran ipeği için İstanbul ve İskenderiye üzerinden transit senaryo varsayımı. Kiralık taşıma kapasitesi geçiş hattının etkin kapasitesiyle sınırlı. Ticaret ve komut dosyalarında INT birleştirmesi gerekli. ECO-18 sırada.

## ECO-18 · 24/24 geçti. Pamuk teslimi, siyasi fiyat etkisi ve devredilen senet ayrı doğrulandı.

src/Sim/Trade/AmsterdamMarket.cs src/Sim/Trade/TradeSystem.cs src/Sim.Tests/CottonLedgerTests.cs

Release filtresi CottonLedger, PortNetwork, Amsterdam, Bill, FinanceStress. AmsterdamMarket.PolicyFactor POL-05 ile aynı alandır, birleşimde tek kez kalsın. 10 pamuk 27,5 teklif ve %8 navlunla 253 akçe getirdi. Yolda değişen katsayı eski ödemeyi değiştirmedi. Kapalı limanda 230 akçelik alacak BillBook üzerinde bloke kaldı. Birikimli sayaçlar eski kayıt yüklemesinden itibaren başlar. ECO-19 sırada.

## ECO-19 · 27/27 ekonomi, geçici birleşimde 26/26 liman ve ruhsat testi geçti.

src/Sim/Core/SimState.cs src/Sim/Trade/TradeSystem.cs src/Sim/Trade/LagoonMarket.cs src/Sim.Tests/LagoonTests.cs

Release filtresi Lagoon, Trade, RevisedSpec, CottonLedger. POL dalı 89a3f79 ile geçici birleşimde Venice, Lagoon, Amsterdam, CottonLedger geçti. INT için CityEconomy kuruluş döngüsünde siyasi zümreleri kur, AmsterdamMarket.PolicyFactor alanını tek kez tanımla, LastReceived kalsın. Venedik Senatosu kotası sevkte kalır. Lagoon 6 birim haftalık tüketir, tahıl fiyatını stokla ayarlar, ödeme navlun sonrası net tutardır. Yeni oyun dengesi varsayımları kampanya testi gerektirir. ECO-20 sırada.

## ECO-20 · 15/15 geçti. İki hanede aynı şok, kefalet kısıtı ve kesirli alacak sınandı.

src/Sim/Economy/HouseBalance.cs src/Sim/Economy/InvestmentSystem.cs src/Sim/Core/CommandHandler.cs src/Sim.Tests/HouseBalanceTests.cs

Release filtresi HouseBalance, Investor, FinancingExposure, CreditMarket, FinancePolicy. Nakit ve alacakları 7000 olan iki haneden kefilin yatırılabilir tutarı 3500, rakibinin 6000. 5000 için ikinci hane izin aldı. Teklif ve izin anında kefalet tekrar kontrol edilir. HouseBalance atölye varlıklarını içermez, devredilmiş senedin kesri ihracatçıda kalır. INT birleştirmesinde CommandHandler permit kontrolünü koru. Sırada ECO-21.

### ECO-19 · Venedik fiyatı ve haftalık denetim

`src/Sim.Tests/BugHuntMoneyTests.cs` smuggler 1 koşusunda ikinci hafta 0,330336 akçe fark bulundu. Testin bağımsız tahmini eski sabit dış fiyatı kullanıyordu. Açılış tahıl stoku etkisini ayrıca hesaplayan denetim tüm koşuyu geçti. Tolerans ve gerçek tahsilat değişmedi.

## ECO-21 · 24/24 geçti. Özel atölye çıkışı, yeniden yatırım, stok mülkiyeti ve giriş doğrulandı.

src/Sim/Core/Entities.cs src/Sim/Core/CommandHandler.cs src/Sim/Economy/WorkshopExit.cs src/Sim.Tests/WorkshopExitTests.cs

Release filtresi WorkshopExit, HouseBalance, Investor, Settlement. close_workshop yalnız yeni özel izinle açılmış, ücret borcu ve açığı olmayan zanaat işletmesinde kullanılabilir. Artan hammadde eski sahibine ait lot olarak depoya, nakit ve kesir sahibine geçer. Eski kayıtların sahiplik türü belirsiz olduğundan çıkışa kapalıdır. Ortak işletmeler ayrı ele alınacak. 900 akçe temettü ikinci izni finanse etti. ECO-23 sırada.

## ECO-23 · 27/27 geçti. Ortak kâr, zarar, yarım akçe ve ayni stok payı doğrulandı.

src/Sim/Core/Entities.cs src/Sim/Core/CommandHandler.cs src/Sim/Economy/Textiles.cs src/Sim/Economy/MarketSystems.cs src/Sim/Events/EventEngine.cs src/Sim.Tests/JointWorkshopTests.cs

Release filtresi JointWorkshop, Textile, WorkshopExit, BugHuntEvent, HouseBalance. Yeni ortaklıklarda çalışma sermayesine taraflar 5000'er katılır. İnşaat kamu gideridir. Satılmayan çıktıya gelir yoktur. leave_partnership komutu kamuya mevcut nakdin ve alınmış stokun yarısını verir. Diğer yarı özel işletmede kalır. Temettü çıkışa kadar işletmede tutulur. Eski kayıtta ortaklık bilgisi bulunmayan atölyeler önceki işleyişini korur. INT sırasında EventEngine yıkımındaki kamu payını ve CommandHandler bağlantısını koru. ECO-24 sırada.

## ECO-24 · 44/44 geçti. Maaş, finansör, kefil sırası ve tek tahsilat doğrulandı.

src/Sim/Politics/TermCredit.cs src/Sim.Tests/ClaimPriorityTests.cs

Debug filtresi ClaimPriority, Credit, FinanceStress, FinancingExposure, Payroll, HouseBalance, JointWorkshop. Kamu maaşı borcu için tam akçe rezerv ayrılır. Ücreti yalnız WagesSystem öder, sonra kalan hazineyle önce finansör, sonra kefil tahsil eder. 125 akçeden 100 ücret korunurken 25 alacak ödendi. Kayıt dönüşü ve kısmi borçta kefil ikinci kez ödeme yapmadı. Sıra oyun varsayımı. POL-36 mali tepki bağlantısı INT işidir. ECO-25 sırada.

## ECO-25 · 30/30 geçti. Değer kaybı, ücretler ve ödenmiş yüklerin tek tahsilatı doğrulandı.

src/Sim/Trade/TradeSystem.cs src/Sim.Tests/CurrencyExposureTests.cs

Debug filtresi CurrencyExposure, Trade, Bill, CreditMarket, Lagoon, CottonLedger. Para değeri 0,8 iken yeni dış teklif 100'den 125'e, işçi ücreti 20'den 25'e çıktı. İmzalı 5750 akçelik senet aynı kaldı. Kur teklifi dış fiyatı değiştirmez, pahalı ithalatı ters yönde satışa çeviremez. Politika varsayımı ihracat sözleşmeleri nominaldir. ECO-26 sırada.

## ECO-26 Hazine defteri (Claude devraldı, 2026-12-21)

- `CashBook` her yılın hazine akışını kategoriye göre tutar, açılış + akışlar = kapanış. Ayrıntı: [HAZINE_DEFTERI.md](../economy/HAZINE_DEFTERI.md).
- Ortak dosyalara ölçüm sarmalayıcıları eklendi: `TickRunner`, `TaxSystem`, `CommandHandler` (`Execute` → `Run`), `SimState.CashBook`. Davranış değişmedi.
- Test: 439/439. Regional 4/5; defterli ve deftersiz koşunun yıllık dosyaları birebir aynı.
- Sıradaki: ECO-34 bu defterle hazine erimesini inceler.

## ECO-34 Hazine erimesi · teşhis (2026-12-21)

- Defterde işaretler: `PeakWeek/PeakYear`, `FirstFallingYear`, `FirstArrearsWeek`. Rapor satırları `_peak_week`, `_first_falling_year`, `_first_arrears_week`.
- Bulgu: limanın 76 hamalı yılda ~79 bin akçe kamu maaşı alıyor, vergiler ~86 bin. Yıllık yükümlülük ve ağ giderleriyle yapısal açık oluşuyor. Ayrıntı: [HAZINE_ERIMESI.md](../economy/HAZINE_ERIMESI.md).
- Düzeltme (kullanıcı seçti): hamaliye, yasal yük birimi başına 1 akçe, tüccardan hazineye. `TradeSystem.Porterage`, `Policies.Porterage/DefaultPorterage`, havale tabanından hariç. Vergiler defterde `tax:<tür>` olarak ayrıldı.
- Sonuç: regional 5/5, finance 5/5 (önce 4/5). Test 442/442. Önce/sonra tablosu belgede.
- INT: `TradeSystem`, `RevenueBook`, `TaxSystem`, `SimState.Create`, `Entities.Policies` değişti. Siyaset dalındaki rapor botları da etkilenecek; birleşimde azil sayıları yeniden ölçülmeli.

## ECO-35 Mali olay kimlikleri (2026-12-21)

- Senet kimliği `<finansör>-<yıl>-<sıra>`, `SimState.FiscalRecords` çıkış kutusu: `late`, `guarantor_lost`, `partial`, `settled`. Ayrıntı: [MALI_OLAY_KIMLIKLERI.md](../economy/MALI_OLAY_KIMLIKLERI.md).
- Test 447/447, finance 5/5 (ECO-34 ile aynı sonuç).
- INT-19: `FiscalRecords` → `s.Fiscal.React` bağlantısı.

## Durum özeti (2026-12-21 akşam, Claude)

- Ekonomi kolunu 2026-12-21'de Claude devraldı (kullanıcı kararı). Son Codex commiti f0f16a7 (15 Aralık).
- Dalda: ECO-26 hazine defteri (d8432e7), ECO-34 teşhis (53c531a) ve hamaliye (5573869), ECO-35 mali olay kimlikleri (65d9fa4). Pano: üçü Dalda. Son tam test 447/447, regional ve finance 5/5.
- Açık: ECO-27..33. Önerilen sıra: ECO-32 (20 tohum dayanıklılık, hamaliye dengesini doğrular) → ECO-33 → ECO-31 → kalanlar.
- Ayar noktası: `Policies.DefaultPorterage = 1`. Oyun fazla kolay gelirse 0,5.
- Birleştirme: önce `feature/politics` ile; INT-19 `FiscalRecords` → `s.Fiscal.React`. Siyaset raporundaki azil sayıları hamaliye ile değişecek, birleşik kopyada yeniden ölçülmeli. Arayüz (`feature/ui`, f9200b6) en son.
- Belgeler: `docs/economy/HAZINE_DEFTERI.md`, `HAZINE_ERIMESI.md`, `MALI_OLAY_KIMLIKLERI.md`.

## ECO-27 · Bölgesel kredi teklifleri

- Ekonomi dalında tamamlandı. Directory.Build.props, src/Sim/Economy/RegionalCredit.cs, src/Sim.Tests/RegionalCreditTests.cs ve docs/economy/BOLGESEL_KREDI.md değişti.
- dotnet test src/Sim.Tests --no-build ile 450/450 geçti. bc95c88 siyaset kaynaklarının geçici kopyasında yeni dosyalarla --filter FullyQualifiedName~RegionalCredit 5/5 geçti.
- POL-08 kaynakları bulununca Offers etkinleşir. INT-01 sonrasında beş testin de çalıştığını doğrula. Karşılaştırma salt okunur, imza ve arayüz eklenmedi. Sırada ECO-28.

## ECO-28 · Ticaret hattında haber ve yerel deneme sürelerini ayır

- src/Sim/Economy/Technique.cs src/Sim.Tests/TechniqueTests.cs src/Sim/Economy/CityEconomy.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~TechniqueTests" geçti. İran hattında 520 hafta gecikme ve kayıt dönüşü sınandı. Teknik ataması senaryo bazlı.
- Sırada ECO-29.

## ECO-29 · Erken üretim eğitimini yatırım ve malzeme hesabına bağla

- src/Sim.Tests/PioneerTests.cs src/Sim/Economy/Technique.cs src/Sim/Economy/CityEconomy.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PioneerTests" geçti. 200 araç ve 100 eğitim maliyeti, 13 haftalık %10 girdi tasarrufu.
- Sırada ECO-30.

## ECO-30 · Rakip şehirlerde yerel bütçe üretim ve ithalat kararları

- src/Sim/Economy/LocalPlan.cs src/Sim.Tests/LocalPlanTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~LocalPlanTests" geçti. Yerel bütçe ve stokla 13 haftalık karar, yalnız yetkili satış. Kopya ve tekrar testi geçti.
- Sırada ECO-31.

## ECO-31 · Krizde otomatik ikmal ve senet ödemelerini durdur

- src/Sim.Tests/MandateTests.cs src/Sim/Trade/CityNetwork.cs src/Sim/Trade/BillBook.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~MandateTests|FullyQualifiedName~NetworkEconomyTests|FullyQualifiedName~BillTests" geçti. Krizde otomatik sipariş ve iskonto durur. Ortak haftalık tavan, manuel işlem ve kayıt testi.
- Sırada ECO-32.

## ECO-32 · Ortak tohumlarda ekonomik dayanıklılığı ölç

- src/Sim.Cli/EconomicStress.cs src/Sim.Tests/EconomicStressTests.cs src/Sim.Cli/Program.cs docs/economy/ECO32.md docs/economy/ECO32.csv
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~EconomicStressTests" geçti. 60 koşu, 6 azil, sıfır fiyat ihlali ve senet temerrüdü. Tahıl politikasında yüksek temel ihtiyaç açığı. ECO32.md.
- Birleşik sürümde yeniden doğrula.

## ECO-33 · Dokuma yatırımı ve üç reçeteyi aynı haftalarda karşılaştır

- src/Sim.Studies/Sim.Studies.csproj src/Sim.Studies/Program.cs src/Sim.Cli/LoomStudy.cs docs/economy/ECO33.csv docs/economy/ECO33.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~Textile" geçti. Tohum 4 ve iki yatırım haftası, üç reçete. Taban fiyatı aynı.
- Sırada ECO-36.

## ECO-36 · İki hamaliye tarifesini beş ortak tohumda ölç

- src/Sim.Studies/Program.cs docs/economy/ECO36.csv docs/economy/ECO36.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~EconomicStressTests|FullyQualifiedName~Porterage" geçti. Beş tohumda 0,5 ve 1 tarife karşılaştırması. Varsayılan korundu.
- Birleşik sürümde yeniden doğrula.

## ECO-37 · Venedik seferinde ortaklık ve kredi risklerini ayır

- src/Sim/Economy/VeniceVoyage.cs src/Sim.Tests/VeniceVoyageTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~VeniceVoyageTests" geçti. 1000 akçede tam kayıp ortaklıkta finansöre, kredide işletmeciye 1060 yük getiriyor. 5 test.
- Sırada ECO-38.

## ECO-38 · Amsterdam takasında nakit gereksinimini ve masrafı ölç

- src/Sim/Economy/AmsterdamClearing.cs src/Sim.Tests/AmsterdamClearingTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~AmsterdamClearingTests" geçti. 1000 borç ve 800 alacakta nakit gereği 1020 → 205, masraf 20 → 5. Açılış bilgisi çağırandan.
- Sırada ECO-39.

## ECO-39 · İsfahan ipeğinde su ve kervan kısıtlarını karşılaştır

- src/Sim/Economy/IsfahanSilk.cs src/Sim.Tests/IsfahanSilkTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~IsfahanSilkTests" geçti. 10 top maliyeti normal 380, kuraklıkta 460, iki kesintide 520. Karma siparişte miktar sınırı doğrulandı.
- Sırada ECO-40.

## ECO-40 · Surat dokuma avansını gecikme ve iptalde uzlaştır

- src/Sim/Economy/SuratContract.cs src/Sim.Tests/SuratContractTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~SuratContractTests" geçti. 5 testte avans tek sayıldı. İptalde iade, üretim gideri ve bekleme maliyeti ayrıldı.
- Sırada ECO-41.

## ECO-41 · Şehirler arası kredi defterlerini kur ve ödeme bazında uzlaştır

- src/Sim/Economy/IntercityCredit.cs src/Sim.Tests/IntercityCreditTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~IntercityCreditTests" geçti. Bursa ve Selanik defterleri, kur, temerrüt ve kayıt geçti. Ortak kimlikler için INT-02 bekleniyor.
- Sırada ECO-42.

## ECO-42 · Pazarlar arası mal akışını kesinti ve toparlanmada doğrula

- src/Sim/Economy/NetworkStock.cs src/Sim.Tests/NetworkStockTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~NetworkStockTests" geçti. Bursa arzı dört hafta kesildi. 20 birim sevkiyat iki hafta sonra açığı kapattı. Çift teslim yok.
- Sırada ECO-43.

## ECO-41 · Senetlerde ortak şehir kimliğini doğrula

- src/Sim/Data/CityIdentity.cs src/Sim/Economy/IntercityCredit.cs src/Sim.Tests/IntercityCreditTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~IntercityCreditTests" geçti. INT-02 (9b6232c) kimlik dosyası aynı. Pazar ve takma ad reddi, kısmi ödeme, temerrüt, kur ve kayıt geçti.
- Birleşik sürümde yeniden doğrula.

## ECO-43 · Beş başlangıcın ilk on yılını eşlenmiş şoklarla karşılaştır

- src/Sim.Cli/OpeningStudy.cs src/Sim.Tests/OpeningStudyTests.cs src/Sim.Studies/Program.cs docs/economy/ECO43.csv docs/economy/ECO43.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~OpeningStudyTests" geçti. 5 şehir ve 5 ortak tohumda 520 haftalık ekonomik senaryo. Oynanabilirlik INT-20/21 kapsamında.
- Birleşik sürümde yeniden doğrula.

## ECO-31 · Yerel ekonomi seçeneklerini kayıtlı oyun komutlarına bağla

- src/Sim.Tests/RegionalCommandTests.cs src/Sim/Core/CommandHandler.cs docs/economy/YEREL_KOMUTLAR.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~RegionalCommandTests|FullyQualifiedName~MandateTests" geçti. Release tam paket 473/473, odak testleri 62/62. Komutlar ve kayıt doğrulandı. Arayüz bağlantısı INT-10. ECO-01–43 ekonomi dalında, INT-01 ile birleşim bekliyor.
- Birleşik sürümde yeniden doğrula.

## ECO-44 · Mevduat rezervini ve panik çekimlerini uzlaştır

- src/Sim/Trade/DepositBank.cs src/Sim.Tests/DepositBankTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~DepositBankTests" geçti. Tek toplu mevduat hesabı, %20 rezerv ve panik sonrası ödeme sınandı. Kurum bağlantısı POL-08 kaynaklarıyla açılır.
- Sırada ECO-45.

## ECO-45 · Merkez borcunu vade ve yetkiye göre yenile

- src/Sim/Trade/PublicNote.cs src/Sim.Tests/PublicNoteTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PublicNoteTests" geçti. İki vadede faiz, yeni anapara ve gecikmiş bakiye korundu. Açılış yılı ve yetki senaryodan gelir.
- Sırada ECO-46.

## ECO-46 · Sefer zararında sigorta primini ve tazminatı sınırla

- src/Sim/Trade/MarinePolicy.cs src/Sim.Tests/MarinePolicyTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~MarinePolicyTests" geçti. Venedik ortaklık ve kredi seferleri, muafiyet, tavan, kayıt sonrası mükerrer başvuru sınandı.
- Sırada ECO-47.

## ECO-47 · Fiziksel arz kaybını piyasadan çekilen stoktan ayır

- src/Sim/Trade/SpeculativeStock.cs src/Sim.Tests/SpeculativeStockTests.cs src/Sim/Economy/NetworkStock.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~SpeculativeStockTests|FullyQualifiedName~NetworkStockTests" geçti. Bursa stok ve nakit uzlaştı. Toplam envanterde özel stok bir kez sayılıyor.
- Sırada ECO-48.

## ECO-48 · Hane varlıklarını borç ve ortaklıkla birlikte devret

- src/Sim/Trade/HouseSuccession.cs src/Sim.Tests/HouseSuccessionTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~HouseSuccessionTests" geçti. İki nesilde işletme hesabı korunur. Hak, ortaklık payı ve banka borcu tek kez devredildi. Ölüm bildirimi POL-59 bağlantısını bekler.
- Sırada ECO-49.

## ECO-49 · Üç şehirde kredi zinciri ve koşullu kurtarmayı ölç

- src/Sim/Trade/CreditChain.cs src/Sim.Tests/CreditChainTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~CreditChainTests" geçti. Akçe üzerinden stres senaryosu. 80 destek iki kademede 80 açığı kapattı. Ana kayıt değişmedi.
- Sırada ECO-50.

## ECO-50 · Kaçak rotalarda aracı bedeli ve el koymayı işle

- src/Sim/Trade/Contraband.cs src/Sim.Tests/ContrabandTests.cs src/Sim/Trade/TradeSystem.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~ContrabandTests" geçti. İsteğe bağlı rota. Tam yakalama ve geçişte aracı, ceza ve belgeli sevkiyat kontrol edildi.
- Sırada ECO-51.

## ECO-51 · Kartel çözülmesi ve yeni girişin piyasa payını ölç

- src/Sim/Trade/CartelMarket.cs src/Sim.Tests/CartelMarketTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~CartelMarketTests" geçti. 100 birim piyasada toplam marj kartelde 600, ayrılmada 420, rakip girişinde 200.
- Sırada ECO-52.

## ECO-52 · Rakiplerin siparişlerini ulaşan fiyat haberleriyle sınırla

- src/Sim/Trade/MarketLetter.cs src/Sim.Tests/MarketLetterTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~MarketLetterTests|FullyQualifiedName~LocalPlanTests" geçti. Rakipler yalnız teslim edilmiş haberle bütçe seçer. Güncel gizli fiyat, haber yaşı ve kayıt dönüşü sınandı.
- Sırada ECO-53.

## ECO-53 · Yol ve liman bakımını sevk kapasitesine bağla

- src/Sim/Trade/TransportAsset.cs src/Sim.Tests/TransportAssetTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~TransportAssetTests|FullyQualifiedName~NetworkEconomyTests" geçti. İsteğe bağlı yol ve liman aşınması. Ertelemede kapasite 30→22, onarım ve çift ödeme kontrolü geçti.
- Sırada ECO-54.

## ECO-54 · Usta göçünü ücret ve konut kapasitesine bağla

- src/Sim/Trade/SkilledLabor.cs src/Sim.Tests/SkilledLaborTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~SkilledLaborTests|FullyQualifiedName~NetworkEconomyTests" geçti. Ücret farkı ve iki konutluk boşlukta yalnız iki usta taşındı. Nüfus ve eğitimli kişi toplamı korundu.
- Sırada ECO-55.

## ECO-55 · Liman seçiminde süre ücret ve teslim riskini fiyatla

- src/Sim/Trade/PortBid.cs src/Sim.Tests/PortBidTests.cs  docs/economy/IKINCI_DONEM.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PortBidTests" geçti. Liman geliri tekilleşti. Release 489/489, ortak kopyada 37/37. docs/economy/IKINCI_DONEM.md bağlantı notları.
- Ortak sürümde yeniden doğrula.

## ECO-54 · Göç davetinde eğitimli nüfus sınırını ayrı doğrula

- src/Sim/Trade/SkilledLabor.cs src/Sim.Tests/SkilledLaborTests.cs src/Sim/Trade/CityNetwork.cs docs/economy/IKINCI_DONEM.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~SkilledLaborTests|FullyQualifiedName~NetworkEconomyTests" geçti. Göç daveti usta sayısını koruyor. Release 490/490. Ortak dal 6ecc1f5 geçici kopyasında 38/38. ECO-44–55 entegrasyonu Claude sorumluluğunda.
- Ortak sürümde yeniden doğrula.

## ECO-56 · Konut talebi ve liman erişimiyle haftalık kira

- src/Sim/Trade/UrbanLease.cs src/Sim.Tests/UrbanLeaseTests.cs src/Sim/Trade/CityNetwork.cs docs/economy/UCUNCU_DONEM.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~UrbanLeaseTests" geçti. Kira haftalık ağ adımında tahsil edilir. Ödenmeyen bakiye devreder, kefalet korunur.
- Sırada ECO-57.

## ECO-57 · Özel bankalarda kuruluş ve mevduat rekabeti

- src/Sim/Trade/PrivateBank.cs src/Sim.Tests/PrivateBankTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PrivateBankTests|FullyQualifiedName~DepositBankTests" geçti. ECO-44 defteri kullanılır. Yerel teklifleri senaryo sağlar. Faiz tercih puanıdır, otomatik ödeme yok.
- Sırada ECO-58.

## ECO-58 · Vadeli emtia satışında teminat ve teslim

- src/Sim/Trade/ForwardSale.cs src/Sim.Tests/ForwardSaleTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~ForwardSaleTests|FullyQualifiedName~SpeculativeStockTests" geçti. Vadede özel stok teslim edilir. Teslim edilemezse alıcı bedel ve teminat alır.
- Sırada ECO-59.

## ECO-59 · Ortak sermaye, pay satışı ve kâr dağıtımı

- src/Sim/Trade/TradingCompany.cs src/Sim.Tests/TradingCompanyTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~TradingCompanyTests" geçti. Ortaklık payları satışta el değiştirir, dağıtım sermayeyi korur. Kesirler şirkette kalır.
- Sırada ECO-60.

## ECO-60 · Sikke ayarı ve gümüş arzını ithalat teklifine bağla

- src/Sim/Trade/SilverStandard.cs src/Sim.Tests/SilverStandardTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~SilverStandardTests|FullyQualifiedName~NetworkEconomyTests" geçti. İthalat fiyatı en çok iki katına çıkar. Spot kayıt ve eski sevkiyat değişmez.
- Sırada ECO-61.

## ECO-61 · Bölgesel uzmanlığı üretim ve usta göçüne bağla

- src/Sim/Trade/CraftQuality.cs src/Sim.Tests/CraftQualityTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~CraftQualityTests|FullyQualifiedName~SilverStandardTests|FullyQualifiedName~SkilledLaborTests" geçti. Yerel girdi ve yeterli usta haftalık kaliteyi yükseltir. İhracat primi en çok yüzde 20.
- Sırada ECO-62.

## ECO-62 · Geçim payını koruyarak sınıfa göre lüks tüketim

- src/Sim/Trade/LuxuryBasket.cs src/Sim.Tests/LuxuryBasketTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~LuxuryBasketTests" geçti. Dört geçim grubu stok ve harcanabilir nakitle sınırlı. INT-38 sınıf kaynağını bağlayacak.
- Sırada ECO-63.

## ECO-63 · Kapalı rotalarda uygun aktarmaları karşılaştır

- src/Sim/Trade/TransitMarket.cs src/Sim.Tests/TransitMarketTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~TransitMarketTests|FullyQualifiedName~DiversionTests" geçti. Mevcut aktarma komutu kullanılır. Kapasite, bütçe, yasaklar ve haftalık gecikme maliyeti korunur.
- Sırada ECO-64.

## ECO-64 · Yerel tarımda ekim düzeni ve toprak yorgunluğu

- src/Sim/Trade/FieldRotation.cs src/Sim.Tests/FieldRotationTests.cs src/Sim/Economy/CityEconomy.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~FieldRotationTests|FullyQualifiedName~CityEconomyTests" geçti. 13 haftalık plan yerel arzı etkiler. Nadas ithalatı kesmez. Yalnız tarımsal şehirlerde etkinleştir.
- Sırada ECO-65.

## ECO-65 · Şehir üretimi ve talebiyle çeyreklik ekonomik döngüler

- src/Sim/Trade/BusinessCycle.cs src/Sim.Tests/BusinessCycleTests.cs src/Sim/Economy/CityEconomy.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~BusinessCycleTests|FullyQualifiedName~CityEconomyTests|FullyQualifiedName~FieldRotationTests" geçti. Üretim ve talep birlikte yüzde 10 eşiğini aşınca vardiya en çok yüzde 5 değişir. Kayıt ortasında sayaçlar korunur.
- Ortak sürümde yeniden doğrula.

## ECO-62 · Vadeli ödeme ve kirayı lüks tüketimden önce işle

- src/Sim/Trade/CityNetwork.cs src/Sim.Tests/LuxuryBasketTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~LuxuryBasketTests|FullyQualifiedName~ForwardSaleTests|FullyQualifiedName~UrbanLeaseTests" geçti. Aynı haftada önce vadeli satış ve kira, ardından lüks tüketim. Kayıt dönüşünde bakiye doğrulandı.
- Ortak sürümde yeniden doğrula.

## ECO-48 · Kuşak devrinde özel hesap, şirket payı ve sözleşme haklarını koru

- src/Sim/Trade/HouseSuccession.cs src/Sim.Tests/HouseSuccessionTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~HouseSuccessionTests|FullyQualifiedName~TradingCompanyTests|FullyQualifiedName~PrivateBankTests|FullyQualifiedName~UrbanLeaseTests|FullyQualifiedName~ForwardSaleTests" geçti. Özel banka özkaynağı, mevduat, şirket payları, vadeli emanet, kira alacağı ve borcu mirasta bir kez sayılır. INT-38 için hazır.
- Ortak sürümde yeniden doğrula.

## ECO-57 · Mevduat getirisini özel bankanın özkaynağından öde

- src/Sim/Trade/PrivateBank.cs src/Sim.Tests/PrivateBankTests.cs src/Sim/Trade/CityNetwork.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PrivateBankTests|FullyQualifiedName~DepositBankTests|FullyQualifiedName~HouseSuccessionTests" geçti. Yıllık oran haftalık paylara ayrılır. Getiri banka özkaynağı ve likidite ile sınırlı. Çekim kuyruğunda durur.
- Ortak sürümde yeniden doğrula.

## ECO-65 · On yıllık bölgesel ekonomiyi ara kayıtlarla karşılaştır

- src/Sim.Tests/RegionalCycleTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~RegionalCycleTests|FullyQualifiedName~BusinessCycleTests" geçti. 520 haftalık iki ekonomi koşusunda 14 ara kayıtla haftalık göstergeler eşleşti. Siyasi olaylar kapsam dışı.
- Ortak sürümde yeniden doğrula.

## ECO-65 · Üçüncü dönem ekonomi devir notları ve birleşik test kanıtı

- docs/economy/UCUNCU_DONEM.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~RegionalCycleTests|FullyQualifiedName~BusinessCycleTests" geçti. 520 hafta ve 14 ara kayıt eşleşti. cd88d60 ile 6f95ab6 geçici birleşiminde Release 949/949. docs/economy/UCUNCU_DONEM.md bağlantı notları.
- Ortak sürümde yeniden doğrula.

## ECO-57 · Özel banka ticari kredisini vadeye ve çekimlere bağla

- src/Sim/Trade/PrivateBank.cs src/Sim/Trade/HouseSuccession.cs src/Sim/Trade/CityNetwork.cs src/Sim.Tests/PrivateLoanTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PrivateLoanTests|FullyQualifiedName~PrivateBankTests|FullyQualifiedName~DepositBankTests|FullyQualifiedName~HouseSuccessionTests|FullyQualifiedName~RegionalCycleTests" geçti. 26 haftalık ticari kredi, kısmi tahsilat ve çekim kuyruğu. Miras hesabında kalan ücret ve borç birlikte izlenir.
- Ortak sürümde yeniden doğrula.

## ECO-57 · Banka seçiminde son on üç ödemenin gerçekleşen getirisini değerlendir

- src/Sim/Trade/PrivateBank.cs src/Sim.Tests/PrivateBankTests.cs
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PrivateBankTests|FullyQualifiedName~PrivateLoanTests|FullyQualifiedName~RegionalCycleTests|FullyQualifiedName~HouseSuccessionTests" geçti. Son 13 ödeme oranı mevduat seçimini etkiler. Geciken ticari kredi kapanana kadar yeni mevduat kabul edilmez.
- Ortak sürümde yeniden doğrula.

## ECO-57 · Özel banka ruhsatı ve kredi sınırını yerel kurumlara bağla

- src/Sim/Trade/PrivateBank.cs src/Sim.Tests/PrivateLoanTests.cs docs/economy/UCUNCU_DONEM.md
- dotnet test src/Sim.Tests --filter "FullyQualifiedName~PrivateBankTests|FullyQualifiedName~PrivateLoanTests|FullyQualifiedName~HouseSuccessionTests|FullyQualifiedName~RegionalCycleTests" geçti. Yerel ruhsat ve kriz limiti, 26 haftalık kredi ve gerçekleşen getiri. Ortak 77805da ile geçici birleşimde Release 954/954. Oyuncu komutu entegrasyonda.
- Ortak sürümde yeniden doğrula.
