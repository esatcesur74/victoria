# Oynanış devri

Dal: `feature/gameplay` (taban `balance/fixes-v1` df79fc7, içinde `feature/ui-screens` 5015924). Ortak dala birleştirilmedi; kullanıcının onayı gerekir. Panoda satırı yok.

## Kullanıcı kararları (2026-12-22)

- İnşaat odaklı döngü, önce İzmir'in ilk yılı denenir. Ekonomi dosyalarına ayrı dalda dokunmak onaylandı.
- Oyun tek düze olmayacak, siyaset dengeyi kuracak, her seçimin küçük ve büyük etkisi olacak, bazı kararlar geri alınamayacak.
- İnşaat ve rıhtım ekranlarının taslağı onaylandı ve kodlandı. Arayüz metni İngilizce.
- 21:40–21:48: rıhtımda tek ortak seçme kaldırıldı. Siyasi kararlar ülke ilişkisini oynatır, ilişki satış sırasını belirler, en dipte kapılar kapanır. Çok sayıda ve birbirine bağlı mal; ama hepsini üretmek mümkün değil (nüfus, iş gücü, itibar, para). Her şehir dışa bağımlı; Afrika ve Asya'ya keşif seferi; hepsi yerin kaynaklarına göre.
- 2026-12-23: bu dalda sormadan, durmadan derinleştir. Bazı yapılar önce araştırma ister, inşaat kolay olmaz, hammadde dışarıdan gelir. Valinin her kararı zümrelere işler; siyaset dalında kodlanan her şey oyunda kullanılır.
- 20:46: "Oynanış Victoria 3 tarzı olana kadar devam et, kararları kendin ver." Ortak dala birleştirme bunun dışında, ayrıca sorulur.

## Çalışma biçimi

`src/Sim/Economy/CityWorks.cs`, `CityWorks.Years.cs`, `CityWorks.Goods.cs` (`s.Works`) ve `src/Sim/Trade/ForeignMarkets.cs` (`s.Abroad`). Kapalı başlar; İzmir, Venedik, Amsterdam, İsfahan ve Surat'ın yeni oyununda, 0. haftada `construction_start` komutu açar. Arayüz bunu kendisi çağırır. Açılmadıkça eski kayıtlar ve denge botları değişmez.

| Konu | Kural |
|---|---|
| Para | 40.000 akçe. Ambardaki açılış tahılı üreticinin emanetidir, satışı hazineye girmez. Öşür yılda bir gelir; `Reserve` hasada kadar gereken parayı söyler. Yılbaşında 100.000 akçenin üstündeki paranın %40'ını, 250.000 üstünün ayrıca %35'ini İstanbul alır. |
| İnşaat | `build <bina> --choice city/merchants/vakif`, `build_cancel`, `crews ±1`. 2 ekip, en çok 6; ekip sayısının 4 fazlası sırada bekler. Yerli kereste ve taş işi %40'a kadar hızlandırır. Her iş sonrakini pahalılaştırır, büyüyen nüfus bunu hafifletir. Arsa biterse dış mahallede yer açılır (bin kişiye 5 bina); sahnede şehrin kenarında çizilir. |
| Finansör | Tüccar İstanbul'un tahılı için 6.000 akçe ayırır, kalanıyla öder. Tüccar ve vakıf işi iki yılda kendini öder. 26 hafta sipariş gelmezse tüccar kendi başına yapar. |
| Üretim | Atölye yalnız malzemesi kadar üretir. Zarar eden atölye vardiyasını kısaltır. Tarlalar kendi ambar yerini getirir; önceden hasadın fazlası ambar dolduğu için yok oluyordu. |
| Dokuma | Bir top kumaş 300 akçe. Tezgâh verimi bu başlangıçta 0,08'e indirildi, yoksa hazineye haftada 50.000+ akçe giriyordu. |
| Talep | Finansör 1. ve 4. işinden 26 hafta sonra bedel ister. Kabul kalıcıdır, cevapsızlık kabul sayılır. |
| İaşe | Gemilerin yılbaşına kadar taşımadığı kota, para varsa hazineden 1,5 kat fiyatla tamamlanır. Para yoksa eski itibar cezası sürer. |
| İlk yıl | Dokuz görev: start, finish, follow, study, abroad, yard, council, rival, remit. Dördü valinin kendi komutunu bekler (`Works.Did`). Görevin sayfası menüde ünlemle işaretlenir. İlk anlaşmazlık 30., ilk rakip hamlesi 40. haftadan sonra gelir. |
| Yıl | Her yılbaşı hesap ve üç plandan biri (`year_plan`). Yılda biten her iş 1 itibar, en çok 4. |
| Bölümler | İlk yıl görevlerinden sonra dört bölüm: feed, craft, harbour, century. İlkinden sonra şehrin yolu bir kez seçilir (`city_path`). |

Bütün sayılar oyun dengesi varsayımıdır, tarihî veri değildir.

## İlk üç yıl: her şey sırayla

Ölçüm (2026-12-23, `--walk-tour`): oyun ilk gün 12 sayfanın hepsini açıyor, üç yılda 42 kart getiriyordu (ilk yıl 13).

| Konu | Dosya | Kural |
|---|---|---|
| Sayfalar | `src/Sim/Integration/Primer.cs`, `game/Scripts/Main.Firsts.cs` | Yeni oyun Build, Market, Treasury ve Population ile başlar. Diğer sayfalar ve Meclis sekmeleri görev isteyince, ilk işi gelince veya en geç belirli haftada açılır; açılan sayfa kapanmaz. Kayda bir şey yazılmaz. Ayarlarda "Guided start" kapatılırsa hepsi açıktır. |
| Kart arası | `Main.Prompts.cs` | İlk yıl 6, ikinci yıl 4, sonra 3 hafta (`Primer.RestBetween`). `Pressing` türleri beklemez. Süresi biten kart da beklemez; ertelenen kart son haftasında bir kez daha gelir. Aynı anahtarla yeni süre alan kart (soruşturmadan dönen komplo) yeniden açılır. |
| Zamanlama | `Divan`, `ForeignMarkets` | İlk yılda divan arası 20 hafta, ilk ülke kavgası 38. hafta, ilk rakip hamlesi 56. haftadan sonra. |
| Kart metni | `UI/FirstWords.cs` | Türünün ilk kartı ne olduğunu bir kez anlatır. Her kart cevap verilmezse ne olacağını yazar. Yeni kart türü eklenince iki listeye de satır eklenir. |
| Sonuç | `Reckoning` (`Primer.cs`), `Main.Firsts.cs` | Her cevaptan sonra sağ altta hazine, borç, itibar, ülke ve zümre değişimi görünür. Hasat öşürü geldiğinde paranın kaynağı söylenir. |

`--walk-tour=<klasör> [--weeks=n] [--pictures=ad,ad]` ilk üç yılı ekrandan oynar ve hafta hafta yazar; `--headless` ile yaklaşık bir dakika sürer. Bir oyuncu henüz denemedi.

## Araştırma, malzeme, yasalar, zümreler

| Konu | Dosya | Kural |
|---|---|---|
| Araştırma | `CityWorks.Study.cs` | `study <konu>`; 23 konu. Bilinmeyen iş sipariş edilemez. Okul (1.800 akçe, en çok 4) ve kâğıt hızlandırır; ilişkisi 60'a varan ülkenin hocası süreyi üçte bir kısaltır. |
| Avlu | `CityWorks.Yard.cs` | Her iş kereste, taş ve demir ister. Avlu 230/110/26 ile açılır; haftada ancak 1,5 kereste ve taş kendiliğinden gelir. Demir hiçbir şehirde yoktur, dışarıdan alınır. Malzemesiz iş durur, ekip sıradakine geçer. |
| Çalışma biçimi | `CityWorks.Ways.cs` | `way <iş> --choice <biçim>`; bazısı araştırma veya yasa ister, bazısı geri alınamaz. |
| Halk | `CityWorks.People.cs` | Sınıfların geçimi ve öfkesi; öfke hareketi, hareket yasa talebini veya grevi getirir. |
| Yasalar | `CityWorks.Laws.cs` | `law --choice <yasa>`; altı alan, her birinde üç yasa. Divan oyu zümrelerin gücünün kareköküyle, köylülerde yarısıyla sayılır. Bazıları kalıcıdır. |
| Divan | `Integration/Divan.cs` | 22. haftadan sonra, en az 12 hafta arayla, siyaset dalının sırada bekleyen işlerinden birini önüne getirir. `divan` kapatır. |
| Zümre izi | `Politics/Echo.cs` | Her komut zümrelerde bir yıl süren iz bırakır (en çok 8). `Echo.Previews` seçimden önce sonucu gösterir; arayüzde portre ve işaretli sayı. Yalnız ayar olan `automation_limit` etkisizdir. |

Beş olay dosyasına (`bad_harvest`, `corsairs`, `crete_war`, `debasement`, `plague`) zümre etkisi eklendi. İçerik özeti değiştiği için `SaveGame.BeforeEstateAnswers` önceki sürümün kayıtlarını kabul eder. Veri bir daha değişirse bu eşleme yenilenmeli.

## Mal ağı, kapasite ve iş gücü

`CityWorks.Goods.cs`. 46 iş beş grupta. Üç tür bağ var:

- Reçete: malzemesi yoksa atölye durur, malzemesi hiç bulunmayan iş sipariş edilemez.
- Yardımcı mal (`Helpers`): iş onsuz da yürür, onunla %4–20 fazla verir. Alet yıpranır; aletsiz kalan iş %20'ye kadar az üretir. Demir hiçbir şehirde çıkmaz.
- Şehrin kendi kullanımı (`Uses`): gemi, yelken, halat ve kervan ticareti; barut korsan savunmasını; kâğıt itibarı besler.

Kapasite: açılıştaki mesleklerin üstüne `1 + nüfus/1000 + itibar basamakları (45, 60, 75, 90)` yeni meslek sığar. Fazlası herkesi %5'er yavaşlatır. `trade_close <iş>` meslekten vazgeçer. Yeni iş ailesinin yarısı açılışta, kalanı itibar ve gıdaya göre haftalar içinde gelir (`Hands`).

`Lacks` ve `Rich` şehrin toprağıdır: orada hiç kurulamayan ve %25 fazla veren işler.

Yabancı evlerin 30.000 akçenin üstündeki parasının haftada binde 4'ü yerli tüccara, binde 3'ü memleketine gider. Önceden tek ev 800.000 akçe biriktiriyordu.

## Dış dünya

| Konu | Kural (`abroad <ülke> --choice …`) |
|---|---|
| Sıra | Her ülke 13 haftada bir sınırlı mal satar. En sevilen alıcı önce alır, sona kalan artanı alır. Sevgi `s.Diplomacy.Influence` değeridir, yani onu oynatan bütün siyasi kararlar sırayı da oynatır. |
| Sipariş | `order:<mal>` değer 0–4 (çeyrek pay), her satışta tekrarlanır. Mal yol süresi sonunda şehre gelir ve pazarda satılır; satılmayanı tüccar %80 fiyata başka şehre götürür. Tohum bir sonraki hasadı en çok %20 artırır. |
| Kapılar | 10 ve altında kapanır, 20'de açılır. Tüccarın o ülkeyle hattı da ilişkiye göre 0,70–1,30 arası çalışır. |
| Yakınlaşma | `gift` (düşmanı −3), `whisper:<rakip>` (%65; yakalanırsa iki ülke de kızar). |
| Fiyat | Harcamanın %55'inden fazlası tek ülkeye giderse %15 pahalı. Keşfedilen limanlar Avrupa'nın yarı fiyatına. |
| Anlaşmazlık | 30–50 haftada bir beş türden biri; her cevap birini sevindirir, birini kırar (`answer:a/b/none`). |
| Sefer | `sail:small/strong`: Moha, Musavva, Mombasa, Gine, Golkonda, Bengal, Açe, Nagazaki. Yelken, halat, barut ve harita tehlikeyi azaltır. Kıyıyı kendinin sayan ülke −8. Toprağın zenginliği varınca belli olur. |

