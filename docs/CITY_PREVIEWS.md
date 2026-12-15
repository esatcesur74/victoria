# Şehir önizlemeleri

İzmir açıkken F2 Venedik, F3 Amsterdam, F4 İsfahan ve F6 Surat sahnesini açar. F5 kayıt için ayrılmıştır. Önizlemede ok tuşları veya alt şeritle şehir değiştirilebilir. Sol tuşla sürükle, sağ tuşla döndür, tekerlekle yaklaş veya uzaklaş. Esc ile İzmir'e dön. Önizleme mevcut oyunu duraklatmaz. Gezinirken zamanın ilerlememesi için önce oyunu duraklat.

Sahneler ölçeği ve tarihi yapıları yorumlayan 3D taslaklardır. Yeni kampanya seçimi, yerel yönetim ve ayrı ekonomi verisi INT-20 ile INT-21 kapsamında açıktır.

## Görsel devir

- CityView.Gallery.cs önizleme kamerasını ayrı bir 3D dünyada tutar. Port.Regions.cs arazi, kanallar, meydanlar, yollar ve bina yerleşimlerini üretir. Kamera ve model seçimi kayıt verisini değiştirmez.
- Port.Fleet.cs yük mavnası, gondol, kare yelkenli ticaret gemisi ve çift direkli üçgen yelkenli üretir. Eski tek direkli model Port.cs içinde korunur. Modeller dönem çağrışımlı özgün yorumlardır. [Rijksmuseum katalog kaydı](https://www.rijksmuseum.nl/en/collection/publication/17th-century-Dutch-merchant-ships-text-photos-and-plans-for-the-ship-modeler--271e75c8e8553ce7bab118cd664aff24) ve [Greenwich deniz müzesi tekne modeli](https://www.rmg.co.uk/collections/objects/rmgc-object-6915) biçim referanslarıdır. İkinci örnek daha geç tarihlidir.
- gulf.gdshader kıyı ve su temasını, port.gdshader [yüzey dokularını](../game/Art/Surfaces/SOURCES.md) işler. Tekne izleri gövde çevresinde yaklaşık hesaplanır. Şehirlerin gemileri demirdedir.
- Godot .NET ile `--path game -- --regional-preview` dört şehri sırayla yükler ve İzmir'e dönüşü kontrol eder. Grafik modunda önceden oluşturulmuş `.tools` klasörüne her şehir için PNG yazar. `--city-preview` ve `--smoke-test` İzmir seçimini ve simülasyonu doğrular.
