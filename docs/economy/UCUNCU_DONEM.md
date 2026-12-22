# Üçüncü dönem devir planı

Ekonomi ECO-56–65, siyaset POL-71–80. Claude ortak dalda önce ECO-44–55 ve POL-59–70 birleşimini doğrular. INT-32–37 ile kesişen çıktılar aynı geliri iki kez üretmemeli.

INT-38 eğitim ve mülk erişimini, mirası, payları, kredi ve siyasi yetkiyi kuşak devrinde birlikte değerlendirecek. Köylü, zanaatkâr, tüccar, banker ve siyasi seçkin statüleri iki yönde değişebilir. Statü tek başına gelir veya yetki üretmez. Eski kayıtta varsayılan kapalıdır. Nüfus ve bilanço önce ve sonra karşılaştırılır.

Katsayılar oyun varsayımıdır. Yeni sözleşmeleri şehir, dönem ve yerel kurum koşulları sağlanınca senaryodan tanımla. Arayüz, komut ve ortak kayıt geçişi entegrasyon kolunda doğrulanır. Her özellik için test ve dosya listesi docs/handoff/economy.md içindedir.

## ECO-56–65 uygulama ve sınırlar

Ekonomi kodu cd88d60. İlk test senaryosu src/Sim.Tests/RegionalCycleTests.cs içinde. Ortak sürümde INT-32–37 için kullanılan banka ve hane kimliklerini koru. INT-38 için gereken POL-74 henüz bekleniyor.

| Görev | Senaryonun verdiği veri | Haftalık sonuç veya komut |
|---|---|---|
| ECO-56 | Leases içinde şehir başına bir temsilî kira sözleşmesi | Kiracı kefaleti saklı tutulur, kalan borç devreder. |
| ECO-57 | Charter için şehir, kurucu ve o şehre ait yetkili RegionalCredit teklifleri | PlaceDeposit faiz ve likiditeyi karşılaştırır. Her özel bankada tek toplu tasarruf hesabı var. Yıllık getiri özkaynak ve rezervle sınırlı. |
| ECO-58 | SignForward için benzersiz kimlik, açık pazar, alıcı bedeli ve satıcı teminatı | Vade geldiğinde Hoards üzerinden teslim, aksi halde alıcıya iade ve tazminat. |
| ECO-59 | Incorporate ile ortakların ödediği paylar | Sell payı devreder. Receive müşteri ödemesini alır. Distribute sadece sermaye fazlasını dağıtır. |
| ECO-60 | ImportStandards ile kaynak şehir başına ayar ve arz endeksleri | Yeni alım teklifinde prim uygulanır. Yola çıkmış yükler yeniden fiyatlanmaz. |
| ECO-61 | Specialties, yerel mal ve Trades içindeki ustalar | Yeterli yerel girdide kalite yükselir. Prim ithalat teklifine bir kez girer. |
| ECO-62 | Baskets ile hane, geçim payı, mal ve tüketim sınıfı | Vadeli sözleşme, banka getirisi ve kira sonrasında stoktan tüketim. INT-38 ileride tüketim sınıfını besleyecek. |
| ECO-63 | TransitMarket.Offers ile kapalı rota ve haftalık kayıp | Redirect yalnız uygun aktarmada mevcut reroute_import komutunu çağırır. Yasak malı taşımaz. |
| ECO-64 | CityEconomy.Fields ile yerel tarım planı | 13 haftalık dönem boyunca plan sabit. Nadas ithal girdiyi azaltmaz. |
| ECO-65 | CityEconomy.Cycle ile etkinleştirme | Üretim ve talep birlikte yüzde 10 eşiğini aşınca sonraki vardiya ölçeği en çok yüzde 5 değişir. |

ECO-48 miras hesabı mevduatı, borcu, özel banka özkaynağını, şirket payını, kira alacağını ve henüz kapanmamış sözleşme emanetini dikkate alır. INT-38 bu kalemleri tekrar eklememeli. Özel banka kayıtları PrivateBanks içindedir. ECO-44 Banks kullanan siyasi tepkiler için ayrı bağlantı gerekir.

Özellikler mevcut kayıtları korumak için varsayılan olarak kapalı. Yeni oyun başlangıç verileri, komut izinleri, hükümet ve dönem kontrolleri, siyasi tepkiler ve ekranlar ortak sürümde bağlanacak. Yerel tekliflerin doğruluğu senaryoyu kuran katmanın sorumluluğunda. Bölgesel test tam kampanya süresini ölçmez.

## Doğrulama

- Ekonomi dalı 3fe9ddb üzerinde Release 511/511. cd88d60 ile eklenen RegionalCycleTests ve BusinessCycleTests birlikte Release 3/3.
- 520 hafta boyunca iki bölgesel koşu karşılaştırıldı. İkinci koşuda 14 ara kayıt kullanıldı. İlk nadas döneminde 13 haftalık sipariş düşüşü uygulandı. Haftalık nakit, kira borcu, banka rezervi, tüketim, üretim, ciro, verimlilik, kalite ve döngü eşleşti.
- integration/claude 6f95ab6 ve feature/economy cd88d60 geçici birleşim ağacı 587572e338e4f285d80063577ad525005f991bac. Seçili 53/53, ardından dotnet test src/Sim.Tests -c Release --no-build ile 949/949, atlanan 0. Bu doğrulama ortak dala kod göndermedi.

## Özel banka bağlantısı · ECO-57

- Yerel kurumların bulunduğu oyun sürümünde beş parametreli CityNetwork.Charter(s, city, founder, rate, capital) kullan. Bu yöntem şehrin kendi RegionalCredit.Offers sonucunu denetler. Elle teklif verilen eski çağrı, kurum modelini içermeyen senaryolara ayrıldı. Mevcut kayıtlarda UsesLocalCharter varsayılan olarak kapalı.
- FinanceTrade tek ticari kredi açar. Bir bankanın aynı anda tek borçlusu ve tek toplu tasarruf hesabı olabilir. Kurucu ve o hesabın sahibi yeni kredi kullanamaz. Yeni yerel kredinin üst sınırı kriz anında yeniden hesaplanır. Eski sözleşmenin anaparası ve ücreti korunur.
- Vade 26 hafta. Mevcut tüccar tarifesinin yüzde 6 ücreti bir kez belirlenir. Bunlar denge varsayımlarıdır. Vade gelince kefalet dışı nakitten önce anapara, sonra ücret tahsil edilir. Kalan kısım için haftada bir kez yeniden denenir. Tahsilat çekim kuyruğuna öncelik verir. Ödeme geciktiğinde yeni mevduat kabul edilmez.
- Mevduat puanı son 13 vadesi gelen faiz ödemesinin gerçekleşme oranını, güveni ve nakit riskini içerir. Ödenmeyen getiri mevduat bakiyesine eklenmez. Kurucunun alacağı ile borçlunun yükümlülüğü mirasta aynı ücret tutarını içerir.
- Senaryo bağlantıları için PrivateLoanTests ve PrivateBankTests örneklerine bak. Yerel kurum testi LOCAL_INSTITUTIONS ile çalışır. Oyuncu komutu ve arayüz ayrı entegrasyon işidir.
