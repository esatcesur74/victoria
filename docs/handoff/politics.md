# Siyaset devri

Görev listesi: `origin/balance/fixes-v1:docs/TASKS.md`. Pano satırları `scripts/Update-Task.ps1` ile güncellenir.

## Durum

| Görev | Durum | Commit |
|---|---|---|
| POL-01 | Tamam. Kullanıcı A önerisini seçti. | – |
| POL-02 | Tamam. [Yerel zümreler](../politics/YEREL_ZUMRELER.md), himaye, ayaklanma. | 74ec644–7d9aeef |
| POL-03 | Tamam. Yerel kriz karar olayı. | 2dd493d |
| POL-04 | Tamam. [Yönetim biçimleri](../politics/YONETIM_BICIMLERI.md). | 55afde4 |
| POL-05 | Tamam. [Amsterdam naip meclisi](../politics/AMSTERDAM.md). | a1aaee0 |
| POL-06 | Tamam. [Diplomasi](../politics/DIPLOMASI.md). | 8c96f1b |
| POL-07 | Tamam. Nüfuz ve yaptırım (aynı belge). | 605ca09 |
| POL-08 | Tamam. [Kurumlar](../politics/KURUMLAR.md). | 243f5c7 |
| POL-09 | Tamam. [Dilekçeler](../politics/DILEKCELER.md). | c759f53 |
| POL-10 | Tamam. [İttifaklar](../politics/ITTIFAKLAR.md). | 9cd7c9d |
| POL-11 | Tamam. [Temsilci](../politics/TEMSILCI.md). | 7dbadc7 |
| POL-12 | Tamam. [Merkezle pazarlık](../politics/MERKEZ_PAZARLIK.md). | 13fda41 |
| POL-13 | Tamam. [Kayırma](../politics/KAYIRMA.md). | e42dae5 |
| POL-14 | Tamam. [Göç](../politics/GOC.md). | 7e60a3f |
| POL-15 | Tamam. [Venedik](../politics/VENEDIK.md). | e516774 |
| POL-16 | Tamam. [Elçiler](../politics/ELCILER.md). | 0531159 |
| POL-17 | Tamam. [Çatışan anlaşmalar](../politics/CATISMA.md). | 7b7aeab |
| POL-18 | Tamam. [Karşı taraf kararları](../politics/KARSI_TARAF.md). | aa5cee9 |
| POL-19 | Tamam. [Olay zincirleri](../politics/OLAY_ZINCIRLERI.md). | 1afea57 |
| POL-20 | Tamam. [Denge raporu](../politics/DENGE_RAPORU.md). | 06568e7 |
| POL-21 | Tamam. [Vali Gündemi](../politics/VALI_GUNDEMI.md) çekirdeği, İzmir'in üç kolu. | 5f62184 |
| POL-22 | Tamam. Vali'nin mirası (aynı belge). | 9175e70 |
| POL-23 | Tamam. Şehir ve dönem odakları (aynı belge). | 600774e |
| POL-24 | Tamam. Odakların diplomatik duruşu (aynı belge). | f03e744 |
| POL-25 | Tamam. [Ajanlar](../politics/AJANLAR.md). | 1bd3116 |
| POL-26 | Tamam. [Rakip liman Sakız](../politics/SAKIZ.md). | 6bd139c |
| POL-27 | Tamam. [Hazinedeki sapma](../politics/HAZINE_SAPMA.md). | 4c4ec5a |
| POL-28 | Tamam. [Strateji botu](../politics/STRATEJI_BOTU.md). | 9f78a5f |
| POL-29 | Tamam. [Taahhüt](../politics/TAAHHUT.md). | 6b0ca0b |
| POL-30 | Tamam. [Ortak dilekçe](../politics/DILEKCELER.md). | d355e03 |
| POL-31 | Tamam. [Lonca arabuluculuğu](../politics/LONCA_ARABULUCULUK.md). | bu dalın HEAD'i |

## POL-03 · Yerel kriz