Ülkeler ve mallar döneme uygundur; stok, fiyat ve olasılıklar oyun varsayımıdır.

## Antlaşmalar, rakip şehirler, Baltık

`ForeignMarkets.Pacts.cs` ve `ForeignMarkets.Towns.cs`. Eski kayıtlar ilk haftada `Widen` ile bunları kazanır.

| Konu | Kural |
|---|---|
| Antlaşma | `abroad <ülke> --choice pact:supply/open/brothers[:sweet]`, `unpact`. Üç yıl sürer, iki taraf isterse yenilenir, aynı anda en çok üç. Ülkenin tarttıkları açık puanla görünür; 1.500 akçelik hediye 10 puan. |
| Sabit pay | Her satışın %30'u ayrılır, fiyat %10 düşük. Her satışta en az 500 akçelik alınmalı, üst üste iki kez alınmazsa bozulur. |
| Açık liman | Hat +%15, geçiş vergisi yok, kapı kapanmaz. Haftada 30 akçe gider, ambargo bozar. |
| Yeminli dostluk | Kıtlıkta yılda bir tahıl, sefer tehlikesi −10 puan, ilişki soğumaz. Düşmanı −10. Savaşta yardım çağrısı gelir (`call:coins/ships/refuse`); sessizlik bozar. |
| Bozmak | O ülke −30 ve beş yıl görüşmez, ötekiler −6, itibar −6, beş yıl boyunca her görüşmede −12 puan. Karşı taraf da bozabilir, o zaman 2.000 akçe öder. |
| Rakip şehir | Her şehre üç rakip (`TownsOf`). Gücü 0–100; iki yabancı pazarda sıraya girer, oradaki hattı 0,85–1,08 arası çarpar. `rival <şehir> --choice press/lure/truce/break/ruin`. |
| Tasfiye | Güç 20 ve altındayken 10.000 akçe, her sonrakinde iki katı, en çok iki şehir. Hat kalıcı +%5, itibar −5, ötekiler +8. |
| Rakibin hamlesi | 34–56 haftada bir dört karttan biri: usta çağırma, elçi, yangın, ucuz mal. |
| Baltık | İzmir, Venedik, Amsterdam. Bol kereste, demir, kendir. Aralık–Mart satış yok, Sund geçiş vergisi +%15. |

Şehirler gerçek yerlerdir; güç, şart ve olasılıklar oyun varsayımıdır.

## Büyük eserler

`src/Sim/Economy/CityWorks.Great.cs`, komut `great <eser> --choice begin:own/foreign/levy` ve `mend/redo/hide`. Bütün sayılar oyun varsayımıdır, tarihsel veri değildir.

| Konu | Kural |
|---|---|
| Seçim | Üç soru, her birinin iki cevabı: harbour ya da walls, bazaar ya da mills, waters ya da library. İlk taş diğerini sonsuza kadar kapatır. Aynı anda tek eser yapılır. |
| Koşul | İkinci bölüm biter ya da şehir ilk bölümü bitirip sekiz yılı doldurur. Her eser bir araştırma ister. |
| Bedel | 48.000–62.000 akçe, üç aşamada. Sonraki her eser %70 daha pahalıdır. Bitenin haftalık gideri 90 akçe. |
| Malzeme | Avludan kereste, taş, demir ve bir pahalı mal (alet, bakır, barut, cam, kâğıt). Pahalı mal her aşamada satıcısı olana göre seçilir. Mal yoksa iş durur. Bir ekip meşgul kalır. |
| Ustalar | Kendi ustaları; yabancı (60 ilişki ister, %40 hızlı, %30 pahalı); angarya (%20 hızlı, %30 ucuz, köylü öfkelenir). |
| Çatlak | İkinci aşamanın ortasında kart çıkar: parayla onar, 14 hafta yeniden yap ya da sıva. Sıvanan eser etkisinin %60'ını verir. Altı hafta cevapsızlık sıvamak sayılır. |
| Etki | Kalıcı çarpan, yaşam, öfke, araştırma, iş yeri hakkı ve zümre görüşü. Aşama 26 hafta sahipsiz kalırsa lonca ve köylü söylenir. |

Baltık artık taş da satar (260). Taş ocağı olmayan Amsterdam'da işler bu yüzden duruyordu; 14 yılda biten iş 33'ten 50 dolayına çıktı.

## Tehlikeler

`src/Sim/Integration/Dangers.cs` (`s.Dangers`). Komutlar: `ready raid/plague/fire/hunger --choice more/less`, `danger --choice <cevap>`. Sayılar oyun varsayımıdır.

| Konu | Kural |
|---|---|
| Kaynak | Eski `plague` ve `corsairs` olayları, `construction_start` ile açılan oyunda anında vurmaz, buraya haber olarak gelir. Yangın yenidir (kuru aylar). İsfahan'da olay olmadığı için akıncılar buradan atılır. `bad_harvest` kendi kartını korur; sonunda tahıl ambarı açılır ve boşalır. |
| Haber | Beş ile yedi hafta önceden gelir, %22 olasılıkla geçip gider. İlk 60 hafta ve bir tehlikeden sonraki 26 hafta yenisi gelmez. |
| Hazırlık | Her biri için üç kademe; bedel, haftalık gider ve zümre etkisi. İkinci kademe araştırma ister. Her kademe zararı %24 azaltır. Sur, su kemeri ve korsan savunması çarpanı da korur. |
| Zarar | Veba nüfus ve üretim, akıncı hazine, mal ve en işlek hat (20 hafta), yangın atölyeleri kapatır. |
| Kalıcı iz | Büyük yangından sonra taş ya da ahşap: taş, sonraki yangınları kalıcı olarak %40 azaltır. Haraç alan akıncı daha güçlü döner. İyi ya da kötü geçen tehlike köylü ve loncada iki yıl hatırlanır. |

## Belediye: siyasetin işe etkisi

`src/Sim/Integration/Statecraft.cs`, ekran `CouncilScreen.Hall.cs` ("Town hall" sekmesi). Yalnız inşaat başlangıçlı oyunda çalışır; eski oyunlarda bütün çarpanlar 1'dir.

- Makamlar: kadı naibi yasaları (+%15 / −%10), gümrük emini ticaret odasını (+1 yer) veya bina fiyatını (+%6), muhtesip ekip hızını (+%8 / −%7) belirler. İlk sayı ehil, ikinci sadık adam içindir. Haftalık maaş 14 / 6 akçe.
- Vakıf okulu ve yabancı mahalle bilgi üretir; konsolos mahkemesi vebayı artırır. Savunma birliği akıncıyı, ticaret birliği oda sınırını etkiler. Meclis yasaları yavaşlatır, berat bir ticarete yer açar ama binaları pahalılaştırır, temsil akıncı zararını azaltır.
- Sığınan ustalar ekiplere, tüccarlar odaya katkı verir. Gizli cemiyet, komplo, sızıntı ve söylentiler yalnız belirtileriyle görünür. Gizlenen çatlak ve kötü karşılanan tehlike cemiyetin baskısını artırır.
- Müfettiş cezası (`fine pay/later`): ceza ödenmeden itibar artmıyordu ve bunu yalnız eski karar sayfası söylüyordu. Artık karttır, ertelenirse 26 hafta sonra döner.
- Söylenti yalanlaması doğruysa bir kez geri teper, sonra kapanır. Önceden her hafta yinelenebiliyor ve her seferinde itibar −3 veriyordu. Kıtlık söylentisi ambarlar boşken doğrudur; ambar doldurularak bitirilebilir.
- Saklayacak şeyi olmayan vali mal bildirimini bir kez elle yapar. Süresiz divan konuları her görüşmeden sonra daha uzun bekler.

## Hazine: boşta duran altının bedeli

`src/Sim/Integration/Coffers.cs` (`s.Coffers`, komutlar `coffers found <vakıf>`, `coffers answer <kim>:<cevap>`), ekran `CouncilScreen.Coffers.cs` ("Treasury" sekmesi).

- 45.000 akçenin üstü binaları ve haftalık ücretleri pahalılaştırır; artış 320.000 akçede %100'e ulaşacak hızda ilerler, %70'te durur.
- Boşta 35.000 akçe varsa 48–74 haftada bir biri para ister: başkent, dost bir ülke, askerler veya yoksullar. Üç cevap vardır, cevapsızlık ret sayılır. Kart, divan konusunun yerine geçer.
- Ülke borcu dörtte bir fazlasıyla dört yılda döner, duruş 35'in altına inerse o taksit yanar. Başkent her taksiti %30 olasılıkla unutur.
- Geri alınamayan iki seçim: hastane veya saray, şehir bankası veya şehrin özgürlüğü. Biri seçilince öteki kapanır. Birinci bölümden sonra açılır, düğme iki kez basılarak onaylanır.

## Şehrin zemini: her yerin kendi bedeli

`src/Sim/Integration/Ground.cs` (`s.Ground`, komut `ground --choice whole/half/levy/none`). İkinci yıldan sonra her 44. haftada kart gelir, 6 hafta cevap beklenir, cevapsızlık "bu yıl yapılmasın" sayılır.

| Şehir | Zemin | Bedel (o yılın öşüründen pay) | Bakımsızlığın zararı |
|---|---|---|---|
| İsfahan | Nehrin su kanalları | %28 | Hasat, en çok %45 |
| Surat | Tapti'nin kıyıları | %22 | Hasat, en çok %45 |
| Amsterdam | Setler | %1,5 (en az 1.500 akçe) | Hasat, en çok %20 |
| Venedik | Lagünün dolması | %8 | Ticaret ve dış teslimat, en çok %20; dış alım pahalanır |
| İzmir | Gediz'in çamuru | %12 | Ticaret ve dış teslimat, en çok %30; dış alım pahalanır |

Tam onarım 40 kereste ve 40 taş ister; avluda eksik olan 4 kat fiyatla alınır. Durum bir yıl bakımsızlıkta %30 düşer, tam bakımda %20 düzelir. Köylüyü çağırmak ucuzdur ama uzun süre unutulmaz. Neden: İsfahan 1614'te yılda 80.000–107.000 akçelik ücreti ödemiyordu, Surat'ın öşürü 335.000'e çıkıyordu. Yer adları gerçektir, sayılar oyun varsayımıdır.

## Her şehrin kendi parası

`src/Sim/Integration/Dues.cs` (`s.Dues`, komut `dues <seçim>`, kart `dues:`). Eski `Convoys` bunun içindedir. İkinci yıldan başlayarak üç yılda bir sorulur, cevap süresi 6 hafta. Tutarlar `Passing` payıdır: kapısı açık her ülke, ilişkisi oranında yılda en çok 7.000 akçe. Her cevabın zümre etkisi `Echo` içindedir.

| Şehir | Konu | Kolay cevap | Para getiren | Üçüncü yol |
|---|---|---|---|---|
| Amsterdam | Geçen gemiler | Olağan rüsum: %60 | Tam: %100, ülkeler −5 | Açık liman: gelir yok, dış mal %7 ucuz, ülkeler +5 |
| İzmir | Yasak yükler | Koyları koru: itibar +2 | Göz yum: %30, ülkeler +3, itibar −5 | Ruhsat sat: %60 peşin, yılda %25 geri |
| Venedik | Tuz tekeli | Fiyat aynı | Pahalı tuz: %45, her yıl yarıya iner, itibar −3 | Tuza karşı borç: %60 peşin, yılda %25 geri |
| İsfahan | İpek | Herkes satsın | Saray satsın: %30, dış mal %4 pahalı, ülkeler −6 | Culfa avansı: %60 peşin, yılda %25 geri |
| Surat | Hac gemileri | Gemi sahipleri | Hacıdan geçiş parası: %25, itibar −5 | Yoksulu şehir taşısın: gider %20, itibar +5, ülkeler +3 |

