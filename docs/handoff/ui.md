# Arayüz devir notu (feature/ui)

Dal: `feature/ui` (`balance/fixes-v1` üzerinden). Görsel tasarım panonun dışında; kod birleştirmesi ortak dal sorumlusuna aittir.

## Yapılanlar
- Figma'da onaylanan ekranlar Godot'ya taşındı, tüm arayüz metni İngilizce:
  giriş, yükleme, ayarlar, vali oluşturma, ana HUD, olay kartı, 2D sancak haritası, Eski Dünya haritası.
- Yeni dosyalar: `game/Scripts/UI/*` (Ui, Lexicon, TitleScreen+LoadingScreen, SettingsScreen, CharacterScreen, MapScreen),
  `game/Scripts/Main.Hud.cs`, `Main.Event.cs`, `Main.Flow.cs`, varlıklar `game/Art/UI/` (kaynaklar `CREDITS.md`).
- `Main.cs`: `Build()` yeni HUD'u kurar; `ShowCrisis` `Main.Event.cs`'e taşındı. Smoke testin kullandığı düğüm adları korunuyor
  (`market`, `budget`, `decisions`, `detail` kutuları alt menünün çekmecesinde).
- Olay kartında konuşan kişinin portresi: `game/Art/UI/Characters/<olay id>.png`, dosya yoksa `steward.png` (Kethüda).
  Vali ekranında `governor.png`. Hepsi Blender 3D modelinden alınmış saydam render, mipmap açık.
