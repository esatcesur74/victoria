# Ortak geliştirme panosu

Tek güncel liste `origin/balance/fixes-v1:docs/TASKS.md`. Her iki çalışma alanında önce `.\scripts\Coordination.ps1 -Refresh` çalıştır. Yerel kopya eski olabilir. Görevin sahibi durumunu [devir akışına](HANDOFF.md) göre günceller. Her satır bir teslim hedefidir, birden fazla commit içerebilir.

| Grup | Sorumlu dal | Kapsam |
|---|---|---|
| ECO | feature/economy | Ekonomi ve finans |
| POL | feature/politics | Siyaset ve diplomasi |
| INT | balance/fixes-v1 | Ortak dosyalar ve sürüm birleştirme |
| QA | balance/fixes-v1 | Test koordinasyonu ve oyuncu ölçümleri |
| EXT | balance/fixes-v1 | Kapsam kararı ve dönem geçişleri |

**Sıra** · Kendi grubunda ilk uygun açık veya kısmi görevden başla. Bağımlılığı eksikse engeli kaydet ve bağımsız işe geç. Bir görevi bitirince durumunu, kanıt commitini ve test sonucunu panoya işle. Sonra devir notlarını kontrol edip sıradaki işe geç.

**Durumlar** · Açık, Sürüyor, Kısmi, Bekliyor, Dalda, Bitti, Koşullu. Dalda, özellik dalında doğrulanmış işi belirtir. Bitti, ortak sürümde doğrulanan işi belirtir. İnsan ölçümleri için gerçek deneme kaydı gerekir. Görsel tasarım, arayüz estetiği, 3D ve çizim işleri bu panonun dışında.

**Ortak dosyalar** · `SimState.cs`, `CommandHandler.cs`, `TickRunner.cs`, kayıt ve içerik şemaları, Godot bağlantıları ve proje dosyalarını INT sorumlusu koordine eder. Devir notunda dosya, beklenen sözleşme ve bağlı görevleri belirt. ECO ve POL birbirinin hesaplarını çoğaltmaz. Ortak dala görev kaydı dışında yalnız entegrasyon sorumlusu kod taşır.

**Güncel devir** · Ortak b211067, ekonomi 5f2e4b8, siyaset bc95c88 ve arayüz f9200b6 kontrol edildi. ECO-26, 34, 35 ve POL-39–48 dalda. Vali, halef ve Girit olaylarını yeniden kurma. Ekonomi ECO-27–33 ve ECO-36–43, siyaset POL-49–58 ile devam eder. Önce INT-22 incelemesi, INT-01 kapsamında siyaset ve ekonomi birleşimi, INT-19 ve QA-07 ölçümü, ardından INT-23. INT-20 ve INT-21 için QA-09 ve QA-10 kanıtlarını bekle. QA-06 öncesi QA-07–13 sonuçlarını incele.

**Görsel durum** · bb6d919 ve ff052ca ile dokular, arazi, tekneler ve su güncellendi. Dört dış şehir önizleme aşamasında. Mevcut görünümü koru. Grafik ve harita tasarımı bu iş listesinin dışında kalır.

## Ekonomi, üretim ve finans

