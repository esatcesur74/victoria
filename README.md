# İzmir 1600

1600–1700 Osmanlı Ege’sinde geçen, tek şehir ölçeğinde bir ekonomi simülasyonu. Şehrin yöneticisi olarak vergi, narh, gümrük, ambar ve imar izinleri üzerinden ekonomiye yön verirsiniz. Özel işletmeleri tüccarlar ve vakıflar kurar.

Saf C# motoru Godot’dan bağımsızdır. İçerik JSON dosyalarından yüklenir; rastgelelik kaydedilebilir tek bir seed üzerinden yürür. Oyun haftalık hesaplanır ve duraklatılmış başlar.

## Başlatma

Gerekenler: .NET SDK 8 ve Godot 4.5.1 **.NET** sürümü.

```powershell
dotnet build Victoria.sln --configuration Release
dotnet test Victoria.sln --configuration Release
dotnet build game/Victoria.csproj
```

Godot’da `game/project.godot` dosyasını açın ve F6/F5 ile sahneyi çalıştırın. Çalıştırılabilir dağıtımda `data/` klasörü uygulamanın yanında bulunmalıdır. Godot’nun standart sürümü C# projelerini çalıştırmaz.

Oyunda 1×, 2× ve 4× hızları, Space ile duraklatma, F5 ile kayıt ve F9 ile yükleme bulunur. Kayıtlar Godot’nun uygulamaya özel kullanıcı klasöründedir. Şehirde bir slota tıklamak bina veya kamu yatırımı ayrıntısını açar. Pazar satırları seçili malın ayrıntısını gösterir. Kararlar sekmesindeki narh düğmelerinin üzerinde bekleyerek tahmini fiyat/zümre değişimini görebilirsiniz. Krizler zamanı durdurur; bir seçenekten sonra oyuncu zamanı yeniden başlatır.

## Ekransız çalıştırma

```powershell
dotnet run --project src/Sim.Cli -- run --city izmir_1600 --years 1
dotnet run --project src/Sim.Cli -- run --years 10 --scenario m1 --output reports/m1
dotnet run --project src/Sim.Cli -- balance --years 100 --seeds 20 --scenario m1 --output reports/balance-m1
dotnet run --project src/Sim.Cli -- balance --years 100 --seeds 20 --output reports/balance-full
dotnet run --project src/Sim.Cli -- run --years 1 --save saves/city.json
dotnet run --project src/Sim.Cli -- run --years 1 --load saves/city.json
```

`run` fiyat ve nüfus satırlarını `prices.csv`, `pops.csv` dosyalarına akıtır. Her komut `balance.csv` üretir. Ondalık ayıracı noktadır. `--seed` ilk seed’i, `--seeds` denge koşusu sayısını belirler. Geçersiz seçenekler 2, başarısız denge koşusu 1, başarılı koşu 0 dönüş kodu verir.

`m1`, onaylanan altı gıda malını ve temel ekonomi sistemlerini kullanır. `full` mevsimsel ambarı, dış ticareti, siyaseti, yatırımı ve olayları açar. CLI’de `run` varsayılan olarak `--policy baseline` kullanır: krizlerde ilk seçenek, başvurularda onay. `balance` varsayılan olarak `--policy caretaker` kullanır: işçi kapasitesini aşan yatırımları reddeder, mevsimlik ambar satışını ayarlar, yasak ihracatı sıkı denetler, köylü memnuniyeti en az 45 iken yeni göçü sınırlar, tağşişi reddeder ve üç isteğe bağlı hedef seçer. Politikalar yalnız oyuncu komutlarını kullanır; kararlar kayıt günlüğündedir. `--policy` ile açıkça değiştirilebilir. Etkileşimli oyunda tüm kararlar oyuncuya aittir.

Denge kontrolleri serbest fiyatın bazın %25–175 aralığını, başlangıç nüfusunun en az %25’inin hayatta kalmasını, hazinenin mutlak değerinin 1 trilyon akçeyi aşmamasını ve istenen sürenin tamamlanmasını denetler. İtibar nedeniyle görevden alınma başarısız koşu sayılır; rapor gizlemez. Her seed için yıllık nüfus, stok, itibar, iaşe oranı ve ihtiyaç karşılanması `annual-<seed>.csv` dosyasına yazılır. Başarısız koşuların durum dosyaları da rapor klasörüne kaydedilir.

## Kanunlar, ticaret ve görev dönemi

11 pazar; kara, deniz ve aracılı ticaret olarak tanımlıdır. Dolaylı yükler gecikmeyle gelir; aracılar fiyatı artırır. Dış fiyatlar seed’li haftalık ±%1 yürüyüş ve yıllık %1,5 eğilim kullanır. Hollanda hattı 1612’de açılır, Venedik 1645–1669 arasında kapanır. M3 için verilen İstanbul/Venedik başlangıç fiyatları uygulanır.

`data/rules/ottoman/` altındaki 12 kanun sabittir. Kararlar sekmesinde **gevşek / normal / sıkı** uygulama seçilir; ahidname oranı değişmez. Kaçakçılık, teftiş riski, iaşe kotası ve vakıf kredisi bu sistemle hesaplanır. Ambar saklama hizmetidir: hasat sahibinin malı satışa kadar üreticiye aittir; devlet tüm hasadı peşin satın almaya zorlanmaz.

İtibar 10’un altına inerse derhal; üç yıllık değerlendirmede 30’un altında kalırsa azil olur. Normal mod son değerlendirmeye dönüş sunar; Demir modda azil kesindir. Aynı anda en fazla üç isteğe bağlı hedef seçilebilir. 1700’de nüfus, servet, ticaret, itibar ve hedeflere dayalı skor, şehir hikâyesi ve yıllık grafikler gösterilir; ardından serbest devam seçilebilir.

## Yapı

| Dizin | İçerik |
|---|---|
| `src/Sim` | Tanımlar, haftalık motor, emirler ve kayıt |
| `src/Sim.Cli` | CSV raporu ve çok seed’li denge aracı |
| `src/Sim.Tests` | xUnit formül ve bütünleşme testleri |
| `game` | Türkçe Godot arayüzü ve sabit şehir görünümü |
| `data` | 71 mal, 54 bina, 11 pazar, 12 kanun, 6 hedef ve 9 olay (8 tarihsel/kriz, 1 konsolosluk başvurusu) |

Tasarım: [SPEC.md](SPEC.md). Sayısal varsayımlar ve açık noktalar: [docs/DESIGN_NOTES.md](docs/DESIGN_NOTES.md). GitHub Actions testleri ve denge raporlarını her push’ta üretir. Son sanat ve ses çalışması ayrı tasarım aşamasıdır; mevcut şehir görünümü yer tutucu çizimdir.

Doğrulanan sürüm ve sonuçlar: [docs/VERIFICATION.md](docs/VERIFICATION.md).
