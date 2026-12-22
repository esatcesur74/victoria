# Şehir önizlemeleri

İzmir açıkken F2 Venedik, F3 Amsterdam, F4 İsfahan ve F6 Surat sahnesini açar. F5 kayıt için ayrılmıştır. Önizlemede ok tuşları veya alt şeritle şehir değiştirilebilir. Sol tuşla sürükle, sağ tuşla döndür, tekerlekle yaklaş veya uzaklaş. Esc ile İzmir'e dön. Önizleme mevcut oyunu duraklatmaz. Gezinirken zamanın ilerlememesi için önce oyunu duraklat.

Sahneler ölçeği ve tarihi yapıları yorumlayan 3D taslaklardır. Yeni kampanya seçimi, yerel yönetim ve ayrı ekonomi verisi INT-20 ile INT-21 kapsamında açıktır.

## Görsel devir

- CityView.Gallery.cs önizleme kamerasını ayrı bir 3D dünyada tutar. Kamera ve model seçimi kayıt verisini değiştirmez.
- Port.Regions.cs dört şehrin kıyı haritasını, arazisini, rıhtımlarını ve köprülerini kurar. Port.Cities.cs şehir planlarını ve anıt yapıları, Port.Izmir.cs İzmir'i, Port.Streets.cs sokakları ve cepheye dizilen evleri, Port.Homes.cs beş bölgenin ev tiplerini, Port.Nature.cs ağaç ve kayaları, Port.Light.cs gökyüzü görünürlüğü haritasını üretir.
- Port.Relief.cs yükseltileri (tepe, tümsek, basamaklı kayalık, dağ), Port.Meadow.cs otları, korulukları ve ağaçlı yolları, Port.Life.cs sürüleri, kervanları, bostanları, baca dumanını ve kuşları kurar. Tarla ve bitkiler kaba arazi hücresinin altında kalmasın diye `Lay` yüksekliğini kullanır.
- Görünmeyen dünya çizilmez: harita, tam ekran menü veya başka bir şehir açıkken İzmir sahnesi gizlenir.
- Yerleşim önce sokağı çizer, sonra evleri iki yanına dizer. Çakışma `plan` doluluk haritasıyla önlenir. Yeni bir yapı eklerken önce `Claim`, sonra çizim çağrılmalıdır.
- Port.Fleet.cs yük mavnası, gondol, üçgen yelkenli ve çift direkli tekneyi üretir. Büyük ticaret gemileri taranmış modellerdir.
- [Doku, model ve gökyüzü kaynakları](../game/Art/City/SOURCES.md). Yapıların ölçüsü, konumu ve sayısı yorumdur, ölçülü bir rekonstrüksiyon değildir.
- Işık yarı pozlamada hesaplanır, atmosphere.gdshader AgX eğrisiyle geri açar. Yeni malzemelerde renkler gerçek yüzey rengi olarak verilmelidir.
- Godot .NET ile `--path game -- --regional-preview` dört şehri sırayla yükler ve İzmir'e dönüşü kontrol eder. Grafik modunda önceden oluşturulmuş `.tools` klasörüne her şehir için PNG yazar. `--city-preview` ve `--smoke-test` İzmir seçimini ve simülasyonu doğrular.