- Amsterdam'da kolay cevap da para getirir, çünkü tarlası az: hasat vergisi yılda 204.000'den 70.000'e inerken ücretler 80.000–90.000'de kalıyor.
- Boş kasa geri ödemeyi yapamazsa kalan %10 gecikmeyle yazılır, itibar −1. Kasa eksiye düşmez. Cevapsız kart avansı ikinci kez almaz.
- Tarih: Hollanda'nın convooien en licenten vergisi, Batı Anadolu ürününe konan ihraç yasağı ve kaçakçılık, Venedik Tuz Dairesi, şahın ipek tekeli (gerçekte 1619'dan sonra), Surat'ın Mekke filosu. Seçenekler ve sayılar oyun varsayımıdır.
- Gümrük iltizamı zaten `RevenueBook` içinde olduğu için burada tekrarlanmadı.

## Komplo artık haber veriyor

İzmir 2. tohum her ölçümde 1606'da düşüyordu: loncaların memnuniyeti bir hafta 26'ya inince komplo başlıyor, 50'ye çıksalar bile 50 hafta gizlice ilerliyor ve oyuncu hiç uyarılmadan görevden alınıyordu. İnşaat oyununda (`Works.Enabled`) komplo en geç yarı yolda ortaya çıkar. Elebaşının memnuniyeti 45'e dönerse komplo geriler ve dağılır; memnun destekçiler çekilir. Klasik kipte kural değişmedi. Belediye sayfasında bela işaretleri artık ilk sırada (sayfa dokuz kart alır).

## İleriki yıllar

Sayım (dikkatli bot, 15 yıl, 5 şehir, tohum 1–4): 8. yıldan sonra yılda 13 kart geliyordu, neredeyse hepsi ilk yılların aynısıydı.

- `src/Sim/Integration/Aftermath.cs` (`s.Aftermath`, komut `aftermath <olay> <seçim>`, kart `aftermath:`): eski büyük kararların sonucu yıllar sonra bir kez sorulur. 20 olay: şehrin yolu (3), altı büyük eser, iki geri dönüşsüz yasa, yıkılan rakip, bozulan antlaşma, vakıf ve banka gibi dört kuruluştan üçü, binaları kimin ödediği (2), şehir parası, araştırma. Beşinci yıldan sonra, neden görüldükten en az 78 hafta sonra, 40–70 hafta arayla. Cevap kalıcıdır (`Factor`: hasat, ticaret, üretim, deniz savunması). Cevapsız kalırsa hazineden para gitmeyen son seçenek uygulanır.
- Şehrin zemini: aynı "hepsini yap" cevabı iki yıl üst üste verilirse üç yıl sorulmadan yapılır; kasa ücret payını karşılamazsa yine sorulur.
- Ülke kavgalarına üç olay eklendi (çalıntı gemi, liman haritası, kaçak ustalar; 5. yıldan sonra). Bir kavga, ötekiler sırasını almadan geri gelmez.
- İtibar: 6. yıldan sonra 70'in üstündeki kısım yılda yaklaşık üçte bir söner; oyuncuya bir kez haber verilir.
- Hata: divan ilk iki makam dolunca üçüncüyü hiç önermiyor, onun yerine görevden almayı sunuyordu; bu yüzden aynı konu her yıl geliyordu. Artık yalnız boş makam masaya gelir.

Sonuç: ileriki yıllarda kart 12,8'den 12,2'ye indi, makam kartı 8 yılda 6–7'den sıfıra indi. Dikkatli bot 20 oyunun 20'sinde 1615'te görevde, itibar 71–100 (önce 80–100 dolayı). Bazı yıllık olaylar (rüşvet, söylenti, mülk davası) hâlâ aynı metinle geliyor: sıradaki iş olabilir.

## Valinin kökeni yabancı şehirlerde

`Governor.Opinion` artık şehirde aynı görevi gören zümreye de uygulanır (`Works.PartsOf`). Vali ekranı o şehrin zümre ve köken adlarını yazar (`Lexicon.GovernorIn`). Köylülerin yerini tutan zümre Amsterdam'da Regentler olduğu için "Man of the people" orada Regentleri memnun eder. Ad listesi (`Names.Men`), altı köken ile yüz, ten ve sakal başlangıcı (`CharacterScreen.Origins`) her şehrin kendisinindir; Surat ailesinin adları da Gucerat adlarıdır. Oyuncunun yazdığı ad şehir değişince korunur. Hitap: Ser Marco, Heer Pieter, Abbas Khan, Ahmed Pasha. Giysiler hâlâ Osmanlı (arayüz işi).

## Aynı kusura iki ceza ve cevapsız ceza kalktı

- Bir teftiş tek dosya açar: iki gizli rüşvet birlikte bulunursa bir kayıt düşer, ikisi de tazmin edilir. Kayıt varken gelen teklif kartı ikinci kaydın görevi bitireceğini yazar.
- Sokağa dökülen gizli cemiyet açığa çıkmış sayılır, kartı gelir. Önce altı haftada bir −3 itibarla sürüyor, cevap verilemiyordu.
- Hükümdarın çağrısı ödenemezse eksik kadar itibar gider, eksik borca yazılır; aynı hafta yıllık pay da ödenmemişse ikinci kez itibar düşmez.
- Finansörün ikinci talebi birinciyi tekrar etmez (`Granted`): tüccar bütün işlerini, vakıf %10 ekmek sınırını, lonca kârın yarısını ister. Tam tanınan cemaat hakkı bir daha istenmez.

## Diğer dört şehirde bulunan hatalar

- Vali ekranı Venedik, Amsterdam, İsfahan ve Surat'ta istisna atıyordu, çünkü `Religion.Countries` yalnız Osmanlı'yı tanıyordu. Her ülkenin kendi dini eklendi (`katolik`, `reformist`, `sii`).
- Mülk davası kartı `court:` anahtarını yabancı sarayla paylaşıyordu; kart geldiğinde ekran istisnayla duruyordu (İzmir dahil). Anahtar artık `lawsuit:`, metni İngilizce.
- Kartların tamamı `Works.Say`'den geçer; Venedik'te İstanbul, Amsterdam'da kadı yazmaz. `--walk-tour` artık `--city=venice` alır ve kart metnini basar.

## Diğer dört şehir

`CityWorks.Cities.cs`. Kurallar, fiyatlar ve hız aynıdır. Şehre göre değişenler:

- `Parts`: İzmir'in altı zümresinden her birinin rolünü üstlenen yerel zümre.
- `Say`: İzmir için yazılmış cümleyi şehrin sözcükleriyle verir. Yeni oyuncu metni eklenirse buradan geçmeli.
- İsfahan'da balıkçı teknesi yok.
- Hükümdarın çağrısı: her yılbaşı 2.000 akçe, her yıl 400 akçe artar. Ödenemezse itibar −12. İzmir'de yok, orada İstanbul kotası var.
- 60'ın üstündeki itibarın %15'i her yılbaşı silinir. Bir yıl hiç iş verilmez ve bir mal %95'in altında kalırsa itibar −6.

Tüccar evleri bu şehirlerde kapalıdır, çünkü komşu şehirleri yok.

## Bursa, Selanik, Kahire

Üçü de İzmir'in altı zümresiyle oynanır; toprağı, komşuları ve devlet işi kendisinindir. Tablolar: `CityWorks.Cities.cs` (Styles), `ForeignMarkets.Pacts.cs` (Reach), `ForeignMarkets.Towns.cs`, `Ground.cs`, `Dues.cs`, `CityProfiles.Ottoman.cs`.

| | Bursa | Selanik | Kahire |
|---|---|---|---|
| Yetişmeyen | Deniz işleri, pamuk, tütün, kenevir, palamut | İncir, palamut, kökboya, kenevir | Kereste, bağ, kökboya, kenevir, palamut |
| Bol olan | İpek atölyesi, kereste, taş | Buğday, koyun, aba | Buğday, arpa, pamuk ipliği |
| Yeni ortaklar | Venedik, Marsilya, Kırım | Kırım | Toros iskeleleri (kereste), Sennar (altın, fildişi) |
| Rakipler | Halep, Sakız, Tokat | Ragusa, Tekirdağ, Eğriboz | Halep, Cidde, Trablus |
| Saraya | Para çağrısı | Tahıl kotası | Altı kat para çağrısı (Mısır irsaliyesi) |
| Zemin | Dağ dereleri, hasat | Vardar ağzı, ticaret | Nil bentleri, hasat |
| Kendi parası | İpek terazisi | Yeniçeri çuhası | Yemen kahvesi |
| Devlet işi | Kalenderoğlu, 1607 | Haham Kovo, 1636 | Tulba ve asker isyanı, 1607 |

- Tarih: Kalenderoğlu'nun Aralık 1607'de Bursa'ya girmesi, hisarın dayanması ve Emir Sultan'ın yanması ile Kul Kıran Mehmed Paşa'nın valiliği (1607–1611) kaynakta doğrulandı. Kovo'nun 1637'de asılması ve Tanta yemini (1609) genel bilgidir, ayrıca doğrulanmadı. Bütün sayılar oyun varsayımıdır.
- Kırım İran'ın düşmanıdır: Bursa'da tahıl dostluğu ipek dostluğunu yıpratır.
- `FloorBread`: en düşük ücret yasası varken ekmek tavanı %12 yükselir. Yoksa fırınlar zararına çalışıp kapanıyor, ekmek yıllarca %20'de kalıyordu. Bütün şehirlerde geçerli.
- `EventChains.WorksScale`: devlet işlerinin bedeli inşaat oyununda on kattır (400 yerine 4.000 akçe). Kart bedeli ve itibar etkisini artık koddan yazar.
- `CityStyle.Call`: saray çağrısının katı. Kahire'nin ilk yıl öşürü 100.000 akçeyi geçtiği için 6.

## Londra ve İstanbul

| | Londra | İstanbul |
|---|---|---|
| Yetişmeyen | Kereste, taş, bağ, pamuk, kökboya, incir, palamut | Pamuk, kökboya, kenevir, tütün, incir, palamut, kereste |
| Bol olan | Koyun, tabakhane, halat | Balık, tabakhane, tersane |
| Yeni ortaklar | Baltık (kereste, taş), Tyne (kömür, tuz, demir) | Tuna (buğday, kereste, tuz), Kırım |
| Rakipler | Bristol, Anvers, Hamburg | Halep, Trabzon, Sakız |
| Saraya | Para çağrısı | Üç kat para çağrısı, artı fırın denetimi |
| Zemin | Thames'in yatağı, ticaret | Kırkçeşme suları, bütün üretim |
| Kendi parası | Şehrin ölçü resmi | Un kapanı |
| Devlet işi | Essex Kontu, 1601 | At Meydanı'nda sipahiler, 1603 |

- Başkent kuralı (`CityStyle.Capital`, `StepOvens`): 13 haftada bir padişah tebdil gezer. Ekmek %60'ın altındaysa itibar −2, yeniçeri −4, köylü −2 (26 hafta); %95 ve üstündeyse itibar +1, yeniçeri +2. Ekmek düşükken defterde kaç hafta kaldığı yazar. Eşik önce %70, ceza 4 idi; ekmek tavanı vaat edilen bir oyunda vali 1608'de azledildiği için yumuşatıldı.
- `Lexicon` içindeki geçici Londra tablosu kalktı.
- Tarih: Essex'in 8 Şubat 1601 yürüyüşü ve halkın katılmaması, 25 Şubat'taki idamı, Newcastle hostmenlerinin 1600 beratı, belediyenin kömür ve tahıl ölçme hakkı ile Thames bekçiliği, İstanbul'un tahılının Karadeniz, Tuna ve Trakya'dan gelip kapanda fırıncılara dağıtılması kaynakta görüldü. 1603 sipahi olayı genel bilgidir, ayrıca doğrulanmadı. Sayılar oyun varsayımıdır.
- İstanbul'un rakip limanı (`RivalPort`) yok.

