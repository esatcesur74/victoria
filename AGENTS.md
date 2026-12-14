# Ortak çalışma kuralları

Önce kullanıcının son talimatını, [görevleri](docs/TASKS.md), [devir yöntemini](docs/HANDOFF.md) ve [kararları](docs/DECISIONS.md) oku. Türkçe iletişim kur. Yerel dosyalar ile uzaktaki son kayıt farklı olabilir.

1. `git status -sb` ve `git worktree list` ile konumu doğrula. `scripts/Coordination.ps1 -Refresh` ile uzak kayıtları ve iki iş kolunun notlarını kontrol et. Ağ yoksa son yerel görünümü kullan ve bunu belirt.
2. Yalnız kendi görevine ait dosyaları değiştir. Aynı dosyaya iki kişi ihtiyaç duyuyorsa önce [görev panosunda](docs/TASKS.md) tek bir sorumlu belirle. Bağımsız kısımları sürdürebilirsin.
3. Değişikliği ilgili testlerle doğrula. Simülasyon zamanı, kayıt uyumluluğu ve mali dengeleri koru. [Mimari](docs/ARCHITECTURE.md) ve [yol haritası](docs/ROADMAP.md) başlangıç noktalarıdır.
4. Her anlamlı değişikliği ayrı commit yap. Yalnız kendi dosyalarını seçerek ekle, `git diff --cached --check` ve `git diff --cached` ile incele. Git yazar ve kaydeden kimliği mevcut esatcesur74 hesabı olmalı. Otomatik imza, ortak yazar, araç adı veya tanıtım ekleme. Kimlik uyuşmazsa kimliği değiştirmeden bildir.
5. Her commitin ardından kendi dalını origin'e gönder ve sonucu bildir. Push reddedilirse nedenini incele. Force push, geçmişi yeniden yazma ve başkasının değişikliğini silme. Başarısız gönderimi yapılmış sayma.
6. Her görevi başlatırken ve tamamladığında [pano güncelleme akışını](docs/HANDOFF.md) uygula. Önce kendi devir notunu, değişen yolları ve testleri kaydet. Kendi dalına push yaptıktan sonra `scripts/Update-Task.ps1` ile ortak `docs/TASKS.md` satırını güncelle ve uzaktan doğrula. Yalnız görev kaydı bu yolla ortak dala gider. Kod entegrasyonunu ortak dal sorumlusu yapar. Başkasının çalışma dosyalarını ve yerel görsel çalışmaları koru.