- 13 hafta ağır küskünlük artık doğrudan ceza değil, 4 haftalık bir karar açar (`LocalCrisis.cs`, komut `city_crisis`).
- Seçenekler: **taviz** (200 + 600 × ağırlık akçe, zümre 45'e çıkar, rakibi −5), **bastır** (150 akçe; garnizon güçlüyse itibar −1, destek −5, isyancı zümre ağırlığı −0,05; zayıfsa itibar −3 ve merkez payı 26 hafta yarıda), **bekle** (merkez payı 13 hafta yarıda). Karar verilmezse bekle uygulanır.
- Bastırma için yeniçeri ağırlığı en az 0,30 ve memnuniyeti en az 40 olmalı. Aynı bastırma Selanik'te başarılı, Bursa'da başarısız (test).
- Açık kriz varken ikinci kriz açılmaz ve ceza yazılmaz. Kriz bir kez kapanır; süre dolunca tek bir 13 haftalık direniş uygulanır (test).
- Açık kriz kayda girer; kayıttan sonra aynı seçim aynı sonucu verir (test).

## POL-04 · Yönetim biçimleri

- `GovernanceForm.cs`: eyalet (varsayılan), muhafız, tüccar naipleri. Her biçimin bir avantajı ve bir dezavantajı var. Vergi tepkisi, zümre eğilimi, himaye/taviz fiyatı ve bastırma kuralını değiştirir.
- Komut `city_governance`: 800 akçe, 156 hafta kilit, açık krizde kapalı, naipler Osmanlı şehrine seçilemez.
- Eski kayıt `eyalet` ile açılır, önceki tepkiler ve fiyatlar aynı (test). Bölgesel `balance.csv` POL-03 ile birebir aynı.
- INT-03 bağlantısı: yönetim değişince yetkilerin yenilenmesi için sözleşme `GovernanceForm.Change` üzerinden kurulabilir.

## POL-05 · Amsterdam

- `AmsterdamCouncil.cs`: naip yönetimli üç zümre, 13 haftalık tutum kararı (olağan, prim, yönelme). İzmir'den arz kesilince prim; güven de düşükse yönelme (testler).
- Mal ve para çift sayılmaz: meclis yalnız teklif çarpanını değiştirir.
- Ortak / ekonomi dosyalarına asgari bağlantı: `SimState.Dutch` alanı ve `Create` kurulumu; `AmsterdamMarket.PolicyFactor` ve `Bid` çarpanı; `GovernanceSystem` içinde `s.Dutch.Step(s)`. ECO-18 (Amsterdam piyasası) stok ve ödeme sözleşmesini kurarsa çarpan oraya taşınmalı.
- Regional 4/5; yalnız 4 numaralı koşu küçük farkla değişti.

## POL-06 · Diplomasi

- `Diplomacy.cs`: genel süreli anlaşma kaydı (teklif, kabul, ret, düşme, bitiş, bekleme süreleri). İlk anlaşma `dutch_berth`.
- Kabulde mevcut `PortCharter` 104 hafta `dutch` kurulur; liman imtiyazı sürerken kabul engellenir. Böylece kapasite, güven ve zümre etkisi tek kez uygulanır.
- Bağlantılar: `SimState.Diplomacy`, `AmsterdamMarket.LastReceived`, `CommandHandler` `diplomacy`, `GovernanceSystem` adımı.
- Ekonomi notu: tahmini prim (`PremiumValue`) rapor içindir, deftere yazılmaz; gerçek para `TradeSystem` üzerinden akar.

## POL-07 · Nüfuz ve yaptırım

- Çeyrek teslim taahhüdü (78 birim), nüfuz (+3/−8), ikinci ihlalde iptal ve 26 haftalık hat yaptırımı (`route:amsterdam` ×0,5), 600 akçe tazminatla erken kaldırma.
- İlgisiz hatların kapasitesi değişmiyor ve yaptırım tam süresinde bitiyor (testler `SanctionTests`).
- Risk: yaptırım `Modifier` listesinde; ekonomi kolu `route:` çarpanını başka amaçla kullanırsa çarpımsal birleşir.

## POL-08 · Kurumlar

- `Institutions.cs`: avarız vakfı (1620) ve malikâne (1695). Hazırlık, erken benimseme primi ve ulema tepkisi; komut `city_institution`.
- Senet sicili ve İzmir hazinesi değişmiyor. ECO-27 (bölgesel finans kurumları) aynı `Institution` kaydını kredi kurumları için kullanabilir.
- Risk: tarihsel yıllar birincil kaynakla doğrulanmadı (belgede ayrı).

## POL-09 · Dilekçeler

- `Petitions.cs`: liman ve iç mahallede ekmek ve iş dilekçesi; tekrar yok, kendiliğinden kapanma, söz/ret/yanıtsız etkileri İzmir zümre görüşüne gider.
- Ortak dosya bağlantıları: `SimState.Petitions` ve `Create`, `EstateSystem` hedefi, `GovernanceSystem` adımı, `CommandHandler` `petition`.
- Arayüz ihtiyacı: açık dilekçe listesi ve iki düğme (söz, reddet).

## POL-10 · İttifak

- `EstateAlliance.cs`, `CityCompact.Alliance`: tek istişarelik ittifak, ortaklardan biri 35 altına düşünce dağılır. Güç bir kez sayılır.
- Arayüz ihtiyacı: istişare panelinde destekleyen/karşı çıkan zümre seçimi.

## POL-11 · Temsilci vaadi

- `Stewardship.cs`: olağan/iddialı vaat, başarıda ucuz yenileme, başarısızlıkta 52 hafta yasak; tek değerlendirme.
- `CommandHandler` `appoint_steward` artık `Choice` ile vaadi alır (boş = eski davranış).

## POL-12 · Merkezle pazarlık

- `ProvincialCouncil`: `Counters`, `Counter`, `Deliberate`, `EffectiveShare`. Komut `city_counter`. Tahakkuk eden haftalar değişmez.
- Ekonomi notu: merkez geliri kabul süresince %25 ile tahsil edilir; regional bot karşı teklif vermediği için koşular değişmedi.

## POL-13 · Kayırma

- `Favoritism.cs`: ayrıcalık defteri, şikâyet, şeffaf inceleme / örtbas, yıllık teftişte tek seferlik ifşa.
- Bağlantılar: `SimState.Favors`, `RuleSystem` bulgu anı, `LocalEstates.Patronize`, `Stewardship.Appoint`, `CommandHandler` `favor_review`.
- Risk: bot politikaları temsilciyi aynı zümreye tekrar atarsa teftiş riski artar; regional koşuda etkisi görülmedi.

## POL-14 · Göç

- `LocalEstates.Migrate`: `CityNetwork.Moves` kayıtlarından geçici zümre tepkisi; küçük hareket sessiz, tek okuma, yavaş sönüm.
- Regional: 2 numaralı koşunun azli 1675 → 1677 (destek farkı göç yönünü etkiliyor). ECO kolu göç kuralını değiştirirse bu tepki kendiliğinden uyar.

## POL-15 · Venedik

- `VeniceSenate.cs`: patrizi, mercanti, arsenale. Venedik hattına giden tahılı izler; 8 hafta açıkta tahıl ruhsatı ister.
- `Diplomacy.cs`: `grain_license` türü, İzmir'in kendi teklifi (`Pitch`, komut `diplomacy` + `offer:<tür>`), karşı tarafın zümre puanı (`VeniceSenate.Weigh`, `AmsterdamCouncil.Weigh`), ruhsat resmi, Girit Savaşı'nda ihlalsiz askı.
- Aynı teklifi Amsterdam reddeder, Venedik kabul eder; Venedik'in yanıtı nüfuza ve tahıl açığına bağlı. Frenk gümrüğü %3 korunur (testler `VeniceTests`, 7).
- Ortak dosya bağlantıları: `TradeSystem.Dispatch` memnu meta koşuluna `!s.Diplomacy.Licensed(...)`; `SimState.Venice` ve `Create` kurulumu; `GovernanceSystem` içinde `s.Venice.Step`; `EstateSystem` içinde `s.Diplomacy.Opinion`; `CommandHandler` `offer:` seçimi. INT onayı gerekir.
- Ekonomi notu: ruhsat İstanbul iaşesiyle aynı buğdaya talip olur. ECO tarafı tahıl dengesi kurarsa ruhsatlı ihracat oraya bağlanmalı.

## POL-16 · Elçiler

- `Diplomacy.cs`: `Envoys`, `TravelWeeks` (Venedik 4, Amsterdam 8), yoldaki durumlar (`travelling`, `accepting`, `pitched`, `answering`), varışta yeniden denetim ve `lost`. `Pitch` artık antlaşma kaydını döndürür.
- Karşı taraf elçi vardığında karar verir; yanıt penceresi varıştan açılır; geç ulaşan kabul bir kez uygulanır; yoldayken kayıt/yükleme aynı sonuca varır (testler `EnvoyTests`, 6).
- Ortak dosya: `SimState.Create` içinde `Diplomacy.Envoys = true`. Eski kayıt anlık haberle kalır.
- UI notu (yalnız kayıt): yoldaki teklifler `Diplomacy.Pending(partner)` ile gösterilebilir; arayüze dokunulmadı.

## POL-17 · Çatışan anlaşmalar

- `Diplomacy.cs`: `Privilege`, `Holder`, `Conflict` (mevcut yükümlülük + ihlal maliyeti metni), `Renegotiate`/`Buyout`, `Withdraw`; yeni `venice_berth` antlaşması (+%15 hat, 150 akçe/çeyrek kira). `VeniceSenate` doyurulmuş ve dost iken iskele önceliği ister.
- Komut: `diplomacy` + `renegotiate`. Vazgeçme mevcut `reject` ile.
- Testler `TreatyConflictTests` (6): çatışma metni, vazgeç, yeniden müzakere (yaptırımsız), süresi dolanın engellememesi, farklı ayrıcalıkların bir arada olması, elçi varışında kayıp.
- Risk: `venice_berth` çarpanı `route:venice` üzerinde; POL-07 yaptırımıyla çarpımsal birleşir (tasarım gereği).

## POL-18 · Karşı tarafın kararları

- `Counterparts.cs`, `EventChains.cs`, `PoliticalLayer.cs`: `PartnerView` (yalnız karşı tarafın gördükleri), saf `Decide` (teklif / bekle / reddet), `Consider` (kayıt, askıya alma, teklif). Amsterdam ve Venedik teklifleri artık buradan geçer.
- `Diplomacy.cs`: `Decisions` (son 60), `RefusingUntil`, `Treaty.Initiator`; askıdaki taraf İzmir elçisini reddeder.
- Sıklık: 104 haftada en çok 2 teklif, aralarında en az 26 hafta.
- Testler `CounterpartTests` (5).
- UI notu (yalnız kayıt): `Decisions` kaydı "karşı tarafın gerekçesi" paneline uygundur; arayüze dokunulmadı.

## POL-19 · Olay zincirleri

- `EventChains.cs`: "Konsoloslar İzmir'e taşınıyor" (1619–1624) ve "Viyana seferi ve Kutsal İttifak" (1683–1686). Her biri iki seçim ve gecikmeli sonuç; kaynaklar belgede.
- Komut `event_chain`; 8 hafta yanıt süresi, sonra varsayılan. Alternatif kipte kayma bir kez çekilir ve saklanır; zincir bir kez başlar.
- Bağlantılar: `SimState.Chains` (+ `Create` içinde etkin), `GovernanceSystem` adımı, `EstateSystem` görüş terimi, `Diplomacy.Adjust`.
- Bölgesel koşu değişti (bot varsayılanları alıyor): 1 numara hazine 31662 → 9083 (geçiyor), 3 numara itibar 56 → 75. Ayrıntı belgede.
- Ortak dosya notu: zincirler `data/events` katalogunu kullanmıyor; veri katalogu sahibi isterse INT aşamasında JSON'a taşınabilir. Kutsal İttifak yıllarında Venedik hattı veride açık; ECO/veri sahibi isterse kapanış eklenebilir.

## POL-20 · Yüzyıllık denge raporu

- `PoliticalLayer.cs` (katmanı kapatır), `src/Sim.Cli/PoliticsReport.cs` (açık/kapalı beş başlangıç ve kayıttan devam), `Program.cs` içinde `politics` alt komutu (ortak dosya, tek satır). `Diplomacy.Refusals` tam oyun sayacı.
- Sonuç: açık kipte 5/5, kapalıda 4/5 (2 numara 1676 azil). Açıkken ortalama destek 55, kapalıda 63. Kriz 0. Antlaşmaların hepsi Venedik'ten; Amsterdam güveni düşük kaldığı için 347 kez reddediyor. 1650 kaydından devam kesintisiz koşuyla aynı.
- Sorunlar ve açık ihtiyaçlar rapordaki listede; özetle: Amsterdam bot oyununda ölü, kriz eşiğine ulaşılmıyor, ruhsat/kira gelirleri cömert, tohumlar arası çeşitlilik düşük.
- Testler `PoliticsReportTests` (3).

## Denge ayarı (POL-20 sonrası)

- Kriz eşiği 27, ruhsat kotası haftada 4 (`Diplomacy.LicenseQuota`), taahhüt 26, kira 100, düşük teslimat güveni artık "bekle". Ayrıntı ve tablo `DENGE_RAPORU.md` sonunda.
- `PoliticsReport` içinde `active` test botu (krizleri ve zincirleri yanıtlar, ruhsat elçisi gönderir).
- Ortak dosya: `TradeSystem` memnu meta satırı kota mantığıyla değişti.
- 450/450 test. Sıradaki: rakip liman Sakız (kullanıcı onaylı, başlanmadı). Arayüz ayrı thread'de.

## Liste sonu

POL-01–20 tamamlandı. Sonraki iş kullanıcı ya da entegrasyon kararına bağlı: rapordaki denge ayarları, ECO-18/19 bağlantıları ve INT onayları.

## Değişen yollar (POL-02–20)

- Siyaset: `src/Sim/Politics/LocalEstates.cs`, `LocalCrisis.cs`, `GovernanceForm.cs`, `AmsterdamCouncil.cs`, `Diplomacy.cs`, `Institutions.cs`, `Petitions.cs`, `EstateAlliance.cs`, `CityCompact.cs`, `Stewardship.cs`, `Favoritism.cs`, `VeniceSenate.cs`, `Counterparts.cs`, `RuleSystem.cs`, `EstateSystem.cs`, `ProvincialCouncil.cs`, `src/Sim.Tests/LocalEstateTests.cs`, `GovernanceFormTests.cs`, `AmsterdamCouncilTests.cs`, `DiplomacyTests.cs`, `SanctionTests.cs`, `InstitutionTests.cs`, `PetitionTests.cs`, `EstateAllianceTests.cs`, `StewardPledgeTests.cs`, `CounterOfferTests.cs`, `FavoritismTests.cs`, `MigrationMoodTests.cs`, `VeniceTests.cs`, `EnvoyTests.cs`, `TreatyConflictTests.cs`, `CounterpartTests.cs`, `EventChainTests.cs`, `PoliticsReportTests.cs`, `docs/politics/`.
- Ortak / ekonomi dosyaları, entegrasyonda onay gerekir:
  - `src/Sim/Core/CommandHandler.cs`: `city_patron`, `city_crisis`, `city_governance`, `diplomacy`, `city_institution`, `petition`, `estate_alliance`, `city_counter`, `favor_review` case'leri.
  - `src/Sim/Economy/CityEconomy.cs`: `Estates` alanı, `Step` içinde `Estates?.Step`, `SettleTaxes` siyasi terimi, `EnsureCities` atama.
  - `src/Sim.Cli/Program.cs`: `politics` alt komutu; `src/Sim.Cli/PoliticsReport.cs` yeni (POL-20).
  - `src/Sim/Trade/TradeSystem.cs`: memnu meta koşulunda `Diplomacy.Licensed` (POL-15).
  - `src/Sim/Core/SimState.cs`: `Venice` alanı ve `Create` kurulumu (POL-15).
  - `src/Sim.Tests/CouncilEconomyTests.cs`: `ChangingTheShareCannotRepricePreviousWeeks` son satırı.

## Doğrulama

- `dotnet test src/Sim.Tests -c Release -m:1` → 450/450 (POL-20).
- `balance --scenario full --years 100 --seed 1 --seeds 5 --policy regional` → 4/5; POL-14 sonrası 2 numara 1677'de azil, ayrıntı GOC.md. POL-15–18 sonrası bütün CSV dosyaları POL-14 ile aynı. POL-19 zincir varsayılanları sonuçları değiştirdi (OLAY_ZINCIRLERI.md).

## Açık riskler

- Ekonomi dalı (4662ddd) ile 7d9aeef birleşik denemesi 393/393 ve regional 5/5 verdi; POL-03 sonrası tekrar denenmeli.
- Godot arayüzü zümreleri, himayeyi ve kriz seçeneklerini göstermiyor. `LocalCrisis.Options` arayüz için hazır.
- Ağırlıklar kodda; `data/` altına taşınırsa parmak izi ve `SaveGame` geçişi gerekir.

## POL-21 · Vali Gündemi çekirdeği

- Yeni: `src/Sim/Politics/FocusTree.cs`, `src/Sim.Tests/FocusTreeTests.cs`, `docs/politics/VALI_GUNDEMI.md`.
- Ortak dosya dokunuşları (INT bilgisine): `SimState.Focus` özelliği ve `Create` içinde `FocusTree.Create(CityId)`; `CommandHandler` `focus` komutu; `GovernanceSystem.Step` içinde `Focus.Step`; `EstateSystem` görüş terimi; `PoliticalLayer.Disable` ağacı kapatır.
- Kayıt: eski kayıtta `focus` yok, ağaç kapalı. Etkiler `focus:<id>:<n>` kimlikli kalıcı modifier olarak kayıtta durur; tamamlanan liste ikinci uygulamayı engeller.
- Ağaç şimdilik kodda; INT-05 veri doğrulaması gelince `data/focus/<şehir>.json` dosyasına taşınabilir.
- Test: `dotnet test src/Sim.Tests -c Release -m:1` 458/458. Bölgesel 5 tohum POL-20 ile aynı.
- INT-17 için sözleşme: başka şehir seçilince `FocusTree.Create(cityId)` ağaç bulamazsa kapalı kalır; şehir ağacı POL-23'te eklenecek. Arayüz için `Blocker(s, focus)` gerekçe metni verir.


## POL-22 · Vali'nin mirası

- Yeni: `src/Sim/Politics/Legacy.cs`, `src/Sim.Tests/LegacyTests.cs`. `FocusTree.Ending` kayıtta durur.
- Ortak dosya dokunuşu: `GovernanceSystem.Dismiss/FinishPeriod` puanı `Legacy.Apply` ile çarpar. Ağaç kapalıysa veya odak yoksa puan aynı; bölgesel 5 tohum POL-20 ile aynı.
- `politics` raporuna `focus_liman/iase/lonca` kipleri ve `focuses,ending,score` sütunları eklendi (6 kip × 5 tohum, ~5 dk).
- Sonuç: kol puan ortalamaları 30 940 / 33 055 / 33 015 (%7 fark). Denge için İaşe hasat çarpanı un/arpa üretimine, Levant ticareti ×1.07'ye, Zanaatkârlar ticaret bedeli kaldırılıp üretim ×1.06'ya çekildi.
- ECO açık soru: genel hasat artışı bölgesel politikada hazineyi eritiyor (ayrıntı belgede).
- Test: 464/464. Kayıttan devam aynı.

## POL-23 · Şehir ve dönem odakları

- `FocusTree.cs`: Bursa (İpek), Selanik (Çuha), İstanbul (Payitaht) kolları; ortak İaşe ve Lonca; 7 dönem odağı (`ToYear`, `Shifts`). `Legacy.cs` yeni kol sonlarını tanır, dönem odaklarını saymaz.
- INT-17 sözleşmesi: `SimState.Create` yeni şehir kimliğiyle `FocusTree.Create("bursa_1600" | "selanik_1600" | "istanbul_1600")` çağırınca ağaç hazır. Hat çarpanları (`route:persia`, `route:istanbul`) o şehrin hat kimlikleri farklıysa etkisiz kalır; şehir verisi gelince eşleştirilmeli.
- Kayıt: alternatif kipte dönem kaymaları bir kez çekilir ve saklanır; tarihsel kipte rastgele çekim yok (bölgesel 5 tohum aynı).
- Denge: kol puanları 32 054 / 28 047 / 31 931 (%12.5). Tohum 4'te Liman ve İaşe 1693'te azil; hazine erimesi ECO sorusu olarak açık.
- Test: 469/469 (sonraki küçük denge ayarından sonra odak testleri 23/23).

## POL-24 · Odakların diplomatik duruşu

- `FocusTree.Stance/StanceLabel`, `Focus.Stance` alanı; `Diplomacy.Standing(s, partner)` nüfuz + duruş. `Counterparts.View`, `Diplomacy.CanOffer`, Venedik `Weigh` ve `VeniceSenate` bunu okur. Kayıtlı `Influence` değişmez.
- Amsterdam'ın teslim güveni (`Amsterdam.Trust`) ekonomi ölçüsü olarak bırakıldı; duruş yalnız nüfuza eklenir.
- Test: 472/472. Bölgesel 5 tohum aynı. Politics: odaksız satırlar aynı; kol puanları 32 054 / 29 333 / 31 922 (%9).

## POL-25 · Ajanlar

- Yeni: `src/Sim/Politics/Agents.cs`, `src/Sim.Tests/AgentTests.cs`, `docs/politics/AJANLAR.md`.
- Ortak dosya dokunuşları: `SimState.Agents` (Create'te siyaset açıksa etkin), `CommandHandler` `agent` komutu, `GovernanceSystem.Step` içinde `Agents.Step`, `EstateSystem` görüş terimi, `Diplomacy.Standing` duruş terimi, `PoliticalLayer.Disable`.
- ECO sözleşme ihtiyacı: fiyat artıran simsar için tek yoldan okunan bir fiyat çarpanı (`price:<mal>` ya da hat fiyatı). Gelene kadar simsar kapasite çarpanı kullanır.
- Test: 477/477. Bölgesel 5 tohum aynı (bot ajan tutmuyor).

## POL-26 · Rakip liman Sakız

- Yeni: `src/Sim/Politics/RivalPort.cs`, `src/Sim.Tests/RivalPortTests.cs`, `docs/politics/SAKIZ.md`; İzmir ağacına `rakip_sakiz` odağı (sonlara sayılmaz).
- Ortak dosya dokunuşları: `SimState.Sakiz` (Create'te yalnız İzmir'de etkin), `GovernanceSystem.Step` içinde `Sakiz.Weekly`, `PoliticalLayer.Disable`.
- Denge: `Legacy.FadedReputation` 40 → 30; Sakız'da narh etkisi +2. Kol puanları 33 439 / 30 770 / 32 424 (%8.7).
- Test: 482/482. Bölgesel 5 tohum aynı; politics odaksız satırlar aynı, devam kontrolü aynı.
- POL-21–26 tamam. Açık bağımlılıklar: INT-17 başlangıç şehri seçimi; ECO fiyat çarpanı (simsar); ECO hasat artışının hazineyi eritmesi; bölgesel politikada 1630 sonrası hazine erimesi (azilleri birkaç tohumda şansa bırakıyor). Arayüz: `FocusTree.Blocker`, `Agents.Blocker`, `StanceLabel`, `Sakiz.Label` metin döndürür.

## POL-27 · Hazinedeki sapma

- Tohum 4 açık/kapalı yan yana: ilk ayrışma hafta 21 (Venedik tahıl ruhsatı gümrüğü). Asıl fark: ilk dokuma tezgâhı açıkta 1666, kapalıda 1683; tek tezgâh haftada ~24 bin hasılat, bez 300 → 525, lonca resmi ~100 kat. 1660–1690 vergi farkı +787 bin.
- **ECO için kanıt:** tezgâh hasılatı ve bez fiyat sıçraması, yatırım eşiğinin duyarlılığı. Ayrıntı `docs/politics/HAZINE_SAPMA.md`. Siyaset kodu değişmedi.
- Test: `SeedFourFirstDivergesWhenTheVeniceLicenceArrives`.

## POL-28 · Strateji botları

- `PoliticsReport.Agenda` stratejiye göre ajan tutar (`AgentsFor`); rapora `agent_wages, agents_caught, sakiz_pull`; `Resume` yardımcı yöntemi düz ve `focus_liman` için 1650 devamını doğrular (ikisi de aynı).
- Sonuç: Liman 33 113, İaşe 25 812 (2 azil), Lonca 33 398. Ajan ücreti 104–140 bin/yüzyıl.
- Test 484/484.

## POL-29 · Görev başında taahhüt

- Yeni `Pledge.cs`, `pledge` komutu, `SimState.Pledge` (Create'te etkin), `GovernanceSystem` adımı, `EstateSystem` terimi, `PoliticalLayer`.
- Test: `PledgeTests` 5/5. Söz verilmezse etki yok (bölgesel bot söz vermiyor).

## POL-30 · Mahallelerin ortak talebi

- `Petitions.cs`: iki mahalle aynı sıkıntıda tek ortak dilekçe ("both"), açık mahalle dilekçesi cezasız birleşir, sonuç ×1.5, kapanışta iki mahalle sessiz.
- Bölgesel: tohum 5 küçük fark (hazine 159 574 → 159 481), diğerleri aynı. `PetitionTests` 8/8.

## POL-31 · Lonca arabuluculuğu

- Yeni `GuildMediation.cs`; `LocalEstates.Dispute`; hedefe tek terim; `guild_mediation` komutu.
- Bölgesel değişti (bot anlaşmazlığı yanıtlamıyor): t1 hazine 9 083 → 45 485, t2 azil 1677 → 1678, t4 717 933 → 1 445 820 (POL-27 dokuma duyarlılığı); 4/5 geçer korunur. Tam takım 498/498.


## POL-32 · Temsilci değişimi

- `Stewardship.cs`: başarısız dönemde tut/değiştir kararı (8 hafta, varsayılan değiştir), `Trust` terimi `EstateSystem` hedefinde, `steward_decision` komutu (`CommandHandler`), `SimState.Create` içinde `Decisions=true`. Ayrıntı `docs/politics/TEMSILCI.md`.
- Test: `StewardDecisionTests` 5/5; eski temsilci testleri `Decisions=false` ile aynı. Kayıt sürekliliği doğrulandı.
- Arayüz: karar bekleyen temsilci `Steward.Failed`, son tarih `DecisionUntil`.

## POL-33 · Elçi vekâleti

- `Diplomacy.cs`: `Treaty.Leg` ve `Treaty.Credentials` gidişte sabit; `Travel(s, partner)` tercümanla −1 hafta (yalnız yeni görev); `Standing(s, partner, credentials)`. `Agents.cs` tercüman metni.
- Test: `EnvoyCredentialTests` 5/5 (yolda tutma, yolda çıkarma, yeni görev farkı, süresi dolan teklif, kayıt). Eski elçi testleri aynı.
- Politics raporundaki liman stratejisi tercüman tutar; sonuçları POL-38'de yeniden ölçülecek.

## POL-34 · Diplomatik itibarın onarımı

- Yeni `DiplomaticRepair.cs` (`Repair`, `Diplomacy.Repairs`, `RepairOffers` yeni oyunda açık); bozulmada `Offer`, haftalık `Weekly` (Diplomacy.Step içinde), `diplomacy` komutunda `repair`; `PoliticalLayer` kapatır.
- Test: `DiplomaticRepairTests` 4/4 (süreli teklif, taraf bağımsızlığı, yeniden yüklemede tek taksit, eski kayıt). Bölgesel 5 tohum aynı.
- Arayüz: `DiplomaticRepair.Open(s, partner)` ve `Blocker` metin döndürür.

## POL-35 · Sakız ile geçici mutabakat

- `RivalPort.cs`: `Rivalry` (eski `Factor`), `Effective(week)` pakt bandı, `Pact`/`PactBlocker`, süre bitiminde bildirim ve 52 hafta bekleme; tek `Apply` değiştiricisi. `sakiz_pact` komutu.
- Test: `SakizPactTests` 4/4, `RivalPortTests` aynı. Tam takım 516/516.

## POL-36 · Mali krizde siyasi tepki

- Yeni `FiscalReactions.cs` (`FiscalEvent` salt okunur kayıt, `SimState.Fiscal`, yeni oyunda açık); `EstateSystem` hedefine tek terim; `GovernanceSystem` süresi biteni siler; `PoliticalLayer` kapatır. Ayrıntı `docs/politics/MALI_KRIZ_TEPKI.md`.
- Test: `FiscalReactionTests` 5/5 (gecikme, kefil kaybı, mükerrer engeli, yeniden yükleme, salt okunur / eski kayıt). Henüz olay üreten yok, koşular değişmez.
- **INT için defter bağlantısı:** gerçek borç defteri (ECO) her gecikmede ve kefil çekilmesinde bir kez `s.Fiscal.React(s, new FiscalEvent(...))` çağırmalı. `DebtId` borç başına kalıcı olmalı (kayıtta değişmemeli). Mevcut `TermCredit` için uyarlama noktaları: `TermCredit.Pay` içinde `Overdue` true olduğu an (`late`, `WeeksLate = s.Week - DueWeek`) ve `CreditHistory.Default` içinde `GuarantorClaim > 0` (`guarantor_lost`). Bu bağlantı ortak dosya değil ama ekonomi defterine dokunduğu için INT sorumlusu yapmalı; tepki çift sayılmasın diye `TermCredit.Pressure` ile birlikte değerlendirilmeli.

## POL-37 · Kurumlara yerel itiraz

- Yeni `InstitutionObjection.cs`; `Institution` kaydına `Loser`, `Adopt` itirazı açar, `Open` tek açılış noktası; `LocalEstates.Objections` (yeni oyunda açık) ve `Objection`, hedefe tek terim, haftalık `Review`; `institution_objection` komutu. `EstateName` internal oldu.
- Test: `InstitutionObjectionTests` 4/4 (kaybeden ve açılış öncesi etkisizlik, müzakere/erteleme süre ve destek farkı, dayatma, kayıt). `InstitutionTests` itirazsız kurgu ile aynı. Bölgesel 5 tohum aynı (bot kurum kurmuyor).

## POL-38 · Yeni katmanların dengesi

- `PoliticsReport.Decide(s, branch, skip)`: söz, temsilci (itibar < 80), temsilci kararı, arabuluculuk, kurum ve itiraz, onarım, Sakız paktı; rapora 8 yeni sütun. `Stewardship.KeptTerm`: tutulan temsilciye tek şans.
- Sonuç ve bulgular `docs/politics/DENGE_POL38.md`. Krizler belirgin düştü; arabuluculuk çok sık (öneri: bekleme 104 hafta, karar bekliyor); kalan aziller hazine erimesine bağlı (ECO).
- Test: `LegacyTests.EachStrategyAnswersTheNewDecisionsItsOwnWay`, `StewardDecisionTests.AKeptRepresentativeGetsOnlyOneSecondChance`. Tam takım 527/527. Devam kontrolleri aynı.
- POL-27–38 tamam. Açık: INT-17, ECO fiyat çarpanı, ECO hazine erimesi/dokuma hasılatı, INT mali defter bağlantısı (POL-36).
- Kullanıcı kararı: arabuluculuk bekleme süresi 52 → 104 hafta (`GuildMediation.Cooldown`). Bölgesel 4/5 geçer; t1 hazine 8 927, t4 717 963. Tam takım 527/527.

## POL-40 · Mali tepki sözleşmesi

- `FiscalReactions.cs`: `FiscalEvent.Collected` (varsayılan 0), yeni aşamalar `partial` ve `written_off`, `Closed` kümesi. Kısmi tahsilat −2/−4, kesin kayıp −8 (52 hafta) ve önceki tepkileri değiştirir.
- Test: `FiscalStageTests` 4/4; POL-36 testleri aynı. Örnek girişler `docs/politics/MALI_KRIZ_TEPKI.md`.
- **INT:** `TermCredit` ve ekonomi dosyaları bilinçli olarak değiştirilmedi; bağlantı noktaları POL-36 notunda.

## POL-41 · Liman rekabeti ve kıtlık

- `RivalPort.Apply`: yaptırımlı hatta Sakız kesintisi atlanır (çifte yaptırım yok). Yalnız siyaset karar yolu değişti.
- Test: `PortRivalryShortageTests` 3/3 (yaptırım + güçlü Sakız, pakt + tahıl ruhsatı aynı hafta, yaptırım kalkınca dönüş).

## POL-42 · Vali devrinde bekleyen kararlar

- Yeni `TermEnd.cs`, `Petitions.HandOver`; `GovernanceSystem.Dismiss/FinishPeriod` devri miras öncesi bir kez çağırır. Ayrıntı `docs/politics/GOREV_DEVRI.md`.
- Test: `TermEndTests` 3/3 (azil, 1700 + serbest oyun + azil tek miras, yeniden yükleme).

## POL-43 · Yerel temsil ve göç

- Yalnız doğrulama: `LocalRepresentationTests` 3/3 (kazanan/kaybeden şehir tutarlılığı, göçsüz tarafsızlık, yüklemede tek etki). Kod ve nüfus hesabı değişmedi; tutarsızlık bulunmadı.
- Not (Trade/INT): `CityNetwork.Moves` son 8 kaydı tutar; çeyrekte bir göç olduğu için kayıp yok, ama göç sıklığı artarsa sınır gözden geçirilmeli.

## POL-39 · Arabuluculuk sıklığı

- 104 hafta korundu. 52/104 beş tohum karşılaştırması `docs/politics/ARABULUCULUK_SIKLIGI.md`: arabuluculuk −%30–40, kriz aktif modlarda arttı (lonca 1 → 7), toplam azil 10 → 7. Kod değişmedi.

## POL-45 · Venedik teslim zamanı

- `VeniceSenate`: `ArrivalFeed` (kapalı), `Expect(week, amount)` salt okunur giriş, `Arrivals` kuyruğu; açıkken senato `LastReceived`'ı o hafta gerçekten varan tahıldan okur. Piyasa kodu değişmedi; varsayılan davranış aynı.
- Test: `VeniceArrivalTests` 2/2 (sevkiyat değil teslim haftası, yolda yük kayıt sonrası bir kez iner).
- **INT-18 için:** ticaret tarafı Venedik'e tahıl gönderirken `s.Venice.Expect(varış_haftası, miktar)` çağırmalı ve bağlantı kurulunca `s.Venice.ArrivalFeed = true` (yeni oyunlarda `SimState.Create`). Varış haftası, gemi süresiyle (`Diplomacy.TravelWeeks("venice")` = 4, ya da ekonominin gerçek yol süresi) hesaplanmalı.

## POL-46 · Zümre ve meslek hareketi

- Yeni `WorkforceReactions.cs` (`WorkforceEvent`, `SimState.Labour`, yeni oyunda açık), `EstateSystem` hedefine tek terim, `GovernanceSystem` süre sonu, `PoliticalLayer` kapatır. Ayrıntı ve INT bağlantısı `docs/politics/ISGUCU_TEPKISI.md`.
- Test: `WorkforceReactionTests` 4/4 (mezuniyet ≠ göç, nüfus iki kez artmaz, küçük hareket/eski kayıt, yeniden yükleme). Ekonomi dalındaki `WorkforceTransitions` birleştirilmedi.

## POL-47 · Borç sonrası güven

- `FiscalReactions.cs`: `settled` aşaması, `FiscalEvent.GuarantorPaid` ve `Loss`; kesin kayıpta yalnız kimsenin ödemediği tutar sayılır (yarısından az → −4). Kapanış tek seferlik.
- Test: `DebtTrustTests` 3/3; POL-36/40 testleri aynı.

## POL-44 · Siyasi regresyon raporu

- `docs/politics/REGRESYON_POL44.md`: POL-40–47 koşuları değiştirmedi (girdiler beslenmedikçe); INT için 7 maddelik dosya/test listesi. Ekonomi birleştirilmedi.

## POL-48 · Siyasi karar yükü

- `PoliticsReport.Decades` ve `politics-decades.csv` (karar, tekrar, seyrek/yoğun). Bulgu `docs/politics/KARAR_YUKU.md`: 1645–1669 seyrek (7–11 karar/on yıl, Girit Savaşı), yoğun dönem yok. Test `LegacyTests.DecadeLoadCountsOnlyPoliticalDecisionsAndRepeats`. Tam takım 550/550.

## Girit Savaşı olayları (kullanıcı onayı 15 Aralık, panoda satırı yok)

- Yeni `WarYears.cs` (`SimState.War`, yeni oyunda İzmir için açık), `war_event` komutu, `EstateSystem` hedefine tek terim, `GovernanceSystem` adımı, `PoliticalLayer` kapatır, `TermEnd` devreder. Bot (`Decide`) stratejiye göre yanıtlar; `war_event` karar yükü sayımına eklendi.
- Test: `WarYearsTests` 7/7, tam takım 557/557. Ölçüm ve tarih/varsayım ayrımı `docs/politics/GIRIT_SAVASI.md`: 1645–1669 karar yükü 7–13 → 14–22 / on yıl; bölgesel 4/5 korunur; pasif oyuncuda bir azil.

## Vali karakteri ve din (2026-12-15, panoda satırı yok)

- Ne: oyun başında vali oluşturma. Köken, 3 puanlık özellik, en çok 1 kusur, oyunda kazanılan sıfatlar, din. Din ülke kabulüne (Osmanlı: devlet/zimmî/müstemin/sapkın) ve şehrin nüfus payına bağlı. Mühtedi vali doğduğu cemaatin cizyesini ×1.10 toplar.
- Dosyalar: `src/Sim/Politics/Governor.cs`, `src/Sim/Politics/Religion.cs`, testler `GovernorTests.cs`, `ReligionTests.cs`. Belge: [KARAKTER.md](../politics/KARAKTER.md), Codex ve arayüz için komut ve katalog tabloları içerir.
- Ortak dosyalara tek satırlık bağlantılar: `SimState.Governor`, `CommandHandler` `governor` komutu, `TaxSystem` cizye çarpanı, `EstateSystem` görüş terimi, `Diplomacy.Standing`.
- Testler: tam paket 569/569. Bölgesel koşu değişmedi (4/5, t1 5,887, t4 695,145). Siyaset raporu: devam kontrolleri aynı. Azil: on 1/5, active 1/5, liman 1/5, iaşe 3/5, lonca 3/5; iaşe ve lonca azilleri 1689–1699 arası, hazine sıfıra yakın (ECO hazine erimesi).
- Sıradaki: arayüzde karakter ekranı bu kataloğa bağlanmalı (INT/UI). Başka ülke tablosu (ör. Venedik) eklenirse `Religion.Countries` genişletilir.

## Vali yaşı, ölüm ve halef (2026-12-21, panoda satırı yok, kullanıcı seçti)

- Ne: valiye yaş ve yıllık ölüm ihtimali. Ölünce 4 haftalık halef penceresi: `governor heir ogul|atama`, sonra aynı oluşturma komutları; süre dolarsa İstanbul rastgele atar. Kurallar: [KARAKTER.md](../politics/KARAKTER.md).
- Dosyalar: `src/Sim/Politics/Governor.cs`, `src/Sim.Cli/PoliticsReport.cs` (bot halef seçer), test `SuccessionTests.cs`.
- Testler: tam paket 574/574. Siyaset raporu: devam kontrolleri aynı. Azil: on 1/5, active 1/5, off 1/5, liman 2/5, iaşe 2/5, lonca 3/5; hepsi 1676 sonrası, hazine erimesi döneminde.
- Pano: POL-48 satırı Dalda olarak düzeltildi.
- Arayüz/INT: `Succession == "pending"` iken halef ekranı açılmalı; hanedan listesi `Governor.Line`.

## Özelliğe bağlı olay seçenekleri (2026-12-21, panoda satırı yok)

- Ne: Girit Savaşı olaylarına valinin köken ve özelliğine bağlı 7 seçenek. Tablo: [KARAKTER.md](../politics/KARAKTER.md).
- Dosyalar: `src/Sim/Politics/WarYears.cs` (`Requires`, `Open`, `Options`), `src/Sim.Cli/PoliticsReport.cs`, test `TraitOptionTests.cs`.
- Testler: 579/579. Rapor: devam kontrolleri aynı; azil on 1/5, active 1/5, off 1/5, liman 2/5, iaşe 2/5, lonca 2/5.
- Sıradaki öneri: aynı `Requires` kalıbı dilekçe, kâhya ve lonca arabuluculuğu kararlarına; gayrimüslim cemaat olayları.

## Durum özeti (2026-12-21 akşam)

- Pano: POL-01..48 hepsi Dalda. Panoda olmayan, kullanıcının istediği eklemeler de dalda: Girit Savaşı olayları (815f71b), vali karakteri ve din (4617f93), yaş/ölüm/halef (f3d647b), Girit olaylarında özelliğe bağlı seçenekler (c3ab6bc). Son tam test 579/579.
- Codex için tek kaynak: [KARAKTER.md](../politics/KARAKTER.md) (komutlar, kataloglar, din kuralları, halef, özel seçenekler).
- Ekonomi kolunu da Claude devraldı (kullanıcı kararı). ECO-26, 34, 35 `feature/economy` dalında; ayrıntı `docs/handoff/economy.md`.
- Arayüz `feature/ui` dalında (f9200b6): giriş, vali oluşturma, yükleme, ayarlar, ana HUD, olay kartı, 2D harita. Vali oluşturma ekranı simülasyona bağlı değil.
- Önerilen birleştirme sırası: 1) `feature/politics` + `feature/economy` (hamaliye ve `FiscalRecords` iki tarafa dokunuyor; INT-19 ile `FiscalRecords` → `s.Fiscal.React`), 2) birleşik testler ve politika raporunda azillerin yeniden ölçümü, 3) `feature/ui` en son; vali ekranı `governor` komutlarına ve `Governor.Catalogue`/`Religion.Choices`/`Blocker` metinlerine bağlanır.
- Ortak dosya dokunuşları (INT dikkat): `SimState`, `CommandHandler`, `TaxSystem` (cizye çarpanı burada, ekonomi tarafında `Execute`→`Run` ve defter ölçümleri), `EstateSystem`, `Diplomacy.Standing`.
- Sıradaki siyaset önerileri: `Requires` kalıbını dilekçe, kâhya ve lonca kararlarına yaymak; gayrimüslim cemaat olayları.