## Lizbon ve kart hikâyeleri

- Lizbon'da yetişmeyen: kereste, pamuk, kökboya, palamut, kenevir, tütün, incir, üzüm, melas. Bol olan: tuz, zeytinyağı, tersane. Yeni ortak Brezilya (`brazil`: şeker, boya, deri, tütün, kereste; 12 hafta yol) ve Baltık. Rakipler Sevilla, Setúbal, Porto. İaşeyi genel vali ister. Zemin: Alfama kaynakları. Kendi parası: şeker sandıkları (damga, ağır tartı, mültezim). Devlet işi: 1601'de Venedik'te çıkan sahte Kral Sebastião.
- `Cases.cs` (`s.Cases`): rüşvet 8, söylenti 10, dava 8, cemaat 8, casus 6 hikâye. Her kartın yalnız ona ait bir yolu var: `case <yuva> --choice own`. Hikâye üretime ya da ticarete dokunur (`case:{id}`, `way:{id}`), deste bitmeden tekrar etmez, kendi zarını kullanır. Eski komutlar aynen çalışır.
- Söylentilere dört yeni konu eklendi (define, azil, kuyu, tercüman); en az anlatılan önce gelir.
- `Aftermath` artık 21 devam olayı: Brezilya ya da Gine kapısı açıksa köle gemisi kartı gelir, karar geri alınmaz.
- Pamuk ticareti olmayan şehirde Hollanda iskelesi antlaşması oyunu çökertiyordu (Londra). Düzeltildi.
- Günlükte Türkçe kalmış elliye yakın satır `Notices.cs` içinde çevrildi. `Lexicon` içindeki geçici Lizbon tablosu kalktı.
- Tarih kaynakları görev sırasında tarandı; oranlar, ücretler ve süreler oyun varsayımıdır.

## Sevilla

- Yetişmeyen: kereste, taş, pamuk, kökboya, palamut, kenevir, tütün, melas; tersane yok. Bol olan: zeytinyağı, sabun, ipek. Yeni ortaklar `new_spain` (22 hafta), `tierra_firme` (24 hafta) ve Baltık. Rakipler Cádiz, Lizbon, Málaga. Zemin: Guadalquivir'in sığlıkları (ticaret). Kendi parası: filonun kayıt dışı gümüşü. Devlet işi: 1603 bakır para buyruğu (`resello`).
- Tarih: 18 Eylül 1603 buyruğu (bakır para darphanede damgalanıp iki katı değerle geçti, süre 30 gün) ve nehrin sığlıkları, batıkları, Triana tuğlacılarının kıyıyı aşındırması kaynakta görüldü. Tersane yokluğu, gümüş kartı ve bütün sayılar oyun varsayımıdır.
- Kendi ülkesi artık şehre yurt dışında rakip olmaz (Lizbon'a karşı Portekiz, Sevilla'ya karşı İspanya).
- `hold` devam olayı Tierra Firme için de gelir. `Lexicon` içindeki geçici Sevilla tablosu kalktı.

## Boş hazine

- `Straits.cs` (`s.Straits`): hazine 1.000 akçenin, borç 5.000 akçenin yanlış tarafında sekiz hafta kalırsa alacaklılar kart olarak gelir. Hasada altı hafta kalmışsa beklerler. Cevaptan sonra bir yıl gelmezler. Komut `straits --choice <yol>`.

| Yol | Ne getirir | Ne götürür |
|---|---|---|
| half | Kamu ücretleri bir yıl %40 az | Ticaret bir yıl %5 az, köylü ve yeniçeri küser |
| settle | Borcun yarısı silinir, üç yılda bir | İtibar −4, her ülke −6, bütün zümreler küser, en çok tüccar |
| offices | 14.000 akçe, bir kez | Atölyeler kalıcı −%3 |
| plate | 11.000 akçe, bir kez | İtibar −2, ulema −8 |
| commons | 24.000 akçe, bir kez | Hasat kalıcı −%5, köylü −7 |
| crown | Bütün borç ödenir, bir kez | Yıllık çağrı kalıcı %30 fazla, itibar −6 |

- Tutarlar nüfusla ölçeklenir. Kartta ilk dört açık yol görünür. Cevapsızlık itibar −2. İzmir ve Selanik'te çağrı olmadığı için `crown` yoktur; kamu yapısı olmayan şehirde `half` yoktur.

## Tüccar evleri

`src/Sim/Integration/MerchantHouses.cs` (`s.Houses`). Yeni İzmir oyununda `construction_start` ardından `houses_start` ile açılır; arayüz bunu kendisi çağırır. Yalnız testlerin kurduğu ECO-46..65 parçalarını oyunda çalıştırır.

| Kendiliğinden | Oyuncunun kararı (`houses <iş> --choice`) |
|---|---|
| İş döngüsü, usta göçü ve kumaş kalitesi | `masters <şehir>`: 600 akçe, bir yıl usta çeker |
| Tarla nöbeti; şimdiki verim nöbetli ekim sayılır | `fields <şehir>:rotation/continuous/fallow` |
| Yol ve liman aşınması, onarım parası | `upkeep izmir/<şehir>:pay/defer` |
| Stokçuluk ve vadeli satış | `release <şehir>`: ambarları açtırır, fiyat %15 yüksekse |
| Yılda bir batı seferi, %15 batma payı | `insurance on/off` |
| Mevduat, borç, sarraf paniği | `bank`: kalıcı izin |
| Şirket kârı ve paylaşımı | `company`: kalıcı berat, ticaret +%6 |
| Ev başına 28 yılda bir miras | `heirs tax/waive`: karar kartı `works-heirs`, cevapsızlık vergisiz sayılır |
| Kira, lüks alım, liman seçimi, harp senedi, akçe ayarı | `tender open/merchant`: ustalara yarım yıllık malzeme |

Kararların hepsi `Affairs.cs` içinde `houses:*` kayıtlarıdır ve "Affairs" sayfasında görünür.

`TransitMarket` artık ülke sayfasında kapalı yolda kalan malın aktarma tekliflerini verir. `CreditChain` bağlanmadı: yalnız iki borcun aynı anda battığı durumu hesaplayan bir deneme aracıdır, oyuncu kararı değildir.

## Ekranlar

- `UI/BuildScreen.cs`: "Build" veya B tuşu. `UI/AbroadScreen.cs`: "Abroad" veya T tuşu; ülkeler, uzak kıyılar (`UI/RouteMap.cs` ile) ve mal ağı. `Main.Build.cs`: yeni oyun akışı ve defter satırları.
- `UI/CouncilScreen.cs`: "Council" veya C tuşu; halk, yasalar, bilgi, büyük eserler (`CouncilScreen.Great.cs`, çizimler kodla), tehlikeler (`CouncilScreen.Dangers.cs`). `UI/EchoChips.cs`: zümre rozetleri. İnşaat ekranında malzeme şeridi ve "How they work" sekmesi.
- Diğer kararlar (`works-claim`, `works-path`, `works-year`, `abroad-dispute`) genel karar kartını kullanır ve oyunu bir kez durdurur.
- Görüntüler: `--ui-tour=<klasör> --works-only`.

## Zümreden borç

- `EstateLoans.cs` (`s.Loans`), komut `lender <zümre> --choice shop|word|pay|due:<cevap>`. Council sayfasında `Lenders` sekmesi (28. hafta, hazine 3.000 altına inerse daha erken). En çok iki açık borç, bir zümreden bir tane. Memnuniyeti 35 altındaki zümre vermez. Tutar nüfus ve memnuniyetle ölçeklenir.
- `shop`: şehrin kendi atölyelerinden en çok üçü rehin, tutar değerlerinin 1,25 katıyla sınırlı. `word`: yalnız valinin sözü, tutar %60, faiz 8 puan fazla. Hazine makamını tutan zümre 5 puan ucuza verir. Vadesi 26 haftadan yakın borç `Reserve` içinde sayılır.

| Zümre | Tutar | Faiz | Hafta | Kalıcı imtiyaz |
|---|---|---|---|---|
| Tüccar | 18.000 | %22 | 78 | Kapı vergisiz, haftada 45 akçe |
| Lonca | 9.000 | %12 | 52 | Bir yeni iş kolu yeri eksik |
| Ulema | 12.000 | %15 | 104 | Kendi mahkemesi, yasalar %10 yavaş |
| Yeniçeri | 14.000 | %28 | 52 | Şehrin sofrası, haftada 55 akçe |
| Köylü | 6.000 | %6 | 40 | Hasattan ilk pay, hasat −%3 |
| Konsoloslar | 22.000 | %30 | 104 | Rıhtımda bayrak, ticaret −%5 |

- Vadede kart (`loan-due`, 6 hafta): öde; rehin atölyeleri ver (sahibi ve `Funder` değişir, kârı onlara gider, geri gelmez); imtiyaz ver (kalıcı, zümre +5, güç +250); imtiyaz zaten varsa makam ver (üç yıl geri alınamaz); bir yıl ertele (+%25, bir kez); kov (itibar −8, üç yıl küs, beş yıl kimse vermez). Cevapsız kalırsa sırayla para, atölye, imtiyaz alınır.
- Yeni sahip `estate_<rol>` kaydıdır; tüccar ve ulema mevcut `merchant` ve `vakif` sahibini kullanır.

## Kabine

- `Ministries.cs` (`s.Ministries`), komut `ministry <makam> --choice <zümre>|own|empty`. Council sayfasında `Cabinet` sekmesi (46. hafta veya ilk atamada). Beş makam: hazine `defterdar`, gümrük `emin`, işler `muhtesib`, mahkeme `naib`, muhafız `subasi`. Kişiler `Offices.Holders` içindedir (`zumre` türü); eski `office` komutu üç makamda çalışmaya devam eder.
- Her zümrenin her makamda −2 ile +2 arası becerisi vardır: haftada 30 akçe, ticaret %1,5, ekip %5, yasa %5, akın zararı %7 (adım başına). Makam alan zümre +3 (en çok iki makam sayılır) ve makam başına 150 güç kazanır, karşısındaki −2. Makamı elinden alınan iki yıl −6.

| Düzen | Koşul | Sonuç | Kendi olayı |
|---|---|---|---|
| Paylaşılan | En az 4 makam, 3 zümre, kimsede 3 makam yok | Herkes +2, yasalar %10 yavaş | İki zümre kavga eder, birini haklı bul ya da iş 13 hafta yavaşlasın |
| Tekel | Bir zümrede 3 veya daha çok | İyi becerileri 1,5 kat, yasalar %10 hızlı, yapılar %5 pahalı, ötekiler −4 (beşi de onlarda ise −7), 400 güç | Fazlasını ister: makam, para, imtiyaz, ret ya da tekeli kır |
| Kendi adamları | En az 4 liyakatli | Yasalar %10 hızlı, bütün zümreler −3 | İstanbul'a mektup: iki makam ver, ziyafet ya da itibar −4 |

- Tekel 156 hafta sürerse makamlar âdetle onların olur (`Rooted`): tek tek geri alınamaz, kırmak itibar −8 ve üç yıl −24 (önce −4 ve −15). Yarım yıl önceden haber verilir. İlk olay 30 hafta sonra, sonrakiler 78 hafta arayla.
- Tarih: zümrelere makam satma ve borca karşı gelir devri dönemde yaygındı; beş makamlı ortak kabine ve bütün sayılar oyun varsayımıdır.

