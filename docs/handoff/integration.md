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

## integration/claude dalının kaydı

Bu dal `balance/fixes-v1` tabanından açıldı. Kullanıcı kararı (2026-12-22): INT işleri burada yapılır. Ortak dala birleştirme ve pano satırlarını entegrasyon sorumlusu yapar. Bu dal başka dalı kendiliğinden birleştirmez.

## INT-02 Ülke ve şehir kimliği (kısmi)

- Envanter: [INT-02_ENVANTER.md](../integration/INT-02_ENVANTER.md).
- Kod (Definitions):
  - `CityDef.Market` eklendi; şehrin kendi pazarına giden rota yüklemede reddedilir.
  - `cities/<şehir>/zumre.json` varsa o dosya okunur, yoksa ortak liste okunur. İzmir'in parmak izi değişmedi.
- Test: CityIdentityTests 3/3; tam paket 353/353.
- Görünen metin: CityNetwork ve ProvincialCouncil şehir adını `s.Defs.City.Name` üzerinden alıyor; İzmir metni aynı kaldı. Siyaset dalındaki Governor, Counterparts ve ForeignCourts metinleri birleşmeden sonra aynı yolla düzeltilmeli.
- Sırada: iki mahalleli şehir tanımı (Districts, DistrictRelief, SaveGame ikamet).
- Siyaset dalıyla birleşince: `CityProfiles.Estates` önerisi her şehrin `zumre.json` dosyasına yazılabilir.
- Pano önerisi: INT-02 Kısmi.

## INT birleşik koşu (2026-12-22)

Kullanıcı: "ekonomi ve politik dallar şimdilik bitti, entegrasyon adımlarını tamamla".

- INT-01/22: `feature/economy` ve `feature/politics` bu dala birleşti (91ac18a). Çakışmalar:
  - `CityDef`: Market ve RegionalSources ikisi de tutuldu.
  - `EnsureCities`: ekonominin veri döngüsü korundu, siyasi zümreler her yeni şehirde bir kez kuruluyor (INT-18).
  - `AmsterdamMarket.PolicyFactor` tekilleştirildi, `LastReceived` korundu.
  - `CashBook.Measure`: para oynatmayan (reddedilen) komut defteri değiştirmiyor.
- INT-18/19 (60d6392):
  - Venedik tahılı limana indiği hafta senatoya gidiyor (`ArrivalFeed`, yalnız yeni oyun).
  - `FiscalRecords` her hafta bir kez `FiscalReactions`'a akıyor (`Fed` imleci).
  - Göç ve ustalık çeyrekte bir olay olarak `WorkforceReactions`'a gidiyor.
  - Test: IntegrationFeedTests.
- INT-06/09/17/26 (4052e47):
  - `tools/make_cities.py` yedi başlangıcı İzmir kataloğundan üretiyor: İstanbul, Bursa, Selanik, Venedik, Amsterdam, İsfahan, Surat.
  - Şehir yalnız kendi olaylarını yüklüyor.
  - Parmak izi başka şehir klasörlerini saymıyor, İzmir kayıtları geçerli kalıyor.
  - Lonca rolü `CityDef.Guild` üzerinden.
  - Hukuk klasörü yoksa kural yok.
  - Test: StartCityTests.
- INT-07/08: `SaveGame` önceki kaydı `.bak` olarak saklıyor, `ReadOrBackup` bozuk kayıtta yedeğe dönüyor; sürekli ve kayıttan devam eden koşular aynı (ReplayTests, İzmir ve Venedik).
- INT-15: CI matrisi regional ve finance'i de koşuyor; başarısız tohumların durumu raporla yükleniyor.
- INT-14: 20 tohum regional ve finance, birleşik kodda 18/20 geçti. Kalan 2'si oyun içi azil (seed 9 ve 20, itibar), teknik arıza yok.
- INT-13: 100 yıl, tek tohum. İzmir 12,7 sn ve kayıt 17 MB; Selanik 12,9 sn ve 18,6 MB.
- Başlangıç dengesi:
  - Caretaker politikasında yedi başlangıç da 1700'e ulaşıyor.
  - Venedik, Amsterdam, İsfahan ve Surat hazineleri çok yüksek (1,9–9,1 milyon): yerel kural, merkeze ödeme ve gider yok. ECO-43 ve QA-12'ye kalıyor.
  - İstanbul iaşe kotası İstanbul'un kendisine ve İstanbul rotası olmayan şehre uygulanmıyor.
- Test: tam paket 793/793.

