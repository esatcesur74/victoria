# Şehir önizlemeleri

İzmir açıkken F2 Venedik, F3 Amsterdam, F4 İsfahan, F6 Surat, F7 İstanbul ve F8 Bursa sahnesini açar. Selanik ve sonraki şehirlere ok tuşlarıyla geçilir. F5 kayıt için ayrılmıştır. Önizlemede ok tuşları veya alt şeritle şehir değiştirilebilir. Sol tuşla sürükle, sağ tuşla döndür, tekerlekle yaklaş veya uzaklaş. Esc ile İzmir'e dön. Önizleme mevcut oyunu duraklatmaz. Gezinirken zamanın ilerlememesi için önce oyunu duraklat.

Sahneler ölçeği ve tarihi yapıları yorumlayan 3D taslaklardır. Yeni kampanya seçimi, yerel yönetim ve ayrı ekonomi verisi INT-20 ile INT-21 kapsamında açıktır.

## Görsel devir

- CityView.Gallery.cs önizleme kamerasını ayrı bir 3D dünyada tutar. Kamera ve model seçimi kayıt verisini değiştirmez.
- Port.Regions.cs dört şehrin kıyı haritasını, arazisini, rıhtımlarını ve köprülerini kurar. Port.Cities.cs şehir planlarını ve anıt yapıları, Port.Izmir.cs İzmir'i, Port.Streets.cs sokakları ve cepheye dizilen evleri, Port.Homes.cs pencere, çatı ve duvar parçalarını, Port.Homes.More.cs beş bölgenin ev tiplerini, Port.Surat.cs Surat planını, Port.Surat.Works.cs nehir kalesini, büyük camiyi, gümrük konağını, üç kemerli kapıyı, bahçeli türbeyi, taş rıhtımı ve karşı kıyıdaki Rander kasabasını, Port.Nature.cs ağaç ve kayaları, Port.Light.cs gökyüzü görünürlüğü haritasını üretir.
- Port.Relief.cs yükseltileri (tepe, tümsek, basamaklı kayalık, dağ), Port.Meadow.cs otları, korulukları ve ağaçlı yolları, Port.Life.cs sürüleri, kervanları, bostanları, baca dumanını ve kuşları kurar. Tarla ve bitkiler kaba arazi hücresinin altında kalmasın diye `Lay` yüksekliğini kullanır.
- Şehrin çevresi 76 birimden sonra `game/Art/City/Country/country_<şehir>.png` haritasına geçer (Country.cs, Port.Country.cs). Haritayı `tools/terrain/bake_country.py` Blender ile üretir: `blender --background --factory-startup --python tools/terrain/bake_country.py -- Venice <geçici klasör> <çıktı klasörü>`. Kırmızı ve yeşil kanal 16 bit yükseklik (−12…116), mavi su akışı, alfa tortudur. Kanallar veri taşıdığı için kayıplı sıkıştırma kullanılmamalı.
- `Horizon` araziyi 352 birime kadar iki kaba halkayla sürdürür, `Wilderness` uzak ormanı ve kayalıkları diker. Arazi köşeleri `CityMesh.Ground` içinde bir kez ve paralel ölçülür; hücreler köşeleri paylaşır.
- Gündüz genel ışığın %45’i gökyüzünden, gerisi sıcak gri bir renkten gelir (`CityView.Lighting`); yalnız gökyüzü kullanılınca gölgedeki beyaz duvarlar lacivert görünüyordu. Gece bütünü gökyüzündendir.
- Tek sahneyi sekiz açıdan çekmek için: `-- "--city-tour=<klasör>;<şehir>;<hafta>"`. Birden çok şehir virgülle ayrılır, şehir ve hafta isteğe bağlıdır.
- Görünmeyen dünya çizilmez: harita, tam ekran menü veya başka bir şehir açıkken İzmir sahnesi gizlenir.
- Yerleşim önce sokağı çizer, sonra evleri iki yanına dizer. Çakışma `plan` doluluk haritasıyla önlenir. Yeni bir yapı eklerken önce `Claim`, sonra çizim çağrılmalıdır.
- Yan yana iki ev aynı tipi almaz: `Form` seçiciyi konuma göre çalıştırır. Yeni ev tipi eklerken ilgili `...Form` yöntemine bir dal, ağırlık listesine bir sayı eklenir. Pencere ve kapılar `Pane` ile yazılır; derinliği port.gdshader içindeki 18 numaralı `Opening` katmanı hesaplar, geometriye üçgen eklemez.
- Mevsimler CityView.Seasons.cs içindedir. `Climate(şehir, hafta)` kar, buz, yağmur, kuru ot, ekin ve yaprak değerlerini simülasyonun haftasından üretir; simülasyona yazmaz ve kayda girmez. Kar yüzeyi season.gdshaderinc, çıplak ağaçlar trees_winter.webp ile çizilir. `WeekOnShow` ekran görüntüsü için başka bir haftayı gösterir.
- İklim: Amsterdam'da kar ve donan kanallar (buzda kayanlar yalnız o haftalarda görünür), Venedik'te birkaç hafta ince kar, İsfahan'da kuru soğuk kış ve karlı dağlar, İzmir'de yeşil ve yağmurlu kış, kar yalnız zirvelerde, Surat'ta kar yok, kurak bahar ve muson. Hafta sınırları oyun varsayımıdır, ölçülmüş iklim verisi değildir.
- İnsanlar Port.Folk.cs içindedir. Her şehrin 14 ile 16 figürü `People/people_<şehir>.glb` dosyasında durur; `CastOf` hangisinin ne sıklıkta görüneceğini, yürüyüp yürümeyeceğini ve kumaş rengini seçer. Her figür tek MultiMesh ile çizilir; kol ve bacakları folk.gdshader sallar (UV2.x uzuv, UV2.y eklem yüksekliği, köşe alfası 1 olan kumaş kişinin rengini alır), yürüyenleri `Walk` ilerletir. Yeni bir kalabalık için `Person`, `Stand`, `Company` (sohbet eden grup) veya `Stroll` çağrılır, sonda `FinishFolk` çalışır.
- Figürleri `tools/people` üretir, kıyafet listesi `cast.py` içindedir: `blender --background --python tools/people/build_people.py -- <MakeHuman skins klasörü> <çıktı klasörü> <Şehir> [figür…]`. Blender'da MPFB eklentisi kurulu olmalıdır. Kıyafetler dönem yorumudur, müze kaynaklı bir rekonstrüksiyon değildir.
- Kamera 36 birimden yakınken güneş gölgesi iki bölüme ayrılır (`Shade`), ön plan kendi keskin haritasını alır. `--city-bench=<Şehir>` içindeki `street` satırı bu bakışı ve yaklaşırken en uzun kareyi ölçer.
- Port.Market.cs tezgâh, tente ve hayvanları, Port.Clutter.cs duvar dibi eşyasını (fıçı, sandık, çuval, küp, odun, saksı) kurar. `Furnish` boş yeri `plan` haritasından bulur ve kendi rastgele dizisini kullanır, yerleşimi değiştirmez.
- Revaklar `Loggia`, büyük İran kapıları `Iwan` ile gerçek derinlikte kurulur. Durgun havuz suyu port.gdshader içindeki 19 numaralı `Pool` katmanıdır.
- Port.Fleet.cs yük mavnası, gondol, üçgen yelkenli ve çift direkli tekneyi üretir. Büyük ticaret gemileri taranmış modellerdir.
- [Doku, model ve gökyüzü kaynakları](../game/Art/City/SOURCES.md). Yapıların ölçüsü, konumu ve sayısı yorumdur, ölçülü bir rekonstrüksiyon değildir.
- Işık yarı pozlamada hesaplanır, atmosphere.gdshader AgX eğrisiyle geri açar. Yeni malzemelerde renkler gerçek yüzey rengi olarak verilmelidir.
- Godot .NET ile `--path game -- --regional-preview` İzmir dışındaki bütün şehirleri sırayla yükler ve İzmir'e dönüşü kontrol eder. Grafik modunda önceden oluşturulmuş `.tools` klasörüne her şehir için PNG yazar. `--city-preview` ve `--smoke-test` İzmir seçimini ve simülasyonu doğrular.
- Ağaçlar iki aşamalıdır. Uzaktakiler `trees.webp` resimleridir. Kameraya 50 birimden yakın olanların yerine `NearTrees.cs` en çok 260 model koyar (`trees_near.glb`), geçişi `foliage.gdshader` yumuşatır. Yapraksız kış ağaçları her uzaklıkta resimdir, gölgeyi hep resim düşürür. Yakınlaşma sınırı `CityView.Closest` (10) değeridir.

