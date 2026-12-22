# Entegrasyon devir notu (integration/claude)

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
