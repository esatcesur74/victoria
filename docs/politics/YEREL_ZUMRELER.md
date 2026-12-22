# Şehre özgü zümreler (POL-02)

Durum: deneme. Sayılar oyun dengesi varsayımıdır. Tarihsel nüfus, güç veya vergi verisi olarak okunmamalı. Şehirlerin zümre bileşiminin tarihsel dayanağı ayrıca araştırılmalı.

## Kural

Uydu şehirlerin her birinin kendi zümre karışımı var. İzmir'in `EstateSystem` zümrelerine dokunulmaz.

| Şehir | Ağırlıklar (başlangıç) |
|---|---|
| İstanbul | yeniçeri 0,40 · ulema 0,30 · loncalar 0,20 · tüccarlar 0,10 |
| Bursa | tüccarlar 0,45 · loncalar 0,35 · ulema 0,15 · yeniçeri 0,05 |
| Selanik | yeniçeri 0,50 · loncalar 0,30 · tüccarlar 0,10 · ulema 0,10 |

Her hafta her zümrenin memnuniyeti hedefe doğru en çok 2 puan kayar. Hedef 50 + tepki:

| Zümre | Ağır vergi (levy) | Hafif vergi (relief) | Merkez payı %30 / %10 | Diğer |
|---|---|---|---|---|
| Tüccarlar | −15 | +10 | −8 / +6 | Yol +8 |
| Loncalar | −8 | +6 | – | Kıtlık en çok −10, her genişleme −4 |
| Yeniçeri | +20 | −20 | +8 / −8 | Hizmet borcu −15, kıtlık en çok −10 |
| Ulema | 0 | +4 | – | Kıtlık en çok −15, merkez avansı borcu −6 |

Şehir desteğinin siyasi hedefi `60 + 1,2 × Σ ağırlık × (memnuniyet − 50)`. Bu, eski tekdüze vergi ve merkez payı terimlerinin yerini alır. Kıtlık terimi (`−40 × kıtlık`) ekonomide kalır. Tarafsız zümreler eski dengeli hedefi (60) verir.

## Sonuçlar

- Aynı ağır vergi Selanik'te desteği artırır, Bursa'da düşürür. Hafif vergide tersi olur.
- Merkez payını %30'a çıkarmak İstanbul'da desteği artırır, Bursa'da düşürür. Bu yüzden itiraz (%30 ve destek < 50) daha çok Bursa'da çıkar. İtiraz bildirimi en çok küsen zümreyi adıyla verir.
- Ağırlığı en az 0,20 olan ve memnuniyeti 30'un altına düşen loncalar veya tüccarlar merkezin ortak yatırım ödeneğini veto eder.
- Ağırlıklar kalıcı değil. Tamamlanan her genişleme loncalara +0,05, tamamlanan yol tüccarlara +0,08 ekler (sonra toplam 1'e normalleşir). Oyuncu yatırımla şehrin siyasi karakterini değiştirir.

## Yerel kriz (POL-03)

Ağırlığı en az 0,20 olan bir zümrenin memnuniyeti 13 hafta üst üste 15'in altında kalırsa 4 haftalık karar açılır (`city_crisis`):

| Seçenek | Bedel | Sonuç |
|---|---|---|
| Taviz | 200 + 600 × ağırlık akçe | Zümre 45'e çıkar, rakibi −5 |
| Bastır (yeniçeri ≥ 0,30 ve ≥ 40) | 150 akçe | İtibar −1, şehir desteği −5, isyancı zümre ağırlığı −0,05 |
| Bastır (garnizon zayıf) | 150 akçe | İtibar −3, merkez payı 26 hafta yarıda |
| Bekle / süre dolar | – | Merkez payı 13 hafta yarıda |

Yeniçeri ayaklanması bastırılamaz. Açık kriz varken yeni kriz açılmaz.

## Himaye komutu

`city_patron` (hedef şehir, seçim zümre). Şehir hazinesinden `150 + 300 × ağırlık` akçe ödenir. Zümre 26 hafta +15 tepki alır. Rakip zümre aynı süre −6 alır: tüccarlar ↔ loncalar, yeniçeri ↔ ulema (oyun varsayımı). Bir şehirde aynı anda tek himaye olur. Yerel hizmet borcu varken verilemez.

Örnek: Selanik'te hafif vergi tutup yeniçeriyi himayeyle yatıştırmak mümkün. Bedeli yerel hazine ve küsen ulema.

## Kayıt uyumluluğu

`CityEconomy.Estates` yeni alan. Yeni oyunlarda `EnsureCities` doldurur. Eski kayıtlarda boş kalır ve şehir eski tekdüze kuralla devam eder. Kayıt sürümü ve içerik parmak izi değişmedi; ağırlıklar bu yüzden şimdilik kodda (`LocalEstates.ForCity`). `data/` altına taşınması INT-01 kararıdır.

## Doğrulama

- `dotnet test src/Sim.Tests -c Release -m:1`: 365/365 geçti. Yeni testler `LocalEstateTests` (15).
- Bölgesel koşu (`balance --scenario full --years 100 --seed 1 --seeds 5 --policy regional`), 100 yıl ortalama şehir desteği:

| | İstanbul | Bursa | Selanik | Sonuç |
|---|---|---|---|---|
| Önce (dd220cb) | 61,7 | 60,1 | 69,6 | 4/5 geçti, 2 numara 1676'da itibar < 10 |
| Sonra | 59,0 | 57,5 | 52,3 | 4/5 geçti, 2 numara 1675'te üç yıllık değerlendirmede itibar < 30 |

Selanik düşüşünün nedeni: `HeadlessPolicy` 0. haftada Selanik için `relief` seçiyor (satır 167). Yeni kuralda bu, ağırlığın yarısını tutan yeniçeriyi küstürüyor. Otomatik oyuncu yeni kuralı bilmiyor; insan oyuncunun önündeki seçim tam olarak bu.

## Göç ve yerel temsil doğrulaması (POL-43)

- Nüfus kazanan şehirde tüccar olumlu, loncalar olumsuz; kaybeden şehirde ulema ve loncalar olumsuz etkilenir. Zümre ağırlıkları göçle değişmez, toplamı 1 kalır; göç etkisi ±15 ile sınırlı.
- Göç yokken her zümrenin göç terimi 0'dır; tepki göçsüz kopyayla birebir aynıdır.
- Kaydedilip henüz hissedilmemiş bir göç, yüklemeden sonra bir kez hissedilir (`SeenMigration` kayıtta).
- Nüfus hesapları değiştirilmedi. Sıra: şehir zümreleri adımı göç kaydından önce koşar; kayıt bir sonraki hafta hissedilir.