## Yeni şehir ekleme

Şehir dört parçadan oluşur: ölçülmüş arazi, bölgesel yapı biçimi, sokak planı ve iki ile dört arası elle kurulmuş simge yapı.

1. `tools/terrain/bake_survey.py` içindeki `CITIES` tablosuna merkez, bakış yönü ve ölçek yaz, çalıştır. `country_<şehir>.png` ve `shore_<şehir>.png` çıkar; `.import` dosyalarında `importer="image"` olmalıdır.
2. `CitySite` listesine ad, `Recipe.cs` tablosuna satır ekle (`Surveyed=true`). Toprak, su, kültür, kamera ve kumsal yüksekliği orada durur. Kültür; ev tipini, sokak insanlarını, pazarı ve eserleri seçer.
3. Kendi dosyasında planı kur (`Port.Istanbul.cs` örnektir). Sıra önemlidir: anıtlar için `Shelf` ve `Claim`, sokaklar, surlar, anıt gövdeleri, mahalleler, bahçeler, kırlar.
4. `Port.Regions.cs` (`town`), `Port.Country.cs`, `Port.Great.cs` (`LayGreat`), `Port.Cities.cs` (`Moorings`) ve `CityView.Seasons.cs` içine birer dal ekle.

- Osmanlı parçaları `Port.Ottoman.cs` içindedir: `Imperial` (sıfır, bir, iki veya dört yarım kubbeli selatin camisi), `Medrese`, `Turbe`, `Minare`, `Curtain` (sur), `Arches` (su kemeri), `Revetment` (terasın istinat duvarı), `Overgrow` (dik yamaçları yeşillendirir). Bursa ve Selanik için de bunlar kullanılır.
- Ahşap cumbalı evler `Port.Homes.Timber.cs` içinde, `Style.Bosphorus` biçimidir.
- İstanbul 1600 yılına göredir: Sultanahmet Camii, Yeni Cami, Revan ve Bağdat köşkleri yoktur. Anıtların yeri gerçek koordinatlardan gelir, boyları araziye göre büyüktür. Marmara'dan Eyüp'e bir birim 56 metredir, yükselti yaklaşık dört kat abartılıdır.
- Bursa 1600 yılına göredir. Doğudan batıya (soldan sağa) Yıldırım, Emir Sultan, Yeşil, çarşı ve Ulu Cami, hisar, Muradiye gerçek sırasıyla durur; bir birim 40 metre, yükselti yaklaşık iki kat abartılıdır. Şehrin önündeki nehir (Nilüfer) manzara için gerçek yerinden çok daha yakına alındı, Çekirge kaplıcası da şehre yaklaştırıldı. Bunlar oyun varsayımıdır.
- Deniz seviyesinin üstündeki şehirler: `bake_survey.py` içinde `base` en alçak zeminin yüksekliği, `rivers` ise ölçümde görünmeyen dar sulardır. Yamaçtan inen dere `beds` listesiyle yatağını açar, suyu `Stamp(mask,…,1)` ile boyanır. Nehirde `Waters.Surge` düşük tutulur, yoksa deniz köpüğü çıkar.
- Erken Osmanlı parçaları `Port.Bursa.Works.cs` içindedir: `UluCami` (çok kubbeli), `Lodge` (ters T planlı zaviyeli cami), `GreenTomb`, `PrincesGarden` (türbe bahçesi), `ShopBridge` (dükkânlı köprü), `HotBaths`, `SilkLines`, `Mulberries`.
- Selanik 1600 yılına göredir: Rotunda 1591'de camiye çevrilmiştir, Beyaz Kule badanasız taş rengindedir ve çevresinde alçak dış surları durur. Anıtlar gerçek koordinatlarındadır, bir birim 32 metre, yükselti yaklaşık iki buçuk kat abartılıdır; bugünkü liman dolgusu çıkarıldı. Bizans parçaları `Port.Salonica.Works.cs` içindedir: `Byzantine` (haç planlı kilise), `Nave` (bazilika), `Rotunda`, `GaleriusArch`, `LionTower`, `Cloister`. Surların dışında kalan büyük Yahudi mezarlığı ayrıca modellenmedi.
- Yakın bakışta kamera zemini izler (`PlaceCamera`), böylece yamaçtaki mahalleler ekranın ortasında kalır.
- Duvara yapışık parçalar (`Panel`, `Arch`, `Ledge`) gölge haritasına çizilmez (`CityMesh.Flat`).

