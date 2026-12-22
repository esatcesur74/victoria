# Oynanış devri

Dal: `feature/gameplay` (taban `balance/fixes-v1` df79fc7 ve `feature/ui-screens` 548ae2d). Ortak dala birleştirilmedi; kullanıcının onayı gerekir. Panoda satırı yok.

## Kullanıcı kararları (2026-12-22)

- İnşaat odaklı döngü, önce İzmir'in ilk yılı denenir. Ekonomi dosyalarına ayrı dalda dokunmak onaylandı.
- Oyun tek düze olmayacak, siyaset dengeyi kuracak, her seçimin küçük ve büyük etkisi olacak, bazı kararlar geri alınamayacak.
- İnşaat ve rıhtım ekranlarının taslağı onaylandı ve kodlandı. Arayüz metni İngilizce.
- 20:46: "Oynanış Victoria 3 tarzı olana kadar devam et, kararları kendin ver." Ortak dala birleştirme bunun dışında, ayrıca sorulur.

## Çalışma biçimi

`src/Sim/Economy/CityWorks.cs` ve `CityWorks.Years.cs` (`s.Works`). Kapalı başlar; İzmir, Venedik, Amsterdam, İsfahan ve Surat'ın yeni oyununda, 0. haftada `construction_start` komutu açar. Arayüz bunu kendisi çağırır. Açılmadıkça eski kayıtlar ve denge botları değişmez.

| Konu | Kural |
|---|---|
| Para | 40.000 akçe. Ambardaki açılış tahılı üreticinin emanetidir, satışı hazineye girmez. Öşür yılda bir gelir; `Reserve` hasada kadar gereken parayı söyler. Yılbaşında 100.000 akçenin üstündeki paranın %40'ını İstanbul alır. |
| İnşaat | `build <bina> --choice city/merchants/vakif`, `build_cancel`, `crews ±1`. 2 ekip, en çok 6; ekip sayısının 4 fazlası sırada bekler. Yerli kereste ve taş işi %40'a kadar hızlandırır. Her iş sonrakini pahalılaştırır. Arsa biterse eldeki bina büyür. |
| Finansör | Tüccar İstanbul'un tahılı için 6.000 akçe ayırır, kalanıyla öder. Tüccar ve vakıf işi iki yılda kendini öder. 26 hafta sipariş gelmezse tüccar kendi başına yapar. |
| Üretim | Atölye yalnız malzemesi kadar üretir. Zarar eden atölye vardiyasını kısaltır. Tarlalar kendi ambar yerini getirir; önceden hasadın fazlası ambar dolduğu için yok oluyordu. |
| Dokuma | Bir top kumaş 300 akçe. Tezgâh verimi bu başlangıçta 0,08'e indirildi, yoksa hazineye haftada 50.000+ akçe giriyordu. |
| Talep | Finansör 1. ve 4. işinden 26 hafta sonra bedel ister. Kabul kalıcıdır, cevapsızlık kabul sayılır. |
| İaşe | Gemilerin yılbaşına kadar taşımadığı kota, para varsa hazineden 1,5 kat fiyatla tamamlanır. Para yoksa eski itibar cezası sürer. |
| Rıhtım | 8–52. haftalar arasında `quay venice/amsterdam/local`. Geri alınamaz. |
| Yıl | Her yılbaşı hesap ve üç plandan biri (`year_plan`). Yılda biten her iş 1 itibar, en çok 4. |
| Bölümler | İlk yıl görevlerinden sonra dört bölüm: feed, craft, harbour, century. İlkinden sonra şehrin yolu bir kez seçilir (`city_path`). |

Bütün sayılar oyun dengesi varsayımıdır, tarihî veri değildir.

## Diğer dört şehir

`CityWorks.Cities.cs`. Kurallar, fiyatlar ve hız aynıdır. Şehre göre değişenler:

- `Parts`: İzmir'in altı zümresinden her birinin rolünü üstlenen yerel zümre.
- `Say`: İzmir için yazılmış cümleyi şehrin sözcükleriyle verir. Yeni oyuncu metni eklenirse buradan geçmeli.
- `Quays`: bir kez verilebilen ticaret ayrıcalığı. İsfahan'da rıhtım yerine kervansaray; İsfahan'da balıkçı teknesi de yok.
- Hükümdarın çağrısı: her yılbaşı 2.000 akçe, her yıl 400 akçe artar. Ödenemezse itibar −12. İzmir'de yok, orada İstanbul kotası var.
- 60'ın üstündeki itibarın %15'i her yılbaşı silinir. Bir yıl hiç iş verilmez ve bir mal %95'in altında kalırsa itibar −6.

Tüccar evleri bu şehirlerde kapalıdır, çünkü komşu şehirleri yok.

Ölçüm, 40 yıl, tohum 1: boş vali 1609 (Venedik, Amsterdam, Surat) ve 1612'de (İsfahan) azledildi. Üç finansörü kullanan bot dördünde de 1640'a ulaştı; yalnız şehir parasıyla oynayan bot İsfahan'da 1618'de iflas etti. Hazine 70.000–540.000 akçe; döngüden önce kabul botu 0,9–7 milyon ölçmüştü. İyi oynayanda itibar 73–97 arasında kalıyor, hâlâ kolay sayılır.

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

Kararların hepsi `Affairs.cs` içinde `houses:*` kayıtlarıdır. Bu dalda kayıtları gösteren çekmece yok; arayüz işinde yapılıyor. O gelene kadar yalnız miras kartı ekranda görünür.

Bağlanmayanlar: `CreditChain` ve `TransitMarket` hesap yardımcısıdır; yönlendirme zaten `reroute_import` ile oynanır.

## Ekranlar

- `UI/BuildScreen.cs`: menüde "Build" veya B tuşu. `Main.Build.cs`: yeni oyun akışı, defter satırları, rıhtım kartı. `UI/QuayCard.cs`: üç teklif.
- Diğer kararlar (`works-claim`, `works-path`, `works-year`) genel karar kartını kullanır ve oyunu bir kez durdurur.
- Görüntüler: `--ui-tour=<klasör> --works-only`.

## Ölçüm

Tohum 1–4, olay kartında ilk seçenek:

- Boş oyun: 1606–1612 arasında azil. İlk yıl sonu hazine yaklaşık 37.000 akçe (tohum 1).
- Kıtlık listesini izleyen basit bot, üç finansörle: azil 1645–1687. Yalnız şehir parasıyla: 1636–1651.
- Tüccar evleri açık ve kapalı, 45 yıl, tohum 1–6, aynı bot: açıkken 4, kapalıyken 2 oyun azille bitti. Hazine ve nüfus aynı aralıkta.
- Gıda karşılanması ikinci yılda %65'ten yaklaşık %80'e çıkıyor (tohum 1). Hazine 30.000–350.000 akçe arasında kalıyor.

## Testler

`CityWorksTests` 30, `MerchantHousesTests` 14, `CityWorksCitiesTests` 20 test. Tüm takım 1066 test. Açılış denemesi (`--smoke-test`) geçti. `BugHuntTests` yüzyıllık koşular yüzünden dakikalar sürer; politikaya göre bölüp çalıştır.

## Kalan

- İnsan denemesi yok; zorluk yalnız botlarla ölçüldü.
- `houses:*` kayıtlarını ekranda gösteren çekmece.
