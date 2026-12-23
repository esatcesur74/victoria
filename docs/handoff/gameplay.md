# Oynanış devri

Dal: `feature/gameplay` (taban `balance/fixes-v1` df79fc7 ve `feature/ui-screens` 548ae2d). Ortak dala birleştirilmedi; kullanıcının onayı gerekir. Panoda satırı yok.

## Kullanıcı kararları (2026-12-22)

- İnşaat odaklı döngü, önce İzmir'in ilk yılı denenir. Ekonomi dosyalarına ayrı dalda dokunmak onaylandı.
- Oyun tek düze olmayacak, siyaset dengeyi kuracak, her seçimin küçük ve büyük etkisi olacak, bazı kararlar geri alınamayacak.
- İnşaat ve rıhtım ekranlarının taslağı onaylandı ve kodlandı. Arayüz metni İngilizce.
- 21:40–21:48: rıhtımda tek ortak seçme kaldırıldı. Siyasi kararlar ülke ilişkisini oynatır, ilişki satış sırasını belirler, en dipte kapılar kapanır. Çok sayıda ve birbirine bağlı mal; ama hepsini üretmek mümkün değil (nüfus, iş gücü, itibar, para). Her şehir dışa bağımlı; Afrika ve Asya'ya keşif seferi; hepsi yerin kaynaklarına göre.
- 20:46: "Oynanış Victoria 3 tarzı olana kadar devam et, kararları kendin ver." Ortak dala birleştirme bunun dışında, ayrıca sorulur.

## Çalışma biçimi

`src/Sim/Economy/CityWorks.cs`, `CityWorks.Years.cs`, `CityWorks.Goods.cs` (`s.Works`) ve `src/Sim/Trade/ForeignMarkets.cs` (`s.Abroad`). Kapalı başlar; İzmir, Venedik, Amsterdam, İsfahan ve Surat'ın yeni oyununda, 0. haftada `construction_start` komutu açar. Arayüz bunu kendisi çağırır. Açılmadıkça eski kayıtlar ve denge botları değişmez.

| Konu | Kural |
|---|---|
| Para | 40.000 akçe. Ambardaki açılış tahılı üreticinin emanetidir, satışı hazineye girmez. Öşür yılda bir gelir; `Reserve` hasada kadar gereken parayı söyler. Yılbaşında 100.000 akçenin üstündeki paranın %40'ını İstanbul alır. |
| İnşaat | `build <bina> --choice city/merchants/vakif`, `build_cancel`, `crews ±1`. 2 ekip, en çok 6; ekip sayısının 4 fazlası sırada bekler. Yerli kereste ve taş işi %40'a kadar hızlandırır. Her iş sonrakini pahalılaştırır, büyüyen nüfus bunu hafifletir. Arsa biterse dış mahallede yer açılır (bin kişiye 5 bina); oradaki bina sahnede görünmez. |
| Finansör | Tüccar İstanbul'un tahılı için 6.000 akçe ayırır, kalanıyla öder. Tüccar ve vakıf işi iki yılda kendini öder. 26 hafta sipariş gelmezse tüccar kendi başına yapar. |
| Üretim | Atölye yalnız malzemesi kadar üretir. Zarar eden atölye vardiyasını kısaltır. Tarlalar kendi ambar yerini getirir; önceden hasadın fazlası ambar dolduğu için yok oluyordu. |
| Dokuma | Bir top kumaş 300 akçe. Tezgâh verimi bu başlangıçta 0,08'e indirildi, yoksa hazineye haftada 50.000+ akçe giriyordu. |
| Talep | Finansör 1. ve 4. işinden 26 hafta sonra bedel ister. Kabul kalıcıdır, cevapsızlık kabul sayılır. |
| İaşe | Gemilerin yılbaşına kadar taşımadığı kota, para varsa hazineden 1,5 kat fiyatla tamamlanır. Para yoksa eski itibar cezası sürer. |
| Yıl | Her yılbaşı hesap ve üç plandan biri (`year_plan`). Yılda biten her iş 1 itibar, en çok 4. |
| Bölümler | İlk yıl görevlerinden sonra dört bölüm: feed, craft, harbour, century. İlkinden sonra şehrin yolu bir kez seçilir (`city_path`). |

Bütün sayılar oyun dengesi varsayımıdır, tarihî veri değildir.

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

## Diğer dört şehir

`CityWorks.Cities.cs`. Kurallar, fiyatlar ve hız aynıdır. Şehre göre değişenler:

- `Parts`: İzmir'in altı zümresinden her birinin rolünü üstlenen yerel zümre.
- `Say`: İzmir için yazılmış cümleyi şehrin sözcükleriyle verir. Yeni oyuncu metni eklenirse buradan geçmeli.
- İsfahan'da balıkçı teknesi yok.
- Hükümdarın çağrısı: her yılbaşı 2.000 akçe, her yıl 400 akçe artar. Ödenemezse itibar −12. İzmir'de yok, orada İstanbul kotası var.
- 60'ın üstündeki itibarın %15'i her yılbaşı silinir. Bir yıl hiç iş verilmez ve bir mal %95'in altında kalırsa itibar −6.

Tüccar evleri bu şehirlerde kapalıdır, çünkü komşu şehirleri yok.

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
- Diğer kararlar (`works-claim`, `works-path`, `works-year`, `abroad-dispute`) genel karar kartını kullanır ve oyunu bir kez durdurur.
- Görüntüler: `--ui-tour=<klasör> --works-only`.

## Ölçüm

Bu sürümde:

- Boş vali, İzmir, tohum 1–4: 1606–1611 arasında azil.
- Hediye veren, dışarıdan alan bot, 15 yıl, İzmir, tohum 1–4: hepsi görevde, itibar 69–89. 25 yıl, tohum 1: Venedik 75, Amsterdam 77, İsfahan 95, Surat 88 itibar.
- Yalnız eksik listesini izleyip alet alan dikkatsiz bot, 15 yıl, tohum 1–8: İzmir'de 5–6 oyun ayakta.

## Testler

`CityWorksTests` 28, `ForeignMarketsTests` 23, `MerchantHousesTests` 14, `CityWorksCitiesTests` 16 test. Tüm takım 1083 test. Açılış denemesi (`--smoke-test`) geçti. `BugHuntTests` yüzyıllık koşular yüzünden dakikalar sürer; politikaya göre bölüp çalıştır.

## Kalan

- İnsan denemesi yok; zorluk yalnız botlarla ölçüldü.
- Dış mahalledeki binalar şehir sahnesinde görünmüyor.
