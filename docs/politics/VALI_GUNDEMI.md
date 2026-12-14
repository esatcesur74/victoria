# Vali Gündemi (POL-21)

Oyuncu her seferinde bir odak yürütür. Odak başında ücret ödenir, süre dolunca kazanç ve bedel **bir kez** uygulanır. Kollar birbirini kısmen dışlar; odak sırası şehrin oyun tarzını belirler. Komut: `focus` (`Target` = odak, `Choice` = `cancel` ile bırak). Bırakılan odağın ücreti geri verilmez, gündem 13 hafta kapanır.

Ağaç şehir kimliğine göre seçilir (`FocusTree.Trees`): `izmir_1600`, `bursa_1600`, `selanik_1600`, `istanbul_1600`. Tanımsız şehirde ağaç kapalıdır. Başlangıç şehri seçimi INT-17'dedir; diğer üç şehir o bağlanınca oynanır. Etkiler mevcut yollardan gider: `Modifier` (kalıcı), zümre görüşü (`EstateSystem` terimi), itibar.

## İzmir ağacı

| Kol | Odak | Ücret / hafta | Önkoşul | Kazanç | Bedel |
|---|---|---|---|---|---|
| Liman | İskeleyi genişlet | 400 / 26 | – | ticaret ×1.05, tüccar +3 | köylü −2 |
| Liman | Konsoloslara kapı aç | 300 / 26 | İskele | frenk +6, tüccar +3 | ulema −4; *Gedikleri tanı* ile dışlanır |
| Liman | Korsana karşı kadırga | 600 / 26 | İskele | korsan savunması ×1.25, yeniçeri +3, tüccar +2 | – |
| Liman | Venedik hattını kolla | 300 / 26 | Konsolos | Venedik hattı ×1.10 | Amsterdam hattı ×0.95; Hollanda ile dışlanır |
| Liman | Hollanda'ya yaslan | 300 / 26 | Konsolos | Amsterdam hattı ×1.10 | Venedik hattı ×0.95 |
| Liman | **Levant'ın kapısı** (1620+) | 1200 / 52 | Kadırga + (Venedik veya Hollanda) | ticaret ×1.07, tüccar +5, frenk +5 | lonca −6, ulema −4 |
| İaşe | Ambar defteri | 300 / 13 | – | un üretimi ×1.05, köylü +3 | tüccar −2 |
| İaşe | Narhı sıkılaştır | 200 / 26 | Ambar | köylü +5, ulema +3 | tüccar −5 |
| İaşe | Vakıf aşevleri | 500 / 26 | Ambar | itibar +3, ulema +5, köylü +3 | – |
| İaşe | Ova tarlalarını aç | 600 / 52 | Ambar | buğday ve arpa üretimi ×1.08, köylü +2 | yeniçeri −3 |
| İaşe | Mahalle kethüdaları | 300 / 26 | Aşevleri | itibar +4, lonca +2 | frenk −2 |
| İaşe | **İstanbul'un ambarı** (1620+) | 1000 / 52 | Narh + Tarla | buğday ×1.10, arpa ×1.05, itibar +5, köylü +5 | tüccar −6, frenk −3 |
| Lonca | Gedikleri tanı | 300 / 26 | – | lonca +6 | tüccar −3 |
| Lonca | Usta-çırak nizamı | 200 / 13 | – | bez ve pamuk ipliği ×1.05, lonca +3 | – |
| Lonca | Boyahane imtiyazı | 500 / 26 | Usta | boya ×1.10, bez ×1.05, lonca +2 | köylü −2 |
| Lonca | Bursa ipeğini getir (1610+) | 600 / 26 | Usta | ipekli ×1.10, tüccar +2, lonca +2 | – |
| Lonca | Esnaf vergisi uzlaşması | 300 / 26 | Gedik | itibar +2, lonca +4 | tüccar −3 |
| Lonca | **Zanaatkârlar şehri** (1620+) | 1200 / 52 | Boyahane + İpek + Esnaf | üretim ×1.06, lonca +6 | frenk −5 |

