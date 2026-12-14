# Vali Gündemi (POL-21)

Oyuncu her seferinde bir odak yürütür. Odak başında ücret ödenir, süre dolunca kazanç ve bedel **bir kez** uygulanır. Kollar birbirini kısmen dışlar; odak sırası şehrin oyun tarzını belirler. Komut: `focus` (`Target` = odak, `Choice` = `cancel` ile bırak). Bırakılan odağın ücreti geri verilmez, gündem 13 hafta kapanır.

Ağaç şehir kimliğine göre seçilir (`FocusTree.Trees`). Şimdilik yalnız `izmir_1600` var; başka şehirde ağaç kapalıdır. Başlangıç şehri seçimi INT-17'dedir, şehir ağaçları POL-23'te eklenecek. Etkiler mevcut yollardan gider: `Modifier` (kalıcı), zümre görüşü (`EstateSystem` terimi), itibar.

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
| İaşe | **İstanbul'un ambarı** (1620+) | 1000 / 52 | Narh + Tarla | buğday ×1.10, arpa ×1.05, itibar +5, köylü +5 | ticaret ×0.95, tüccar −5 |
| Lonca | Gedikleri tanı | 300 / 26 | – | lonca +6 | tüccar −3 |
| Lonca | Usta-çırak nizamı | 200 / 13 | – | bez ve pamuk ipliği ×1.05, lonca +3 | – |
| Lonca | Boyahane imtiyazı | 500 / 26 | Usta | boya ×1.10, bez ×1.05, lonca +2 | köylü −2 |
| Lonca | Bursa ipeğini getir (1610+) | 600 / 26 | Usta | ipekli ×1.10, tüccar +2, lonca +2 | – |
| Lonca | Esnaf vergisi uzlaşması | 300 / 26 | Gedik | itibar +2, lonca +4 | tüccar −3 |
| Lonca | **Zanaatkârlar şehri** (1620+) | 1200 / 52 | Boyahane + İpek + Esnaf | üretim ×1.06, lonca +6 | frenk −5 |

Kalın odaklar kol sonlarıdır; yalnız biri alınabilir. POL-22 sonları bu sayıma (`BranchCounts`) dayanacak.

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

| Kol | Puan ortalaması | Azil | Son |
|---|---|---|---|
| Liman | 30 940 | 1 (tohum 4, 1699) | 4 × Levant'ın kapısı |
| İaşe | 33 055 | 0 | 5 × İstanbul'un ambarı |
| Lonca | 33 015 | 0 | 5 × Zanaatkârlar şehri |

En yüksek ile en düşük arası %7 (hedef %15). Odaksız `on/active/off` satırları önceki raporla aynı.

**Bulgu (ECO için):** İaşe kolunun ilk sürümündeki genel hasat çarpanı (×1.05 × 1.05) beş tohumun beşinde 1645–1668 arası hazineyi eritip azle yol açtı. Hasat artışı bölgesel politikada gelir yerine kayıp üretiyor; nedeni ekonomi kolunda incelenmeli. Odaklar bu yüzden hasat yerine un ve arpa üretimine bağlandı.

## Tarih ve varsayım

- Tarihsel dayanak: İzmir 17. yüzyılın başında Sakız'ın yerini alarak Batılı tüccar ve konsoloslar için ana Levant limanı oldu (Goffman 1990); İstanbul'un iaşesi ve narh düzeni Osmanlı şehir yönetiminin temel görevleriydi (İnalcık 1980); gedik ve lonca tekelleri 17. yüzyılda yaygınlaştı.
- Oyun varsayımı: ücretler, süreler, çarpanlar, görüş puanları, 1610/1620 eşikleri ve dışlamalar denge içindir; tarihsel ölçüm değildir.

## Doğrulama

`FocusTreeTests` (8): ağaç bütünlüğü, tek ücret ve tek etki, önkoşul/yıl/hazine, dışlama, tek kol sonu, bırakma, kayıt ortasında devam, eski kayıt ve başka şehir kapalı. `LegacyTests` (6): üç son, gölgede son, eğilim eşiği, tek uygulama, azil ve kapalı ağaç, gündem botu. Tam takım 464/464. Bölgesel 5 tohum `balance.csv` POL-20 ile aynı (bot odak seçmiyor).
