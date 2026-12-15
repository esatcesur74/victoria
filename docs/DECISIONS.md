# Karar kaydı

## 2026-12-14 · Paralel geliştirme

- Ortak taban `balance/fixes-v1`. İş kolları `feature/economy` ve `feature/politics`. Ayrı Git çalışma ağaçları kullanılır.
- Ana klasördeki yerel 3D, arayüz, README ve SPEC düzenlemeleri iş kollarına kopyalanmadı. Görsel entegrasyon ayrı incelenecek.
- Otomatik koşularda azil geçerli bir oyun sonucudur. Denge değişiklikleri karşılaştırmalı ölçüm gerektirir.
- Kampanya 1600–1700. Tarihsel yorum, oyun dengesi varsayımı ve ölçülen sonuç ayrı tutulur.

## 2026-12-14 · Vali Gündemi ve başlangıç şehri

- Oyuna odak ağacı ("Vali Gündemi") eklenir. Oyuncu odak seçerek oyun tarzını belirler: süreli, bedelli ve koşullu odaklar kalıcı kazanç ve bedel verir. Üç ana kol (Liman ve Ticaret, İaşe ve Halk, Lonca ve Zanaat) birbirini kısmen dışlar. Ağaç şehre ve döneme göre değişir, diplomatik tutuma ve ajanlara bağlanır. Görevler POL-21–POL-26.
- Oyunun sonu: 1700'de veya azilde baskın kola göre tek bir "Vali'nin mirası" sonu ve puan çarpanı. Serbest oyun sürer.
- Oyuncu başlangıç şehrini seçebilir (İzmir, Bursa, Selanik, İstanbul). Şehir verisi, `SimState.Create` ve yeni oyun menüsü ortak dosya olduğundan INT-17 altında entegrasyon sorumlusuna aittir. POL kolu odak ağacını şehir kimliğine göre yükler, başka şehirde veri yoksa ağaç kapalı kalır.
- Dosyalar: ilk sürümde ağaç `FocusTree.cs` içinde şehir kimliğine göre tanımlıdır; veri doğrulama (INT-05) hazır olunca `data/focus/<şehir>.json` dosyasına taşınır. `src/Sim/Politics/FocusTree.cs`, `focus` komutu (`CommandHandler`), `SimState.Focus`. Kayıt uyumu: eski kayıtlarda ağaç kapalı. Doğrulama: birim testleri, bölgesel koşu ve `politics` raporu.
- Tarihsel dayanak ile oyun varsayımı odak belgelerinde ayrı yazılır.

## 2026-12-15 · Avrupa ve Asya'da oynanabilir şehirler

- Oyuncu 1600'de farklı devletlerde şehir yönetebilecek. İlk sürümde bütün ülkeleri temsil etme şartı yok. Öncelik mevcut ticaret ağıyla bağlantılı, yönetim ve üretim açısından farklı kararlar sunan merkezlerde.
- İlk dış şehirler için çalışma listesi Avrupa'da Venedik ve Amsterdam, Asya'da İsfahan ve Surat. İzmir mevcut başlangıç olarak korunur. INT-17 kapsamındaki diğer Osmanlı şehirleri planda kalır. Sonraki adaylar için ilk koşuların sonuçlarına bakılır.
- Şehir seçimi yerel idareyi, yetkileri, vergileri, üretim maliyetlerini, ticaret bağlantılarını, kredi kurumlarını, olayları ve hedefleri belirler. Her başlangıçta aynı Osmanlı görev zincirini kullanma. Tarihî kaynakları ve oyun dengesi varsayımlarını ayrı belgele.
- Her yeni şehir için `data/cities/<şehir>_1600` verisi, yönetim kuralları, `SimState.Create`, yeni oyun seçimi ve kayıt yükleme birlikte doğrulanır. Eski İzmir kayıtları korunur. Şehir kimliği ile dış pazar kimliği ayrılır, oyuncu kendi şehriyle dış ticaret yapamaz.
- Görsel önizleme veya ticaret rotası oynanabilirlik kanıtı sayılmaz. INT-20 ve INT-21 için başlangıçtan dönem sonuna simülasyon, yerel kararlar ve kaydet/yükle denemesi gerekir.

Yeni kararlarda tarih, gerekçe, kapsanan dosyalar, kayıt uyumluluğu ve doğrulama yöntemini belirt.