## Çağlar

- `Ages.cs` (`s.Ages`), komut `age <çağ> --choice <tutum>|hold|ease`. İlk çağ altıncı yılda başlar, dört yıl sürer, arada 78–156 hafta boşluk kalır. Sıra kendi zarıyla (`Dice`) çekilir; dokuzu da görülmeden biri tekrarlanmaz.
- Başta kart: üç tutumdan biri (çarpan, haftalık para, itibar, zümrelerde çağ boyunca süren iz). İki yıl sonra bir kez: aynen kal, zararı para ile yarıya indir (9.000 akçe, nüfusla ölçekli) ya da tutumu değiştir (itibar −1). Cevapsız kalırsa en ucuz tutum.
- Sonda hedef ölçülür: tutarsa itibar +3 ve kalıcı iyi miras, tutmazsa −2 ve kalıcı kötü miras (%3–6). Hedef ve kalan süre ana ekranın defterinde.

| Çağ | Zarar | Hedef |
|---|---|---|
| `cold` yazsız yıllar | Hasat −%12 | Dört yılda ihtiyacın ortalama %90'ı |
| `silver` değersiz para | Yapılar +%12 | 12 yeni yapı |
| `war` uzun savaş | Ticaret −%8 | İtibar 65 |
| `smoke` tütün ve kahve | Yasalar −%12 | Hazinede 40.000 akçe |
| `corsairs` korsanlar | Ticaret −%5, akın +%35 | Üçüncü basamak kıyı muhafızı |
| `fever` veba yılları | Atölye −%6, veba +%25 | Nüfus +%2 |
| `looms` köy tezgâhları | Atölye −%5 | Lonca 55 |
| `zeal` vaizler | Yasalar −%10, ticaret −%3 | Hiçbir zümre 45 altında değil |
| `north` kuzeyin gemileri | Ticaret −%6 | İki ülkeyle ilişki 60 |

- Tarih: soğuk yıllar, fiyat artışı, 1618–1648 savaşları, tütün ve kahve, Mağrip korsanları, veba, köy dokumacılığı, Kadızadeliler ve kuzey gemileri dönemin olgularıdır. Sıra, süre ve bütün sayılar oyun varsayımıdır.

## Okullar (araştırmanın ikinci basamağı)

- `Masteries.cs` (`s.Masters`), komut `mastery <okul>` (kur ya da sürdür), `mastery <okul> --choice shrink` (bir basamak küçült), kart cevabı `mastery <kart> --choice <cevap>`. Arayüz `CouncilScreen.Schools.cs`, Knowledge sekmesinde her alanın altında.
- Bir alandaki bütün araştırmalar bitince o alanda iki okuldan biri kurulur; kurulmayan sonsuza dek kapanır. Üç basamak, 260, 420 ve 640 puan. Kartla seçilen okul öteki araştırmalar bitince başlar, sayfadan emredilirse hemen. Her basamak itibar +2.
- Basamak başına haftada 6–10 akçe gider. Üçüncü basamakta okul ünlenir ve giderinin sekiz katını kazandırır. Ustaya söz verilen zam hep ödenir. Okullar zümrelerde +1/−1 kalıcı iz bırakır.

| Alan | Okul | Basamak başına | Karşısındaki | Basamak başına |
|---|---|---|---|---|
| Toprak | `deep` | Hasat +%1,5 | `gardens` | Ticaret +%2,5, hasat −%1 |
| Zanaat | `piece` | Atölye +%1,5, ticaret +%1 | `hundred` | Atölye +%3 |
| Deniz | `pilots` | Ticaret +%2,5 | `watch` | Akın zararı −%10, yasalar +%1 |
| Şehir | `code` | Yasalar +%4 | `news` | Ekipler +%3, ticaret +%1 |

- Sekiz hikâye (`offer`, `pupils`, `secret`, `heresy`, `quarrel`, `proof`, `war`, `statue`): 70–130 haftada bir, kendi zarıyla. Cevapsız kalırsa para istemeyen son seçenek uygulanır.
- `FiscalObligations.CloseYear`: inşaat oyununda yıllık pay için hazinede ne varsa gönderilir, itibar cezası (en çok 15) eksik kalan paya göredir. Önceden bir akçe eksik olsa hiçbir şey ödenmiyordu. `CallYears`: saraydan gelen yıllık istek yirmi yıldan sonra yarı hızla artar.

## Görev süreleri ve şehir zorluğu

- `Terms.cs` (`s.Terms`), komut `term --choice <istek|hold|coin|press>`. İlk üç yıl kimse bir şey istemez. Sonraki her üç yıllık değerlendirmede kart gelir: üç istekten biri seçilir, üçüncüsü iddialıdır (%20 fazla). 8 hafta cevapsız kalırsa ilki geçerlidir.
- On istek: `purse` para (sözü tutulsa da tutulmasa da gider: tutulursa istenen, tutulmazsa hazinenin yarısı), `works` bina, `people` nüfus, `friends` dost ülke, `order` en küskün zümre, `food` ortalama ihtiyaç, `guard` tehlike hazırlığı, `name` itibar, `learning` araştırma ya da okul, `great` büyük eser aşaması. Miktar şehrin o günkü hâline, geçen döneme ve kaçıncı dönem olduğuna göre hesaplanır; yapılamayacak ya da zaten yapılmış istek sunulmaz.
- Tutulmayan söz itibar −5 ve bir sabır götürür; sabır bitince görev biter. Tutulan söz itibar +3, iddialı olan +7. İddialı söz ya da arka arkaya üç söz bir sabır geri verir.
- Çok kolay ve kolay şehirlerde kıl payı kaçan söz (`Terms.Nearly`) sabır götürmez: para, yemek, düzen ve itibarda %97, nüfusta istenen artışın onda dokuzu, sekiz ve daha çok binada bir eksik. Bedeli itibar −2 ve bozulan sıradır.
- Dönemin yarısında müfettiş gelir: bekle, rüşvet ver (`coin`, istek %20 küçülür, itibar −3), şehri zorla (`press`, istek %13 küçülür, dönem sonuna dek her zümre −6). Bitime 26 hafta kala geride kalan söz için haber düşer. Defterde söz, ilerleme, kalan hafta ve sabır yazar.
- `Terms.Cities`: her şehrin zorluğu (1 çok kolay, 5 çok zor) ve nedeni. Zorluk `CityStyle` kaynak listelerinden ve ölçümden elle verildi; istek çarpanı `Asked`, sabır `Trust`. İkisi de oyun varsayımıdır.
- Yıllık payın ödenmeyen kısmının itibar cezası inşaat oyununda zorluğa göre 6, 10, 13, 13, 15 (`Terms.Debt`); öteki kipte hâlâ 15.
- Şehir seçimi (2026-12-24, kullanıcının onayladığı tasarım): önce ülke, sonra şehri, sonra bilgi kartı; haritada işaret yok. `StartMap.cs` ülkeyi çizer ve yakınlaşır, `CharacterScreen.Cities.cs` alttaki şehir kartlarını (`CityCard`) ve büyük kartı (`ShowCity`) kurar. Kartta zorluk, neden, nüfus, hazine, topluluklar, zümrelerin gücü ve havası (`EstateBalance.Opening`), ünlü mallar ve dışarıdan alınması gerekenler (`CityWorks.Styles` içindeki `Rich` ve `Lacks`) vardır. ×, Esc ya da boş yer önce kartı, sonra ülkeyi kapatır. Hızlı resim: `--ui-tour=<klasör> --cities-only`.
- Harita: `tools/maps/bake_start.py` `start.jpg` (siyasetsiz doğal yüzey) ve `start_realms.png` (ülke numarası, sınıra ve kıyıya uzaklık) dosyalarını pişirir; renk, sınır ve parlama `start.gdshader` içindedir. Ülke, şehrin koordinatının altındaki numaradan bulunur, elle liste yoktur. Harita 29° batıdan 167° doğuya uzanır; Meksika için batıya genişletilmesi gerekir.
- `EstateBalance.cs`: her şehirde zümrelerin açılış gücü (yüzde) ve havası (puan). Güç dağılımı kalıcıdır, hava 208 haftada söner. Önceden bütün Osmanlı şehirleri neredeyse aynıydı. Sayılar oyun varsayımıdır. Yalnız siyaset açıkken çalışır.
- Yeni başlangıç şehri altı yere eklenir: `Lexicon.Cities`, `RouteMap.Homes` (enlem ve boylam), `Terms.Cities` (zorluk ve neden, yoksa orta sayılır), `EstateBalance` (güçlerin toplamı 100), `game/Art/UI/Cities/<kimlik>.jpg` (688x216) ve `game/Art/UI/Cities/Large/<kimlik>.jpg` (1600x908, `.import` dosyasında mipmap açık, yoksa dar resim kullanılır). Resimler oyunun kendi şehir sahnelerindendir.

## Yurt dışında ortaklık