Kalın odaklar kol sonlarıdır; yalnız biri alınabilir.

## Şehre özel kollar (POL-23)

Bursa, Selanik ve İstanbul'da Liman kolu yoktur; yerine şehrin kendi kolu gelir. İaşe, Lonca ve dönem odakları ortaktır.

| Şehir | Kol | Odaklar (sonuncusu kol sonu, 1620+) |
|---|---|---|
| Bursa | İpek | Koza Han'ı düzenle (ipekli ×1.05) → İran ipeğine yol aç (İran hattı ×1.10) / Kemha tezgâhları (ipekli ×1.08) → **İpek yolunun şehri** (ipekli ×1.10, ticaret ×1.03) |
| Selanik | Çuha | Yün kotası (yün ipliği ×1.05) → Sefarad ustalarını kolla (aba ×1.08) / Yeniçeri çuhası teslimi (yeniçeri +6, itibar +3) → **Çuha tezgâhı** (aba ×1.10, yün ipliği ×1.05) |
| İstanbul | Payitaht | Kapan hanını denetle (un ×1.05) → Kapı halkına yakınlaş (itibar +4) / Selâtin vakıfları (ulema +6) → **Payitahtın kalbi** (ekmek ×1.05, itibar +6) |

## Dönem odakları (POL-23)

Her şehirde açıktır, yalnız kendi döneminde başlatılabilir, sonlara sayılmaz. Alternatif olay kipinde her pencere bir kez ±`HistoricalShiftYears` kayar, kampanya içinde kalır ve kayıtta saklanır (`Focus.Shifts`).

| Dönem | Odak | Kazanç | Bedel |
|---|---|---|---|
| 1600–1610 | Kervan yollarına sekban | İstanbul hattı ×1.05, yeniçeri +3, köylü +3, itibar +2 | 400 akçe |
| 1633–1640 | Tütün yasağını sıkı uygula | ulema +6, itibar +2 | tüccar −4; göz yummayı dışlar |
| 1633–1640 | Tütüne göz yum | tütün ×1.10, tüccar +4 | ulema −6 |
| 1645–1669 | Girit ordusuna erzak | itibar +6, yeniçeri +4 | 800 akçe, tüccar −2 |
| 1656–1676 | Köprülü teftişine hazırlan | itibar +4 | tüccar −2, lonca −2 |
| 1683–1699 | Sefer imdadını topla | itibar +5, yeniçeri +4 | 1000 akçe, köylü −3 |
| 1695–1700 | Malikâne mukataasına gir | tüccar +5 | köylü −2 | POL-22 sonları bu sayıma (`BranchCounts`) dayanacak.

## Vali'nin mirası (POL-22)

Görev 1700'de veya azille bitince tek bir son seçilir ve puan çarpanı bir kez uygulanır (`Legacy.cs`, sonuç `Focus.Ending` içinde saklanır).

| Durum | Son | Çarpan |
|---|---|---|
| Azil | Azledilen vali | ×1.00 |
| Kol sonu alındı, itibar ≥ 40 | Levant'ın kapısı / İstanbul'un ambarı / Zanaatkârlar şehri | ×1.25 |
| Kol sonu alındı, itibar < 40 | Aynı son "gölgede" | ×0.90 |
| Kol sonu yok, bir kolda en az 3 odak ve açık önde | İskele valisi / Halkın valisi / Esnafın valisi | ×1.10 |
| Diğer | Sıradan bir görev | ×1.00 |

Ağaç kapalıysa (eski kayıt, başka şehir, siyaset kapalı) puan değişmez.

**Kol dengesi** (`politics` raporu, `focus_<kol>` kipleri: etkin bot + kolunu önce bitiren, 2000 akçe yedek tutan gündem botu, 5 tohum):

| Kol | POL-22 | POL-23 (dönem odaklarıyla) |
|---|---|---|
| Liman | 30 940 | 32 054 (1 azil, tohum 4, 1693) |
| İaşe | 33 055 | 28 047 (1 azil, tohum 4, 1693) |
| Lonca | 33 015 | 31 931 |

