# Hata ayıklama devir notu

Dal: `fix/debug`, tabanı `claude/project-thread-5bfrs1` (1968192).

## 2026-12-22

- **Interface scale kaldırıldı.** Bütün ekranlar sabit 1600×960 yerleşimde. %100 dışındaki her değer ekranı bozuyordu, %150 ayarlara dönüşü de kapatıyordu. Eski `settings.cfg` içindeki değer artık okunmaz. Yerleşim pencereye uyar hâle gelince ayar geri eklenebilir.
- **Hiçbir şeye bağlı olmayan iki ayar kaldırıldı:** Texture quality ve Day–night cycle. Gece/gündüz tuşu (N) Controls sayfasına yazıldı.
- **Back artık değişen ayarları uygular.** Önceden yalnız kaydediyordu, değişiklik sonraki açılışta görünüyordu.
- **Olay kartı oyunu `PendingEvent` ile durdurur, `Paused` değerine dokunmaz.** Seçimden sonra oyun önceki hızında sürer. Oyuncu zaten durdurmuşsa durmuş kalır. Kart açıkken Space bir şey yapmaz.
- **Tarih gün gün ilerler.** Simülasyon haftalık kalır, gün `WeekClock.Progress` değerinden hesaplanır (`Ui.Date`).
- **M tuşu haritayı açıp kapatır.** Controls sayfasında yazıyordu ama çalışmıyordu.

Testler: Sim.Tests 353/353, `--smoke-test` geçti.

Birleştirirken: `balance/fixes-v1` içindeki `Main.Prompts.cs` siyasi kartı açarken `pause` komutu veriyor ve sonra geri almıyor. Aynı davranış için o komut kaldırılmalı, `_Process` içindeki `running` koşuluna `promptCard == null` eklenmeli.