## INT-23..25, 31 Arayüz birleşimi ve şehir seçimi (2026-12-22)
- `origin/feature/ui` bu dala çakışmasız birleşti (3 commit). Grafik dalları (`feature/city-graphics`, `feature/graphics`) birleştirilmedi.
- Yeni oyun: vali ekranında "City" satırı; sekiz başlangıç seçilebilir. Ekran seçilen şehrin taslak durumunda simülasyonun kendi `governor` komutlarını çalıştırır (köken, din, özellik, kusur, puan kuralı). Begin taslağı oyuna verir. Yer tutucu öznitelik ve 12 sahte özellik kaldırıldı; yaş kökenden gelir (sim `StartAge`).
- Kayıt: `SaveGame.CityOf(path)` kaydın şehrini tanımlar yüklenmeden okur; yükleme `ReadOrBackup` ile yapılır. Kayıt yolu tek (`user://izmir-save.json`, eski kayıtlarla uyum için adı korundu).
- HUD: amblem adı ve alt satırı şehre göre; zümre portre satırı şehrin kendi zümrelerinden kurulur (yabancı zümreler şimdilik en yakın İzmir portresini kullanır).
- Siyasi kararlar: `Sim.Politics.Prompts` bekleyen her kararı (savaş, iskele krizi, olay zinciri, saray lobisi, Surat imtiyazı, dilekçe, merkeze şikâyet, halef) komutlarıyla ve engel nedeniyle tek listede verir; `Take` engelliyse hiçbir şey değiştirmez. Arayüzde defter satırı ve olay kartı tarzında karar kartı (`Main.Prompts.cs`); yeni savaş/kriz/zincir/saray/halef kartı bir kez açılıp oyunu durdurur, dilekçeler defterde bekler.
- Vali adı boşsa `"{şehir} Valisi"` olur (eskiden sabit "İzmir Valisi").
- Bilinen eksikler: 3B sahne her şehirde İzmir (şehir grafikleri ayrı dalda). Savaş/zincir seçenek metinleri ve engel nedenleri Türkçe veri metni olarak kalıyor (arayüz çerçevesi İngilizce).
- Test: PromptTests (3), SaveReliabilityTests +1; tam paket 797/797. Godot derlemesi 0 hata; `--ui-tour` 13 ekran (yeni: 7-decision, 5-hud-venice).
- Önerilen pano durumu: INT-23, INT-24, INT-25, INT-31 Dalda (integration/claude).

## INT-03/04/05/10/11/12/16 Doğrulama (2026-12-22)
- INT-03: yönetim biçimi değişince şehrin hazinesi bedel kadar azalır, `Estates.Governance` değişir; diğer bütün yerel kaynaklar (stok, kaynaklar, borç) aynı kalır ve kayıttan döner.
- INT-04: her hafta duraklatılan, ortada kaydedilip yüklenen 5 yıllık koşu kesintisiz koşuyla bayt bayt aynı; aynı olay kararı ikinci kez uygulanamaz.
- INT-05: `Definitions.Validate` artık başlangıç/bitiş yılı, hukuk sistemi (`Jurisdictions`), lonca zümresi, yinelenen rota, rota mallarını ve yıllarını, gemi rotasını reddediyor; hata mesajı geçersiz kimliği adlandırıyor. Sekiz başlangıç da doğrulamadan geçiyor.
- INT-10: `PromptTests` her siyasi kararın komutunu ve engelini sim ile eşleştiriyor (100 yıl).
- INT-11: hedef ödülü bir kez verilir (`AGoalPaysOnce`).
- INT-12: dönem sonu ve azilde borç ve süreli kredi silinmez; serbest oyunda kredi süresini doldurur. Açık karar devri `TermEndTests`'te.
- INT-16: temiz worktree'den Sim.Cli ve Godot derlemesi, proxy kapalı `--smoke-test` PASS. Oyun ağ çağrısı yapmıyor.
- Test: IntegrationValidationTests (9).

## INT-20/21, 27..30 Avrupa ve Asya başlangıçları (2026-12-22)
- Yeni `src/Sim/Integration/CityVentures.cs`, komut `venture` (Target = tür, Value = miktar, Choice = seçenek). Her yabancı şehrin kendi işi ekonominin kendi hesaplayıcısıyla kapanır:
  - Venedik `voyage` (500–2500, partnership/credit, 26 hafta, ECO-37 `VeniceVoyage`). Üst sınır ECO-37 kredi limiti.
  - Amsterdam `clearing` (1000–20000, bank/direct, anında, ECO-38 `AmsterdamClearing`).
  - İsfahan `silk` (5–60 top, 8 hafta, ECO-39 `IsfahanSilk.Source`; kuraklık yıl%7, yol kesintisi yıl%11 oyun varsayımı).
  - Surat `weaving` (10–100 top, ECO-40 `SuratContract`; avans peşin, muson bekleyişi, %10 iptal).
  - Aynı anda tek iş, 13 hafta ara; rastgelelik ayrı `Fate` ile, ana zar akışına dokunmaz. Kayda girer (`SimState.Ventures`).