## POL-49 Halef ve bekleyen işler (2026-12-22)

- `TermEnd.Succession(s, officeOpenUntil)`: vali ölünce söz (`Pledge`) ödülsüz ve cezasız `handed_over` olur. Dilekçe, kâhya ve savaş kararları şehrindir, açık kalır. Savaş kararının süresi makam boşken dolmaz (en az halef süresi + 4 hafta). Şehir borcu (`Debt`, `Credit`) değişmez. Azil `TermEnd.Close` ile bir kez kapanır.
- Test: `SuccessionHandoverTests` 3/3 (ölüm, boş makamda savaş kararı, kayıt dönüşü ve sonradan azil).

## POL-50 Girit dönemi ölçümü (2026-12-22)

- `PoliticsReport.Decades` savaş kararlarını, özel seçenekleri ve dönem dışı tetiklemeyi sayar. Sonuç [KARAR_YUKU.md](../politics/KARAR_YUKU.md): savaş on yıllarında 14–29 karar, dönem dışı 0, özel seçenekler dal botlarında kullanılıyor.

## POL-51 Vali yetkileri (2026-12-22)

- `GovernorAuthorityTests`: köken, din, özellik ve kusur birleşimlerinin her aşamasında bütün işlem × kimlik çiftlerini dener; reddedilen komut bütün durumu (JSON) değiştirmez ve `Blocker` metniyle aynı hatayı verir. Kod değişmedi. Tam paket 584/584.