## Liman, su ve sık doku

- `Port.Mole.cs` İzmir'in taş liman yapılarını kurar: gümrük platformu ve gümrük binası, iki mendirek, küçük deniz kalesi, dalgakıran ve feneri. Planın ölçüleri ve binaların görünüşü oyun varsayımıdır; 1600 yılı limanının ölçülmüş çizimi değildir. `decks` listesindeki güverteler `Surface` ve `DryLand` tarafından bilinir, bu yüzden insan, yük ve fener üzerlerine normal yolla konur. Liman kendi rastgele dizisini kullanır, sokak düzenini değiştirmez.
- `Port.Light.cs` içindeki `Shoals` sudaki duvar, kazık ve güvertelere uzaklığı `works` dokusuna yazar. `gulf.gdshader` köpüğü ve duvar gölgesini bütün şehirlerde buradan alır.
- Kaleye çıkan yol ve rıhtım boyu `Allee` ile çınar dizilidir. Mahalleler büyütüldü ve dört yeni mahalle eklendi.
- `--city-tour` listesinde `harbour` ve `limit` durakları vardır, dördüncü bölüm olarak `;night` gece görüntüsü verir. Kare süresi hep `top` durağında ölçülür. Tek başına ölçüm: İzmir 6,5 ms (önce 6,2), Surat 5,9 ms, Venedik 4,6 ms, RTX 4060 Ti, 1600×960.
- Surat: nehir genişletildi, arkadaki dağlar alçak ormanlı tepelere indirildi, muson yağmuru seyrekleştirildi. Yapıların yeri ve ölçüsü oyun yorumudur, ölçülmüş plan değildir.
- Amsterdam: Port.Homes.North.cs yeni ev biçimlerini (taş kuşaklı cephe, sıra evler, bira evi, kuleli köşe evi), yuvarlak liman kulesini ve kızaktaki gemiyi kurar. Orman payı şehir dışında artırıldı, uzak tepeler de ağaçla kaplandı.
- Venedik: aynı dosya sütunlu ticaret evi, yuvarlak alınlıklı cemaat evi, Rönesans sarayı, teraslı ev, su deposu ve tersaneyi kurar. Yapıların yeri ve ölçüsü oyun yorumudur.
- Deniz: kanal köpüğü artık bankın genişliğine göre kısılır, açık liman suyu İzmir ile aynı köpük ve renk düzenini kullanır. Kışın su grileşir.
- Kar: Amsterdam ve Venedik'te çatılar, tarlalar ve ağaçlar beyazlar; İsfahan'da kuru soğuk kar, İzmir'de yalnız dağlarda (27 birimin üstü) kar görülür; Surat'ta kar yoktur.
- İzmir: `Port.Homes.East.cs` beş yeni ev biçimi kurar (toprak damlı küp ev, avlulu ev, tüccar evi, katları taşan boyalı konak, işçi odaları). Mahallelere sekiz mescit, iki bazilika ve üç türbe eklendi (`Quarters`). İsfahan'a kubbeli oda, tuğla tüccar evi, bahçeli köşk ve beşik tonozlu dokuma işliği geldi, nehrin rengi koyulaştırıldı. Yerleri ve sayıları oyun yorumudur.
- Başarım: `--city-bench=<şehir>` üç bakışta kare süresini ve parça parça maliyeti yazar. Gürültü artık her piksel için hesaplanmaz, `Port.Noise.cs` açılışta iki döşenen doku boyar (`noise_map`, `fractal_map`). Kayalar bloklara bölündü ve uzakta sade biçimleriyle çizilir, gölge haritasında görünmeyecek kadar ince parçalar gölge geçişine girmez, güneş tek gölge haritası kullanır. Proje Debug derlemesiyle çalıştığı için `Victoria.csproj` iyileştirmeyi açar. 2446×960 bakışta, RTX 4060 Ti ile alçak bakış: İzmir 11,6 → 8,4 ms, İsfahan 8,4 → 5,9 ms. Şehre geçiş: Surat 6,0 → 1,9 sn, Amsterdam 4,4 → 2,1 sn.
- Dağlar: `tools/terrain/bake_country.py` İzmir, İsfahan ve Venedik'te zemini yükseltip akarsuların kesmesini hesaplar (`uplift`). Vadiler dallanır, sırtlar tek bir doruktan iner. Yükseklikler ve eğimler azaltıldı, yakın tepelerdeki iğne gibi zirveler `Crests` içinde yuvarlatıldı. Arazi üretimdir, ölçülmüş yükseklik değildir.
