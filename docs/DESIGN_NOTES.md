# Sayısal varsayımlar ve içerik sınırları

Bu uygulama SPEC.md içindeki M0–M7 sistemlerini ve M6 yer tutucu şehir görünümünü hedefler. M8 nihai resim, bina sprite’ları, ses ve kaplamalar ayrı sanat tasarımını bekler.

- TODO(spec): Dış pazar fiyatları kesinleştirilmemiştir. Şehir JSON’undaki İstanbul ve Venedik fiyatları oyun dengelemesi için geçici değerlerdir.
- TODO(spec): Sekiz olayın onaylanmamış sayısal etkileri geçici olarak JSON’da tutulur. Celali örneğinin nüfus/hazine etkileri tasarımdan alınmıştır. Yaklaşık kırk olaylık havuzun geri kalanı yazılmamıştır.
- TODO(spec): Başlangıç hazinesi belirtilmediğinden şehir verisinde 250.000 akçe kullanılır. Başlangıç işletme kasaları ve sahip servetleri de geçici denge değerleridir.
- TODO(spec): Yetişkin erkek kohortları verilmediğinden cizye için toplam nüfusun %25’i kullanılır. Vergi muafiyeti ve Frenk müstemen statüsü ayrıca değerlendirilir.
- TODO(spec): Sayısal terfi/düşüş kuralları verilmemiştir. Servet, ücret ve göç hesaplanır; meslekler kendiliğinden dönüştürülmez.
- TODO(spec): Lonca rekabeti ve kahve baskısı koşulları desteklenir; kesin yasa ağacı verilmemiştir.
- TODO(spec): İrsaliye miktarı ve müfettiş zincirinin gecikmesi belirtilmemiştir. Yıllık 500 akçe ve üst üste iki ödenmeyen yılda görevden alma geçici kuraldır.
- TODO(spec): Hasat haftaları tahıllarda 26., zeytinde 41. hafta olarak veriyle seçilmiştir. Yıllık verim haftalık verimin 52 katıdır. Başlangıç ambarı ilk hasada kadar tedarik sağlar.
- TODO(spec): Yeni içerik tarifleri, üretim ölçekleri ve fiyatları tarihsel ölçüm iddiası taşımaz. Barut devlet mülkiyetine, tütün 1610 ve sonrasına kısıtlanmıştır. Ham ipek, kahve ve bazı lüksler dış pazardan sağlanır.

## Kabul verisindeki gerilimler

1. Fırınlar 1.080 un kullanır; çiftçi, değirmenci ve fırıncı ücretlerinin tamamını aynı zincirin geliriyle finanse etmek, bölüm 14’teki 22–24 akçe çiftçi ücretini kendiliğinden garanti etmez. Ücretler kâra göre haftada en fazla %2 ayarlanır; raporlar kalibrasyon sonucunu gösterir.
2. İkame formülü un ve arpayı hane tüketimine de açar; tüm unun fırınlara gitmesiyle hesaplanan 1.200 ekmek kabul hesabı, hanelerin un talebiyle birlikte yeniden sınanmalıdır.
3. Limanın 76 hamalının ücretini hazine öder. Vergi tabanı, başlangıç servetleri ve irsaliye sayıları kesinleşmeden uzun tam-sistem koşularında bütçe açığı olabilir. Denge aracı görevden alınmayı başarı gibi sunmaz.

## Varlık sözleşmesi

Her bina ve gemi `owner_id` taşır. Şehir slotları normalize edilmiş `x/y` koordinatları ve tür taşır. Nihai şehir arka planı bu koordinatlarla aynı sabit kamerayı kullanmalıdır. Bina sprite’ları bu slotların merkezine hizalanır; tarih, fiyat ve karar metinleri görsel dosyasına gömülmez. Böylece resimler değiştiğinde simülasyon veya arayüz mantığı değişmez.

## Doğrulama ortamı

Windows üzerindeki Smart App Control bu makinede yerel derlenen imzasız DLL’leri engelliyor. Güvenlik ayarı değiştirilmemiştir. Derleme ile çalışma zamanı doğrulaması ayrı raporlanır; GitHub Actions Linux ortamında xUnit ve CLI koşularını yürütür.