- `ForeignMarkets.Holdings.cs` (`s.Abroad.Holdings`). 10. yıldan sonra, ilişkisi en az 55 olan açık bir ülkede tek bir maden, tarla ya da atölyeden pay alınır; ülke başına bir, toplam en çok dört. Fiyat on yıllık getirisidir, her yeni pay %25 pahalıdır. Pay olağan stokun dörtte biridir; değersiz malda yarıya kadar çıkar, çok değerlide küçülür (yıllık getiri 5.000–16.000 akçe arasında tutulur).
- Mal her satışta kuyruktan önce ayrılır. `bring` eve getirir, `vend` orada satar (taban fiyatın %60'ı). `quit` satar, paranın %60'ı döner. Komut `abroad <ülke> --choice hold:<mal> | bring:share | vend:share | quit:share | calm:share | brave:share | tale:<öykü>:<cevap>`.
- Ülke yabancı sahibi sevmez: ilişki yılda 1 düşer. İlişki 35'in altına inerse 26 hafta sonra pay karşılıksız alınır; kart önceden sorar (hediye, satış, bekleme). Savaşta ve ambargoda yalnız mal gelmez.
- 12 mektup (`Stories`): 30–60 haftada bir gelir, hepsi anlatılmadan biri tekrar etmez, 8 hafta cevapsız kalırsa bedelsiz olan son cevap geçerlidir. Bedel payın fiyatıyla büyür, getiri değişiklikleri kalıcıdır, her cevap zümrelere işler (`Echo` "tale").
- Zümreler: tüccar her paydan hoşlanır; orada satılan mal köylüyü, şehrin de yaptığı mal loncayı küstürür, eksik hammadde ve gıda memnun eder.
- Brezilya, Yeni İspanya ve Tierra Firme'de pay alınmaz: oradaki değirmen ve madenlerde köleleştirilmiş insanlar çalıştırılıyordu.
- Ekran: Abroad, ülke sayfasında üçüncü sekme "Your share" (`AbroadScreen.Holdings.cs`). Resimleri `--ui-tour=/klasör --holdings-only` çeker. Koşullar, fiyatlar ve öyküler oyun varsayımıdır.

## Büyüyen şehir

`Integration/GrowingPains.cs` (`s.Pains`). 1640'tan sonra araştırmalar ve büyük eserler bitiyor, şehir 24.000 kişiye büyüyor ama hiçbir şey değişmiyordu. Artık on nüfus eşiğinde (7.000, 8.500, 10.000, 12.000, 14.000, 16.000, 18.000, 20.000, 22.000, 24.000) şehir bir şeye sığmaz: sokak, varoş, su, mezarlık, gece, ekmek, kimsesiz çocuk, mahkeme, odun, ikiye bölünme.

| Kural | Değer |
|---|---|
| Komut | `pain <id> --choice <çözüm>\|leave\|mend` |
| Bedel | Her sorunda iki çözüm; kişi başına bir kez ödenir, bazıları her hafta da ister. Seçim kalıcıdır. |
| Bırakmak | Bedava, ama kalıcı zarar; on yıl sonra iki katına çıkar. Sonradan düzeltmek ilk çözümün 1,5 katıdır (Affairs, Province). |
| Süre | İlk soru 4. yıldan sonra, cevap 10 hafta, iki soru arası en az 60 hafta |
| Devamı | Her çözümün yıllar sonra tek seferlik bir sonucu var (`Later`, 20 kart, `Aftermath` sorar) |
| Şehir hizmeti | 10.000 kişinin üstündeki her bin kişi haftada 150 akçe |

`Aftermath.LargestCity` 1,6'dan 5'e çıktı: geç kartların parası nüfusla büyümeye devam eder. Eşikler, bedeller ve etkiler oyun varsayımıdır.

`Trade/ForeignMarkets.Later.cs`: en çok tekrar eden iki desteye geç dönem kartları. 12 yabancı ülke tartışması (10. yıldan 35. yıla kadar açılır) ve 8 rakip şehir hamlesi (5. yıldan 20. yıla kadar). `Deal` son çıkanları deste eksi iki kadar tutar; bir kart ötekiler çıkmadan geri gelmez. Yeni kart yalnız tabloya bir satırdır.

## Surların dışı ve zengin şehrin harcamaları

Ölçüm: 10.000 kişilik şehir yılda 500.000 akçe kadar çeviriyor (öşür 200.000-430.000, lonca 160.000-240.000, kendi işlerinin kârı 180.000'e kadar), fiyatlar ise 1600'deki kasabaya göreydi. Hazinedeki 250.000 akçe aslında yarım yıllık ciro.

- `Integration/Outskirts.cs` (`s.Outskirts`, komut `outskirts "" --choice ask`, sonra `outskirts what --choice <mahalle>`, `outskirts <mahalle> --choice city|estate|levy|later`): 8.000, 11.000 ve 15.000 kişide surların dışında yer açılır. Altı mahalleden üçü, geri dönüşsüz: gemiler, bahçeler, atölyeler, askerler, okullar, yabancılar. Üç yıl sürer; para her hafta, kereste, taş ve demir avludan gider (malzeme yoksa yarı hız, para yoksa durur). Fiyat: 180.000 akçe × nüfus/8.000 (0,8-3) ile geçen yılın vergilerinin %45'inden büyük olanı.
- Yapan elinde tutar: şehir (tam fiyat, kira şehrin), zümre (yarı fiyat, kira onun, kalıcı güven ve rakibin küskünlüğü), angarya (%60 fiyat, daha hızlı, itibar −5 ve kalıcı köylü küskünlüğü). Her biri için `Aftermath`ta sonuç kartı: `Outskirts.Later`, 12 kart.
- Yıllık plan: 25. yıldan sonra sekiz plan daha; `PlanCost` 8.000 kişinin üstünde nüfusla büyür (en çok 3 kat).
- Hazine kapısı: `Coffers.Callers`, 10. yıldan 40. yıla kadar açılan 12 yeni gelen. Sıra `Lately` ile döner.
- Yurt dışı mektupları sekiz hikâyeden sonra yarı sıklıkta gelir.

## Şehrin kendi işleri (tekel kararı)

Ölçüm: tek zengin İzmir oyununun sebebi şehrin kendi atölyeleriydi. 1625'te şehrin dokuma tezgâhları, değirmenleri ve pamuk tarlaları yılda 870.000 akçe kâr getiriyordu; İstanbul bunun 650.000'ini yılbaşında alıyor, kasada yine 400.000 kalıyordu.

- `Integration/CrownShops.cs` (`s.Shops`, komut `shops <bina> --choice own|lease|fair|inspect|leave`): bir iş türü şehre bir yılda 60.000 akçeden fazla getirince eskiden o işle geçinenler kapıya gelir (atölyede loncalar, tarlada köylüler). Yılda en çok bir soru.
- `lease` geri dönüşsüz: yarım yıllık kâr peşin, sonra her yüzde 35. `fair` geri dönüşsüz: yüzde 55, itibar +3, alıcılar memnun. `own`: hepsi şehrin, ama arka kapıdan kaçak her yıl %7 artar (en çok %60); `inspect` yıllık kârın %8'i karşılığında kaçağı sıfırlar. Sekiz yılda bir yeniden sorulur. Cevapsız kalan soru `own` sayılır.
- Şehre ulaşmayan para oyundan çıkar, zümre kasasına yazılmaz.
- Aynı soru zengin hasadın öşrü için de gelir (`tithe`, yılda olağan payın 1,4 katından fazlaysa; bir İzmir oyununda yalnız pamuk öşrü 700.000 akçeydi). Olağan pay (kişi başına 45 akçe, en az 300.000) her durumda şehrindir, yalnız üstü bölünür. Kiralayan tüccarlardır, alıcı yerinde köylüler durur.
- Altı sonuç kartı: `CrownShops.Later`. İşler sayfasında "The city's own trades".

## Kâtibe bırakılan mektuplar

100 yıllık bir oyunda aynı türden kart çok geliyor (bir İzmir oyununda 110 yabancı saray, 72 söylenti, 42 dava). `Integration/Standing.cs` (`s.Standing`, komut `standing <tür> --choice <cevabın sırası>|leave|back|tale:<cevap>`):

- Göreve başladıktan beş yıl sonra sekiz tür (`Letters`) kartın altında "Always answer like this" çıkar; seçilen cevap bundan sonra her seferinde kâtip tarafından verilir. Saray kavgası yalnız "Take no side" olarak bırakılabilir ve bir daha masaya gelmez.
- Bedel: her emir haftada 25 akçe × nüfus/4.000 (en çok 4 kat) ve her zümrede kalıcı −1. Üç ile beş yılda bir kâtibin bir işi ortaya çıkar: kov (emir biter), iyi öde (altı yıl dürüst), göz yum. Cevapsız kalırsa göz yumulmuş sayılır.
- Emir Affairs sayfasından geri alınır. Kâtibin verdiği cevaplar `CommandLog`a yazılmaz, emirden türer.

Sözler (`Terms.Need`): `great` artık 1 (cesur 2), `guard` 4 (cesur 5) basamak ister; `people` en çok son üç yılın büyümesi + 0,6 puan ister (en az %1,5); `name` 86 itibarı (cesur 90) geçince artış değil koruma ister; `learning` önceki dönemin dörtte üçünü ister.

## Ölçüm

### Yeni mahalleler ve yeni fiyatlarla (2026-12-25)

Ölçümler ikinci ve üçüncü yer 13.000 ve 19.000 kişide açılırken yapıldı; sonra 11.000 ve 15.000'e indirildi, bu haliyle yeniden ölçülmedi.

40 yıl, dikkatli bot, 8 tohum: İzmir 8, Selanik 7, Lizbon 7, Kahire 6, İstanbul 6. Agra 16 tohumda 7 (önce 11). İzmir, Selanik, Lizbon, Kahire ve İstanbul fiyatın vergi payı eklenmeden önce ölçüldü.

100 yıl, 4 tohum: İzmir 3/4 (son hazine 193.000, 293.000 ve 814.000), Surat 2/4 (262.000 ve 280.000). Para yığılması bitmedi; tek bir İzmir oyunu 1625'ten sonra 400.000'in altına az indi. İlk kez görülen kart sayısı da çok değişmedi (beş yılda 8-14), ama aynı kartın dönüşü seyrekleşti: hazine kapısında 4 yerine 16 kişi, yıllık planda 6 yerine 14 seçenek.

### Şehrin kendi işleri ve öşür kararıyla (2026-12-25)

- 40 yıl, dikkatli bot, 8 tohum: İzmir 8 (öşrün olağan payı nüfusla büyümeden önce ölçüldü; 1640'ta en zengin kasa 258.000, önce 428.000). Manila 7 ve Malakka 4, yeni karardan önce; Malakka yeni karar ve doyurma hedefiyle 2. Agra 16 tohumda 9 (doyurma hedefi düzeltilmeden 6).
- 100 yıl, İzmir, 4 tohum, son haliyle: 3/4 oyun 1700'e ulaştı, son kasa 0, 31.000 ve 101.000. Beş yıllık bakışlarda en yüksek kasa 229.000. Olağan pay sabit 300.000 iken 1/4'tü: 15.000 kişilik şehir iflas ediyordu.
- "Halkı doyur" sözü sabit %84-89 istiyordu, Agra 11 sözün hiçbirini tutamadı. Hedef artık en çok son üç yılın ortalaması + 2,5 puan.

### Sözler ve kâtip (2026-12-25)

Dikkatli bot, 40 yıl, 16 tohum, son haliyle: Agra 13, İstanbul 7, Paris 7 görevde kaldı. Malakka 7 (sözler değişmeden önce). İzmir 8/8 ve 100 yılda 4/4 (kâtip dört tür mektubu üstlenmiş, son iki söz düzeltilmeden önce; son kasa 0-60.000).

Botla kart sayısı azalmaz, çünkü kâtibin verdiği cevap da sayılır.

### Yüz yılın tamamı (2026-12-25)

Dikkatli bot, 4 tohum, 1600–1700. Tohum az olduğu için 1700'e ulaşan sayısı kabadır.

| Şehir | Önce: 1700'e ulaşan, son hazine | Büyüyen şehir ve geç kartlarla |
|---|---|---|
| İzmir | 3/4, 386.000–485.000 | 4/4, 204.000–326.000 |
| Surat | ölçülmedi | 1/4, 247.000 (geç kartlar olmadan 3/4, 248.000–333.000) |
| İsfahan | ölçülmedi | 0/4, 1669–1693 (geç kartlar olmadan 1/4) |
| Kahire | ölçülmedi | geç kartlar olmadan 0/4, 1642–1675 |
| İstanbul, Londra, Amsterdam | 0/4, en geç 1678 | yeniden ölçülmedi |

1645'ten sonra beş yılda ilk kez görülen kart: Surat 10,5'ten 11,0'a, İsfahan 10,5'ten 11,7'ye. Yani geç dönem hâlâ büyük ölçüde tekrar; en çok gelen desteler ülke tartışması, pay mektupları, yıl hesabı, rakip şehir ve hazine. İzmir ve Surat'ta boşta para azaldı ama bitmedi.

40 yıllık sonuç (8 tohum, geç kartlardan önce): İzmir 8, Lizbon 8, Kahire 7, İstanbul 5, Agra 5.

Yurt dışı payı ve kıl payı kuralından sonra (2026-12-25, 40 yıl, dikkatli bot, boş parasıyla pay alır; tohum 1–8, orta zorlukta ayrıca 101–108):

| Zorluk | Şehirler (görevde kalan) | Toplam |
|---|---|---|
| Çok kolay | İzmir 8, Surat 8 | 16/16 |
| Kolay | İsfahan 8, Selanik 6 | 14/16 |
| Orta | Kahire 7+6, Lizbon 7+6, Agra 5+6, İstanbul 7+2 | 46/64 |
| Zor | Amsterdam 4, Venedik 4, Paris 3, Bursa 2, Osaka 1, Pekin 1 | 15/48 |
| Çok zor | Londra 2, Sevilla 1 | 3/16 |

Kıl payı kuralı bütün şehirlerde geçerliyken orta 29/32, çok zor 10/16 çıktı; bu yüzden yalnız kolay iki kademeye verildi. Zor ve çok zorda istek çarpanı 1,05 ve 1,08 oldu (önce 1,02 ve 1,05). 1640 hazinesi İzmir 0–278.000, Surat 77.000–306.000, İsfahan 49.000–190.000 akçe: pay almak zenginliği tek başına bitirmiyor, para yıl içinde dönüyor (İzmir'de yılda 230.000–625.000 akçe öşür, 220.000–290.000 akçe inşaat).

Önceki ölçüm, zümre dengesi değiştikten sonra (2026-12-24, 40 yıl, dikkatli bot, tohum 1–8; bu tabloda Paris ve Osaka orta, Agra kolay ayarla oynandı; ölçümden sonra ilk ikisi zora, Agra ortaya alındı):

| Zorluk | Şehirler (8 oyundan görevde kalan) | Toplam |
|---|---|---|
| Çok kolay | İzmir 7, Surat 7 | 14/16 |
| Kolay | Selanik 7, İsfahan 7 | 14/16 |
| Orta | Kahire 6, Lizbon 6, Agra 6, İstanbul 5 | 23/32 |
| Zor | Amsterdam 5, Pekin 4, Paris 3, Osaka 2, Venedik 1, Bursa 1 | 16/48 |
| Çok zor | Londra 1, Sevilla 0 | 1/16 |

Yeni tohumlar (101–108): Paris 4/8 ve Osaka 2/8 (zor ayarda), Pekin 1/8, Agra 4/8 (hâlâ kolay ayarda). İki ölçümün toplamı Agra 10/16, Paris 7/16, Pekin 5/16, Osaka 4/16. Agra orta ayarda yeniden oynandı: 1–8 ile 5/8, 101–108 ile 2/8. Hindistan şehirlerinde %62 Müslüman, %38 Hindu oranı oyun verisindendir, tarihî oran değildir.

Önceki ölçüm (zümre güçleri her şehirde neredeyse aynıyken, 16 tohum: ayar 1–8, doğrulama 101–108) dikkatli botla: Hiçbiri insan değil; oran insan için farklı olabilir.

| Zorluk | Şehirler | Ayar tohumları | Yeni tohumlar | Toplam |
|---|---|---|---|---|
| Çok kolay | İzmir, Surat | 15/16 | 15/16 | %94 |
| Kolay | Selanik, İsfahan | 14/16 | 15/16 | %91 |
| Orta | İstanbul, Kahire, Lizbon | 18/24 | 19/24 | %77 |
| Zor | Bursa, Venedik, Amsterdam | 10/24 | 8/24 | %38 |
| Çok zor | Londra, Sevilla | 4/16 | 2/16 | %19 |

Kararlarının yarısını düşünmeden veren bot (tohum 1–8): 11/16, 5/16, 10/24, 5/24, 3/16. Hep ilk seçeneği alan ve hiç hazırlanmayan bot: 96 oyunun 4'ü. 100 yılın tamamı ölçülmedi.

Okullar (2026-12-24, 30 yıl, tohum 1–8, dikkatli bot): Londra 8/8, Venedik 6/8 görevde. Aynı kurallarla okul kurmayan bot Venedik'te 8/8 kaldı, yani okullar dar bütçeli şehirde hâlâ yük; kesin sebep bulunamadı, ne tek başına çarpanlar (8/8) ne tek başına zümre izi (7/8) aynı kaybı veriyor. Bot dört okulu da körlemesine kuruyor ve hiç küçültmüyor. İzmir'in 1640 hazinesi okullarla 536.000 akçeden 290.000–307.000 akçeye indi (tek tohum, son ayardan önce). 14 yıl, 4 tohum: İzmir 4/4, Venedik 4/4, Lizbon 4/4, Sevilla 3/4 (bilinen 2. tohum lonca komplosu).

Çağlar (2026-12-24, 30 yıl, tohum 1–4, dikkatli bot): Londra 4/4, Venedik 3/4 görevde; biten 32 çağın 25'inde hedef tuttu. Venedik 1. tohum 1629'da itibarla azledildi: hazine 1625'te, büyük liman eserinden (111.000 akçe) sonra boşaldı. Çağsız 40 yıllık oyunda aynı tohum görevde kalıyordu, yani çağlar dar bütçeyi zorluyor. İzmir hâlâ fazla zengin (1640'ta 375.000–550.000 akçe). 40 yılda beş yılda bir görülen yeni kart 8'den 9–17'ye çıktı.

Zümre borcu ve kabine (2026-12-24, 14 yıl, dikkatli bot): hazine 4.000 altına inince her seferinde borç alan bot Lizbon 4/4, İzmir 4/4, Sevilla 2/2, İsfahan 2/2; paylaşılan kabine İzmir 4/4; makamları yeniçeriye veren bot İzmir 4/4 görevde. Bot borcu para ile hiç ödemedi, hep atölye, imtiyaz ya da makam verdi: Lizbon'da oyun başına 4–6 atölye gitti, 4 oyunun 2'sinde borç makama, makam tekele dönüştü ve itibar 35–38'e indi. Bu iki sistem kullanılmadığında eski ölçümler geçerlidir. Kendi adamlarıyla İzmir 2/2, Venedik 2/2 görevde. Diğer şehirler ölçülmedi.

Sevilla ve boş hazine krizi (2026-12-23, 14 yıl, dikkatli bot): Lizbon 8/8 (krizden önce 7/8), Sevilla 7/8 (2. tohum 1602'de lonca komplosu), diğer on şehir 4 tohumla 40/40 görevde. Kriz Lizbon'da 8 oyunun 7'sinde, oyun başına 1–4 kez; bot yarım maaşı ve borç silmeyi hiç seçmedi; 2026-12-24'te ikisi de zorla seçtirildi: Lizbon 8 tohum, yarım maaş 8/8 (itibar 45–90), borç silme 8/8 (itibar 63–90) görevde; diğer on şehrin 40 oyununda toplam 7 oyunda. Lizbon para bakımından en zor başlangıç. Boş vali Sevilla'da 1605'te azil.

Lizbon ve kart hikâyeleri (2026-12-23, 14 yıl, dikkatli bot): 11 şehirde 4 tohumla 44 oyunun 44'ü görevde. Son iki ekten sonra (yeni söylenti sırası, köle gemisi) yalnız Lizbon, İzmir ve Venedik 8 tohumla yeniden ölçüldü: Lizbon 7/8, İzmir 8/8, Venedik 8/8. Lizbon'un kaybı 3. tohum: 1606 ve 1607 hasadı yarıya indi, hazine bitti, genel valinin çağrısı üç yıl ödenemedi, 1612'de azil. Boş vali 1604–1606 arasında azil. 1614 hazinesi Lizbon 0–64.000 akçe.

Londra ve İstanbul (2026-12-23, 14 yıl, tohum 1–4, dört ayrı oyun biçimi): 32 oyunun 32'si görevde. 1614 hazinesi Londra 3.000–60.000, İstanbul 32.000–126.000 akçe; itibar Londra 40–78, İstanbul 69–97.

Sekiz şehir (2026-12-23, 14 yıl, tohum 1–4, ekmek ya da un %75'in altındayken yalnız gıda işi yaptıran dikkatli bot): 32 oyunun 32'si görevde. 1614 hazinesi, bin akçe: İzmir 36–70, Venedik 0–74, Amsterdam 39–127, İsfahan 33–78, Surat 83–128, Bursa 0–37, Selanik 7–87, Kahire 28–101. Gıdaya öncelik vermeyen bot Selanik'te 4 oyunun 3'ünde görevde kaldı: aba tezgâhları için koyun ağılı açıp halkı aç bıraktı. Bursa en küçük ve en yoksul başlangıçtır, iki oyunda 35.000 akçeyi aşan gecikmiş borç gördü.

Şehir paraları ve komplo uyarısıyla (2026-12-23, 14 yıl, tohum 1–4, dikkatli bot): bütün oyunlar görevde. 1614 hazinesi, bin akçe:

| Şehir | Kolay cevap | Para getiren | Üçüncü yol |
|---|---|---|---|
| İzmir | 56–97 | 66–110 | 42–134 |
| Venedik | 32–76 | 13–82 | 0–61 |
| İsfahan | 34–105 | 36–146 | 40–115 |
| Surat | 79–118 | 73–100 | 83–146 |
| Amsterdam | 25–80 | 8–130 | 0–101 |

Venedik'te sürekli borç alan bir oyun 53.000 akçe gecikmiş borç ve 41 itibarla bitti: tuza karşı borç gerçekten tehlikeli.

Önceki ölçüm (2026-12-23, zemin kurallarıyla, 14 yıl, 5 şehir, tohum 1–4): dikkatli bot 20 oyunun 19'unda görevde (İzmir 2. tohum 1606'da komployla düştü). 1614 hazinesi İzmir 61.000–136.000, Venedik 26.000–78.000, İsfahan 30.000–93.000, Surat 63.000–141.000, Amsterdam 0–78.000 akçe. Amsterdam'da iki tohum 84.000–113.000 akçe borçla bitiyordu. Dikkatsiz bot, İzmir: 6 oyunun 2'si ayakta, ikisi ikinci rüşvet kaydından, ikisi tutulmayan söz ve bozulan antlaşmalardan düşüyor.

Bu sürümde, vali kurulmuş oyunlarla, 14 yıl (aşağıdaki eski ölçümler vali kurulmadan yapıldı, yani aile, makam, rüşvet, komplo, söylenti gibi 15 sistem o oyunlarda hiç çalışmadı; zorluk için yalnız bu bölüm geçerlidir):

- Sonucu önceden tartan dikkatli bot (antlaşma, büyük eser, tehlike hazırlığı, ehil memurlar): İzmir 4/4, Amsterdam, İsfahan, Surat 2/2, Venedik 1/2 görevde. İtibar 83–100: bu bot insandan iyi oynar.
- Hep ilk seçeneği alan, hazırlanmayan, sadık adam atayan bot: 10 oyunun 7'si görevde, itibar 42–80.
- Boş vali: İzmir, Venedik, Surat, 6 oyunun 6'sı 1602–1606 arasında azil.
- Hazine kurallarıyla: dikkatli bot 12/12 görevde, 1614 hazinesi İzmir 67.000–157.000 (önce 67.000–368.000), Venedik ve Amsterdam 32.000–72.000, İsfahan ve Surat 155.000–202.000 akçe; son iki şehir hâlâ zengin. Büyük eser ve vakıf yapmayan biriktirici İzmir'de 3/4 görevde, bir oyunda 256.000 akçe. Dikkatsiz bot 7/10 (artış sınırı %40 iken ölçüldü). Kartlar 14 yılda 130–157.
- Toplam kart: İzmir 14 yılda 200–228, önceki sürümde 187–242.

Valisiz eski ölçümler:

- Boş vali, İzmir, tohum 1–4: 1604–1608 arasında azil.
- Hediye veren, dışarıdan alan bot, 15 yıl, İzmir, tohum 1–4: hepsi görevde, itibar 56–82, hazine 5.000–324.000 akçe.
- Aynı bot, 14 yıl: Venedik ve Amsterdam 4/4, İsfahan ve Surat 3/3 görevde.
- Bütün köktenci yasaları geçiren bot, İzmir: 4 oyunun 3'ü ayakta.

- Antlaşma yapan ve rakiplere sürekli baskı kuran bot, 14 yıl, İzmir, Venedik, Amsterdam, tohum 1–4: 12 oyunun 12'si görevde, itibar 31–91. Tasfiye sınırı ikiye bu ölçümden sonra indirildi.

- Büyük eser yapan aynı bot, 14 yıl: İzmir 4/4, Venedik ve Amsterdam 3/3 görevde. İzmir hazinesi 57.000–96.000 akçe (eserler olmadan önceki turda 105.000–383.000), itibar 27–80. Zayıf itibarla üçüncü esere başlayan İzmir oyunu 1615'te görevden alındı.
- Tehlikelerle, 14 yıl: hazırlanan bot İzmir 3/4, Venedik ve İsfahan 2/2; hazırlanmayan İzmir 3/4, Venedik 1. tohumda hazine 0 ve itibar 20, hazırlanan aynı tohumda 58.000 akçe ve itibar 89. İzmir 1. tohum iki durumda da 1612'de azledildi; bu tohum tehlikelerden önce de sınırdaydı (itibar 27). Boş vali 1604–1606 arasında azil.

## Eksik gemiler, Timbuktu ve geç yüzyıl (2026-12-25)

- **Gemiler:** Malakka ve Manila'nın hiç gemisi yoktu; Lizbon, Sevilla, Londra, Paris ve Osaka'nın da bazı deniz yolları boştu. Gemisiz yol mal taşımaz, gümrük de getirmez. `tools/make_cities.py` artık gemisi olmayan her kendi deniz yoluna bir tüccar gemisi koyar (`StartCityTests.EverySeaLaneHasAShip`). Eski kayıtlar için yedi parmak izi `SaveGame.BeforeEstateAnswers` içinde.
- **Timbuktu:** şehir metni tahılın ırmaktan geldiğini söylüyor, oysa buğday tarlası kurulabiliyordu. Artık kurulamaz. Zorluk yazısı Hard yerine Medium.
- **Zorluk yazıları:** Malakka Hard yerine Medium, Lizbon Medium yerine Easy.
- **Geç yüzyıl:** `Integration/Century.cs`, 1640–1690 arasında yılına bağlı 24 kart; `Aftermath` sorar. Kar yağmayan şehirlere kış ve kurt kartı, Timbuktu'ya orman kartı, Paris'e 1685 dokumacıları gelmez. Olaylar ve sayılar oyun varsayımıdır; 1664 ve 1680 kuyrukluyıldızları ile 1685 göçü tarihîdir.

Dikkatli bot, 40 yıl, görevde kalan (yazı değişmeden önce): Lizbon 14/16, Malakka 11/16, Manila 7/8, Timbuktu 6/8, Osaka 4/8, Londra 2/8, Sevilla 2/8, Paris 8/32. Paris eski gemi verisiyle aynı 32 tohumda 10/32; fark ölçülemeyecek kadar küçük. İlk 16 tohum 2 ve 7 vermişti: 16 oyunluk ölçüm tek başına yetmiyor.
100 yıl, İzmir, kâtiple: 4/4 oyun 1700'e ulaştı, son kasa 21.000–179.000 akçe. 1645'ten sonra beş yılda 9–21 yeni kart (önce 8–14).

## Verilen sözler ve yüz yıl (2026-12-28)

Orta ve zor şehirlerde bot 1700'e hiç ulaşmıyordu; nüfus ve itibar sözlerinin %55-60'ı, çoğu kıl payı, bozuluyordu. `Terms.cs`:

- Nüfus sözü artık son üç yılın hızının %90'ını ister (`GrowthHeld`, en az %1). Önce her seferinde öncekinden daha hızlı büyüme isteniyordu.
- İtibar 70'in üstündeyken 8 yerine 4 puan artış istenir; yıllarla yükselen taban 5 puan indi.
- Orta ve zor şehirlerde dördüncü dönemden sonra (`KnownAfter`) kıl payı kaçan söz sabır götürmez, ama üst üste iki kez değil (`Spared`). Kart bunu önceden söyler.
- Çok zor şehirler (Londra, Sevilla) eski sert kurallarda kaldı (`NeverFrom`); yeni kurallarla 18/32'ye çıkmışlardı.
- Osaka Hard yerine Medium.

40 yıl, dikkatli bot: Agra 7/8, İstanbul 6/8, Malakka 5/8, Osaka 13/16 (Hard iken), Mexico City 4/8, Paris 2/8, Londra ve Sevilla birlikte 11/32.

100 yıl, kâtiple, 4 tohum: önce Agra, İstanbul, Osaka 0/4 (son yıllar 1630-1663), Lizbon 2/4. Sonra Osaka 1/4 (biri daha 1693), Agra en geç 1677, İstanbul 1663, Paris 1654. Kalan kayıpların çoğu boş kasa ve düşen itibar.

## Hasada kadar kasa ve itibar defteri (2027-01-01)

Oyuncu neden kaybettiğini göremiyordu. Yan liste öşrün yılda bir geldiğini saymadan her hafta "hazine eriyor" diyor, kasanın gerçekten hasada yetmediğini ise hiçbir yer söylemiyordu. İtibarı 100'den fazla yer değiştiriyor, nedeni hiçbir ekranda yazmıyordu.

- **Kasa (`Integration/ChestOutlook.cs`, `game/Scripts/Main.Outlook.cs`):** Hazine sayfasında "Until the harvest": her haftalık gider ve gelir, hasada kalan ya da eksik para, geçen yılın özeti. Eksik varsa giderleri kısan düğmeler ve borç kapısı. Yan listedeki uyarı yalnız para hasada yetmiyorsa çıkar. `CityWorks.WeeklyNeed` artık kâtip ve yasa giderlerini de sayar, yani bütün sistemler aynı hesabı kullanır.
- **Yarım ücret:** en büyük gider şehrin kendi adamlarının ücretidir (yılda 60.000–130.000 akçe). `straits half` emri artık kasa hasada yetmiyorsa kriz kartını beklemeden de verilebilir: bir yıl %60 ücret, ticaret %5 düşük, zümreler kartta olduğu gibi tepki verir. Ardından bir yıl tekrar edilemez (`Straits.HalveBlocker`).
- **İtibar defteri (`Integration/NameBook.cs`, `game/Scripts/Main.Names.cs`):** `SimState.Reputation` her değişikliği o an çalışan komut ya da haftalık sistem adına yazar. Yeni sistem eklerken bir şey yapmak gerekmez; daha ince bir neden için `s.Names.By("neden", ...)` kullan ve adını `CauseName` listesine ekle. Üst şerit, Politika sayfası, 40'ın altında "Your office is in danger" uyarısı ve oyun sonu ekranı bunu gösterir. Oyun sonu metni artık İngilizce.
- Ekranlar: `--ui-tour=/klasör --outlook-only` ve `--names-only`.

Dikkatli bot, 40 yıl, 16'şar tohum. Kısma önerisine uymadan: İstanbul 11/16, Paris 4/16. Uyarak (muhafızlara dokunmadan): İstanbul 14/16, Paris 4/16. Fark 16 tohumla kesin değildir. Muhafızları da kısan ilk deneme İstanbul'da 4/8 verdi, bu yüzden muhafızlar listede sondadır.
Defterin gösterdiği: Paris'te düşen valilerin en büyük kaybı üç yılda 14–24 puanla ekmek denetimi ve başkente ödenemeyen para. Ekmek fırın, değirmen ve tarlayla %100'e çıkabiliyor; denge değiştirilmedi.

## Yüz yıla ulaşmak (2027-01-02)

İtibar defteriyle yüz yıllık ölçüm: dört şehirde 65 itibar sözünün 30'u bozuluyordu. 70'in üstündeki itibar kendiliğinden eriyor, başkent ise var olanın üstüne 4 puan istiyordu. `Terms.cs`:

- 70'in üstündeki itibarda söz, 70 ile bugünkü değer arasının yarısını korumaktır (`FameHeld`, en az 74). 70'in altında 8 puan artış istenir ama 74'ü geçmez. Çok zor şehirler eski kuralda.
- Nüfus sözü son üç yılın hızının %80'i (`GrowthHeld`, önce %90).
- `CityWorks.Neglected`: yiyecek darken bir yıl hiç sipariş verilmezse gelen 6 puanlık ceza artık 16 hafta önceden yan listede yazıyor.

Dikkatli bot, kâtip ve kısma önerileriyle, 100 yıl, 1700'e ulaşan: önce (4 tohum) Agra 1, İstanbul 1, Osaka 2, Paris 0. Sonra (8 tohum) Agra 3, İstanbul 4, Osaka 6, Paris 0; Paris'te 4/8 oyun 1640'ı geçti, en geç 1699. Orta zorlukta 13/24, hedef olan "yaklaşık yarısı".
Kalan neden: İstanbul'da loncalar olaylardan kalan ve hiç silinmeyen `EventOpinion` (-18'e kadar) yüzünden küskün kalıyor; kararların kalıcı bedeli sayıldı, değiştirilmedi.

## İlk insan denemesi: daha az olay, kendiliğinden gelmeyen para (2 Ocak 2027)

Kullanıcı 38bc28e sürümünü oynadı: 4x hızda oyunu kartlar durduruyordu, İnşaat ve Meclis hiç açılmadan iki yıl para geliyordu. Rastgele tıklayarak dördüncü yılda kaybetmesini iyi buldu. İsteği: biraz daha az olay, diğer mekaniklere daha çok ağırlık.

- **Saat** (`WeekClock`): hafta 1x hızda 3 saniye (önce 1), 4x hızda bir yıl 39 saniye (önce 13). Ekranın dinlenme süresi artık oynanan saniyeyi de sayar: iki sıradan kart arasında en az 8 saniye (`Main.Prompts.cs`, `CalmSeconds`).
- **Gündem** (`Integration/Docket.cs`, `s.Docket`): küçük konu açan on sekiz sistem aynı kapıdan geçer. Son konudan (büyükler dahil) sonra 10 hafta yeni küçük konu açılmaz. Savaş, tehlike, söz, borç ve tarihî olaylar kapıdan geçmez.
- Divan ve söylenti kart açmaz, listede bekler: cevap verilmezse kayıp yoktur.
- **Şehre bakmak** (`CityCare`, `s.Care`): vali 52 hafta inşaat vermezse hasat ve ondalık %8 azalır, en çok beş kez. Her yeni inşaat bir basamağı geri getirir. 52 hafta kanun ve çalışma yoksa bütün zümreler −2, en çok −6; tek emir siler. İkisi de 16 hafta önce listede uyarır. Bilginlerin kendi seçtiği çalışma emir sayılmaz.

Ölçüm (rastgele tıklayan, inşaat yapmayan bot, 4 şehir, 3 tohum): kart sayısı yılda 13-20 yerine 2-15; 12 oyunun 12'sinde 1604-1606 arasında görevden alındı (önce ilk 4 yılda hiçbiri). Dikkatli bot, 40 yıl, 4 tohum: İstanbul 4, İzmir 4, Paris 2. Dört tohum kesin hüküm için azdır.

`--walk-tour` için yeni seçenek `--no-orders`: yalnız kartlara cevap veren vali.

## Testler

`ChestOutlookTests` 8, `NameBookTests` 6, `CityWorksTests` 28, `ForeignMarketsTests` 23, `MerchantHousesTests` 14, `CityWorksCitiesTests` 16, `CityLifeTests` 20, `RivalsAndPactsTests` 28, `GreatWorksTests` 16, `DangersTests` 16, `StatecraftTests` 20, `CoffersTests` 11, `GroundTests` 23, `DuesTests` 15, `AftermathTests` 15, `CasesTests` 21, `StraitsTests` 21, `EstateLoansTests` 37, `HoldingsTests` 13, `MinistriesTests` 23, `OttomanCitiesTests` 27 test (yeni üç şehir diğer şehir testlerine de eklendi). 2026-12-23'te tüm takım ve yüzyıllık koşular geçti. Açılış denemesi (`--smoke-test`) geçti. `BugHuntTests` yüzyıllık koşular yüzünden dakikalar sürer; politikaya göre bölüp çalıştır.

## Kalan

- Yabancı şehirlerde valinin giysisi hâlâ Osmanlı.
- İnsan denemesi yok; zorluk yalnız botlarla ölçüldü.
- Kart ölçümü (dikkatli bot, 6 yıl, tohum 1–2): İzmir ilk yıl 8, sonra yılda 8–15 kart; Venedik yılda 4–9. Önceki sürümde İzmir'in ilk yılı 12–14 karttı.
