# İzmir’den dünya haritasına

Şehirde tekerlekle kamera sınırını geçince Ege açılır. Birkaç kademe sonra arazi kâğıt haritaya dönüşür. M dünyaya geçer veya İzmir’e döner. Atlas açıkken Esc ve Home da geri döner. Sol veya orta tuşla sürükle, bir yer seçerek bilgilerini gör, çift tıklayarak odaklan. İzmir’e çift tıklamak yerel sahneyi açar.

## Görsel çalışma devri

- WorldAtlas.cs şehir girdisini dinler. Harita yalnızca simülasyonu okur. Yerel 3D liman ayrı bir çalışma olduğundan kamera bulunmayan sürümde ilk uzaklaşma adımı atlası açar.
- Atlas.gdshader Ege’de yüksekliği araziye dönüştürür. Ascent.gdshader şehir geçişini yumuşatır. Chart.gdshader uzak ölçekte 2D haritayı çizer ve bu ölçekte 3D atlas çizimi durur.
- Oyun verisindeki dört şehir ile ticaret noktaları ayrı gösterilir. Bölge konumları temsilidir. Yeni şehirler için Places listesine koordinat ekle. 1600 siyasi sınırları modellenmedi. Şehirdeki yerel kamera ile bölge ayrı sahnelerdir.
- Godot 4.5.1 .NET ile derleme, --smoke-test, --city-preview ve --atlas-preview geçti. Görsel deneme için depo kökünde .tools klasörü oluştur ve grafik modunda Godot çalıştır. Örnek argümanlar `--path game --fixed-fps 30 --write-movie ../.tools/Izmir-Ege.avi -- --atlas-preview`. Deneme haritaya çıkışı, Bursa seçimini, tüm etiketlerin yerleşimini ve dönüşü kontrol eder.

## Oyundaki dünya haritası

- `game/Scripts/UI/WorldSheet.cs` haritayı, `world.gdshader` ülke vurgusunu, deniz parıltısını ve bulutları çizer.
- `tools/maps/bake_world.py` Relief.jpg ile `tools/maps/political_1600.jpg` dosyasından üç çıktı üretir: `world.jpg` (6000 × 3120), `world_realms.png` (kırmızı kanal ülke numarası, yeşil kanal su) ve `world_names.json`.
- Kâğıt `WorldSheet.Earth` dikdörtgenidir: eski 1600 × 960 birimlik çizimin 800 birim batısından ve 112 birim kuzeyinden başlar, 2400 × 1248 birimdir (127° B – 167° D). `Place` değişmedi, eski koordinatlar aynen geçerlidir. Eski politik kâğıt Amerika'yı içermez; oradaki halklar `bake_world.py` içindeki PEOPLES (merkez noktaları) ve CROWNS (İspanyol ve Portekiz yönetimindeki yerler) listelerinden boyanır. Halkların yeri bilinen yurtlarına göredir, aralarındaki çizgiler oyun varsayımıdır.
- Çalıştırma: `blender --background --factory-startup --python tools/maps/bake_world.py -- tools/maps/political_1600.jpg game/Art/UI/Maps/labels.json <çıktı klasörü>`
- Boylam ve enlemden arayüz konumuna: x = 236,863 + 8,15123 × boylam, y = 563,034 − 7,50625 × enlem.
- İsveç, Sibirya, Kamçatka ve Babür sınırları elle düzeltildi. Ülke sınırları ve ticaret yolları oyun varsayımıdır, belgelenmiş 1600 sınırları değildir.

## İzmir çevresinin haritası

- `game/Scripts/UI/AegeanSheet.cs` sancak haritasını çizer. Kaydırma, yakınlaşma, rota çizgisi, gemi ve deve gibi ortak kısımlar `PaintedSheet.cs` içindedir; dünya haritası da onu kullanır.
- `tools/maps/bake_aegean.py` gerçek yükseklik ve deniz dibi verisinden (`Aegean.png`) `aegean.jpg` (4000 × 2400), `aegean_realms.png` ve `aegean.json` üretir. Nehirler suyun akış yönünden, yollar kasabalar arasındaki en kolay araziden hesaplanır.
- Çalıştırma, yaklaşık iki dakika: `blender -b --factory-startup --python tools/maps/bake_aegean.py -- <çıktı klasörü>`. Sona `1` eklenirse 40 saniyede küçük bir deneme çizer.
- Boylam ve enlemden konuma: x = -4137,642 + 179,8709 × boylam, y = 9276,953 − 229,0776 × enlem. Yeni kasaba `TOWNS`, yeni yol `ROADS` listesine eklenir.
- Kasabaların yeri gerçek koordinattır. Sancak sınırları (`tools/maps/sanjaks_1600.png`), yollar, ormanlar ve tarlalar oyun varsayımıdır. Bugünkü baraj gölleri ve kıyı dolguları yükseklik verisinden geldiği için haritada görünebilir.

## Coğrafi veriler

- Relief.jpg — [Natural Earth II, 1:50m](https://www.naturalearthdata.com/downloads/50m-raster-data/50m-natural-earth-2/), NE2_50M_SR_W, 8192 × 4096, public domain.
- Aegean.png — [Mapzen Terrain Tiles](https://registry.opendata.aws/terrain-tiles/), 2026-12-15, AWS Open Data, elevation-tiles-prod/terrarium/8, x 143–150, y 94–101. RGB yükseklik verisi kayıpsız saklanmalıdır. [Kaynaklar](https://github.com/tilezen/joerd/blob/master/docs/attribution.md)
- Europe terrain data produced using Copernicus data and information funded by the European Union - EU-DEM layers.
- Global ETOPO1 terrain data U.S. National Oceanic and Atmospheric Administration.
- United States 3DEP (formerly NED) and global GMTED2010 and SRTM terrain data courtesy of the U.S. Geological Survey.
## Şehir ve harita arasındaki geçiş

`UI/Passage.cs` ve `Art/passage.gdshader`: kamera uzaklık sınırına yaklaşınca bulutlar kenarlardan toplanır; tekerlek bir kez daha çevrilince alt şerit söner, görüntü merkeze doğru bulanıklaşır, deniz renginden geçer ve harita yavaşça durulur. Şehre dönüşte kamera bulutların arasından alçalır. Tekerlek hedef uzaklığı değiştirir, kamera oraya kayar (`CityView.Glide`). Dünya haritasında açık deniz koyulaşır, kıyıda köpük, üstte ince bulutlar vardır.

`--fixed-fps 25 -- --motion-tour=<klasör>` menü ve harita geçişlerini kare kare PNG olarak yazar; harita açılmazsa 1 ile çıkar.
