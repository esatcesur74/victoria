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
| Liman | **Levant'ın kapısı** (1620+) | 1200 / 52 | Kadırga + (Venedik veya Hollanda) | ticaret ×1.10, tüccar +5, frenk +5 | lonca −6, ulema −4 |
| İaşe | Ambar defteri | 300 / 13 | – | hasat ×1.05, köylü +3 | tüccar −2 |
| İaşe | Narhı sıkılaştır | 200 / 26 | Ambar | köylü +5, ulema +3 | tüccar −5 |
| İaşe | Vakıf aşevleri | 500 / 26 | Ambar | itibar +3, ulema +5, köylü +3 | – |
| İaşe | Ova tarlalarını aç | 600 / 52 | Ambar | buğday ve arpa üretimi ×1.08, köylü +2 | yeniçeri −3 |
| İaşe | Mahalle kethüdaları | 300 / 26 | Aşevleri | itibar +4, lonca +2 | frenk −2 |
| İaşe | **İstanbul'un ambarı** (1620+) | 1000 / 52 | Narh + Tarla | buğday ×1.10, hasat ×1.05, itibar +5, köylü +5 | ticaret ×0.95, tüccar −5 |
| Lonca | Gedikleri tanı | 300 / 26 | – | lonca +6 | tüccar −3 |
| Lonca | Usta-çırak nizamı | 200 / 13 | – | bez ve pamuk ipliği ×1.05, lonca +3 | – |
| Lonca | Boyahane imtiyazı | 500 / 26 | Usta | boya ×1.10, bez ×1.05, lonca +2 | köylü −2 |
| Lonca | Bursa ipeğini getir (1610+) | 600 / 26 | Usta | ipekli ×1.10, tüccar +2, lonca +2 | – |
| Lonca | Esnaf vergisi uzlaşması | 300 / 26 | Gedik | itibar +2, lonca +4 | tüccar −3 |
| Lonca | **Zanaatkârlar şehri** (1620+) | 1200 / 52 | Boyahane + İpek + Esnaf | üretim ×1.05, lonca +6 | ticaret ×0.97, frenk −5 |

Kalın odaklar kol sonlarıdır; yalnız biri alınabilir. POL-22 sonları bu sayıma (`BranchCounts`) dayanacak.

## Tarih ve varsayım

- Tarihsel dayanak: İzmir 17. yüzyılın başında Sakız'ın yerini alarak Batılı tüccar ve konsoloslar için ana Levant limanı oldu (Goffman 1990); İstanbul'un iaşesi ve narh düzeni Osmanlı şehir yönetiminin temel görevleriydi (İnalcık 1980); gedik ve lonca tekelleri 17. yüzyılda yaygınlaştı.
- Oyun varsayımı: ücretler, süreler, çarpanlar, görüş puanları, 1610/1620 eşikleri ve dışlamalar denge içindir; tarihsel ölçüm değildir.

## Doğrulama

`FocusTreeTests` (8): ağaç bütünlüğü, tek ücret ve tek etki, önkoşul/yıl/hazine, dışlama, tek kol sonu, bırakma, kayıt ortasında devam, eski kayıt ve başka şehir kapalı. Tam takım 458/458. Bölgesel 5 tohum `balance.csv` POL-20 ile aynı (bot odak seçmiyor).