| Görev | Durum | İş | Kabul ölçütü | Kanıt | Sonuç veya engel |
|---|---|---|---|---|---|
| ECO-01 | Dalda | 1676 azlini yeniden üret | 1 ve 3 ile karşılaştır, itibar kaybını nedenlere ayır. | 93530c3 | 1676 azli yeniden üretildi |
| ECO-02 | Dalda | Ödeme ve alım öncelikleri | Maaş ve sipariş rezervini beş koşuda karşılaştır. | 0df3e1f | Beş koşu karşılaştırıldı |
| ECO-03 | Dalda | Kesirli akçe | Depo, ithalat, ihracat ve senet devirlerinde toplam bakiyeyi koru. | 05893ef | Kesirli tahsilat testleri geçti |
| ECO-04 | Dalda | Vakıf faizi | Küçük borç, kısmi ödeme ve gecikmede yıllık tahakkuku doğrula. | e576ac0 | Faiz ve gecikme testleri geçti |
| ECO-05 | Dalda | Kefil ve liman riski | Aynı sermayeyi iki kez bağlama, blokajda yalnız ilgili yeni teklifi değiştir. | a26424a | Bloke alacak ve kefil testleri geçti |
| ECO-06 | Dalda | Finans yöneticisi ve raporu | Sicili gerçek tahsilatla aç, finansör riskini ayrı ölç. | 4662ddd | Finans raporu beş koşuda üretildi |
| ECO-07 | Dalda | Selanik vergi tepkisi | İndirimi siyasi destek ve hizmet borcuna göre tekrar değerlendir. | 6559f6f | Geçici birleşimde Selanik desteği 57 |
| ECO-08 | Dalda | Finans stres testi | Dış hat kapanması, kefil sıkışması ve yeniden açılışı aynı kayıtta çalıştır. Kim ne kadar kaybetti, defterle doğrula. | 131dd12dd3c5 | FinanceStressTests geçti. 2500 kefalet, 2875 kalan vakıf alacağı ve açılışta tek tahsilat doğrulandı. |
| ECO-09 | Dalda | Kötü hasat açılışı | Aynı koşulda yerel ekmek, İstanbul teslimi ve kefilli yatırım yollarının haftalık ve yıllık sonuçlarını karşılaştır. | d27b96b07277 | Üç yolun 156 haftalık satırı tekrarda aynı. Yerel ekmek açığı ve İstanbul teslimi ayrıştı, kefilli borç kapandı. |
| ECO-10 | Dalda | Şehir ve ülke kaynakları | Yerel ve ithal girdileri bölge verisine bağla. Yeni şehir eklenince eski fiyatları koru. | 21619a8bbf07 | 25/25 geçti. Bursa ipeği %40 ithal, bölgesel stoklar ve eski kayıt fiyatları korundu. |
| ECO-11 | Dalda | Teslim maliyeti | Aynı ürün için girdi, ücret, vergi, navlun ve aracı payını iki şehirde uzlaştır. Coğrafya avantajını tek kez uygula. | e6cf14b9af13 | Release 393/393 geçti. Aynı ürün için iki rotada tahmini marj 360 ve 320. Yol iyileşince fark sıfırlandı. |
| ECO-12 | Dalda | Mevsimsel üretim | Hasat, stok kaybı ve kıtlıkta üreticinin alternatif ürün seçimini ölç. Negatif stoğu engelle. | 8ab3bc05cb03 | Hasat ve stok testleri 26/26 geçti. Kıtlıkta çeyrek tarla ayrıldı. |
| ECO-13 | Dalda | İşgücü ve çıraklık | Eğitim süresi, usta maliyeti ve işgücü açığının üretim etkisini sınayıp aynı işçiyi iki kez sayma. | f0f2cfd15c73 | Çıraklık, işgücü ve ücret testleri 27/27 geçti. |
| ECO-14 | Dalda | Konut ve göç | Kira, iş ve kapasiteyle mahalleler arası hareketi bağla. Hane ve nüfus toplamlarını koru. | f62edd322c0b | 23/23 geçti. Kira, boş iş, konut, gıda ve grup bütünlüğü doğrulandı. |
| ECO-15 | Dalda | Tedarik zinciri | Yün, ipek ve pamuk hatlarında bir eksik girdinin fiyat ve istihdama yayılmasını izle. | c85e872e41ba | 49/49 geçti. Altı tekstil tarifinde yarım girdi, istihdam ve fiyat etkisi sınandı. |
| ECO-16 | Dalda | Liman ve kervan kapasitesi | Yol, depolama ve aktarma darboğazlarında bekleme maliyeti ve teslim sırasını doğrula. | b0cc531960ad | 30/30 geçti. 35 birim aktarma sınırı, öncelik ve ücret tekilliği doğrulandı. |
| ECO-17 | Dalda | Yol değiştirme | Kapanan hat için alternatif güzergâh, gecikme ve ek maliyet sun. Yoldaki malı çoğaltma. | 2be7eb874b34 | 32/32 geçti. Kapalı hattan aktarma, nakit, kapasite ve tek satış doğrulandı. |
| ECO-18 | Dalda | Amsterdam piyasası | POL-05 için yerel stok, talep, fiyat ve ödeme sözleşmesini sağla. Mevcut pamuk hesabını uzlaştır. | 5becb5641bf9 | 24/24 geçti. Pamuk teslimi, siyasi fiyat etkisi ve devredilen senet ayrı doğrulandı. |
| ECO-19 | Dalda | Venedik piyasası | POL-15 için ayrı ürün ve maliyet yapısı kur. Anlaşma istisnasını iki kez uygulama. | 0349407f5afa | 27/27, geçici birleşimde 26/26 geçti. Smuggler 1 haftalık para kontrolü açılış stok fiyatıyla tekrar geçti. |
| ECO-20 | Dalda | Tüccar haneleri | İki bağımsız hanenin bilançosunu ve rakip yatırım kararlarını aynı şok altında karşılaştır. | f7097cc79546 | 15/15 geçti. İki hanede aynı şok, kefalet kısıtı ve kesirli alacak sınandı. |
| ECO-21 | Dalda | Sermaye ve rekabet | Atölye kârı, yeniden yatırım, kapanma ve yeni giriş arasında mal ve nakit devamlılığını doğrula. | 96ead4798900 | 24/24 geçti. Özel atölye çıkışı, yeniden yatırım, stok mülkiyeti ve giriş doğrulandı. |
| ECO-22 | Dalda | Kredi piyasası | Vadeyi, yerel hukuk sınırlarını ve teminatı fiyatla. İmzalanmış borcun koşullarını koru. | 8d4ed02b3bf1 | 43/43 geçti. 26/52 hafta, üç kefalet düzeyi, sıkı vakıf sınırı, kayıt ve temerrüt doğrulandı. |
| ECO-23 | Dalda | Ortak girişim | Kâr ve zarar paylarını gerçek teslimata bağla. Ortak ayrılınca sermayeyi uzlaştır. | 5ec8019a54c7 | 27/27 geçti. Ortak kâr, zarar, yarım akçe ve ayni stok payı doğrulandı. |
| ECO-24 | Dalda | İflas ve alacak sırası | Temerrütte kefil, çalışan ve finansör alacaklarını sırala. Aynı borcu iki kez tahsil etme. | 0c5b1cda1ca9 | 44/44 geçti. Maaş, finansör, kefil sırası ve tek tahsilat doğrulandı. |
| ECO-25 | Dalda | Para ve kur | Değer kaybının ithalata, maaşa ve mevcut sözleşmelere etkisini ayrı ölç. Çevrimle sınırsız kazancı engelle. | f0f16a7a992a | 30/30 geçti. Değer kaybı, ücretler ve ödenmiş yüklerin tek tahsilatı doğrulandı. |
| ECO-26 | Dalda | Merkez bütçesi | Şehir katkısı, hizmet, borç ve yatırımları yıllık uzlaştır. Biriken merkez fazlasını ve alternatif kullanımını ölç. | d8432e7e7f6b | CashBook yillik hazine defteri, treasury-<tohum>.csv, atfedilmemis 0; 439/439; docs/economy/HAZINE_DEFTERI.md |
| ECO-27 | Dalda | Bölgesel finans kurumları | POL-08 koşullarına bağlanan en az iki farklı kredi kurumu için maliyet, kapasite ve kriz riskini karşılaştır. | d3dba3a776e9 | Vakıf ve tüccar teklifleri, limit ve kriz kesintisi. Ekonomi 450/450, bc95c88 kopyasında 5/5. INT-01 sonrası 5 testi yinele. |
| ECO-28 | Açık | Bilgi yayılımı | Buluş, haber, yerel deneme ve yaygınlaşmayı ayır. Hat kapanmasının bilgi gecikmesini ölç. | — | — |
| ECO-29 | Açık | Erken benimseme | Yatırım ve eğitim masrafı nedeniyle öncünün hem kazandığı hem kaybettiği iki senaryo kur. | — | — |
| ECO-30 | Açık | Rakip ekonomi yönetimi | Farklı şehirlerin bütçe, üretim ve ticaret tercihlerini yerel bilgiyle belirle. Aynı tohumla aynı kararı üret. | — | — |
| ECO-31 | Açık | Otomasyon ve istisnalar | Rutin sipariş ve ödemelere limit ile durdurma koşulu ekle. Krizde manuel karar önceliğini sına. | — | — |
| ECO-32 | Açık | Ekonomi dayanıklılığı | En az 20 tohumda kıtlık, fiyat sınırları, iflas, gelir dağılımı ve tek baskın stratejiyi raporla. | — | — |
| ECO-33 | Açık | Dokuma gelirinin dengesi | POL-27 tohum 4 için 3444 ve 4364. haftadaki yatırım koşullarıyla maliyet, ücret, satış ve lonca gelirini ayır. 300 taban fiyatı değiştirmeden en az iki alternatif senaryoyu karşılaştır. | — | — |
| ECO-34 | Dalda | Hazine erimesi | POL-38 azil koşularında nakdin ilk düştüğü haftayı ve en büyük üç gideri bul. ECO-26 defteriyle beş tohumda önce ve sonra raporu çıkar. | 55738692fca2 | Zirve 1603, ilk ödenmeyen maaş tohum 2 1670; en büyük giderler liman maaşı ~79k, yıllık yükümlülük ~11k, ağ ~5k; hamaliye 1 akçe/birim; regional 4/5 -> 5/5; docs/economy/HAZINE_ERIMESI.md |
| ECO-35 | Dalda | Mali olay kimlikleri | Her imzalı senede tekrarlanabilir kalıcı kimlik ver. Gecikme ve kefil ödemesi için iki ayrı kayıt üret. POL-40 ile aynı örnekte kayıt yükleme ve kısmi tahsilatı sına. | 65d9fa4ceb2c | Kimlik lender-yil-sira; FiscalRecords late/guarantor_lost ayri, partial tek, settled; kayit yukleme testi; 447/447; docs/economy/MALI_OLAY_KIMLIKLERI.md |
| ECO-36 | Açık | Hamaliye dengesi | ECO-33 ve 34 sonrası beş tohumda 0,5 ve 1 tarifelerinde hazine, iflas ve azli karşılaştır. | — | — |
| ECO-37 | Açık | Venedik finansı | ECO-27 sonrası deniz ortaklığı ve kredi maliyetlerini kayıp ve başarılı seferde karşılaştır. | — | — |
| ECO-38 | Açık | Amsterdam finansı | ECO-27 sonrası kurum açılışı öncesi ve sonrası takas maliyetini ve likiditeyi ölç. | — | — |
| ECO-39 | Açık | İsfahan üretimi | İpek, kervan ve su maliyetleriyle yerel üretim ve ithalatı normal ve kesintili yılda karşılaştır. | — | — |
| ECO-40 | Açık | Surat ticareti | Dokuma, mevsimsel sefer ve avans maliyetini gecikme ve iptalde uzlaştır. | — | — |
| ECO-41 | Açık | Şehirler arası kredi | INT-02 sonrası kur farkı, kısmi ödeme ve temerrütte iki şehrin defterini eşleştir. | — | — |
| ECO-42 | Açık | Tedarik şoku | ECO-30 sonrası bağlı pazarlarda arz kesintisi ve toparlanmayı ölç. Aynı ürünü iki kez sayma. | — | — |
| ECO-43 | Açık | Başlangıç dengesi | ECO-37–40 sonrası İzmir dahil beş şehir için ilk on yılda nakit, temel gıda ve borcu ortak tohumlarla karşılaştır. | — | — |