POL-23'te fark %12.5 (hedef %15). Sonuç birkaç tohumda hazinenin sıfıra inip inmemesine çok duyarlı; bölgesel politika 1630'dan sonra hazineyi her kipte eritiyor. İaşe kol sonundaki ticaret ×0.95 bedeli bu yüzden kaldırıldı. Odaksız `on/active/off` satırları önceki raporla aynı.

**Bulgu (ECO için):** İaşe kolunun ilk sürümündeki genel hasat çarpanı (×1.05 × 1.05) beş tohumun beşinde 1645–1668 arası hazineyi eritip azle yol açtı. Hasat artışı bölgesel politikada gelir yerine kayıp üretiyor; nedeni ekonomi kolunda incelenmeli. Odaklar bu yüzden hasat yerine un ve arpa üretimine bağlandı.

## Diplomatik duruş (POL-24)

Tamamlanan odaklar Amsterdam ve Venedik'in İzmir'e bakışını değiştirir. Duruş toplamı +10 ve üstü **dost**, −10 ve altı **rakip**, arası **tarafsız**. Duruş saklanmaz; `Diplomacy.Standing` = kayıtlı nüfuz + duruş, yalnız karşı tarafın karar verdiği yerlerde (karşı taraf görünümü, Venedik meclisi tartısı, teklif açılabilirliği) okunur. Böylece bir kez sayılır, ağaç kapanınca kendiliğinden düşer. Duruş etiketi değişince oyuncuya bildirim gelir.

| Odak | Amsterdam | Venedik |
|---|---|---|
| Konsoloslara kapı aç | +5 | +5 |
| Venedik hattını kolla | −8 | +12 |
| Hollanda'ya yaslan | +12 | −8 |
| Levant'ın kapısı | +5 | +5 |
| Narhı sıkılaştır | −3 | −3 |
| Gedikleri tanı | −4 | −4 |
| Zanaatkârlar şehri | −6 | −6 |
| İran ipeğine yol aç (Bursa) | – | +6 |
| Girit ordusuna erzak | – | −15 |
| Sefer imdadını topla | – | −10 |

Etki: Venedik'le nüfuz 42 iken Girit erzakı onu 27'ye çeker; meclis teklif vermek yerine reddeder (nüfuz < 30). Politics raporunda Lonca botunda Venedik retleri 73'ten 88'e çıktı, İaşe botunda 46'dan 32'ye indi. Kol puanları: Liman 32 054, İaşe 29 333, Lonca 31 922 (%9).

## Tarih ve varsayım

- Tarihsel dayanak: İzmir 17. yüzyılın başında Sakız'ın yerini alarak Batılı tüccar ve konsoloslar için ana Levant limanı oldu (Goffman 1990); İstanbul'un iaşesi ve narh düzeni Osmanlı şehir yönetiminin temel görevleriydi (İnalcık 1980); gedik ve lonca tekelleri 17. yüzyılda yaygınlaştı.
- Oyun varsayımı: ücretler, süreler, çarpanlar, görüş puanları, 1610/1620 eşikleri ve dışlamalar denge içindir; tarihsel ölçüm değildir.

## Doğrulama

`FocusTreeTests` (8): ağaç bütünlüğü, tek ücret ve tek etki, önkoşul/yıl/hazine, dışlama, tek kol sonu, bırakma, kayıt ortasında devam, eski kayıt ve başka şehir kapalı. `LegacyTests` (6): üç son, gölgede son, eğilim eşiği, tek uygulama, azil ve kapalı ağaç, gündem botu. `FocusTreeTests` POL-23 ile 13: üç şehir kolu, dönem penceresi, alternatif kayma. `DiplomaticStanceTests` (3): iki tarafa tek etki, karar değişimi, kayıt ve kapalı ağaç. Tam takım 472/472. Bölgesel 5 tohum `balance.csv` POL-20 ile aynı (bot odak seçmiyor).