## POL-52..56 Yabancı saraylar (2026-12-22)

- `ForeignCourts`: Venedik, Amsterdam, İsfahan ve Surat aynı derinlikte (3 zümre, 2 çatışmalı karar, yerel hedef, yönetici değişimi, İzmir'le pazarlık). Komutlar: `court_lobby <saray> <seçenek>`, `surat_concession accept|reject`. Tablo ve kurallar: [YABANCI_SARAYLAR.md](../politics/YABANCI_SARAYLAR.md).
- Testler `ForeignCourtTests` 13/13; tam paket 597/597. Regional 5/5.
- INT/UI: sarayların bekleyen kararı `s.Courts.Courts[i].Pending`, sonuçlar `Outcomes`, Surat teklifi `Concession`. Arayüzde dış ilişkiler panelinde gösterilmeli.

## POL-57 İskele krizi ve POL-58 merkeze şikâyet (2026-12-22)

- `PrivilegeCrisis`: tarafsız / misilleme / uzlaşma karşılaştırması; `Petitions.Escalations`: ortak dilekçe kötü biterse İstanbul'a şikâyet, uzlaşma veya sıkıntı geçince cezasız kapanır, yanıtsızsa tek kınama. Ayrıntı: [ISKELE_KRIZI.md](../politics/ISKELE_KRIZI.md).
- Testler: PrivilegeCrisisTests 3/3, PetitionCentreTests 4/4; tam paket 604/604.

## Şehir derinliği, 1. adım (2026-12-22)

- `CityProfiles`: Venedik, Amsterdam, İsfahan, Surat için zümre önerisi, üç dallı gündem ağacı ve miras sonları, şehre özgü savaş yılları (`WarYears.City`) ve rakip liman (`RivalPort.City`). İzmir ve eski kayıtlar değişmedi. Ayrıntı: [SEHIR_DERINLIGI.md](../politics/SEHIR_DERINLIGI.md).
- Testler: CityDepthTests 27/27; tam paket 630/630.
- Sırada: olay zincirleri ve dilekçeler şehre göre. INT ihtiyaçları belgede.

## Şehir derinliği, 2. adım (2026-12-22)

- Her şehre iki olay zinciri (`CityProfiles.Chains`, `EventChains.Catalogue`) ve dilekçe zümreleri (`Petitions.Estate(city, kind)`). İzmir zincirleri değişmedi.
- Testler: CityDepthTests 39/39; tam paket 642/642.
- Kalan siyasi fark: yabancı saray kararlarının yabancı şehirden görünümü ve bölge sistemleri (INT). Ayrıntı: [SEHIR_DERINLIGI.md](../politics/SEHIR_DERINLIGI.md).

## POL-59 Siyasi aileler ve hane (2026-12-22)
- `Household.cs`: valinin ailesi (kişiler, bağlar, aile kesesi, görücü, dünürcü, hastalık, büyüme olayları). Komut `family` (accept/decline/propose/treat/raise/educate). Kararlar `Prompts` üzerinden (`family:*`). Halef artık kayıtlı oğullardan biri (`heir ogul:<id>`); aile kaydı yoksa eski kural. Kurallar ve sayılar: [AILE_PLANI.md](../politics/AILE_PLANI.md).
- Bağlar aileye ait: oğul halef yarısını, atanan vali hiçbirini almaz; aracılık, söz ve kazanılmış sıfatlar geçmez.
- Aile kesesi şehir hazinesinden ayrı (yıllık 1000 has geliri, oyun varsayımı). Aile kendi zarını kullanır; onaylanmamış vali ile şehir eskisi gibi koşar.
- Testler: HouseholdTests (10), Succession ve Religion testleri aile kaydına göre güncellendi; tam paket 832/832.
- INT/UI: `family:*` kartlarının İngilizce sözcükleri `Main.Prompts.Words` içinde yok (şimdilik Türkçe veri metni). Soy ağacı ekranı taslak bekliyor.
- Sırada: POL-70 miras bölüşümü (şehre göre tarihsel kural, kullanıcı kararı).

## POL-70 Kişisel servet (Kısmi, 2026-12-22)
- Yapılan: ölümde aile kesesinin şehre göre bölüşümü (`Household.Divide`, `Law`, `Joint`, `Person.Wealth`); halef oğul payını yeni kese yapar. Kurallar AILE_PLANI §6.
- `Governor.Die` artık public (testler ölüm başlatıyor).
- Kalan: mal bildirimi, çekilme ve inceleme kararları (POL-60 rüşvet ve POL-69 bürokrasi sonrası). Aile kesesi kamu hazinesinden ayrı; ekonomi bağlantısı yok.
- Testler: HouseholdTests +5 (feraiz, Amsterdam, Venedik ortak kese ve halef, Surat, halef payı); tam paket 837/837.

## POL-60 Rüşvet ve gizli anlaşma (2026-12-22)
- `Bribery.cs` (`SimState.Bribes`, komut `bribe` accept/refuse/report, kart `bribe:<id>`). Onaylı valiye yaklaşık iki yılda bir (rüşvetçi kusuruyla yılda bir) bir zümre 300–1500 akçe teklif eder.
- Kabul: para aile kesesine (POL-70), hazine 1,5 katını kaybeder, zümre +4 (2 yıl), gizli kayıt kalır. Ret: zümre −2. İhbar: itibar +2, zümre −5. 8 hafta yanıtsız kalırsa ret sayılır.
- İfşa: yıllık teftiş bulgusu (`RuleSystem` → `Bribes.Expose`) ya da kayıt başına yıllık %8 muhbir. Her kayıt bir kez işlenir: itibar −6, rüşvetin iki katı tazmin (önce aile kesesinden, kalanı `InspectionRestitution`), 52 hafta gözetim; ikinci kayıt azil (`GovernanceSystem.Dismiss` internal yapıldı).
- Tarihsel çerçeve (pişkeş, rüşvet, teftiş) gerçek; tutarlar, olasılıklar ve iki ihlal kuralı oyun varsayımı. Kendi zarı var, şehir zarına dokunmaz.
- Testler: BriberyTests (7); tam paket 844/844.
- INT/UI: kart metinleri Türkçe; `Main.Prompts.Words` İngilizce karşılık bekliyor.

## POL-61 Yöneticiye komplo (2026-12-22)
- `Plot.cs` (`SimState.Plots`, komut `plot` investigate/pardon, kart `plot:<id>`). Hoşnutluğu 35 altı, aileye bağlı olmayan zümre (13 haftada bir %25) komplo kurar; 45 altı bağsız zümreler destekçi olur. İlerleme haftada (1 + destekçi) × %1.
- İhbar: haftalık %2 + aileye bağlı ya da 70 üstü hoşnut her zümre için %1. Kart: soruştur (400 akçe, 8 hafta, %60 + aile bağı başına %10, en çok %90) ya da affet (itibar −2, elebaşı +3). Başarısız soruşturma komployu gizler ve %20 hızlandırır.
- Girişim (ilerleme %100): şans %30 + destekçi başına %10 − dost zümre başına %10 (%10–80). Başarısız: itibar +3, elebaşı −3 (2 yıl). Başarılı: azil (`GovernanceSystem.Dismiss`). Biten komplodan sonra 3 yıl sessizlik.
- Tarihsel çerçeve (şikâyet, mahzar, valiye karşı hizipler) gerçek; eşik ve olasılıklar oyun varsayımı. Kendi zarı var.
- Testler: PlotTests (7); tam paket 851/851. INT/UI: kart metni Türkçe.

## POL-66 Yabancı müdahalesi (2026-12-22)
- `Meddling.cs` (`SimState.Meddling`, komut `meddle` expel/cut/report ve `meddle out`, kart `meddle:<id>`).
- Alıcı: 13 haftada bir %10 olasılıkla şehrin yabancı güçlerinden biri (Osmanlı şehirleri: Levant Kumpanyası, Felemenk konsolosluğu, Venedik balyosu, Fransız konsolosu; Venedik: Babıâli, İspanya; Amsterdam: İspanyol Hollandası, İngiliz kumpanyaları; İsfahan: Babıâli, Hürmüz Portekizlileri, EIC; Surat: EIC, Portekiz, VOC) en hoşnutsuz zümreye 2 yıl para verir: zümre −3, katıldığı komplo ×1,5 hızlı. İhbar haftalık %1,5 + aile bağı başına %1. Sürgün: zümre −3 (2 yıl), ortak güçle duruş −5. Bildir: itibar +3, duruş −10. Pay al: aile kesesi +300 ve gizli rüşvet kaydı (POL-60 ifşası işler).
- Gönderen: `meddle out` rakip limana aracı (600 akçe + haftada 30, 26 hafta): 4 haftada bir rakip çekimi −1. Haftalık %1 yakalanma (tercüman ya da kapı kethüdası tutuluysa %0,5): itibar −4, rakip +3, 52 hafta bekleme.
- Tarihsel aktörler gerçek; kimin ne zaman karıştığı ve bütün sayılar oyun varsayımı. Kendi zarı var.
- Testler: MeddlingTests (7); tam paket 858/858. INT/UI: `meddle out` için arayüz düğmesi yok; kart metni Türkçe.

## POL-62 Dinî topluluklar ve temsil (2026-12-22)
- `Communities.cs` (`SimState.Communities`, komut `community` grant/limited/refuse, kart `community:<id>`). 13 haftada bir %12 olasılıkla bir cemaat temsil ya da ticaret (mahalle dışı dükkân/depo) ister; yanıtlanınca 1 yıl sessizlik, 8 hafta yanıtsız kalırsa ret.
- Cemaatler ve statüleri yönetime göre (`City.Jurisdiction`): Osmanlı Rum/Ermeni/Yahudi tanınan, Frenk müstemin; Venedik Rum ve Ermeni hoşgörülen, Yahudi kısıtlı, Osmanlı tüccarları yabancı; Hollanda Katolik kısıtlı, Sefarad ve Lutherci hoşgörülen; Safevî Culfa Ermenileri tanınan, Yahudi ve Zerdüştî kısıtlı, misyoner yabancı; Babür Banya ve Bohra tanınan, Parsi hoşgörülen, Avrupa fabrikaları yabancı.
- Hukuk engeli (`Communities.Law`): Osmanlı'da müstemin temsil yalnız konsolosla; Venedik'te Ghetto temsili ve ticareti condotta ile sınırlı; Amsterdam'da Katolik açık ibadet yok; Safevî'de kısıtlı ve yabancı cemaate yalnız sınırlı temsil. Ret her yerde açık.
- Etki (2 yıl, şehrin zümre rolleriyle): kabul tüccar +3, din zümresi −2 (kısıtlıda −3), ticarette lonca −2 ve 300 akçe harç; sınırlı tüccar +1, kısıtlıda din −1, ticarette 100 harç; ret tüccar −2, din +1. Surat'ta din zümresi yok.
- Statüler 1600–1650 uygulamasına dayanır (millet başları, ahidname, Scuola dei Greci, Ghetto condotta, Fondaco dei Turchi, Hollanda gizli kiliseleri, Culfa kalantarı, mahajan); ağırlıklar, harç ve olasılıklar oyun varsayımı.
- Testler: CommunityTests (6), aynı Yahudi ticaret dilekçesi İzmir ve Venedik'te karşılaştırıldı; tam paket 864/864.

## POL-63 Hükümdar değişimi (2026-12-22)
- `Accession.cs` (`SimState.Accession`, komut `accession <anahtar>`, kart `accession:<n>`). Tarihsel saltanat yılları: Osmanlı (III. Mehmed … II. Mustafa), Safevî (I. Abbas … Sultan Hüseyin), Babür (Ekber … Evrengzib), Venedik doçları, Hollanda stathouderleri. Aynı yıl iki cülus varsa sonraki sayılır.
- Osmanlı, Safevî, Babür: cülusta valinin verdiği imtiyazlar (liman imtiyazı, etkin antlaşmalar, son 2 yılın cemaat hakları) 26 hafta içinde harçla yenilenmezse düşer (300/400/200 akçe). Düşen cemaat hakkı tüccar −3 (1 yıl). Venedik ve Hollanda'da imtiyazlar devletindir, kalır. Her değişim saray zümresini (yeniçeri, kızılbaş, liman, patrizi, Orange yanlıları) 1 yıl −2 yapar.
- Merkez değişimi vali ve aileye dokunmaz; vali ölümü cülus açmaz (test).
- Saltanat yılları tarihsel; hangi imtiyazın düştüğü, harç, süre ve zümre etkisi oyun varsayımı. Cülus vali onaysız da işler (merkez olayı).
- Testler: AccessionTests (6); tam paket 870/870.

## POL-64 Özerklik ve ayrılma talepleri (2026-12-22)
- `Autonomy.cs` (`SimState.Autonomy`, komut `autonomy` concede/bargain/refuse, kart `autonomy:<id>:<seviye>`). 26 haftada bir %15: hoşnutluğu 40 altı en güçlü zümre yetki (mahkeme/muhafız) ya da vergi payı ister.
- Taviz: 2 yıl haftada 25 (vergi) / 10 (yetki) akçe, zümre +5; yetki teftiş riskini +%5 artırır. Pazarlık yarısı, zümre +2. Ret: zümre −3 (2 yıl) ve 13 hafta sonra itiraz olarak döner; itiraz reddi itibar −3.
- Ayrılma talebi (3. seviye) yalnız zayıf dönemlerde: Osmanlı 1600–10, 1622–32, 1648–56; Venedik 1606–07; Hollanda 1672–73; Safevî 1629–32, 1694–1700; Babür 1657–59, 1664, 1670. Taviz haftada 60 akçe, zümre +8, itibar −8; ret bastırma 1000 akçe, itibar −4. Dönem dışı itirazdan sonra biter.
- Dönemler tarihsel olaylara dayanır; hangi zümrenin istediği ve sayılar oyun varsayımı. Kendi zarı var.
- Testler: AutonomyTests (6); tam paket 876/876.

## POL-65 Ambargo müzakeresi (2026-12-22)
- `Embargo.cs` (`SimState.Embargo`, komut `embargo <hat>` impose/exempt/lift/accept/reject, kart `embargo:<hat>:<hafta>`). Ambargo hattın kapasitesini %10'a, istisna %50'ye indirir (haftalık `route:<hat>` çarpanı). Ortak güçle duruş −10, tüccar zümresi −4 (istisnada −2).
- 13 hafta sonra karşı taraf 500 akçe tazminatla uzlaşma önerir (8 hafta); kabul ambargoyu kaldırır ve duruş +5, ret 26 hafta sonra yeni teklif.
- Devletin kendi hatları (Osmanlı: istanbul, alexandria, north_africa) ve kapalı hatlar ambargolanamaz. Tarafsız hatlar etkilenmez; yoldaki yüklere dokunulmaz, varır (test).
- Ekonomi kodu değişmedi; yalnız mevcut hat çarpanı kullanılır. Kart ve komut düğmesi arayüzde yok (INT/UI).
- Tarihsel çerçeve (Osmanlı ihracat yasakları, İspanya'nın Hollanda ambargoları); oranlar ve tazminat oyun varsayımı.
- Testler: EmbargoTests (5); tam paket 881/881.

## POL-67 Savaş finansmanı siyaseti (2026-12-22)
- `WarFinance.cs` (`SimState.WarFinance`, komut `war_finance` treasury/imdad/loan/exempt, kart `war_finance:<yıl>`). Savaş yıllarında (İzmir 1645–69; diğer şehirler kendi savaş olaylarının ilk–son yılı) yılın 30. haftasında şehrin kendi harp masrafı 800 akçe sorulur; merkezin `WarYears` bedelinden ayrı.
- Hazine: −800, itibar +1. İmdad: lonca ve yoksul zümre −3 (1 yıl), para yok; yalnız sefer yetkisiyle. Borç: tüccar +2, bir yıl haftada ~18 akçe (toplam 960). Muafiyet satışı: hazine +200, tüccar +2, lonca ve yoksul −4, itibar −1.
- Savaş başlayınca sefer yetkisi verilir; barışta biter ve süren imdad yükü (zümre etkisi) kalkar. Yanıtsız kalan masraf imdad sayılır (şehir parası oynamaz; BugHuntMoney mutabakatı için). Autonomy'de yanıtsız ayrılma talebi de artık bastırma parası çekmez.
- Tarihsel çerçeve (imdad-ı seferiye, avarız, muafiyet) gerçek; tutarlar ve tepkiler oyun varsayımı. Ekonomi bağlantısı: borç `FiscalObligations.Pay("war_loan")`.
- Testler: WarFinanceTests (5); tam paket 886/886.

## POL-68 Söylenti ve kamuoyu (2026-12-22)
- `Rumours.cs` (`SimState.Rumours`, komut `rumour <id>` yalanlama, kart `rumour:<id>:<hafta>`). 13 haftada bir %20: rüşvet, veba, komplo, vergi, kıtlık söylentileri; oyunda doğru olan söylenti iki kat sık çıkar (rüşvet: gizli kayıt, komplo: etkin komplo, vergi: bekleyen savaş kararı).
- Mahalle haberi lonca ve yoksul zümreye 13 hafta, liman haberi tüccar ve yabancı topluluğa 26 hafta −2; çıkışta itibar −1. Yalanlama 150 akçe: yanlışsa söylenti biter, itibar +1; doğruysa teper: itibar −3, teftiş riski +%5, söylenti sürer.
- Aynı söylenti 104 hafta hatırlanır: bu sürede tekrar çıkmaz ve tekrar ceza yazmaz (test).
- Söylentiler ve sayılar oyun varsayımı (kahvehane/çarşı haberi, münadi, kadı ilanı çerçevesi). Kendi zarı var.
- Testler: RumourTests (5); tam paket 891/891.

## POL-69 Bürokrasi ve atamalar (2026-12-22)
- `Offices.cs` (`SimState.Offices`, komut `office <makam>` liyakat/sadakat/dismiss). Makamlar: kadı naibi, gümrük emini, muhtesip; berat harcı 100 akçe.
- Liyakat: gündem süresi ×0,95, teftiş riski haftada −0,0005. Sadakat: patron zümre +2 (makam sürdükçe), gündem ×1,05, risk haftada +0,001. Sadık aday önce valinin evlilikle bağlandığı aileden (POL-59), yoksa en hoşnut zümreden.
- Teftiş bulgusu (`RuleSystem` → `Offices.Inspect`): her sadık memur %50 yolsuzluktan bir kez azledilir, itibar −2. Görevden alma: sadık memurda patron −4 (1 yıl), liyakatlide bedelsiz. Boş makam hiçbir şeyi değiştirmez (eski kayıt ve bot koşuları aynı).
- `FocusTree.Start` süreyi `Offices.Weeks` ile çarpar.
- Makamlar tarihsel, intisap–liyakat tartışması dönemin nasihatnamelerinde var; sayılar oyun varsayımı.
- INT/UI: atama düğmeleri arayüzde yok. Testler: OfficeTests (5); tam paket 896/896.

## POL-70 Kişisel servet ve çıkar çatışması, ikinci kısım (2026-12-22)
- `Interests.cs` (`SimState.Interests`, komutlar `declare full|short`, `recuse bribe|autonomy`, kart `declare:<yıl>`; rüşvet ve özerklik kartlarına aileye bağlı zümrede "Karardan çekil" seçeneği).
- Mal bildirimi her yıl 26. hafta: tam bildirim gizli rüşvet yoksa itibar +1; varsa itiraf sayılır, para aile kesesinden geri verilir, o kayıtlar artık cezalanmaz. Eksik bildirim teftiş bulursa ayrıca itibar −3 (bir kez). Yanıtsız kalırsa eksik bildirim (rüşvet yoksa etkisiz; bot koşuları değişmez).
- Çıkar çatışması: evlilikle bağlı zümreden rüşvet kabulü, ona özerklik tavizi ya da o aileden sadık memur ataması kayıt bırakır; teftiş bulgusunda kayıt başına itibar −1 (bir kez). Çekilme kadıya bırakır (rüşvette ret, özerklikte pazarlık), kayıt bırakmaz.
- İnceleme `RuleSystem` teftiş bulgusunda `Interests.Review` → `Bribes.Expose` → `Offices.Inspect` sırasıyla.
- Aile kesesi ile hazine karışmaz: bu dosya ikisi arasında para taşımaz (testlerle doğrulandı).
- Testler: InterestTests (6); tam paket 902/902.

## POL-71 Hanedan ittifakları (2026-12-22)
- `src/Sim/Politics/Dynasty.cs`, komut `dynasty` (Target = hanedan, Choice = bekâr çocuğun kimliği ya da `end`). POL-59 yerel bağlarından (`Household.Ties`) ayrıdır.
- Her yönetimin kendi dış hanedanları var: Osmanlı Giray, Eflak voyvodası, Venedik soylusu; Venedik Raguza, Habsburg; Hollanda Nassau, Londra; Safevî Gürcü, Babür emiri; Babür Racput, Safevî emiri.
- İzin (yetki): Osmanlı Babıâli itibar 60, Venedik Senato 70, Safevî Şah 60, Babür Padişah 55, Hollanda serbest. İtibar eşiğin 10 altına düşerse izin geri alınır ve ittifak biter.
- Oğul evlenirse gelin çeyizle gelir (kese +800), kız evlenirse çeyizle gider (−800). Ortak saray varsa (Venedik, Londra) duruşu +5. Her yıl müttefik keseye 200 akçe hediye gönderir.
- Veraset: ittifak evli çocuk yaşadıkça ve valinin soyundan kaldıkça sürer. Oğul halef olursa devam eder; dışarıdan biri atanırsa ya da çocuk ölürse biter. Oyuncu bozarsa duruş −15 toplam, itibar −2.
- Tarihsel çerçeve: izin kuralları dönemin pratiğine dayanır; hanedan listesi, eşikler, çeyiz ve hediye oyun varsayımıdır.
- `Household.Add`, `Wed`, `Blood` bu iş için `internal` yapıldı.
- Arayüz için: düğme yok; `Dynasty.Of(s)` seçenekleri, `Blocker` engel metnini verir.
- Testler: DynastyTests (3).
- Sırada POL-72.

## POL-72 Gizli cemiyetler (2026-12-22)
- `src/Sim/Politics/SecretSociety.cs`, komut `society` (crush / reconcile / ignore), kart `society:<id>`.
- Baskı = memnuniyeti 35 altı zümre sayısı + son iki yılda reddedilen özerklik talepleri + valinin kendi baskınları. Baskı 2 ve üstündeyse her 13 haftada %25 ihtimalle en dertli zümre cemiyet kurar. Kurucu zümre −2.
- Güç her hafta 0,02 × baskı artar; dolunca kargaşa: itibar −3, teftiş riski +%5, güç yarıya iner.
- İfşa: haftada %1 + evlilik bağlı zümre başına %1. Bas: 300 akçe, kurucu −5 (104 hafta), baskı +1. Uzlaş: 200 akçe, kurucu +4, cemiyet 13 haftada dağılır ve baskı artmadıkça 104 hafta geri gelmez. Göz yum veya yanıtsız: para oynamaz, cemiyet sürer.
- Kendi zarı var, ana zar akışına dokunmaz. Tarihsel çerçeve (tekke ve yeniçeri-esnaf ağları, Venedik kardeşlikleri, Remonstrant toplantıları, Nuktavîler) belgelendi; sayılar oyun varsayımı.
- Testler: SecretSocietyTests (4).
- Sırada POL-73.

## POL-73 Hukuk reformu ve mahkemeler (2026-12-22)
- `src/Sim/Politics/LawCourts.cs` (`s.Law`), komut `court` (court / divan:<zümre> / reform), kart `court:<id>`.
- Her 26 haftada %20 ihtimalle iki zümre arasında 400–1200 akçelik mülk davası. Yetkili mahkeme yönetime göre: Kadı → Divan-ı Hümayun; Giudici del Proprio → Quarantia Civil; Schepenbank → Hof van Holland; Şer'î mahkeme → Divanbeyi; Kazı → Padişah divanı.
- Mahkeme 4 haftada hükmeder; kaybeden 8 hafta içinde %40 ihtimalle temyize gider; temyiz 13 haftada %30 ihtimalle bozar. Mülk yalnız kesin hükümde bir kez el değiştirir: kazanan +3, kaybeden −3 (52 hafta). Temyiz ve kayıt yükleme ikinci kez uygulamaz.
- Divanda hüküm: vali bir tarafı seçer, hemen kesinleşir, temyiz yok; itibar −2, teftiş riski +%2, bağlı aileyse çıkar çatışması kaydı.
- Tapu kaydı reformu (bir kez, 600 akçe, 26 hafta sonra): mahkeme tapuya göre hükmeder, tapu sahibi kazanınca temyiz yok, yeni dava ihtimali yarıya iner; din zümresi −3 (52 hafta).
- Yanıtsız dava mahkemeye gider; para oynamaz (hükümde harç alınmaz, hazine mutabakatı bozulmasın diye).
- Testler: LawCourtTests (4).
- Arayüz notu: yeni kartların (society, court ve sonrakiler) İngilizcesi feature/ui-screens'teki `game/Scripts/UI/PromptWords.cs` ve `Notices.cs` dosyalarına eklenmeli.
- Sırada POL-74.

## POL-74 Dinî mülkler ve eğitim (2026-12-22)
- `src/Sim/Politics/Endowments.cs` (`s.Schools`), komut `endow` (found / close).
- Okul şehrin vakıf sahibinden (`Owner.Type == "vakif"`, sekiz şehirde de var) ödenir: kuruluş 1000, yıllık 400 vakıf kasasından; hazine yalnız 100 akçe hamilik öder. Yerel adlar: vakıf mektebi, scuola, Latin okulu, vakf medresesi, mektep (madad-i maaş).
- Gelir iki kez sayılmaz: vakfın mülk geliri ekonomide sahibinin hesabına zaten yazılıyor; okul gideri o kasadan çıkar, hazineye gelir olarak eklenmez. Yıllık gider bir kez alınır (`Paid`), kayıt yüklemede tekrar alınmaz. Vakıf ödeyemezse okul kapanır, hazine devreye girmez.
- Etki: okul başına 20 öğrenci; erişim = yer / (nüfus × 0,1). Din zümresi okul başına +2, yoksullar +1. Her yıl yerlerin dörtte biri mezun olur (`Graduates`). INT-38 ve usta göçü için okunabilir.
- En çok 3 okul. Sayılar oyun varsayımı; vakıf, scuola, Latin okulu ve madad-i maaş tarihsel kurumlardır.
- Testler: EndowmentTests (3).
- Sırada POL-75.

## POL-75 Şehir birlikleri (2026-12-22)
- `src/Sim/Politics/CityLeague.cs` (`s.League`), komut `league` (savunma / ticaret / leave / pay).
- Yetki: yalnız Hollanda (Haarlem, Leiden, Delft, Gouda) ve Venedik (Padova, Verona, Vicenza) şehirleri birlik kurabilir. Osmanlı, Safevî ve Babür'de "hükümdar izin vermez".
- Aidat haftada 20 akçe. Savunma: korsan savunması ×1,15. Ticaret: ticaret ×1,03 (tek `league` değiştiricisi, ayrılınca kalkar).
- Hazinenin ödeyemediği aidat birlik borcu olur (kamu borcundan ayrı tutulur). Ayrılırken para varsa borç ödenir. Yoksa borç `Owed` olarak kalır, itibar −3 olur ve borç ödenmeden yeniden girilemez. Birlik dışındayken yeni aidat birikmez. `pay` borcu kapatır.
- Tarihsel çerçeve: Utrecht Birliği, Hollanda Eyalet Meclisi'nin oy veren şehirleri ve Venedik'e bağlı kara şehirleri. Aidat ve etkiler oyun varsayımıdır.
- Testler: CityLeagueTests (3).
- Sırada POL-76.

## POL-76 Yabancı tüccar mahalleleri (2026-12-22)
- `src/Sim/Politics/ForeignQuarters.cs` (`s.Quarters`), komut `quarter` (`grant:<ulus>:yargi|ticaret`, `revoke:<ulus>`).
- İmtiyaz yalnız o ulusla yürürlükteki bir antlaşma varken verilir (`Diplomacy.Active`). Antlaşma bitince imtiyazlar kendiliğinden düşer (`Lapsed`).
- Yargı imtiyazı: yabancı zümre +2, din zümresi −1. Ticaret imtiyazı: o ulusun hattı ×1,05 (`quarter:<ulus>` değiştiricisi), yerli tüccar −1.
- İptal: ulus duruşu −10, yabancı zümre −5, yerli tüccar +3 (52 hafta).
- Tarihsel çerçeve: ahidnamelerle konsolos yargısı (İzmir Frenk mahallesi), Venedik Fondaco dei Turchi, Amsterdam'daki ulus evleri, Surat fabrikaları. Etkiler oyun varsayımıdır.
- Testler: ForeignQuarterTests (3).
- Sırada POL-77.

## POL-77 Karşı istihbarat (2026-12-22)
- `src/Sim/Politics/CounterIntel.cs` (`s.Intel`), komut `intel` (`investigate`, `accuse:<venice|amsterdam|london|yerel>`), kart `intel:<id>`.
- Vali ajan tutuyorsa (POL-25) her 26 haftada %15 + ajan başına %5 ihtimalle sızıntı başlar. Kaynak üç yabancı temsilciden biri ya da yerel bir kâtiptir. Sızıntı sürdükçe ticaret ×0,98 (`leak` değiştiricisi); 52 haftada kendiliğinden biter.
- Soruşturma 300 akçe, 6 hafta sürer, bir kez yapılır. %70 doğru sonuç verir, tercüman tutulmuşsa %80.
- Doğru suçlama sızıntıyı bitirir: itibar +2, o ulusun duruşu −3. Yanlış suçlama: itibar −2, yabancıysa duruş −10, sızıntı sürer. Aynı taraf iki kez suçlanamaz.
- Kartın yanıtsız kalması para oynatmaz. Tarihsel çerçeve: balyosun muhbirleri, iki tarafa çalışan tercümanlar, İzmir konsoloslarının muhabirleri. Sayılar oyun varsayımı.
- Testler: CounterIntelTests (3).
- Sırada POL-78.

## POL-78 Siyasi sürgün ve sığınma (2026-12-22)
- `src/Sim/Politics/Asylum.cs`, komut `asylum` (accept / extradite / refuse; iade talebinde handover / keep), kartlar `asylum:<grup>` ve `asylum-return:<grup>`.
- Gruplar kendi yıllarında, her 26 haftada %15 ihtimalle gelir; her grup oyunda en çok bir kez gelir: Moriskolar 1609–14 (60 usta), Portekizli conversolar 1600–40 (25 tüccar), Venedik sürgünleri (15 tüccar, Venedik), Huguenotlar 1685–1700 (40 usta, Fransa/marseille).
- Kabul: kişiler tek bir nüfus grubuna (usta → esnaf_ustasi, diğerleri kalfa_cirak) bir kez eklenir ve kayda yazılır. Uzmanlığa göre lonca, tüccar ya da din zümresi +2 (104 hafta), ustalar `Skilled` sayacına eklenir. Kaçtıkları devletin duruşu −5. İade: duruş +5, itibar −1. Geri çevirme ya da yanıtsız kalma: değişiklik yok.
- Ortak devletli gruplarda 26 hafta sonra %30 ihtimalle iade talebi gelir. Teslim tam olarak eklenen kişileri bir kez çıkarır: duruş +5, itibar −2. Koruma: duruş −5 ve talep yinelenmez. Yanıtsız talep korunmuş sayılır.
- Gruplar ve tarihler tarihsel olaylara dayanır. Gelecekleri şehir, kişi sayıları ve etkiler oyun varsayımıdır.
- INT notu: `Asylum.Skilled` usta göçü (ECO-54) ve INT-38 için okunabilir; nüfus doğrudan `Pops` üzerinde değişir.
- Testler: AsylumTests (4).
- Sırada POL-79.

## POL-79 Merkezî otorite boşluğu (2026-12-22)
- `src/Sim/Politics/Vacuum.cs`, komut `vacuum` (assume / pay / keep), kartlar `vacuum:<yıl>` ve `vacuum-settle:<n>`.
- Boşluk, POL-63 hükümdar listesine göre başlangıçtan sonra yeni hükümdarın geldiği yıldır (Osmanlı, Safevî, Babür). Hollanda'da 1650 statthaltersız yılıdır.
- Geçici yetki o yıl alınabilir: din zümresi +2. Yıl kapanışında (`FiscalObligations.CloseYear`) olağan merkez payı merkeze gitmez, emanete alınır. Hazine yetmezse kalan kısım ertelenmiş borca yazılır. Aynı yıl ikinci kez emanete alınmaz (`HeldYears`).
- Yeni yılda merkez döner, yetki biter. Emanet bir kez kapatılır. Teslimde emanet merkeze (Council) gider, itibar +2 olur ve o yılın payı ödenmiş sayılır. Tutulursa emanet hazineye döner ve aynı tutar ertelenmiş merkez borcuna yazılır, itibar −6 olur; bu ikinci bir tahsilat değildir. Yanıtsız kalırsa teslim edilir; hazine değişmez.
- Ortak dosya: `FiscalObligations.CloseYear` içine tek satır (yetki yoksa davranış aynı).
- Tarihsel çerçeve: 1622 kral katli, 1648 ve 1687 tahttan indirmeleri, Babür taht savaşı, Hollanda statthaltersız dönemi. Bir yıllık pencere, görüş ve itibar değerleri oyun varsayımıdır.
- Testler: VacuumTests (4).
- Sırada POL-80.

## POL-80 Temsil ve anayasal dönüşüm (2026-12-22)
- `src/Sim/Politics/Constitution.cs` (`s.Charters`), komut `rights` (`grant:meclis`, `grant:temsil`, `grant:berat:<zümre>`, `revoke:<hak>`).
- Yönetim ve döneme göre açılan haklar:
  - Osmanlı: berat (itibar 50) ve 1680'den sonra ayan meclisi (itibar 55).
  - Venedik: meclis her zaman, üst mecliste temsil 1646'dan sonra (itibar 60).
  - Hollanda: meclis, temsil ve berat koşulsuz.
  - Safevî ve Babür: yalnız berat/ferman (itibar 50).
- Etkiler:
  - Meclis: bütün zümreler +2.
  - Berat: sahibi +5, diğerleri −1.
  - Temsil: tüccar +3, verilirken itibar −2.
- Geri alma: itibar −2, hak sahipleri −4 (104 hafta).
- Hükümdar onayına bağlı bir hak, itibar eşiğin 10 altına düşünce merkezce kaldırılır (`Withdrawn`). Bu durumda vali cezası yoktur.
- Tarihsel çerçeve: berat ve geç 17. yüzyıl ayanları, Venedik tebaa şehri meclisleri ve 1646'dan sonra satılan soyluluk, Hollanda vroedschap ve Eyalet Meclisi'nde şehir oyları, Safevî ve Babür fermanları. Açılış yılları ve etkiler oyun varsayımıdır.
- Testler: ConstitutionTests (3).