## Siyaset, yönetim ve diplomasi

| Görev | Durum | İş | Kabul ölçütü | Kanıt | Sonuç veya engel |
|---|---|---|---|---|---|
| POL-01 | Dalda | Siyasi inceleme | İki yaklaşımı karşılaştır ve seçimi kaydet. | 74ec644 | Yerel zümreler seçildi |
| POL-02 | Dalda | Yerel zümreler ve himaye | İki şehirde zıt tepkileri, veto, himaye ve kayıt devamını doğrula. | 3057716 | Himaye ve yerel tepkiler test edildi |
| POL-03 | Dalda | Yerel zümreler ve siyasi krizler | Mevcut 13 haftalık huzursuzluk kuralına bir karar olayı bağla. En az iki seçeneğin mali ve siyasi bedellerini göster. İki şehirde farklı tepkiyi, aynı krizin iki kez ceza vermediğini ve kayıt sonrası sonucu sına. | 2dd493d | İki şehir, tek ceza ve kayıt devamı testleri devir notunda doğrulandı (40d66e9). |
| POL-04 | Dalda | Yönetim biçimleri | En az iki yönetim biçiminde aynı kararın maliyetini ve siyasi etkisini karşılaştır. Her biçime bir avantaj ve bir dezavantaj ver. Eski kayıtlarda varsayılan yönetimin önceki davranışı koruduğunu doğrula. | ecdc802ada10 | Eyalet, muhafız, naip biçimleri; 369/369 test; eski kayıt eyalet ile aynı; regional balance.csv değişmedi |
| POL-05 | Dalda | Amsterdam'ın yerel yönetimi ve ekonomisi | POL-04'ü kullanarak Amsterdam'a kendi zümrelerini ve yerel kararlarını ver. Mevcut pamuk pazarı ve güven hesabıyla bağlantı kur. İzmir'deki arz kesintisinin Amsterdam'daki kararı ve sonraki ticari teklifi değiştirdiğini, mal ve paranın iki kez sayılmadığını sına. | a1aaee01345c | Amsterdam naip meclisi; arz kesintisi teklifi %10 artırır, düşük güvende %15 düşürür; 376/376; ECO-18 stok sözleşmesi bekleniyor |
| POL-06 | Dalda | Diplomasi ve ticari ayrıcalıklar | İzmir ve Amsterdam arasında süreli bir ayrıcalığın teklif, kabul, ret ve sona erme aşamalarını işle. Mevcut liman imtiyazıyla aynı etkinin iki kez uygulanmasını önle. Tarafların kazancını ve yerel tepkiyi göster. | 8c96f1b57ec2 | Hollanda iskele ayrıcalığı: teklif, kabul, ret, düşme, 104 hafta bitiş; liman imtiyazıyla çakışma engelli; 381/381; regional değişmedi |
| POL-07 | Dalda | Devletler arası nüfuz ve yaptırımlar | POL-06'daki taahhütlerin tutulması veya ihlalini nüfuza bağla. Bir ekonomik yaptırımın iki tarafa maliyetini ve kaldırılma koşulunu tanımla. İlgisiz ticaret hatlarının etkilenmediğini ve yaptırımın doğru zamanda bittiğini doğrula. | 605ca09d3eb0 | Çeyrek teslim taahhüdü, nüfuz, 2. ihlalde 26 hafta Amsterdam hattı yaptırımı, tazminatla kaldırma; 386/386; diğer hatlar etkilenmedi |
| POL-08 | Dalda | Tarihsel kurumların açılması | En az iki kurum için dönem, yerel hazırlık ve benimseme maliyeti belirle. Erken benimsemenin faydasını ve bedelini iki şehirde karşılaştır. Mevcut senet sicilini koru. Tarihsel dayanakları ve oyun dengesi varsayımlarını ayrı belgele. | 243f5c77d7f1 | Avarız vakfı 1620 ve malikâne 1695; hazırlık, erken benimseme primi ve ulema tepkisi; İstanbul/Selanik karşılaştırması; senet sicili korunur; 390/390 |
| POL-09 | Dalda | Mahalle dilekçeleri | İzmir'in liman ve iç mahallelerinde ekmek açığı veya iş kaybından doğan talepleri mevcut göstergelerle oluştur. Aynı talebin her hafta tekrarlanmadığını ve sorunun kendiliğinden çözülmesiyle kapandığını sına. | c759f53617b9 | Liman/iç mahalle ekmek ve iş dilekçeleri; tek açık dilekçe, 13 hafta sessizlik, kendiliğinden kapanma; 395/395 |
| POL-10 | Dalda | Zümreler arası ittifaklar | İki zümrenin tek bir meselede geçici iş birliği yapmasını sağla. Bir grubun desteğini çekmesinin sonucu değiştirdiği bir örnek kur. Ortakların nüfuzunu iki kez sayma. | 9cd7c9d70b12 | İstişare ittifakı: destekçi ile karşıt zümre; ortak küserse dağılır ve oylama döner; güç bir kez sayılır; 399/399 |
| POL-11 | Dalda | Şehir temsilcisinin hesabı | Mevcut temsilcilik sistemine görev başında seçilen ölçülebilir bir vaat bağla. Başarı ve başarısızlığın yeniden atanma koşullarına etkisini göster. Görev bitiminde tek değerlendirme yapıldığını sına. | 7dbadc7736b3 | Olağan/iddialı vaat; başarıda 26 hafta ucuz yenileme, başarısızlıkta 52 hafta yasak; tek değerlendirme; 402/402 |
| POL-12 | Dalda | Merkezle pazarlık | Mevcut merkez payı itirazında süreli bir karşı teklif seçeneği kur. Kabul, ret ve sürenin dolması durumlarını sına. Önceki haftalarda tahakkuk eden verginin değişmediğini doğrula. | 13fda4157ee6 | İtirazda 26 hafta %25 karşı teklif; kabul/ret/düşme; önceki tahakkuk değişmez; 406/406 |
| POL-13 | Dalda | Teftiş ve kayırmacılık | Mevcut himaye ve teftiş kayıtlarını kullanarak aynı gruba tekrarlı ayrıcalık vermenin siyasi riskini modelle. Şeffaf inceleme ve örtbas seçeneklerinin maliyetlerini karşılaştır. Bir bulguya iki kez ceza yazılmadığını göster. | e42dae5fd3a4 | Ayrıcalık defteri, 3. ayrıcalıkta şikâyet, şeffaf inceleme/örtbas, örtbas teftişte bir kez tazmin; 411/411 |
| POL-14 | Dalda | Göç ve yerel temsil | Göç alan ve veren şehirlerde yerel zümrelerin tepkisini gerçek göç kayıtlarına bağla. Nüfus taşımayı tekrar uygulama. Göç durunca geçici tepkinin azaldığını ve küçük hareketlerin sürekli olay üretmediğini sına. | 1419c9ff0c78 | Göç kaydına bağlı geçici zümre tepkisi; nüfus tekrar taşınmaz; küçük hareket sessiz; sönüm; 414/414; regional 2 no azil 1677 |
| POL-15 | Dalda | Venedik ile ikinci diplomatik ilişki | Mevcut Venedik ticaret hattını kullan. Amsterdam'dan farklı bir ayrıcalık talebi ve karşılık tanımla. Aynı teklife iki karşı tarafın farklı yanıt verdiğini ve mevcut gümrük istisnasının korunduğunu göster. | aeca2cc0f947 | Venedik Senatosu, tahil ruhsati, ayni teklife farkli yanit; gumruk %3 korunur. 421/421 test, bolgesel CSV POL-14 ile ayni. e516774 |
| POL-16 | Dalda | Elçiler ve haber gecikmesi | Uzak pazarlardan gelen diplomatik tekliflere yol süresi ve yanıt penceresi ekle. Hat kapanması, geciken yanıt ve teklif yoldayken kayıt yükleme durumlarında sonucun yalnız bir kez uygulandığını sına. | ce88d4bcc06a | Elci yol suresi (Venedik 4, Amsterdam 8), pencere varistan, gec kabul bir kez, hat kapanirsa kayip, kayit/yukleme ayni. 427/427, bolgesel CSV ayni. 0531159 |
| POL-17 | Dalda | Çatışan anlaşmalar | Aynı ayrıcalığı iki tarafa verme girişiminde mevcut yükümlülüğü ve ihlal maliyetini göster. Oyuncuya vazgeçme veya yeniden müzakere seçeneği sun. Süresi dolmuş anlaşmaların yeni teklifleri engellemediğini doğrula. | 1f710d057bdc | Iskele onceligi tek tarafa; cakismada yukumluluk ve ihlal bedeli, vazgec veya yeniden muzakere; suresi dolan engellemez. 433/433, bolgesel CSV ayni. 7b7aeab |
| POL-18 | Dalda | Karşı tarafın bağımsız kararları | Amsterdam ve Venedik'in ihtiyaç, güven ve taahhütlerine göre teklif vermesini, beklemesini veya reddetmesini sağla. Aynı başlangıçta kararların tekrarlanabildiğini, gizli oyuncu bilgisinin kullanılmadığını ve teklif sıklığının sınırlandığını göster. | 2caa42eee1a0 | PartnerView + saf Decide (teklif/bekle/reddet), 104 haftada en cok 2 teklif, gizli Izmir bilgisi kullanilmaz, ayni baslangic ayni kararlar. 438/438, bolgesel CSV ayni. aa5cee9 |
| POL-19 | Dalda | Döneme bağlı olay zincirleri | 1600–1700 içinde farklı dönemlere ait iki olay zinciri kur. Her zincirde en az iki oyuncu seçimi ve gecikmeli bir sonuç olsun. Tarihsel kaynakları belirt. Alternatif olay zamanlamasında çifte tetiklenmeyi önle. | a37c33c1d79c | Iki zincir (1619-24 konsoloslar, 1683-86 Kutsal Ittifak), ikiser secim + gecikmeli sonuc, kaynaklar belgede, alternatif kipte tek tetiklenme. 447/447; bolgesel 4/5, seed1 hazine 31662->9083. 1afea57 |
| POL-20 | Dalda | Yüzyıllık siyasi denge ve devir | Aynı beş başlangıçta siyasi kararları açık ve kapalı karşılaştır. Şehir desteği, kriz sıklığı, anlaşma süreleri, azil ve tekrarlanan kararları raporla. En az bir ara kayıttan devamı kesintisiz koşuyla karşılaştır. Sorunları ve açık simülasyon ihtiyaçlarını devir notuna ekle. | a92eea7e7b87 | politics alt komutu: acik 5/5, kapali 4/5; destek 55/63; kriz 0; Amsterdam bot oyununda reddediyor; 1650 kaydindan devam ayni. Sorunlar devir notunda. 450/450. 06568e7 |
| POL-21 | Dalda | Vali Gündemi çekirdeği | Şehre göre yüklenen odak ağacı verisini (koşul, maliyet, süre, kazanç, bedel, dışlama) işle. İzmir için Liman ve Ticaret, İaşe ve Halk, Lonca ve Zanaat kollarını kur. Aynı odağın iki kez etki vermediğini, dışlanan kolun kapandığını, kayıt ortasında devamı ve eski kayıtta kapalı kaldığını sına. | 1a4531c07da3 | Odak ağacı, İzmir 3 kol 18 odak, focus komutu, tek etki, dışlama, kayıt devamı; 458/458; bölgesel CSV aynı |
| POL-22 | Dalda | Vali'nin mirası | 1700'de veya azilde baskın kola ve göstergelere göre tek bir son belirle. Puan çarpanını bir kez uygula. Üç kolun bot oyununda birbirine %15 yakın sonuç verdiğini raporla. | 95297d94bb3c | Vali mirası: 3 kol sonu x1.25, gölge x0.9, eğilim x1.1, tek uygulama; kol puanları 30.9k/33.1k/33.0k (%7); 464/464; bölgesel aynı |
| POL-23 | Dalda | Şehre ve döneme özel odaklar | Bursa, Selanik ve İstanbul için ayrı odaklar ve dönem pencereleri (1620'ler, Girit, 1683–99 vb.) ekle. Alternatif olay kipinde pencerenin tek kez kaydığını ve yanlış şehirde açılmadığını sına. | 600774eb968d | Bursa/Selanik/İstanbul kolları, 7 dönem odağı, alternatif kipte tek kayma; kol puanları 32.1k/28.0k/31.9k (%12.5); 469/469; bölgesel aynı |
| POL-24 | Dalda | Odakların diplomatik duruşu | Seçilen odakların Amsterdam ve Venedik tutumunu (dost, tarafsız, rakip) değiştirmesini mevcut güven ve karşı taraf kararlarına bağla. Aynı etkinin iki kez uygulanmadığını göster. | f03e7440acbf | Odak duruşu (dost/tarafsız/rakip) nüfuza tek yoldan eklenir, saklanmaz; Girit Venediği rakip yapar ve teklif reddedilir; 472/472; bölgesel aynı |
| POL-25 | Dalda | Ajanlar | Simsar, kervanbaşı, tercüman, kapı kethüdası ve kaçakçı ağı için tutma bedeli, fiyat veya iş etkisi ve yakalanma riskini tanımla. Fiyat etkisini ekonomi hesabıyla tek yoldan uygula (ECO bağlantısı devir notunda). | 1bd31168b428 | 5 ajan, haftalık ücret, tek yol etki, kaçakçı %1 risk tek ceza; fiyat çarpanı ECO sözleşmesi bekliyor; 477/477; bölgesel aynı |
| POL-26 | Dalda | Rakip liman Sakız | Sakız'ı ticaret ve diplomasi rakibi olarak ekle. İzmir'in hat payını ve odak seçimlerini etkilediğini, mevcut Venedik ve Amsterdam hesaplarını bozmadığını sına. | 6bd139c57e00 | Sakız gücü odaklarla kayar, Batı hatlarına tek modifier (0.9-1.1), nötrde değişiklik yok; Venedik/Amsterdam hesapları ayrı; 482/482; bölgesel aynı |
| POL-27 | Dalda | Hazinedeki sapma | POL-20 koşusunun 4 numaralı başlangıcını tekrarla. İlk ayrışan haftayı ve gelir/gider kalemlerini bul. Nedeni ve tekrarlama testini kaydet. ECO kaynaklıysa ekonomi devrine kanıt bırak, katsayıyla örtme. | 4c4ec5abd61d | İlk ayrışma hafta 21 Venedik ruhsatı; fark tezgâh yatırımı 1666/1683, tek tezgâh ~24k/hafta, bez 300->525; ECO kanıtı HAZINE_SAPMA.md; test eklendi |
| POL-28 | Dalda | Vali tercihlerini sınayan bot | Liman, iaşe ve lonca stratejilerini aynı beş tohumda karşılaştır. Ajan ücretini, tamamlanan odakları, azli ve mirası raporla. 1650 kaydından devamı doğrula. | 9f78a5ffd84c | Liman 33.1k/1 azil, İaşe 25.8k/2 azil, Lonca 33.4k/0; ajan ücreti 104-140k; 1650 devamı düz ve liman için aynı; 484/484 |
| POL-29 | Dalda | Görev başında taahhüt | Valinin ilk yılında bir zümreye ölçülebilir söz vermesini sağla. Süre sonunda gerçekleşen ve bozulan söz için farklı güven sonuçlarını, söz vermeme ve kayıt devamını sına. | 6b0ca0b81e67 | İlk yıl tek söz, 4 tür; tutulan +8 kalıcı, bozulan 156 hafta -10, bir kez yargı; kayıt devamı; PledgeTests 5/5 |
| POL-30 | Dalda | Mahallelerin ortak talebi | İki mahallede aynı sıkıntı sürerse tek ortak dilekçe aç. Erken çözümle süresi dolan kararı karşılaştır. Aynı hafta iki ceza oluşmasın. | d355e03ef03b | İki mahalle aynı sıkıntıda tek ortak dilekçe, cezasız birleşme, x1.5 sonuç, tek ceza; erken çözüm +5, süre dolumu -6; bölgesel t5 küçük fark |
| POL-31 | Dalda | Lonca arabuluculuğu | Esnaf ve tüccar arasındaki anlaşmazlıkta üç uzlaşma yolu sun. Her seçeneğin desteğe ve ittifak süresine etkisini iki şehirde ölç. | c74586fc8cbb | Esnaf-tüccar anlaşmazlığı, 3 yol (narh/ortaklık/kadı) farklı süre; Bursada ortaklık, Selanikte narh en iyi; 498/498; bölgesel 4/5 korunur |
| POL-32 | Dalda | Temsilci değişimi | Başarısız temsilciyi tutma veya değiştirme kararında yerel güvenle merkez itibarını karşılaştır. Yeni temsilci eski kararın ödülünü tekrar alamamalı. | b22919a04483 | Tut/değiştir kararı, yerel güven terimi; StewardDecisionTests 5/5; bölgesel aynı |
| POL-33 | Dalda | Elçi vekâleti | Tercüman tutup çıkarıldığında yoldaki tekliflerin süre ve yetkilerini koru. Yalnız yeni görevlendirmelerdeki farkı ve süresi dolmuş cevabı sına. | 89a3f79ab564 | Leg/Credentials gidişte sabit, tercüman yalnız yeni görevde −1 hafta; EnvoyCredentialTests 5/5 |
| POL-34 | Dalda | Diplomatik itibarın onarımı | Bozulan anlaşmadan sonra süreli telafi teklifi oluştur. Amsterdam ile Venedik güveni bağımsız değişsin. Tekrar yükleme güveni iki kez artırmasın. | 8240f6cff088 | Süreli onarım teklifi, taraf başına taksit, yeniden yüklemede tek ödeme; DiplomaticRepairTests 4/4 |
| POL-35 | Dalda | Sakız ile geçici mutabakat | Rekabeti sınırlayan süreli pakt ve ihlal seçeneği ekle. Süre bitiminde normal rekabeti döndür. Hat etkisini mevcut Sakız hesabından bir kez geçir. | 7f6a01868c0f | Pakt bandı ±0.02 aynı Sakız değiştiricisinden, süre sonunda olağan rekabet, bozma; 516/516 |
| POL-36 | Dalda | Mali krizde siyasi tepki | Ödeme gecikmesi ve kefil kaybına zümre tepkisi için salt okunur olay girdisi ve örnek testler hazırla. Aynı borç için mükerrer tepkiyi engelle. Gerçek defter bağlantısını INT devrine yaz. | d9df0f24dfb3 | FiscalEvent salt okunur girdi, borç başına tek tepki; defter bağlantısı devir notunda INT için; FiscalReactionTests 5/5 |
| POL-37 | Dalda | Kurumlara yerel itiraz | Yeni kurum açılışında çıkar kaybeden zümreyi belirle. Müzakere ve ertelemenin süre ve destek farkını, kurum açılmadan etki oluşmadığını doğrula. | 8f3ce91ea690 | Kaybeden zümre itirazı, müzakere 8 hf/erteleme 26 hf, açılış öncesi etki yok; InstitutionObjectionTests 4/4 |
| POL-38 | Dalda | Yeni siyasi katmanların dengesi | POL-28 koşularını yeni kararlarla tekrarla. Beş tohum için kriz sayısı, tekrarlanan seçenekler, gelir, azil ve kayıt tutarlılığı farklarını paylaş. Tarihsel dayanakla oyun varsayımını ayır. | de5d50c19e64 | Decide botu, 5 tohum karşılaştırma docs/politics/DENGE_POL38.md; kriz düştü, arabuluculuk sık, aziller hazine erimesine bağlı; 527/527 |
| POL-39 | Dalda | Arabuluculuk sıklığı | f47073e ile seçilmiş 104 haftayı koru. Eski 52 hafta ve 104 haftayı beş tohumda karşılaştır. Kriz ve karar sıklığını paylaş. | 7fe62310911e | 104 hafta korundu; arabuluculuk -%30-40, aktif modlarda kriz arttı, azil 10->7; docs/politics/ARABULUCULUK_SIKLIGI.md |
| POL-40 | Dalda | Mali tepki sözleşmesi | POL-36 olaylarını aynı borç kimliğiyle iki ayrı aşamada sına. Kısmi tahsilatı kesin kayıptan ayır. Gerçek bağlantı için örnek girişleri yaz. TermCredit ve ekonomi dosyalarını INT için bırak. | 1351950ada7e | partial/written_off aşamaları, aynı borç kimliği, örnek girişler; FiscalStageTests 4/4; TermCredit INT için bırakıldı |
| POL-41 | Dalda | Liman rekabeti ve kıtlık | Sakız paktıyla Venedik tahıl talebinin aynı haftada kesiştiği senaryoyu sınayıp çifte yaptırımı önle. Sadece siyaset dalındaki karar yollarını düzenle. | 608e4359c445 | Yaptırımlı hatta Sakız kesintisi yok; PortRivalryShortageTests 3/3 |
| POL-42 | Dalda | Vali devrinde bekleyen kararlar | Azil ve 1700 sonrasında açık dilekçe ve taahhütlerin tek kez kapandığını sına. Serbest oyuna devamda aynı miras iki kez verilmesin. | 9dabcecb6978 | TermEnd.Close: dilekçe/söz/temsilci kararı bir kez devredilir; serbest oyunda tek miras; TermEndTests 3/3 |
| POL-43 | Dalda | Yerel temsil ve göç | Nüfus kazanan ve kaybeden şehirlerde temsilci hesabının tutarlılığını, göç yokken tarafsızlığı ve tekrar yüklemeyi doğrula. Nüfus hesaplarını değiştirme. | f486563e721e | Kazanan/kaybeden şehir, göçsüz tarafsızlık, yüklemede tek etki; LocalRepresentationTests 3/3; kod değişmedi |
| POL-44 | Dalda | Siyasi regresyon raporu | POL-39–43 ile beş tohumdaki azil, kriz ve arabuluculuk sayılarını POL-38 ile karşılaştır. INT için her sorunu dosya ve test adıyla sırala. Ekonomi kodunu birleştirme. | 5f7799cdf0d9 | POL-40–47 koşuları değiştirmedi; INT için 7 madde dosya/test; docs/politics/REGRESYON_POL44.md |
| POL-45 | Dalda | Venedik teslim zamanı | Geciken tahılda senatonun sevkiyat yerine gerçek teslim haftasına tepki vermesini sınayan örnek hazırla. Piyasa kodunu değiştirme. Bağlantı INT-18 içinde. | 6fbc1f549031 | ArrivalFeed + Expect salt okunur giriş, teslim haftasına tepki; VeniceArrivalTests 2/2; INT-18 bağlantısı devir notunda |
| POL-46 | Dalda | Zümre ve meslek hareketi | Aynı mahalle içindeki çırak mezuniyetiyle dış göçün desteğe etkisini ayır. Yeni işçinin nüfusu iki kez artırmadığını siyasi testte doğrula. | 595aad8cc5d1 | WorkforceEvent salt okunur: mezuniyet/gelen/giden ayrı, nüfusa dokunmaz; WorkforceReactionTests 4/4 |
| POL-47 | Dalda | Borç sonrası güven | POL-40 sonrasında kısmen ve tamamen kapanan borçta güvenin toparlanmasını ayrı ölç. Kefilin ödediği tutarı kesin zarar sayma. Aynı olay ikinci kez ödül vermesin. | d95cf24f0e4a | settled +2, kısmi kayıp −4/−8, kefil ödemesi zarar değil, tek ödül; DebtTrustTests 3/3 |
| POL-48 | Dalda | Siyasi karar yükü | POL-44 raporunda on yıldaki karar ve tekrar sayılarını beş tohumda karşılaştır. 10–35 saat hedefine göre seyrek ve yoğun dönemleri işaretle, bot süresini insan süresi olarak kullanma. | 4617f93224e5 | Onyillik karar sayisi 5 tohumda; 1645-69 seyrek, 10-35 saat hedefi icin isaretlendi; docs/politics/KARAR_YUKU.md |
| POL-49 | Dalda | Halef ve bekleyen işler | f3d647b sonrası ölüm ve azilde taahhütlerin, kararların ve şehir borcunun devrini kayıt dönüşünde sına. | 3bea7a4c226d | TermEnd.Succession: söz devredilir, şehir kararları ve borç kalır, savaş kararı boş makamda düşmez; SuccessionHandoverTests 3/3 |
| POL-50 | Dalda | Girit dönemi ölçümü | c3ab6bc sonrası POL-48 ölçümünü yinele. 1645–1669 karar boşluklarını, özellik seçeneklerini ve dönem dışı tetiklemeleri kontrol et. | a30a8aa4e73d | Savaş on yıllarında 14-29 karar, dönem dışı 0, özel seçenek liman 90/iaşe 65/lonca 75 (100 içinde); docs/politics/KARAR_YUKU.md |
| POL-51 | Dalda | Vali yetkileri | Köken, din, özellik ve kusur birleşimlerinde geçersiz komutun durum değiştirmediğini ve engel gerekçesini doğrula. | a30a8aa4e73d | GovernorAuthorityTests: her aşamada reddedilen komut durumu değiştirmez, Blocker metni = hata; 584/584 |
| POL-52 | Dalda | Venedik yönetimi | POL-15 üzerine meclis ve tüccar çıkarlarını çatıştıran iki karar ve yerel hedef ekle. | cdeb57de7521 | Venedik: tahıl tavanı ve arsenal kararları, lagün iaşe hedefi; ForeignCourtTests 13/13; 597/597; docs/politics/YABANCI_SARAYLAR.md |
| POL-53 | Açık | Amsterdam yönetimi | POL-05 üzerine şehir yönetimi ile ticaret çevrelerinin ayrıcalık pazarlığını iki sonuçla sına. | — | — |
| POL-54 | Açık | İsfahan yönetimi | Saray, esnaf ve kervan temsilcileri arasında yükümlülük ve itiraz zincirini iki sonuçla doğrula. | — | — |
| POL-55 | Açık | Surat yönetimi | Liman görevlileri ve tüccarların imtiyaz pazarlığında kabul, ret ve süre bitimini sına. | — | — |
| POL-56 | Açık | Yerel görev devri | POL-52–55 sonrası yönetici değişiminde yerel hedeflerin korunmasını ve ilgisiz Osmanlı olaylarının elenmesini doğrula. | — | — |
| POL-57 | Açık | Uluslararası kriz | POL-18 sonrası üç taraflı ayrıcalık çatışmasında tarafsızlık, misilleme ve uzlaşmayı karşılaştır. | — | — |
| POL-58 | Açık | Mahalleden merkeze itiraz | POL-30 sonrası talebin merkeze taşınmasını, uzlaşınca kapanmasını ve tekrar ceza üretmemesini sına. | — | — |

## Ortak altyapı ve entegrasyon

| Görev | Durum | İş | Kabul ölçütü | Kanıt | Sonuç veya engel |
|---|---|---|---|---|---|
| INT-01 | Kısmi | İlk entegrasyon | İki dalın güncel farklarını incele. Temiz birleşik testleri ve ortak dala alınan sürümü ayrı kaydet. | 8c9ca2c | f0f16a7 ekonomi 435/435. f47073e ile geçici birleşimde INT-18 düzeltmeleri sonrası seçili 93/93. Tam birleşim ve kalıcı aktarım açık. |
| INT-02 | Açık | Ülke ve şehir kimliği | Sabit İzmir varsayımlarını envanterle. Yönetim, bölge ve dış pazar kimliklerini doğrula. | — | — |
| INT-03 | Açık | Hukuk ve yetki sözleşmesi | POL-04 ile ECO-10 için yönetim değiştiğinde yetkileri yenile, yerel kaynakları koru. | — | — |
| INT-04 | Açık | Ortak olay ve komut sırası | Çakışan karar, süre sonu ve olayları bir kez uygula. Duraklatma ve yeniden yüklemede sıra aynı kalsın. | — | — |
| INT-05 | Açık | Veri doğrulama | Mal, zümre, ülke, şehir, tarih ve rota referanslarındaki geçersiz girdileri anlaşılır hatalarla reddet. | — | — |
| INT-06 | Açık | Kayıt geçişleri | Eski ve yeni şehirli kayıtları sürüm ve içerik parmak iziyle doğrula. Eksik alanlar için güvenli varsayılanları sına. | — | — |
| INT-07 | Açık | Kayıt güvenilirliği | Yarım yazma, bozuk kayıt, yedek geri dönüşü ve normal/demir mod sınırlarını test et. | — | — |
| INT-08 | Açık | Deterministik tekrar | Aynı komutlarla hızlar, kesintisiz koşu ve ara kayıttan devamın sonuçlarını karşılaştır. | — | — |
| INT-09 | Açık | Çok şehirli kampanya | İkinci yönetim ve başlangıç şehriyle uçtan uca koşu yap. İzmir'e özel olayların yanlış kentte çalışmasını engelle. | — | — |
| INT-10 | Açık | Oynanabilir komut kapsamı | Her yeni kararın oyuncu komutunu, koşulunu, maliyetini ve sonucunu simülasyonla eşleştir. Yalnız işlevsel erişimi doğrula. | — | — |
| INT-11 | Açık | Hedefler ve puanlama | Ticaret, mali dayanıklılık ve siyasi güven yollarını karşılaştır. Ödülleri tek sefer ver. | — | — |
| INT-12 | Açık | Dönem sonu | Azil, normal bitiş, serbest oyun ve kayıt devamında süreli anlaşmaların ve borçların sonucunu sınayıp raporla. | — | — |
| INT-13 | Açık | Performans | Şehir ve nüfus sayısını artırarak haftalık işlem süresi, bellek ve kayıt boyutunu ölç. Eski ölçümle kıyasla. | — | — |
| INT-14 | Açık | Uzun koşu testleri | Ekonomi ve siyaset bir aradayken regional ile finance için en az 20 ortak tohum kullan. Teknik arızayı oyun içi kayıptan ayır. | — | — |
| INT-15 | Açık | Sürekli doğrulama | Kısa senaryoları, kayıt devamını ve uzun koşu raporlarını CI'da tekrarla. Başarısız tohumları sakla. | — | — |
| INT-16 | Açık | Sürüm adayı | Temiz kurulumdan derle, veri dosyaları, kayıt yolları, çevrimdışı açılış ve ilk 10 yılı doğrula. | — | — |
| INT-17 | Açık | Başlangıç şehri seçimi | Oyuncu yeni oyunda İzmir, Bursa, Selanik veya İstanbul'u seçebilsin. `data/cities/<şehir>_1600`, `SimState.Create` şehir parametresi ve yeni oyun menüsünü bağla. İzmir'e özel sistemlerin başka şehirde kapalı kaldığını, odak ağacının (POL-21) şehre göre yüklendiğini ve eski kayıtların İzmir olarak açıldığını sına. INT-02 ve INT-09'a bağlı. | — | — |
| INT-18 | Açık | Liman ve şehir bağlantıları | CityEconomy.EnsureCities döngüsünde siyasi zümreleri her yeni şehir için bir kez kur. AmsterdamMarket.PolicyFactor alanı tek kalsın, LastReceived korunsun. POL-45 teslim zamanını doğrula. | — | — |
| INT-19 | Açık | Mali tepki entegrasyonu | ECO-35 ile POL-40 olaylarını bağla. Tek borçta çalışan, finansör ve kefil sırasını, siyasi cezanın tek uygulanmasını ve kayıt devamını doğrula. | — | — |
| INT-20 | Açık | Avrupa'da oynanabilir başlangıçlar | INT-02, INT-09 ve INT-17 üzerinden Venedik ve Amsterdam için ayrı yerel yönetim, kredi, üretim, hedef ve olay verisi bağla. Yeni oyun, kendi pazarına satış engeli, kayıt dönüşü ve 1600–1700 koşularını doğrula. | — | — |
| INT-21 | Açık | Asya'da oynanabilir başlangıçlar | INT-02, INT-09 ve INT-17 üzerinden İsfahan ve Surat için kervan ve liman ekonomilerini, yerel yönetim, finans, hedef ve olayları bağla. Yeni oyun, yerel kararlar, kayıt dönüşü ve 1600–1700 koşularını doğrula. | — | — |
| INT-22 | Açık | Ortak dosya incelemesi | INT-01 öncesi Program, CommandHandler, SimState, CityEconomy, TaxSystem, AmsterdamMarket ve TradeSystem farklarını incele. Cizye ve hamaliyeyi ayrı doğrula. | — | — |
| INT-23 | Açık | Oyun ekranlarını bağlama | INT-01, INT-19 ve QA-07 sonrası feature/ui dalını temiz alanda birleştir. Yerel çalışmaları koru. Yeni oyun, devam, yükleme ve ayarları sına. | — | — |
| INT-24 | Açık | Vali oluşturma | INT-23 ve POL-51 sonrası seçimleri Governor.Catalogue, Religion.Choices ve governor komutlarına bağla. Blocker gerekçesini göster ve kaydı yeniden aç. | — | — |
| INT-25 | Açık | Halef seçimi | INT-24 ve POL-49 sonrası ölüm, duraklatma ve halef seçimini bağla. Yüklemede ikinci seçim oluşmasın. | — | — |
| INT-26 | Açık | Şehir ve pazar eşlemesi | INT-02 ve INT-18 sonrası beş başlangıcı tekil kent ve pazar kimlikleriyle eşleştir. Kendi pazarına seferi engelle. | — | — |
| INT-27 | Açık | Venedik verisi | INT-26, ECO-37 ve POL-52 ile venice_1600 başlangıcını kur. İlk karar ve seferi doğrula. | — | — |
| INT-28 | Açık | Amsterdam verisi | INT-26, ECO-38 ve POL-53 ile amsterdam_1600 başlangıcını kur. İlk karar ve takası doğrula. | — | — |
| INT-29 | Açık | İsfahan verisi | INT-26, ECO-39 ve POL-54 ile isfahan_1600 başlangıcını kur. Deniz limanı gerektirmeden kervanı doğrula. | — | — |
| INT-30 | Açık | Surat verisi | INT-26, ECO-40 ve POL-55 ile surat_1600 başlangıcını kur. İlk karar ve avansı doğrula. | — | — |
| INT-31 | Açık | Oturum ve şehir görünümü | INT-23 ve INT-27–30 sonrası seçilen şehir ile görünümü eşleştir. Önizleme ve geri dönüşte etkin kampanyanın değişmediğini sına. | — | — |

## Oynanış ölçümü ve yayın

| Görev | Durum | İş | Kabul ölçütü | Kanıt | Sonuç veya engel |
|---|---|---|---|---|---|
| QA-01 | Açık | Tempo ölçümü | Arka plan, bekleme ve tekrar oynanan süreyi ayır. Yerel kayıt verisini doğrula. | — | — |
| QA-02 | Açık | İlk 10 yıl | 1600–1610 için altı oyuncuyla iki hız dene. İlk karar, boş bekleme, 40–55 dakika ve 10–20 anlamlı seçim hedeflerini ölç. | — | — |
| QA-03 | Açık | Orta ve geç dönem | 1650 ve 1690 başlangıçlarında 10 yıllık kesitlerle karar çeşitliliğini ve tekrarları ölç. | — | — |
| QA-04 | Açık | Tarihsel denetim | Kurum ve olayların dönem, bölge, kaynak ve denge varsayımlarını ayır. Alternatif tarihte önkoşulları test et. | — | — |
| QA-05 | Açık | Tam kampanya | En az 20 bağımsız tamamlanmış insan kaydında 10–35 saat oranını ve 18–22 saat medyan hedefini ölç. Terk ve azilleri ayrıca say. | — | — |
| QA-06 | Açık | Yayın kararı | Kritik hataları, açık denge risklerini, kayıt geçiş sonuçlarını ve sürüm kapsamını tek raporda değerlendir. | — | — |
| QA-07 | Açık | Birleşik mali regresyon | INT-19 sonrası POL-44 koşularını aynı tohumlarla yinele. Azil, hazine ve çift ceza farklarını önceki raporlarla karşılaştır. | — | — |
| QA-08 | Açık | Vali kayıt matrisi | INT-25 sonrası eski İzmir, yeni vali, ölüm öncesi ve halef sonrası kayıtları aç. Yaş, yetki ve kararları karşılaştır. | — | — |
| QA-09 | Açık | Avrupa kabulü | INT-27–28 sonrası iki şehirde 1600–1700 koşusu, yerel karar ve ara kayıt dönüşünü ayrı raporla. INT-20 için kanıt ekle. | — | — |
| QA-10 | Açık | Asya kabulü | INT-29–30 sonrası iki şehirde 1600–1700 koşusu, yerel karar ve ara kayıt dönüşünü ayrı raporla. INT-21 için kanıt ekle. | — | — |
| QA-11 | Açık | Şehirler arası yalıtım | INT-31 sonrası beş başlangıcı sırayla aç. Önceki şehrin borç, olay, hedef ve seçimlerinin taşınmadığını doğrula. | — | — |
| QA-12 | Açık | Kampanya karşılaştırması | QA-09–11 ve ECO-43 sonrası beş şehirde karar yoğunluğu, iflas ve bitirme oranlarını karşılaştır. QA-05 insan ölçümlerini ayrı tut. | — | — |
| QA-13 | Açık | Sürüm paketi | INT-16 öncesi temiz kurulumda oyun açılışı, veri dosyaları, lisanslar, kayıt dizini ve önceki sürüme dönüşü doğrula. | — | — |

## Koşullu genişleme

1600–1700 varsayılan dönemdir. EXT-01 kararı olumlu olmadan sonraki dönemlere başlama. Her dönem önceki dönemin ölçümlerine bağlıdır.

| Görev | Durum | İş | Kabul ölçütü | Kanıt | Sonuç veya engel |
|---|---|---|---|---|---|
| EXT-01 | Koşullu | 1700 sonrası kapsam kararı | QA-03 ve QA-05 verileriyle dönem uzatmanın karar yoğunluğu ve süreye etkisini değerlendir. | — | — |
| EXT-02 | Koşullu | 1700–1750 | Ödeme ağları, kurum rekabeti ve liman krizlerinin devrini ayrı deneme kaydında sına. | — | — |
| EXT-03 | Koşullu | 1750–1800 | Usta, su gücü ve ithal makine maliyetlerini karşılaştır. Lonca ve göç etkilerini doğrula. | — | — |
| EXT-04 | Koşullu | 1800–1850 | Kömür, buhar, konut ve dışa bağımlılığı birbirine bağla. Erken ve geç sanayileşme yollarını karşılaştır. | — | — |
| EXT-05 | Koşullu | Dönem geçişi | 13.000 haftalık koşuda kurum, kayıt, fiyat, nüfus ve performans sınırlarını sına. İnsan süresi ölçülmeden varsayılan bitişi değiştirme. | — | — |