- İsfahan rotaları: İzmir'in İskenderiye–Kahire üzerinden giden Hint/Çin rotaları kara yoluna çevrildi (Kandahar, Buhara), Afrika çıkarıldı, Tebriz–İzmir ipek ve halı kervanı eklendi (`tools/make_cities.py`). Fiyatlar oyun varsayımı. Önceden İsfahan hiç ticaret yapmıyordu.
- Arayüz: iş hazırken defterde "The city's own business is ready" satırı ve seçenek kartı (3 miktar × seçenek).
- Kabul: ForeignStartTests (11): yeni oyun, kendi pazarına rota yok, başka şehrin işi reddedilir, iş ortasında kayıt dönüşü aynı sonuç, formüller ekonomi hesaplayıcılarıyla aynı, İsfahan deniz limanı olmadan ticaret yapar, caretaker + kararlar + işlerle dört şehir de 1700'e ulaşır.
- Açık: yabancı hazineler hâlâ çok yüksek (ECO-43/QA-12). Yabancı şehirlerin 3B sahnesi ve portreleri yok.
- Önerilen pano durumu: INT-03, 04, 05, 10, 11, 12, 16, 20, 21, 27, 28, 29, 30 Dalda (integration/claude).
- Test: tam paket 817/817.

## Ortak dala birleşim (2026-12-22)
- Kullanıcı onayıyla `integration/claude` `balance/fixes-v1`'e hızlı ileri sarmayla gönderildi (geçmiş yeniden yazılmadı). İçinde: feature/economy 4cf2688, feature/politics 980cfec, feature/ui cfb4aa6 ve bütün INT işleri.
- Ortak sürümde tam paket 822/822.
- Pano: INT-01 ve INT-03..31 Bitti. INT-32..37 açık; ECO-44..55 ve POL-59..70 önkoşulları bekleniyor.
- Birleştirilmeyenler: feature/city-graphics ve feature/graphics (aynı şehir sahnesi dosyalarında çakışma bekleniyor).
- Sırada: ECO-44 ve POL-59 dalları bu ortak dal ucundan devam etmeli; yeni dallar `balance/fixes-v1`'den güncellenmeli.