- Ayarlar `user://settings.cfg`, vali seçimleri `user://governor.cfg` içinde. Simülasyon bu dalda vali verisini okumuyor
  (feature/politics'teki `Governor.cs` ile bağlanmalı).

## Soy ağacı ekranı ve İngilizce metinler (dal: feature/ui-screens)
- Alt menüdeki Family düğmesi `UI/FamilyScreen.cs` ekranını açar: ağaç, evlilikler, servet ve miras, kronik; altta bekleyen aile kararları.
  Kararlar `Prompts.Take` ile uygulanır, simülasyon kodu değişmedi.
- Portreler `game/Art/UI/Family/` (kendi Blender üretimimiz, yaş ve cinsiyete göre seçilir).
- `UI/PromptWords.cs` siyasi karar kartlarının, `UI/FamilyWords.cs` aile kararlarının, `UI/Notices.cs` şehir bildirimlerinin İngilizcesidir.
  Simülasyona yeni metin eklenince karşılığı buraya yazılır; karşılığı olmayan metin Türkçe görünür.
- Karar kartında seçeneğin sonundaki parantez (maliyet ve etki) ikinci satıra yazılır.

## Test
- `dotnet build game/Victoria.csproj`
- `xvfb-run Godot --path game -- --smoke-test` → `SMOKE PASS`
- `xvfb-run Godot --path game --resolution 1600x960 -- --ui-tour=/tmp/shots` her ekranın PNG'sini yazar ve yükleme ekranından oyuna geçişi doğrular.

## Açık işler
- Çekmece içeriği (pazar, hazine, kararlar…) ve simülasyon verisi (mal, bina, olay varyantı, bildirim metinleri) hâlâ Türkçe.
- Vali figürü döndürülemiyor. Origin ve Background seçimi görünüşü değiştirmiyor, simülasyon da vali kaydını henüz okumuyor.
- Ekrandaki bütün yazılar İngilizce, simülasyon verisi Türkçe kalır. Veri adları `UI/Names.cs` (`En(...)`), ret gerekçeleri `UI/Refusals.cs` (`Why(...)`), şehir bildirimleri `UI/Notices.cs`, karar kartları `UI/PromptWords.cs` içinde çevrilir. Yeni bir mal, bina veya ret cümlesi eklenince karşılığı buraya yazılmalı.
- `--atlas-preview` bu dalda geçmiyor ("Outward zoom did not open atlas"): tekerlek artık eski `WorldAtlas` yerine `MapScreen` açıyor. Bu çalışmadan önceki `7421825` kaydında da aynı sonuç alındı.
- Hız düğmeleri 1×/2×/4× (WeekClock yalnız 1, 2, 4 kabul ediyor; tasarımdaki 3× yerine 4×).

## Dünya haritası, paneller ve vali ekranı
- Dünya haritası `UI/WorldSheet.cs` ve `Maps/world.gdshader` ile çizilir: gerçek kabartma, ülke adları ve bilgisi, işaretli ticaret yolları, 4,2 kata kadar yakınlaşma. Resim `tools/maps/bake_world.py` ile üretilir, ayrıntı [WORLD_MAP.md](../WORLD_MAP.md).
- `UI/Drawer.cs` çekmece sayfalarındaki düz etiketleri sayfa kurulduktan sonra defter düzenine çevirir (başlık, ad ve rakam). Sayfayı kuran kod düz `Label` eklemeye devam edebilir. Düğme adları değişmedi, `--smoke-test` onları kullanıyor.
- Vali katmanlardan kurulur (`UI/GovernorFigure.cs`): tek gövde, dokuz yüz, on beş başlık (iki Frenk başlığı yalnız başka karakterlerde), kaftan ve üstlük için yedi renk ile yedi desen, kuşak, kürk, sakal, ten ve yapı. Yaş sakalı ağartır. Köken ve geçmiş, oyuncu elle seçim yapana kadar görünümü önerir. Yüzler ile başlıklar `tools/characters/wardrobe_layers.py` ile eski katmanlardan ayrılır; yeni başlıklar `headwear.py` ile Blender'da modellenir; desenler `weaves.py` ile çizilir. Başlıkların kime ait olduğu dönem albümlerine dayanan görsel yorumdur.
- Zümre portreleri `UI/People.cs` içindeki kıyafetlerden üretilir: `--portraits=<klasör>` sekiz resmi yazar, `game/Art/UI/Portraits` içine kopyalanır. Valinin portresi Politics sayfasının başında durur. Bütün seçimler `user://governor.cfg` içine yazılır ve geri okunur.
- Şehir geometrisi ve ağaçlar bloklara bölündü (`CityMesh.Finish`, `Port.Nature.cs`), kamera ve gölge haritası yalnız gördüğünü çizer. Tek sahne, 1600×960, RTX 4060 Ti: kare 4,1 ile 6,2 ms; üçgen İzmir 5,3, İsfahan 4,8, Surat 2,7, Amsterdam 2,1, Venedik 1,7 milyon.

- Menü sayfaları ileri giderken sola, geri dönerken sağa kayar (`Motion.Turn`, `back`); yeni sayfanın parçaları sırayla gelir, valinin resmi öbür yandan girer (`figure` meta işareti).

## Şehir grafikleri (feature/city-graphics)
- `feature/ui` üzerinden açıldı. Beş şehrin 3D sahnesi baştan kuruldu, yalnız görünüm değişti; `src/Sim` ve kayıt biçimi aynı.
- Ayrıntı ve dosya listesi: [şehir önizlemeleri](../CITY_PREVIEWS.md). Alt şeritteki şehir adları İngilizce oldu.
- Sınandı: `--smoke-test` (SMOKE PASS), `--regional-preview` (PASS), `--ui-tour`.
- Geçişler `UI/Motion.cs` içinde: menü sayfaları yana kayar, paneller kısa süzülmeyle gelir, basılan düğme parlar. Şehir ile harita ve şehirler arası geçiş `Passage` (yakınlaşma bulanıklığı, deniz rengi, yaklaşık 1 sn). En uzak görünümde tekerleği bir kez daha çevirmek haritayı açar; haritada en yakın düzeyde bir kez daha çevirmek şehre döner. Otomatik denemelerde `Motion.On` kapalıdır.
- Ses `Sound.cs`: müzik, şehir sesi ve arayüz sesi ayrı kanallardadır; şehir sesi kameranın yakınlığına, kıyıya ve gece durumuna göre karışır. Ses ayarları üç kanala bağlandı. Kaynaklar `game/Audio/SOURCES.md`.
- Limanlar `Port.Harbour.cs` içinde: yük yığınları, ayak vinçleri, ağlar, sandallar. Gece ışığı `Port.Light.cs` içindeki fener haritasından gelir; yeni bir fener `lanterns` listesine eklenince zemini, cepheleri ve suyu aydınlatır.
- İsfahan meydanına çadırlar, su yolu ve çınarlar, evlere rüzgâr kuleleri ve avlu bahçeleri eklendi. İzmir kalesi ana kaya üstüne oturur. İsfahan'ın çevresinde duvarlı bahçeler, güvercin kuleleri ve iki kervansaray var. Bunlar görsel yorumdur, belgelenmiş yerleşim planı değildir.
- `atmosphere.gdshader` çıktısı doğrudan ekran değeridir (0,5 ekranda 128 olur). Gölge açma ve parlaklık değerleri buna göre verilmeli.
- Şehir dışındaki sık ormanlar `Port.Meadow.cs` içindeki `HighForest` ile kurulur. Her şehir ormanın nereye kadar yayılacağını bir oran fonksiyonuyla verir (Amsterdam, İzmir, Surat, Venedik anakarası). İsfahan kurak olduğu için dışarıda bırakıldı.
- Mevsimler eklendi (`CityView.Seasons.cs`, `season.gdshaderinc`). Yalnız görünümdür; hava durumunun ekonomi üzerinde etkisi yoktur.
- Beş şehrin suyu aynı derinlik ve köpük hesabını kullanır; renkler `Port.Regions.cs` içindeki satırlarda verilir. Kanallar derin, kıyılar sığ okunur.
- Surat baştan kuruldu (`Port.Surat.cs`): sur, basamaklı havuz, tapınaklar, iki cami, ticaret evi, çarşı. Yapıların yeri ve sayısı görsel yorumdur.
- 26 yeni ev tipi eklendi (`Port.Homes.More.cs`): İzmir 5, Venedik 5, Amsterdam 4, İsfahan 4, Surat 8. Eski tiplerle birlikte toplam 31.
- Yakın çekim turu: ağaç atlası iki kat çözünürlükte, sokaklarda yürüyen giyimli insanlar, yeni çarşı tezgâhları ve hayvanlar, derin revaklar ve İran kapıları, kurşun levhalı kubbeler, duvar dibi eşyası. Hepsi yalnız görünümdür; kalabalığın sayısı nüfusla bağlantılı değildir.
- Beş müzik ortamı var: İzmir ile dört yabancı şehrin kendi parçası.
- Şehirlerin arkasına aşınmış dağlar, ufka kadar orman ve bulutlu gökyüzü eklendi. Dağların biçimi ve uzaklığı görsel yorumdur; Amsterdam ve Venedik çevresindeki yükseltiler gerçek araziden belirgin biçimde yüksektir.
- RTX 4060 Ti, 1600×960, aynı anda üç sahne çizilirken: kare 5,3 ile 8,3 ms, şehir açılışı 2,7 ile 5,1 sn. Venedik açılışı 18,8 saniyeden 3,1 saniyeye indi.
- `Viewport.Scaling3DScale` 1'in altına inince atmosfer geçişi bozuluyor ve şehir mor bir perde gibi çiziliyor. Çözünürlük ölçeği ayarı eklenecekse önce bu çözülmeli.
- Açık iş: `origin/feature/graphics` aynı şehir dosyalarını değiştiriyor; birleştirmede çakışma beklenir.

- Geniş pencereler artık kenarlara kadar dolar. Yükseklik hep 960, genişlik en az 1600 birimdir. `Ui.Frame(0 | .5 | 1)` 1600 birimlik düzeni sola, ortaya veya sağa yaslar; yeni ekranlarda sabit 1600 yerine bunu kullan. Geniş deneme: `--resolution 2580x1045 -- --ui-tour=<klasör>`.

## Tıklama geçişleri ve ses
- `UI/Touch.cs`: basılan düğmede yayılan ışık, şehirde halka, katman ve gece değişiminde eriyen görüntü. `Main.Answer` her karar türüne ses verir ve açık sayfayı tazeler. N tuşu gece ile gündüzü değiştirir.
- Sınandı: `--motion-tour`, `--sound-tour`, `--smoke-test`. Venedik, Amsterdam ve Surat limanları, yeni evleri, denizi ve kış görünümü tamamlandı. Sancak haritası gerçek yükseklik verisiyle yeniden çizildi ([ayrıntı](../WORLD_MAP.md)). İzmir ile İsfahan'a dokuz yeni ev biçimi eklendi. Kare süresi ve şehir açılışı kısaltıldı ([ölçümler](../CITY_PREVIEWS.md)). Sıradaki iş: ince ayar.

## Birleşik sürüm (feature/ui-screens)
- Şehir grafikleri, geniş pencere düzeni, hata düzeltmeleri ve yeni dağlar bu dalda birleşti. Oyun hangi şehirle başlarsa HUD arkasında o şehrin sahnesi, haritada o şehrin işareti ve yükleme ekranında adı görünür (`CityView.Gallery.cs`, `Enter`).
- Kurulan binaların gövdesi `Port.Works.cs` içindedir: her işletme arsanın arkasında şehrin kendi evini, önünde işini gösteren avluyu kurar (fırın, tekne, kumaş ipleri, tuzla, ocak). Yabancı şehirde arsalar evlerden önce `SetAside` ile ayrılır; yer bulunamazsa yalnız işaret görünür. Dört şehirde 25 arsanın hepsi yer buldu. Yeni bina türü `Work` içine bir satır ister, yoksa fıçı ve çuvallı genel avlu çıkar.
- Yabancı zümrelerin portreleri `UI/People.cs` listesinden `--portraits=<klasör>` ile çizilir. Amsterdam'ın tüccar ve loncaları İzmir'le aynı kimliği taşıdığı için `Lexicon.Portrait` şehre bakar.
- Sınandı: derleme, `--smoke-test`, İzmir, İsfahan ve Amsterdam açılışı, soy ağacı ve bütün menü sayfalarının görüntüsü.

## Sokaktaki insanlar
- Beş şehirde 75 farklı figür var: erkek, kadın, yaşlı, çocuk, iri ve ince yapılı; yük taşıyan, oturan, sohbet eden, bastonla yürüyen. Kamera artık 10 birime kadar iner ve yakında gölgeler keskinleşir ([ayrıntı](../CITY_PREVIEWS.md)).
- Kare süresi, önce ve sonra: İzmir 7,53 / 6,21 / 5,92 ms yerine 7,68 / 6,30 / 5,99 ms; İsfahan 6,49 / 5,51 / 5,66 ms yerine 6,58 / 5,65 / 5,80 ms. Yeni en yakın bakış dört şehirde 4,9 ile 6,8 ms.
- Sınandı: derleme, `--smoke-test`, `--regional-preview`, beş şehrin yakın çekim turu.
- Affairs sayfası (`Main.Affairs.cs`, `UI/AffairRows.cs`, `UI/AffairWords.cs`): `Sim.Integration.Affairs.All` kaydını olduğu gibi çizer. Yeni bir kayıt eklemek yeterlidir, arayüzde satır gerekmez. Kayıttaki kimlikler (`Known`) ve ret metinleri (`Refusals.cs`) İngilizce karşılık ister; karşılığı olmayan ret "That cannot be done now." olarak görünür. Yeni bir grup `AffairWords.Groups` listesine eklenmelidir, yoksa görünmez.
- Bu yönetimin hiç yapamayacağı seçenekler (`AffairWords.Never`) gizlenir; şimdilik yapılamayanlar soluk ve sebebiyle görünür.
- `perf/optimize`, `integration/claude`, `feature/gameplay` ve yeni sokak figürleri bu dalda birleşti.

## Kurulum denemesi
- `--resolution 1600x960 -- --play-tour=<klasör>` (`Main.Trial.cs`): başlıktan yeni İzmir oyununa kendi düğmeleriyle geçer, üç bina ısmarlar, Affairs sayfalarını çeker, Decrees ve Affairs açıkken en yüksek hızda sekizer hafta ölçer, sonra Venedik ve Surat'ı bütün arsaları dolu gösterir. "Begin" düğmesi oyuncunun `governor.cfg` dosyasını yeniden yazar; denemeden önce yedeğini al.
- Düzeltildi: oyun sürerken kurulan bina şehirde görünmüyordu, çünkü `CityView.Sync` yalnız açılışta çağrılıyordu. Artık `Refresh` çağırır. Yabancı şehirde anahtar bakılan şehri de içerir; başka şehre bakıp dönünce binalar yeniden kurulur.
- Ölçüm (RTX 4060 Ti, 1920×1152, kare sınırı yok): Decrees 4,64 ms, Affairs 4,82 ms ortalama; en uzun kare 27,7 ve 25,9 ms, yalnız bazı hafta dönüşlerinde. Başlık ekranı 6,1 sn.
- Sınandı: derleme, `--smoke-test`, `--regional-preview`, `--play-tour`. 1046 birim testi 9bd8f3b üzerinde geçti; sonrasında `src` değişmedi.
- Açılış: İzmir başlık ekranının arkasında kurulur (`Port.Build(..., aside)`, `CityView.raising`). `CityView.Stands` şehir bitene kadar yanlıştır; yükleme ekranı ve turlar onu bekler. Otomatik denemelerde (`AutomatedRun`) şehir eskisi gibi beklenerek kurulur. İki şehir aynı anda kurulmaz.
- Sınandı: 1046 simülasyon testi, `--smoke-test`, `--regional-preview`.
- 25 arsa dolduktan sonra kurulan işletmeler (`outskirts_...` kimlikli yerler) `Port.LayEdge` ile şehrin kıyısında ayrılan 48 yere, kuruluş sırasıyla çizilir. Boş yerler tarla veya bahçedir (`Spare`). Venedik'te yerlerin çoğu lagün adalarında, Amsterdam'da kanalların dışında alçak ahırlardır (`Barn`). 48'den fazlası sahnede görünmez.
- Bina gövdeleri artık haftayı bekletmez: `Port.Sketch` arka planda hesaplar, `Port.Raise` sahneye koyar (`CityView.DrawWorks`). `CityView.Stands` bu iş bitene kadar yanlıştır.
- Sınandı: 1083 simülasyon testi (2e12f24), `--smoke-test`, `--regional-preview`, beş şehrin dolu görüntüsü. Bilgisayardaki kare süresi henüz ölçülmedi.
- Harita katmanları `CityView.Layers.cs` içindedir: `Reading` her binaya bir sözcük ve renk verir, `Shades` sağdaki açıklama kutusunu doldurur. Communities ve Prices önceden hiçbir şey boyamıyordu, Contentment her binada aynı ortalamayı gösteriyordu. Şehirdeki bina ve arsa adları artık İngilizce. Kıyıdaki işletmeler de boyanır. Sınandı: `--smoke-test`, `--regional-preview`, dört katmanın görüntüsü.
- Büyük eserler `Port.Great.cs` içinde üç boyutludur: çarşı, fabrika, kütüphane, su kemeri, surlar ve derin liman (İsfahan'da liman yerine kervan yolu). `CityView.Greats` eserleri `State.Works.Sites` kaydından okur; aşama 1 temel, 2 duvar, 3 son taşlar, 4 bitmiş yapıdır. Yerleri `LayGreat` şehrin kıyısındaki arsalardan önce ayırır; boş dururken tarla görünürler. Çarşı ile fabrika aynı arsayı paylaşır, çünkü oyunda ikisinden yalnız biri seçilir.
- Yalnız görüntüdür, simülasyona dokunmaz. Sınandı: derleme, `--smoke-test`, `--regional-preview`, beş şehirde altı eser, İzmir'de yapım aşamaları.
- İnce çizgiler: 1600×960'tan küçük pencerede (varsayılan 1440×864) 1 kalınlıklı çizgiler iki piksel arasına düşüp kayboluyordu. Tek piksellik çizimde `1` yerine `Ui.Hair`, dolu dikdörtgenle çizilen ayraçta `Ui.Thin` kullan. Sınandı: `--smoke-test`, `--regional-preview`, 1440×864 pencerede Council sayfaları.

## Dünya şehirleri (feature/ui-screens)
- Kullanıcı kararı (23 Aralık): oyun adım adım dünyanın önemli şehirlerine genişler. Sıra: İstanbul, Bursa, Selanik; Kahire, Londra, Lizbon, Sevilla, Paris; Agra, Pekin, Osaka; Malakka, Manila, Meksiko, Timbuktu. Yöntem: `docs/CITY_PREVIEWS.md`, "Yeni şehir ekleme".
- İstanbul bitti: ölçülmüş arazi, Ayasofya, Topkapı Sarayı, Süleymaniye, Beyazıt, Şehzade, Fatih, Selimiye, Mihrimah, Kapalıçarşı, At Meydanı, Bozdoğan Kemeri, kara ve deniz surları, Galata Kulesi, tersane, Kız Kulesi, Üsküdar. `istanbul_1600` oyunu artık bu sahneyi açar.
- Sınandı: derleme, `--smoke-test`, `--regional-preview` (beş şehir), `--walk-tour --city=istanbul` (ekransız, bir hafta), eski dört şehir ve İzmir görüntü karşılaştırması. En ağır yakın bakış yaklaşık 8 milyon üçgen; gerçek ekran kartında ölçülmedi.
- Bursa bitti: Uludağ'ın ölçülmüş arazisi, Ulu Cami, Yeşil Cami ve Türbe, hisar, Osman ve Orhan türbeleri, hanlar, bedesten, Irgandı Köprüsü, Muradiye, Yıldırım, Emir Sultan, kaplıca, dutluklar. `bursa_1600` artık bu sahneyi açar. Sınandı: derleme, `--smoke-test`, `--regional-preview` (altı şehir). En ağır bakış 8,1 milyon üçgen; gerçek ekran kartında ölçülmedi.
- Selanik bitti: ölçülmüş arazi, Beyaz Kule, Rotunda, Galerius Kemeri, Aziz Dimitrios, Ayasofya, Ahiropiitos, Vlatadon, Hamza Bey, bedesten, İshak Paşa imareti, kara ve deniz surları, Yedikule, iskeleler, çuha kurutma yerleri. `selanik_1600` artık bu sahneyi açar.
- Kahire bitti: `kahire_1600` oyun verisi, gündem dalı, dünya haritası yolları ve 3B sahne (Kale, Sultan Hasan, İbn Tulun, Ezher, Hakim, ana cadde külliyeleri, Bab Züveyle, kuzey kapıları, su kemeri, Bulak limanı, türbeler, piramitler). Kaynaklar: A. Raymond, [Mamluk Studies Review VII-2, 2003](https://knowledge.uchicago.edu/record/1086) (15. yüzyıl başında 200.000'in çok altında, 1798'de 263.000); 1600 için kullanılan yaklaşık 200.000 bizim tahminimizdir. Vali adları ve 1604, 1610 olayları Wikipedia'daki Osmanlı Mısırı valileri listesinden alındı. Fiyatlar, mal miktarları ve başlangıç hazinesi oyun varsayımıdır.
- Kahire sınaması: 1248 birim testi, 100 yıllık denge denemesi (tohum 1), `--smoke-test`, `--regional-preview` (sekiz şehir), `--walk-tour --city=kahire`, Bursa ve İstanbul görüntü karşılaştırması. En ağır bakış 11,3 milyon üçgen; gerçek ekran kartında ölçülmedi.
- Su kemerlerinin ayakları düzeltildi (`Arches`): eskiden her açıklık bir sonraki ayağın yerini yol sayıp siliyordu. İstanbul ve öteki şehirlerin kemerleri de artık tam ayaklıdır.
- Kahire, Bursa ve Selanik'in yapı oyunu tabloları (`CityWorks.Cities.cs`, `Ground.Footings`, `Dues.Offices`, `ForeignMarkets`) oynanış iş kolundadır.
- Londra bitti: `london_1600` oyun verisi, gündem dalı, beş portre, dünya haritası yolları ve 3B sahne (Londra Köprüsü, Tower, eski St Paul's, Guildhall, Royal Exchange, Globe, Rose, Swan, Baynard's Castle, Strand sarayları, Whitehall, Westminster, yel değirmenleri). Kışın kar yağar, Thames donmaz. Kullanılan kaynak sayıları: nüfus 1600'de yaklaşık 200.000, köprü 282 metre ve 19 ayak, Nonsuch House 1579, kumpanyalar 1555, 1579, 1592 ve 1600. Kumaşın ihracattaki payı kaynaktan doğrulanamadı; fiyatlar, miktarlar ve hazine oyun varsayımıdır.
- Dünya haritasındaki yollar artık elle çizilmiş iki listeden değil `UI/Seaways.cs` içindeki ortak deniz ve kervan ağından gelir ve her şehrin kendi yerinden başlar. On şehrin haritası görüntüyle kontrol edildi.
- Kalabalık artık kameraya göre çizilir (`Port.Folk.cs`, `Troop`). Londra'da yakın bakış 13,3 milyon üçgenden 3,5 ile 6,1 milyona indi; bütün şehirleri etkiler. Gerçek ekran kartında ölçülmedi.
- Londra sınaması: 1277 birim testi, 100 yıllık denge denemesi (tohum 1), `--smoke-test`, `--regional-preview` (dokuz şehir), `--walk-tour --city=london`.
- Lizbon bitti: `lisbon_1600` oyun verisi, gündem dalı, beş portre, yeni `brazil` pazarı, dünya haritası yolları ve 3B sahne (Ribeira Sarayı, gümrük, Casa dos Bicos, Kral Çeşmesi, São Jorge Kalesi, Sé, Carmo, São Vicente, Rossio ve Todos-os-Santos Hastanesi, tersane, Jerónimos, Belém Kulesi, Hindistan gemileri). Kışın kar yağmaz, yağmur yağar.
- Lizbon kaynak sayıları: 1600'de nüfus yaklaşık 110.000 (CEPESE), 16. yüzyıl ortasında halkın yaklaşık onda biri Afrika kökenli ve çoğu köle, Mocambo mahallesi 1593, veba 1598 ile 1602, Ribeira'nın kulesi 1581, Jerónimos 1501 ile 1601, Belém Kulesi 1514 ile 1519, Bahia donanması 22 Kasım 1624, 1 Aralık 1640 darbesi, Brezilya Kumpanyası 10 Mart 1649. Eksik: oyun metni Mocambo halkını ve kardeşliklerini anar, ama Brezilya şekerinin ve Gine yolunun köle emeğine dayandığını henüz söylemez; bir olay metniyle anlatılmalı. Fiyatlar, miktarlar, olay etkileri ve hazine oyun varsayımıdır. 1605 affının ayrıntısı kaynaktan doğrulanmadı.
- Lizbon sınaması: oynanış dalının 5f8050a kaydı birleştikten sonra 1367 birim testi, 100 yıllık denge denemesi (tohum 1), `--smoke-test`, `--regional-preview` (on şehir), `--walk-tour` (Lizbon, İstanbul, Londra). Yakın bakışlar 2,5 ile 4,5 milyon üçgen; gerçek ekran kartında ölçülmedi.
- Lizbon'un yapı oyunu tabloları ve `ForeignMarkets` içindeki `brazil` ülkesi oynanış iş kolundadır; gelene kadar `Lexicon.Fallback` kullanılır. `newcastle` ve `danube` ülkelerinin dünya haritasında yolu yoktur.
- Sevilla bitti: `seville_1600` oyun verisi, gündem dalı, beş portre, yeni `new_spain` ve `tierra_firme` pazarları, gümüş filosu girişimi, dünya haritası yolları ve 3B sahne (Katedral, Giralda, portakal avlusu, Alcázar, Lonja, belediye, tersane, Torre del Oro ve de la Plata, tekne köprüsü, San Jorge, Santa Ana, Beş Yara Hastanesi, Alameda de Hércules, Carmona kemerleri, Hint filosu). Kar yağmaz; ekin haziranda biçilir, ağustosta ova sararır.
- Sevilla kaynak sayıları: nüfus 1588'de 129.400, 1597'de 121.000 (sevilla.org, belediye tablosu); 1565'te 6.327 köle, halkın yaklaşık %7,4'ü (Obradoiro de Historia Moderna 8737); Casa de Contratación 1503, Consulado 1543, Lonja 1585 ile 1598, yılda iki filo 1561'den beri, 22 Mart 1595'te 332 araba gümüş, Matanzas 7 ve 8 Eylül 1628 (11.509.524 florin), 1649 vebası halkın neredeyse yarısı, Feria ayaklanması 22 Mayıs 1652. Kaynakla doğrulanmayanlar: 1624 kral ziyareti, 1671 San Fernando şenliği, 1635 ve 1649 gümüş el koymaları, Los Ángeles kardeşliği, otuz günlük süre. Fiyatlar, miktarlar ve etkiler oyun varsayımıdır.
- Sevilla sınaması: oynanış dalının 147407c kaydı birleştikten sonra 1456 birim testi, 100 yıllık denge denemesi (tohum 1, birleştirmeden önce), `--smoke-test`, `--regional-preview` (on bir şehir), `--walk-tour`, kış görünümü ve beş büyük eserin yeri. Büyük iskele Sevilla'da nehir dar olduğu için kıyı boyunca uzanır. Yakın bakışlar 3,7 ile 5,4 milyon üçgen, Lizbon'dan ağır; gerçek ekran kartında ölçülmedi.
- Paris bitti (24 Aralık; kullanıcı aynı gün "devam" dedi): `paris_1600` oyun verisi, gündem dalı, beş portre, dünya haritası yolları (Marsilya'ya kara yolu) ve 3B sahne (Notre-Dame, Sainte-Chapelle, Palais, Pont Neuf, evli dört köprü, Louvre, Büyük Galeri, Tuileries, Hôtel de Ville, Halles, Bastille, Temple, Saint-Germain-des-Prés, kolejler, Montmartre). Aralıktan şubata birçok hafta kar vardır, ekin temmuzda biçilir.
- Paris kaynak sayıları: 1600 dolayında 300.000 nüfus (Wikipedia; Larousse 300.000 ile 400.000), 1637'de 415.000, 48.000 usta işçi ve 13.500 usta, 1586'da 141 lonca, 1550 dolayında yılda 600.000 parçaya kadar kumaş bitirme (Heller, Cambridge); belediye: prévôt des marchands, 4 échevin, 24 danışman, 16 quartier (Bernard); tahıl Beauce, Brie ve Soissonnais'den, Grève ve École limanları (Usher); 1658 taşkını 8,96 m; La Reynie 1667, 3.000 fener; 1665'te 23.000 ev; Miron'un kiracı alacaklılar için konuşması 26 Nisan 1605; Québec 3 Temmuz 1608, 1629'da kayıp, 1632'de geri (ville.quebec.qc.ca); capitation 18 Ocak 1695. Kaynakla doğrulanmayanlar: chambres de justice, Briare kanalı, Tuileries dutları, Paris miras hukuku, Gonesse fırıncıları. Fiyatlar, tutarlar ve etkiler oyun varsayımıdır.
- Paris sınaması: oynanış dalı birleştikten sonra 1583 birim testi, 100 yıllık denge denemesi (tohum 1), `--smoke-test`, `--regional-preview` (on iki şehir), `--walk-tour`, kış görünümü ve beş büyük eserin yeri. Yakın bakışlar 3,5 ile 6,5 milyon üçgen; en ağır bakış Notre-Dame'ın üstünden kuzeyedir. Gerçek ekran kartında ölçülmedi.
- Oynanış dalı af3cd95'e kadar birleştirildi (borç verenler, kabine, dokuz çağ). Valinin kendi adamı artık her şehirde yerel giyimli bir portre taşır (`Lexicon.Steward`).
- Agra bitti (24 Aralık): `agra_1600` oyun verisi, gündem dalı, beş portre, dünya haritası yolları (Surat, Lahor ve Bengal yönleri) ve 3B sahne (Kızıl Kale, Delhi Kapısı, nehir köşkleri, bahçeler, at pazarı, Cizvit kilisesi). Babürlü ülkesinde artık iki şehir var; ortak tablolar önce şehre, sonra ülkeye bakar (`CityProfiles.Local`).
- Agra kaynak sayıları: 1609'da 500.000, 1629 ile 1643 arasında 660.000 nüfus; Ekber Ekim 1605'te öldü, Cihangir 3 Kasım 1605'te tahta çıktı; Hüsrev 6 Nisan 1606'da kaçtı; veba 1618 ile 1619; çivit tekeli 1633; Haziran 1658'de kalenin suyu kesildi; Sikandra 28 Mart 1688'de yağmalandı. Mal ve gümrük bilgisi Pelsaert (1626). Cizye 1679 yalnız ikincil kaynak başlığıyla desteklendi.
- Agra sınaması: oynanış dalının aeb5b91 kaydı birleştikten sonra 1639 birim testi, 20 yıllık denge denemesi (tohum 1 ile 3), `--smoke-test`, `--regional-preview`, `--walk-tour --city=agra`, beş büyük eserin yeri. Yakın bakışlar 4,1 ile 6,2 milyon üçgen; gerçek ekran kartında ölçülmedi. 100 yıllık denge denemesi sekiz tohumun yedisinde geçti.
- Pekin bitti (24 Aralık): `beijing_1600` oyun verisi (hadım, Hanlin, loncalar, esnaf ve garnizon zümreleri; altı yol; Jurchen savaşı, veba ve 1644 olayları), altı portre, yirmi Ming kıyafetli sokak figürü (`people_beijing.glb`) ve 3B sahne. Sokak figürleri MPFB eklentisi olmadan, `MAKEHUMAN` ortam değişkeninin gösterdiği klasördeki CC0 dosyalarıyla kurulur (`tools/people/body_mh.py`).
- Pekin kaynak sayıları: Jiajing sonu ile Wanli başında 134.000 hane ve yaklaşık 680.000 kişi (iç şehir 84.600, dış şehir 49.400 hane), Ming sonunda garnizonla yaklaşık 850.000 (Wen Zhai Bao, 2016); iç sur yaklaşık 24 km ve dokuz kapı, dış sur 28 km ve yedi kapı; Chongwenmen gümrüğü; yılda 4 milyon şi vergi pirinci (chinaknowledge.de, caoyun).
- Pekin sınaması: c4037d6 (üç yıllık sözler, yeni oyun haritası) birleştikten sonra 1688 birim testi geçti; sonraki metin düzeltmesinin ardından yalnız `CityWorks` testleri (62) yinelendi. `--smoke-test`, `--regional-preview` ve `--walk-tour --city=beijing` geçti. 20 yıllık denge denemesi sonradan geçti (3 tohumun 3'ü). Yapılmadı: 100 yıllık denge denemesi, yeni oyun haritasında Paris, Agra ve Pekin'in resimle kontrolü, `MingShelter` yol kapısının resmi, gerçek ekran kartında ölçüm.
- Osaka bitti (24 Aralık; kullanıcı akşam "devam et" dedi): `osaka_1600` oyun verisi, gündem dalı, altı portre, 21 sokak figürü (`people_osaka.glb`) ve 3B sahne (`Port.Osaka.cs`, `Port.Osaka.Works.cs`, `Port.Homes.Osaka.cs`). Bakış denizden doğuya, bir birim 40 metre. Sahnede kale (iki hendek, ana kule, saray, Cennet Köprüsü), derebeyi konakları, Senba, Tenma, Nakanoşima pirinç depoları, Kita ve Minami Mido, tapınak sokağı, Şitennoji ve 1594'ün dış savunma hattı var. Japon şehirlerinde sokak feneri kâğıt lambadır (`Port.Light.cs`).
- Osaka sınaması: 1727 birim testi, 20 yıllık denge denemesi (3 tohumun 3'ü), `--smoke-test`, `--regional-preview` (artık on beş şehrin hepsini gezer), `--walk-tour --city=osaka` (iki yıl 48 hafta, hatasız), beş büyük eserin yeri, sonbahar görünümü. Yakın bakışlar 2,6 ile 4,2 milyon üçgen; gerçek ekran kartında ölçülmedi. Karlı hafta resmi alınmadı.
- Osaka oyun seçimleri: ana kule payından büyüktür, Şitennoji zemini en yüksek noktasına göre düzdür, yağmur mevsimi haziranda başlar ve kar seyrektir. Büyük eserlerin Japon biçimi vardır, yalnız yol kapısı (`MingShelter`) Pekin ile ortaktır.
- Osaka kaynakları: kale 1583'te başladı, ana kule 1585, ikinci avlu 1586-88, dış hendek 1594, Senba 1598; ada derinliği 20 ken, lord konakları yaklaşık 100 hektar (Matsuo Nobuhiro, Osaka Tarih Müzesi bülteni 13, 2015). Kule yaklaşık 40 m, kara ahşap ve yaldızlı kiremit (ja.wikipedia). 1625'te 279.610 şehirli (Wikipedia, Japonya nüfus tarihi); 1600 için sayım yok, 200.000 oyun varsayımı olacak. Olay tarihleri (Adams, 1604 iplik ortaklığı, 1654 pirinç senetleri) sonradan kaynaktan doğrulandı. Nishi-yokobori kanalının yılı belirsiz.
- Sıradaki: Malakka, Manila, Meksiko, Timbuktu. Önce oyun verisi (nüfus, mallar, rotalar) kaynaklardan doğrulanıp yazılmalı. Vali kıyafetleri (`CharacterScreen.Clothe`) hâlâ her şehirde Osmanlıdır.
