# İzmir 1600: Ekonomi Simülasyonu Tasarım Spec'i (v0.1)


## 0. Değişmez kurallar

1. **Tarihe sadakat:** Tüm mallar, meslekler, kurumlar, olaylar 1600-1700 Osmanlı Ege'sine uygun olmalı. Dönem dışı bir şey (ör. anonim şirket, ayan sınıfı, demiryolu) eklenmez.
2. **Simülasyon motoru Godot'dan bağımsız:** `Sim` projesi saf C# (.NET 8) kütüphanesidir, Godot referansı içermez. Godot sadece görselleştirir ve girdi alır.
3. **Veri odaklı:** Mallar, binalar, üretim yöntemleri, meslekler, şehirler, olaylar JSON dosyalarındadır. Yeni içerik = yeni JSON, kod değişikliği değil.
4. **Deterministik:** Aynı seed + aynı oyuncu girdileri = aynı sonuç. Tüm rastgelelik `SimRandom(seed)` üzerinden.
5. **Ekransız çalışabilir:** Motor bir CLI aracıyla 100 oyun yılını saniyeler içinde koşabilmeli (denge testi).

## 1. Oyunun özeti

- **Tür:** Victoria 3 tarzı derin ekonomi simülasyonu, tek şehir ölçeğinde.
- **Şehir:** İzmir, başlangıç 1600, ~2.000 kişilik kasaba. Oyun 1700'e kadar sürer. Sonraki sürümlerde başka şehirler (veri dosyası olarak) eklenecek.
- **Oyuncu rolü (v1):** Şehrin yöneticisi (kadı + voyvoda yetkileri). Binaları tek tek kurmaz; vergi, narh, gümrük, inşaat izni, kamu yatırımı ve lonca kurallarıyla ekonomiyi yönlendirir. Binaları yapay zekâ tüccarlar ve vakıflar kurar.
- **Oyuncu rolü (v2, sonra):** Tüccar modu. Oyuncu yapay zekâ yatırımcılardan birinin yerine geçer. Bu yüzden v1'den itibaren her bina ve gemi bir `OwnerId` taşır; oyuncu da sadece bir `Owner` olur.
- **Platform:** PC / Steam. **Motor:** Godot 4 (C#).
- **Görsel yön:** Victoria tarzı paneller ve tablolar + sabit kameralı, resimli (painted/pre-rendered) şehir görünümü. Serbest 3D kamera yok. Binalar şehir resmindeki "slot"lara sprite olarak yerleşir.

## 2. Repo yapısı

```
/SPEC.md
/src/Sim/                 saf C# motor (Godot yok)
  Core/                   SimState, Tick, SimRandom, Ids
  Data/                   JSON yükleyiciler ve tanım sınıfları (Def)
  Economy/                Market, Pricing, Production, Consumption, Wages
  Population/             Pop, Needs, Migration
  Politics/               Zumre (çıkar grupları), Laws/Policies
  Events/                 EventEngine, koşul değerlendirici
  Trade/                  TradeRoute, ExternalMarket
  Save/                   JSON kayıt/yükleme
/src/Sim.Tests/           xUnit testleri
/src/Sim.Cli/             ekransız koşucu + denge raporu (CSV çıktı)
/game/                    Godot 4 projesi (C#), Sim'i referans alır
/data/
  goods.json
  buildings.json
  production_methods.json
  professions.json
  millets.json
  needs.json
  zumre.json
  events/*.json
  cities/izmir_1600/city.json
  cities/izmir_1600/slots.json
```

## 3. Zaman

- **Temel tick = 1 hafta.** Ekonomi her hafta hesaplanır.
- **Ay (4 hafta):** olay kontrolü, en fazla 1 kriz kartı.
- **Mevsim (13 hafta):** hasat, deniz ticaret sezonu (kışın deniz rotaları %50 kapasite).
- **Yıl (52 hafta):** bütçe kapanışı, İstanbul'a irsaliye (yıllık vergi payı), büyük tarihi olaylar.
- Oyun hızları: duraklat, 1x, 2x, 4x. Duraklatılmışken önizleme hesapları çalışır.

## 4. Veri tanımları (JSON şemaları)

Tüm id'ler `snake_case` İngilizce, görünen adlar Türkçe `name` alanında.

### 4.1 Mal (`goods.json`)
```json
{ "id": "wheat", "name": "Buğday", "category": "food_raw",
  "base_price": 12, "storable": true, "spoil_rate_weekly": 0.002,
  "substitution_group": "staple_grain", "substitution_weight": 1.0 }
```
`category`: food_raw, food_processed, textile, craft, construction, export_luxury, import, service.

### 4.2 Bina (`buildings.json`)
```json
{ "id": "flour_mill", "name": "Değirmen", "sector": "food",
  "build_cost": { "timber": 40, "stone": 30 }, "build_weeks": 12,
  "slot_types": ["riverside", "urban"], "workforce": { "kalfa_cirak": 4, "esnaf_ustasi": 1 },
  "production_methods": ["water_mill", "wind_mill"], "owner_types": ["merchant", "vakif", "state"] }
```

### 4.3 Üretim yöntemi (`production_methods.json`)
Victoria 3'teki gibi: bir bina seviyesi başına haftalık girdi, çıktı ve işçi değişikliği.
```json
{ "id": "water_mill", "name": "Su değirmeni",
  "inputs": { "wheat": 10 }, "outputs": { "flour": 9 },
  "workforce_mult": 1.0, "requires": { "slot_type": "riverside" } }
```

### 4.4 Meslek (`professions.json`)
14 meslek: `ciftci, irgat, coban, balikci, hamal, gemici, kalfa_cirak, esnaf_ustasi, tuccar, frenk_tuccar, sarraf, ulema, asker, multezim`.
```json
{ "id": "hamal", "name": "Hamal", "legal_status": "reaya", "base_wage": 2,
  "tax_exempt": false, "zumre_weights": { "koyluler": 0.3, "loncalar": 0.2 } }
```
`legal_status`: askeri, reaya, mustemen.

### 4.5 Millet (`millets.json`)
`muslim, rum, ermeni, yahudi, frenk`. Alanlar: `pays_cizye` (bool), `customs_rate_override` (Frenk için ahidname gümrüğü), `trade_network_bonus` (ör. Ermeni → İran kervanı, Rum → Ege deniz ticareti).

### 4.6 İhtiyaçlar (`needs.json`)
Servet seviyesine göre üç basamak; her ihtiyaç bir ikame grubu tüketir.
```json
{ "id": "staple_food", "tier": "basic", "group": "staple_grain",
  "per_capita_weekly_by_wealth": [[1, 0.9], [30, 1.0], [70, 1.1]] }
```
- **basic:** staple_grain (ekmek/arpa/bulgur/darı), clothing_basic (bez/aba), fat (zeytinyağı/donyağı), salt, fuel
- **daily:** soap, footwear, fish_cheese, coffeehouse, bathhouse, candles
- **luxury:** silk_cloth, broadcloth, carpet, sugar, spices, glass

### 4.7 Zümre (`zumre.json`)
`ulema, yeniceri, loncalar, tuccarlar, frenk_konsolosluklari, koyluler`.
```json
{ "id": "yeniceri", "name": "Yeniçeri ocağı",
  "power_sources": ["pop:asker"], "likes": ["wages_paid_on_time", "low_bread_price"],
  "dislikes": ["coin_debasement", "guild_competition"],
  "bonus_if_satisfied": { "order": 0.2, "corsair_defense": 0.3 },
  "cost": { "mubayaa_discount": 0.25, "mubayaa_goods": ["wheat", "flour", "cloth"] },
  "revolt_threshold": 20 }
```

### 4.8 Şehir (`cities/<id>/city.json`)
Başlangıç tarihi, başlangıç nüfusu (pop listesi), başlangıç binaları, slot listesi, dış pazarlar ve ticaret rotaları, şehre özel olay listesi, harita/arka plan görseli yolu.

### 4.9 Olay (`events/*.json`)
```json
{ "id": "celali_migration", "title": "Celali kaçkınları",
  "date_window": ["1600-01", "1610-12"], "mtth_months": 18,
  "conditions": [ { "type": "date_in_window" } ],
  "text": "Anadolu'dan kaçan köylüler şehrin kapısında.",
  "options": [
    { "label": "Kabul et, han ve vakıf aşevi aç",
      "effects": [ { "add_pop": { "profession": "irgat", "millet": "muslim", "size": 300, "wealth": 8 } },
                   { "treasury": -800 }, { "zumre": { "ulema": 5 } } ] },
    { "label": "Kapıları kapat",
      "effects": [ { "zumre": { "koyluler": -10, "ulema": -5 } } ] } ] }
```
Koşul tipleri (v1): `date_in_window`, `price_above`, `price_below`, `zumre_below`, `treasury_below`, `stock_below`, `pop_wealth_below`, `season_is`, `flag_set`. Etki tipleri: `treasury`, `zumre`, `add_pop`, `remove_pop_pct`, `modifier` (süreli çarpan), `set_flag`, `destroy_buildings_pct`, `ban_good`, `route_capacity`.

## 5. Ekonomi motoru (hibrit model)

**Temel fikir:** Victoria 3'ün haftalık "anlık görüntü" pazarı + tek şehre özel stok (ambar), sezonluk hasat ve narh katmanı.

### 5.1 Haftalık tick sırası (kesin sıra)
1. **Modifier ve mevsim güncelle.** Süresi dolan etkileri kaldır.
2. **Üretim:** Her bina, seçili üretim yöntemine göre, doluluk oranı (işçi / ihtiyaç) ile çarpılmış girdi talebi ve çıktı arzı üretir. Girdi kıtlığı varsa (bkz. 5.4) çıktı orantılı düşer.
3. **Hasat:** Hasat haftalarında tarım binaları sezonluk çıktıyı tek seferde üretir; çıktı ambara gider (bkz. 5.5).
4. **Tüketim:** Her pop, servetine göre ihtiyaç sepetini hesaplar; ikame grupları içinde fiyat ve bulunabilirliğe göre dağıtır (5.3).
5. **Ambar akışı:** Ambarlardan oyuncu ayarlı satış ve alış emirleri eklenir.
6. **Dış ticaret:** Her rota, iç fiyat ile dış pazar fiyatı farkına göre ithalat/ihracat hacmi belirler (5.6). Gümrük hazineye.
7. **Fiyat:** Her mal için alış/satış emirlerinden fiyat hesaplanır (5.2), sonra narh uygulanır (5.7).
8. **Para akışı:** Binalar sattığı çıktı ve aldığı girdi için para alır/öder.
9. **Ücretler:** Binalar işçilere öder. Ücret düzeyi kâra göre her hafta en fazla ±%2 ayarlanır.
10. **Vergiler:** Gümrük, öşür, cizye, lonca harcı, iltizam payı hazineye (6).
11. **Pop güncelleme:** Gelir − harcama farkına göre servet değişir (5.8); memnuniyet, göç, terfi/düşüş.
12. **Zümre güncelleme:** Güç ve memnuniyet yeniden hesaplanır (7).
13. **Yatırım yapay zekâsı:** Tüccarlar ve vakıflar kârlı binalara yatırım başvurusu üretir (8).
14. **İstatistik kaydı:** Fiyat, nüfus, hazine geçmişi (grafikler ve CLI raporu için).

### 5.2 Fiyat formülü (Victoria 3 ile aynı yapı)
```
ratio = (buy - sell) / max(min(buy, sell), ε)
price = base_price * (1 + 0.75 * clamp(ratio, -1, 1))
```
Fiyat baz fiyatın %25'i ile %175'i arasında kalır. Ani sıçramayı önlemek için uygulanan fiyat haftada en fazla ±%10 hareket eder (yumuşatma, `price_smoothing = 0.1`).

### 5.3 İkame
Bir ihtiyaç grubunda her mal için ağırlık: `w = substitution_weight * availability / price`. Talep ağırlıklara göre bölünür. Yoksul pop'lar serbestçe ikame eder; servet ≥ 50 olanlar grubun "tercih edilen" malından en az %50 ister (ör. ekmek, arpa değil).

### 5.4 Girdi kıtlığı
`supply_ratio = sell / buy`. 0.5'in altına düşerse o malı girdi olarak kullanan binaların çıktısı `supply_ratio / 0.5` ile çarpılır. Diğer durumlarda kıtlık sadece fiyatı yükseltir (Victoria 3 davranışı).

### 5.5 Ambar ve stok (hibrit katman)
- Şehirde ambar binaları var (devlet ve vakıf). Her ambarın kapasitesi ve sahibi var.
- Saklanabilir mallar ambara girebilir; her hafta `spoil_rate_weekly` kadar çürür.
- Hasat çıktısı ambara girer, sonra haftalar boyunca pazara sell order olarak dağıtılır (oyuncu hızını seçer).
- Oyuncu "ambarı aç / kapat / doldur" kararları verebilir. Bu, kıtlık krizlerine karşı ana araçtır.

### 5.6 Dış ticaret
- Dış pazarlar `city.json`'da (tam liste bölüm 15). Her birinin mal başına sabit (veya yavaş dalgalanan) fiyatı ve kapasitesi var.
- Haftalık hacim: `volume = capacity * clamp((p_dis - p_ic) / p_ic, -1, 1)` (pozitif = ihracat). Navlun ve gümrük farktan düşülür.
- Rota kapasitesi: gemi sayısı, mevsim, korsan riski, savaş/abluka modifier'ları ile çarpılır.
- İhracat yasağı (oyuncu kararı): bir malın ihracatı kapatılabilir (ör. kıtlıkta buğday). Tüccarlar ve Frenkler memnuniyetsiz olur.

### 5.7 Narh (tavan fiyat)
- Oyuncu seçili mallara narh koyar (v1: ekmek, un, et, zeytinyağı, sabun, kahve).
- `price > narh` ise: uygulanan fiyat = narh; satıcının satmak istediği miktar `narh / price` oranında düşer (kıtlık), açık talebin %30'u "karaborsa"ya gider (karaborsa fiyatı = serbest fiyat; vergisiz; loncalar ve ulema kızar).
- Narh altında satan esnafın kârı düşer → loncalar memnuniyetsiz. Narh halkı (köylüler, yeniçeri) memnun eder.

### 5.8 Pop serveti
- `servet` 1-99 tam sayı. Haftalık net gelir (ücret − ihtiyaç harcaması − vergi) pop büyüklüğüne bölünür.
- Net > 0 ise servet her 4 haftada +1 (üst sınır yoksa), net < 0 ise −1. Sepet servet ile büyür (needs.json tablosu).
- Memnuniyet (0-100): temel ihtiyaç karşılanma oranı %60, gündelik %25, zümre etkisi %15.
- Memnuniyet < 30 uzun süre kalırsa pop göç eder (haftada %0,5). Yüksek ücretli işler göç çeker (Celali dönemi göç olayları buna eklenir).

## 6. Vergiler ve hazine (dönem kurumları)
- **Gümrük:** ithalat/ihracat değeri üzerinden; Frenk tüccar ahidname oranı (düşük, sabit) öder, oyuncu değiştiremez.
- **Öşür:** tarım çıktısından ayni/nakdi pay.
- **Cizye:** gayrimüslim yetişkin erkek başına yıllık sabit.
- **Lonca harcı / ihtisap:** esnaf satışlarından küçük pay.
- **İltizam:** oyuncu bir vergi kalemini (ör. gümrük) 3 yıllığına açık artırmayla mültezime devredebilir: peşin para, ama mültezim fazlasını cebe atar ve halkı sıkar (memnuniyet düşer). Tüccar modunun köprüsü.
- **İrsaliye:** yıl sonunda İstanbul'a gönderilmesi gereken sabit tutar. Ödenmezse olay zinciri (müfettiş, görevden alınma = oyun sonu).
- **Akçe ayarı (tağşiş):** dönem olayıyla para değeri düşer, tüm fiyatlar ve maaş beklentileri etkilenir.
- Borçlanma: sarraflardan faizle borç. Faiz krizi olayları.

## 7. Zümreler
- **Güç** = bağlı pop'ların (büyüklük × servet) ağırlıklı toplamı, ayrıca kurumsal sabit güç (ör. yeniçeri silah, ulema mahkeme).
- **Memnuniyet** = `likes`/`dislikes` koşullarının haftalık değerlendirmesi + olay etkileri, yavaşça (haftada en fazla ±2) değişir.
- **Artı ve bedel:** Her zümre memnun ve güçlüyse `bonus_if_satisfied` uygulanır. Bedeller sürekli işler. Örnek: yeniçeri **mübayaa** ister, ordu için seçili malları piyasanın %25 altından alır (hazine farkı esnafa ödemezse esnaf zarar eder). Ulema kahvehane ve şarap ticaretine baskı yapar. Loncalar yeni üretim yöntemlerine izin vermez (yöntem değiştirmek için lonca memnuniyeti ≥ 50 gerekir). Frenkler düşük gümrük ama yüksek ihracat talebi getirir.
- Memnuniyet `revolt_threshold` altına düşerse ilgili kriz olayları tetiklenebilir hale gelir.

## 8. Yatırım yapay zekâsı (tüccarlar ve vakıflar)
- Her ay, servet havuzu yeterli olan tüccar/vakıf sahipleri aday binaları değerlendirir.
- Aday puanı = öngörülen haftalık kâr / inşaat maliyeti. Öngörü, 5.2 formülünü yeni binanın arz/talebi eklenmiş haliyle tekrar hesaplayarak yapılır (Victoria 3'teki önizleme).
- Başvuru oyuncuya gider: izin ver / reddet / şartlı izin (ör. vergi muafiyeti karşılığı). Oyuncu kamu binası (liman, ambar, kervansaray, su yolu) kendisi kurar.
- Millet ağları: Ermeni tüccar ipek ve kervan binalarına, Rum tüccar gemi ve sabunhaneye, Yahudi sarraf kredi ve boyahaneye daha yatkın (ağırlık tablosu veride).

## 9. İçerik kapsamı

### 9.1 Mallar (66 hedef, dalga dalga)
- **Tarım ve hammadde (15):** buğday, arpa, darı, zeytin, üzüm, incir, pamuk, yün, susam, tütün, afyon, palamut, kökboya, kenevir, bal
- **Hayvan ve deniz (6):** koyun, ham deri, balık, süt, balmumu, donyağı
- **Doğal kaynak (5):** kereste, taş, kil, tuz, odun kömürü
- **Gıda işleme (9):** un, ekmek, bulgur, zeytinyağı, kuru üzüm, kuru incir, şarap, pekmez, peynir
- **Tekstil (8):** pamuk ipliği, bez, yün ipliği, aba, ipekli kumaş, boya, halat, yelken bezi
- **Zanaat (8):** tabaklanmış deri, pabuç, sabun, mum, tuğla-kiremit, çömlek, alet, bakır kap
- **Ağır ve devlet (2):** gemi, barut (devlet tekeli)
- **İthal ve lüks (10):** ham ipek, pirinç, kahve, şeker, biber/baharat, İngiliz çuhası, Venedik camı, kâğıt, demir, Uşak halısı
- **Hizmet (3):** taşımacılık, kahvehane, hamam

### 9.2 Olay havuzu (v1 hedef ~40, ilk 8)
Celali göçü (1595-1610), veba salgınları (sürekli), Toskana ve Malta korsanları, akçe tağşişi (1585 sonrası), IV. Murad'ın tütün ve kahvehane yasağı (1633), Girit Savaşı ve Venedik ablukası (1645-1669), büyük İzmir depremi (1688), kuraklık/çekirge/kötü hasat (mevsimsel).

## 10. Arayüz (Godot)
- **Üst bar:** tarih ve mevsim, hazine ve haftalık değişim, akçe ayarı, nüfus, 6 zümre memnuniyet simgesi, hız düğmeleri.
- **Sol panel (sekmeli):** Pazar (mal, fiyat, 12 haftalık mini grafik, arz/talep), Bütçe, Kararlar (vergiler, narh, ihracat yasakları, ambarlar).
- **Orta:** resimli sabit şehir görünümü. Binalar slotlara sprite olarak yerleşir. Harita katmanları: fiyat, millet, memnuniyet, mülkiyet.
- **Sağ panel:** seçili bina / pop / zümre detayı (sahibi, işçiler, yöntem, kâr, ücret).
- **Alt:** olay kartları ve bildirimler. Kriz kartı açılınca oyun duraklar.
- **Önizleme:** her karar düğmesinin yanında "tahmini etki" (fiyat ve zümre değişimi), 5.2 önizleme hesabıyla.

## 11. Kilometre taşları

**M0 · İskelet**
.NET çözümü: `Sim`, `Sim.Tests`, `Sim.Cli`; Godot projesi `game/`. JSON yükleyici, `SimState`, `SimRandom`, haftalık tick döngüsü (boş adımlar). CLI: `sim run --city izmir_1600 --years 1` çalışır.

**M1 · Pazar çekirdeği (6 gıda malı)**
Mallar: buğday, arpa, un, ekmek, balık, zeytinyağı. Binalar: tarla, değirmen, fırın, balıkçı, yağhane. 5 meslek: çiftçi, balıkçı, kalfa_çırak, esnaf_ustası, hamal. Veriler: bölüm 14. Adım 2, 4, 7, 8, 9, 11 (5.2, 5.3, 5.8). Testler: fiyat formülü, ikame, servet değişimi. CLI 10 yıl koşup `prices.csv`, `pops.csv` üretir.

**M2 · Denge aracı**
`sim balance --years 100 --seeds 20`: fiyatların baz fiyatın %25-%175 aralığında kalıp kalmadığını, nüfusun çökmediğini, hazinenin patlamadığını raporlayan özet. Bundan sonraki her kilometre taşı bu testten geçmeli.

**M3 · Hibrit katman**
Ambar ve çürüme, sezonluk hasat, narh ve karaborsa, dış pazar ve 2 rota (İstanbul, Venedik), ihracat yasağı, gümrük vergisi.

**M4 · Toplum ve siyaset**
14 meslek, 5 millet, cizye ve diğer vergiler, 6 zümre, mübayaa, iltizam, göç. Yatırım yapay zekâsı ve izin başvuruları.

**M5 · Olay motoru**
Koşul ve etki tipleri, 8 tarihi olay, aylık kriz kartı akışı.

**M6 · Godot arayüzü (yer tutucu görsellerle)**
Üst bar, sol/sağ paneller, olay kartı, harita katmanları; şehir görünümü için düz renkli yer tutucu arka plan ve slot kutuları. Kaydet/yükle.

**M7 · İçerik dalgaları**
Tekstil → zanaat → inşaat → ihracat/lüks → hizmet; her dalgadan sonra M2 denge testi.

**M8 · Sanat**
Resimli şehir arka planı, bina sprite'ları, arayüz kaplamaları (ayrı iş, tasarım panosu sonra).

## 12. Kod kuralları
- C# 12, nullable açık, `Sim` içinde `float` değil `double`; para birimi akçe, `long` (tam sayı) olarak tutulur.
- Her sistem bir sınıf ve tek bir `Step(SimState s)` metodu; tick sırası `TickRunner` içinde açıkça listelenir.
- Godot tarafı Sim durumunu sadece okur; oyuncu kararları `PlayerCommand` nesneleriyle Sim'e gönderilir (Tüccar modu ve kayıt tekrarı için gerekli).
- Her yeni formül için birim testi.

## 13. Açık sorular (tasarım sohbetinde karara bağlanacak)
- 40 olayın tam metinleri ve etki sayıları
- 11 dış pazarın tam fiyat tabloları (M3'te İstanbul ve Venedik yeterli)
- Sanat ve ses yönü ayrıntıları

## 14. M1 verileri: İzmir 1600 başlangıcı (onaylandı)

Başlangıç tipi: tarihi küçük kasaba, oyun duraklatılmış açılır, başta kriz yok (Victoria mantığı).
Birim: 1 tahıl birimi = bir kişinin haftalık ekmeklik ihtiyacı (~3,5 kg). Fiyatlar akçe/birim, oyun birimi.

### 14.1 Mallar
| id | ad | base_price | ikame grubu | kişi başı haftalık |
|---|---|---|---|---|
| wheat | Buğday | 6 | — (girdi) | — |
| barley | Arpa | 4 | staple_grain | grup içinde |
| flour | Un | 8 | staple_grain | grup içinde |
| bread | Ekmek | 10 | staple_grain (tercih edilen) | grup toplamı 1,0 |
| fish | Balık | 12 | fish_cheese | 0,15 |
| olive_oil | Zeytinyağı | 15 | fat | 0,10 |

### 14.2 Binalar (seviye başına, haftalık)
| id | işçi | girdi | çıktı |
|---|---|---|---|
| wheat_farm | 10 ciftci | — | 40 wheat |
| barley_farm | 10 ciftci | — | 50 barley |
| olive_grove_press | 10 ciftci | — | 25 olive_oil |
| water_mill | 4 kalfa_cirak | 200 wheat | 180 flour |
| bakery | 1 esnaf_ustasi + 4 kalfa_cirak | 90 flour | 100 bread |
| fishing_boat | 5 balikci | — | 15 fish |
| port | 76 hamal (sabit, M1'de üretimsiz, ücreti hazineden) | — | — |

### 14.3 Başlangıç pop'ları (işçi oranı %40)
| meslek | millet | kişi | işçi | servet |
|---|---|---|---|---|
| ciftci | muslim | 800 | 320 | 18 |
| ciftci | rum | 475 | 190 | 20 |
| balikci | rum | 250 | 100 | 22 |
| hamal | muslim | 190 | 76 | 12 |
| kalfa_cirak | muslim | 180 | 72 | 25 |
| esnaf_ustasi | muslim | 18 | 7 | 45 |
| esnaf_ustasi | rum | 12 | 5 | 45 |
| **toplam** | | **1.925** | **770** | |

### 14.4 Başlangıç binaları (seviye)
wheat_farm 30, barley_farm 16, olive_grove_press 5, water_mill 6, bakery 12, fishing_boat 20, port 1.

### 14.5 Beklenen denge (test için)
- Tahıl: üretim 1.200 ekmek + 800 arpa = 2.000, talep ~1.925 → hafif fazla, ekmek fiyatı baz civarı.
- Balık: 300 / 289 → dengede.
- Zeytinyağı: 125 / 193 → **bilerek kıt**; fiyat baz üstüne çıkmalı, ilk yatırım başvurusu yağhane olmalı.
- Çiftçi işçisi ~22-24 akçe/hafta kazanır, ailesini ekmekle beslemek ~25 akçe → yoksul çiftçiler arpaya kaymalı.
M1 kabul testi: 10 yıllık koşuda bu dört davranış CLI raporunda görülmeli.

## 15. Dış pazarlar (onaylandı)

11 pazar. Uzak pazarlara doğrudan gemi yok: mallar aracı pazarlardan geçer, `delay_weeks` gecikmeli gelir, her aracıda `markup` eklenir.

| id | pazar | yol | İzmir'den alır | İzmir'e satar | özel |
|---|---|---|---|---|---|
| istanbul | İstanbul | deniz | buğday, arpa, zeytinyağı, kuru üzüm, sabun | kahve, şeker, pirinç, barut | iaşe kotası, mübayaa |
| venice | Venedik | deniz | pamuk, kuru üzüm, ham ipek, palamut, balmumu | cam, kâğıt, ipekli | 1645-69 kapalı |
| marseille | Marsilya | deniz | pamuk, iplik, ham ipek, palamut | yünlü kumaş, boya | ahidname gümrüğü |
| london | Londra (Levant Şirketi) | deniz | kuru üzüm, ham ipek, iplik | İngiliz çuhası | ahidname gümrüğü |
| amsterdam | Amsterdam | deniz | ham ipek, pamuk, palamut | baharat, yünlü kumaş | 1612'den sonra açılır |
| alexandria | İskenderiye | deniz | sabun, kereste, kuru incir | pirinç, kahve, şeker, keten | korsan riski yüksek |
| persia | İran kervanı | kara | bez, yünlü kumaş, gümüş | ham ipek | Ermeni ağı bonusu; savaşta kesilir |
| india | Hindistan | dolaylı (Kızıldeniz-Kahire veya Basra-Halep), 8-16 hf | gümüş, yünlü kumaş, kahve | Hint pamuklu kumaşı, çivit, biber | aracı markup |
| china | Çin | dolaylı (İran/Hindistan) | gümüş | porselen, ravent | çok pahalı, düzensiz |
| north_africa | Cezayir, Tunus, Trablusgarp | deniz | kereste, bez, barut | tahıl, deri, yağ, ganimet malları | korsanlık |
| sub_saharan | Sahra ötesi Afrika | dolaylı (Kahire) | bez, bakır kap, cam boncuk | altın, fildişi, arap zamkı | altın para arzını etkiler |

- Fiyat hareketi: haftalık rastgele yürüyüş ±%1, yıllık %1-2 tarihi enflasyon eğilimi, olay şokları.
- Mevsim: deniz rotaları Mart-Ekim %100, kışın %50 kapasite.
- Katalog 71 mal: bölüm 9.1'e hint_cloth, indigo, porcelain, gold, ivory eklenir.

M3 başlangıç dış fiyatları:
| mal | İzmir baz | istanbul | venice |
|---|---|---|---|
| wheat | 6 | 8 | 12 (yasak → kaçak) |
| barley | 4 | 5 | — |
| flour | 8 | 10 | — |
| fish | 12 | 13 | — |
| olive_oil | 15 | 16 | 19 |

## 16. Kurallar (onaylandı, geçici: kullanıcı ileride değiştirebilir)

**Kanun sabit, uygulama oyuncunun.** Oyuncu kanunu değiştiremez; her kural için uygulama sıkılığı seçer: `lax` (gevşek), `normal`, `strict` (sıkı). Gevşek = gelir/memnuniyet artar ama `inspection_risk` birikir; sıkı = düzen ama kayıp gelir ve öfkeli zümreler.

Her kural bir yetki alanına bağlı veri dosyasıdır: `data/rules/<jurisdiction>/*.json` (v1: `ottoman`; ileride `venice`, `mughal`...).
```json
{ "id": "memnu_meta", "jurisdiction": "ottoman", "name": "Yasak mallar",
  "goods": ["wheat","barley","gunpowder","timber"], "applies_to_millets": ["frenk"],
  "enforcement": {
    "lax":    { "smuggling_share": 0.6, "bribe_income_pct": 0.05, "inspection_risk_weekly": 0.004, "zumre": {"tuccarlar": 2, "frenk_konsolosluklari": 3} },
    "normal": { "smuggling_share": 0.25, "inspection_risk_weekly": 0.001 },
    "strict": { "smuggling_share": 0.05, "enforcement_cost_weekly": 40, "zumre": {"frenk_konsolosluklari": -3, "tuccarlar": -2} } } }
```
v1 kuralları (12): memnu_meta (yasak mallar; kaçakçılık = iç/dış fiyat farkıyla orantılı), istanbul_iase (yıllık tahıl/yağ kotası, sabit fiyat), narh_ihtisab, ahidname_customs (değiştirilemez), lonca_izni, para_vakfi_faiz (%10-15 meşru faiz, kredi kaynağı), cizye, sarap, ciftbozan_resmi (köylü göçünü yavaşlatır), vakif_mali (satılamaz), darphane_yabanci_gumus (aslanlı guruş akışı akçe değerini etkiler), iltizam.

Olay havuzu (~40): Doğa (1688 deprem, veba, kuraklık, çekirge, sert kış, çarşı yangını), Savaş (İran 1603-12 ve 1623-39, Girit 1645-69, Çanakkale ablukası 1648-56, Kutsal İttifak 1683-99), Siyaset (Celali 1595-1610, yeniçeri isyanı, müfettiş, sadrazam vergi baskısı, kadı azli), Ekonomi (tağşiş, aslanlı guruş akını, konsolosluk açılışları, Hollanda ahidnamesi 1612, ipek fiyat çöküşü, Hint kumaşı akını), Toplum (Kadızadeliler 1630-80'ler, 1633 tütün ve kahvehane yasağı, Sabetay Sevi 1665-66), Deniz (Malta/Toskana baskını, Kuzey Afrika ganimeti, fırtına, karantina).

## 17. Kazanma ve kaybetme (onaylandı)

- **Oyun 1700'de biter** ve skorla sonuçlanır (Victoria mantığı): nüfus, toplam servet, ticaret hacmi, itibar, tamamlanan hedefler. Son ekranda şehrin hikâyesi ve grafikler. 1700 sonrası serbest devam seçeneği.
- **İtibar (0-100):** İstanbul'un gözündeki itibar. Düşüren: irsaliye eksik, iaşe kotası tutmadı, büyük isyan, müfettiş raporu, güçlü zümre şikâyeti. Yükselten: kota ve vergide fazlalık, hedef kartları, krizleri iyi yönetme.
- **Görev dönemi:** Her 3 yılda bir değerlendirme. İtibar < 30 ise azil → oyun biter. Ayrıca itibar herhangi bir anda 10'un altına düşerse anında azil.
- **Hedef kartları:** isteğe bağlı, aynı anda birkaçı açık, ödül verir (ör. ilk Frenk konsolosluğunu çek, nüfus 5.000, bir veba yılını kıtlıksız atlat, kervansaray + bedesten kur, Girit Savaşı'nda iaşeyi aksatma). Veri dosyası: `data/goals/*.json`.
- **Modlar:** Normal (azilde son değerlendirmeden yükle) ve Demir (azil kesin son). Sandbox modu sonra.

## Balance score revision
Score uses population + household wealth sum / 10 + settled trade quantity / 100 + reputation * 100 + goals + 1200 * log10(1 + max(0, treasury - debt) / 10000), truncated once. All numerical weights are provisional. Grain harvest damage applies to the next wheat and barley harvest at week 25, then expires. Save version 3 migrates earlier active damage.

## Fiscal difficulty revision
Remittance uses trailing assessed tax revenue (55%, minimum 500 akçe); war demands, relief, arrears, inspections and rebuilding follow the provisional formulas in docs/BALANCE_PATHS.md. Save version 4 migrates older fiscal ledgers at zero, preserving existing inspection findings as probation. Event option position never grants reputation.

## Workforce and demographic revision
Investors retain four ranked alternatives. Staffing checks expected occupied jobs, with at least half of candidate jobs staffable; forecasts account for wages, input shortages, sales and prospective export demand. Occupational training, apprenticeship and fractional vital/migration rates follow the provisional formulas in docs/BALANCE_PATHS.md. Save version 5 migrates state and checkpoints and supports the previous catalogue through an exact fingerprint upgrade. Disaster relief and inspection restitution are exposed in city decisions. The final measured survival and diversity targets are not met; rules are implemented but further calibration remains necessary.