## INT-32..37 İkinci dönem bağlantıları (2026-12-22)
- Önce `origin/feature/economy` (ECO-44..55, 4624e82) bu dala çakışmasız birleşti; birleşik paket 919/919.
- Yeni dosyalar `src/Sim/Integration/`: HouseInfluence, BankPanic, WarDebt, PublicTender, PortPower. Ortak dosyalarda yalnız bağlantı satırları: SimState (Panic, WarDebt, Tenders, PortPower), EstateSystem (iki görüş terimi), GovernanceSystem (WarDebt ve Panic adımı), RuleSystem (teftişte ihale), WarFinance (borç seçimi), ProvincialCouncil (liman kaldıracı), TradeSystem (ambargoda kaçak yük).
- Hepsi ekonomi senaryo verisi varken çalışır (senet, banka, kaçak halkası, liman çağrısı, borç veren hane). Bu veriler boşken eski oyun ve bot koşuları değişmez.
- INT-32: hanenin açık alacağı (tuttuğu senet + bankadaki mevduatı) 1000 akçe başına 1 puan, hane başına en çok 3, tüccar zümresine toplam en çok +6. Hane anahtarı mirasta korunur: iki mirasçı olsa da hane bir kez sayılır. İki nesil boyunca sürer; borç kapanınca puan hemen düşer. Hane reisinin ölüm bildirimi oyunda henüz otomatik değil (`Succeed` senaryo çağrısı).
- INT-33: liman söylentisi (rüşvet, veba) bir hafta sonra şehir bankalarında toplu çekim başlatır. O hafta içinde yalanlama çekimi önler; sonra yalanlama kuyruğu dağıtır (mevduat yerinde kalır, güven 100). Her söylenti bir kez vurur, kayıt yüklemede yeniden başlamaz (`Panic.Struck`). Mahalle söylentileri bankaya ulaşmaz.
- INT-34: senaryo bir borç veren hane verirse savaş yılı "loan" seçimi tek senet olur (`war:<yıl>`): hane merkeze öder, merkez 52 hafta sonra %6 faizle döner. Savaşta anapara aynı senette yenilenir, ödenmeyen faiz cezasız bekler. Barışta yenileme yok; kalan borç temerrüttür ve tüccarlar senet başına bir kez küser (−3, 52 hafta). Şehrin haftalık borç ödemesi bu durumda alınmaz (çift tahsilat yok). Borç veren yoksa eski davranış.
- INT-35: tam ambargolu hatta kaçak halkası varsa kalan yük kaçaktır: gümrük ve hamaliye yok, halka bir kez geçirir ya da el koyar. El konan yük yola çıkmaz. İstisna ve kaldırmada yük yeniden yasal; kapasite ve gümrük geri gelir.
- INT-36: `Tenders.Tender` kamu ihalesini kartel piyasasıyla kapatır. Vali ailesi veya sadakat memuru tüccar zümresine bağlıysa bir haneyi kayırabilir: hane önce kendi fiyatıyla doldurur, en ucuz rakibe göre fark "prim" ve çıkar çatışması kaydı olur. Çekilen hane aldığını iade eder, teftiş primi bir kez geri alır (itibar −2). Her adımda kamu defteri = hane defterleri + ödenemeyen borç.
- INT-37: son 52 haftanın liman çağrı payı, adil payın (1/şehir sayısı) üstünde her 10 puan için 1 güç (en çok ±3). Her güç puanı merkez payı itirazında 5 destek puanı sayılır. Pay düşünce güç de düşer; çağrı bir kez sayılır.
- Arayüz: bu köprülerin oyuncu komutu ve kartı yok (ihale, senet ve banka senaryo API'si). Oyuncuya açılması ayrı bir iş.
- Oranlar oyun varsayımıdır, tarihsel veri değildir.
- Test: SecondTermIntegrationTests (8). Tam paket 927/927, oyun derlemesi 0 hata.
- Önerilen pano durumu: INT-32..37 Dalda (integration/claude).

## INT-38 Kuşaklar arası sosyal hareketlilik (2026-12-22)
- `src/Sim/Integration/SocialMobility.cs` (`s.Mobility`), yılda bir kez 50. haftada, kilitli valide çalışır. Komut yoktur.
- Her nüfus grubunun 1/25'i her yıl reşit olur ve şu yollarla zümre değiştirebilir:
  - Servet: zengin usta (40+) tüccar olur. Zengin tüccar (60+) banker (sarraf) olur, ama yalnız şehirde özel banka (ECO-57) ya da sarraf varsa.
  - Yetki: Osmanlı'da 70+ servetli sarraf mültezim olur.
  - Eğitim: vakıf okulu mezunları (POL-74) en yoksul köylü ve zanaatkârdan ulemaya geçer. Her mezun bir kez sayılır.
  - Borç: serveti 8'e düşmüş grubun gençlerinin yarısı bir basamak iner.
- Çıraklık zinciri WorkforceTransitions'ta kalır ve burada ikinci kez sayılmaz.
- Taşınan kişiler servetiyle taşınır: kesir artığı `Residue`'da tutulur. Nüfus ve toplam servet değişmez. Aynı yıl kayıt dönüşünde tekrar etmez (`Done`).
- Hane borcu Pop düzeyinde yok; düşük servet borç göstergesi olarak kullanıldı. Ağ hanelerinin borcu HouseSuccession'da kalır.
- Eşikler ve oranlar oyun varsayımı.
- Testler: SocialMobilityTests (3).
- Gerekli arayüz: Zümre panelinde yıllık "Kuşak değişimi" kaydı (`s.Mobility.Log`).

## Affairs kaydı: her komut oyunda (2026-12-22)
- `src/Sim/Integration/Affairs.cs`: `Affairs.All(s)` bir `Affair(Id, Group, Title, Summary, Lines, Actions, Deadline)` listesi döndürür. Metinler İngilizcedir.
- Her `AffairAction(Label, Command, Blocker)` doğrudan `CommandHandler.Execute` ile gönderilir. Blocker metni simülasyonun Türkçe ret metnidir ve arayüz onu ret tablosuyla çevirir.
- Arayüzün yapacağı: tek bir çekmece açması, kayıtları Group'a göre listelemesi ve her eylem için bir düğme koyması. Deadline > 0 olan kayıtlar oyuncunun kararını bekler.
- Kapsadığı ve daha önce oyunda karşılığı olmayan 29 komut:
  - kâhya kararı, kayırma şikâyeti, zümre ittifakı, görev sözü
  - şehir krizi, lonca arabuluculuğu, kurum itirazı
  - ajanlar, makamlar, hanedan, haklar (meclis, berat, temsil), kuşak kaydı
  - diplomasi (teklif, kabul, ret, yeniden müzakere, tazminat, onarım), yabancı mahalle, Sakız paktı, şehir birliği
  - bölge şehirleri: karşı teklif, himaye, yönetim biçimi, kurum, erken eğitim
  - otomatik alım sınırı, lonca resmi, alım desteği, atölye kapatma, ortaklıktan çıkış, aktarma
  - vakıf okulu
  - yeni oyun ayarları: olay kipi, yerel yönetim, teknik
- `AffairsTests`:
  - Beş şehirde başlangıçta ve iki yıl sonra her eylem ya çalışır ya simülasyonun kendi gerekçesiyle reddedilir.
  - CommandHandler'daki her komut ya oyun kodunda ya Prompts'ta ya Affairs'te geçer. Yeni bir komut eklenirse ve karşılığı yazılmazsa bu test kırılır.
