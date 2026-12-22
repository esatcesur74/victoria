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

## Başarım (dal `perf/optimize`, taban `feature/ui-screens` 23ae209)

- **Yalnız açık çekmece kurulur.** Haftalık yenileme önceden sekiz sayfanın hepsini baştan kuruyordu. `Refresh()` artık sayfaları `stalePages` ile eski sayar, `BuildPage(key)` açık olanı kurar. Yeni çekmece sayfası eklenirken `PageBox` ve `BuildPage` içine de yazılmalı.
- **Açık sayfanın yalnız değişen düğümleri yenilenir** (`UI/Revision.cs`). Kendi `_Draw` yöntemi olan denetim `IPrinted`, düğmeler `Choice` olmalı. Ek olay bağlanan düğmede `Unique = true` gerekir, yoksa eski düğme ekranda kalabilir.
- **İlk hafta takılması:** Başlık ekranı açıkken ayrı bir şehir başka iş parçacığında 53 hafta oynatılır (`Rehearse`). Gerçek şehre ve rastgele sayılara dokunmaz.
- **Pencere arkadayken** en çok 30 kare çizilir.

Ölçüm (ekran kartsız Linux kapsayıcısı): haftalık yenileme ortalama 128–172 ms yerine 3,8 ms. İlk hafta 160 ms yerine 23 ms. Karşılaştırılan her durumda güncellenen sayfa baştan kurulanla aynı çıktı.

Testler: Sim.Tests 930/930, `--smoke-test` geçti, `--ui-tour` çekmece ekranları gözle kontrol edildi. Simülasyon kodu değişmedi.

Açık iş: açılışın en uzun kısmı `CityView` içindeki `town.Build` (kapsayıcıda 3,9 sn). `Port*.cs` başka iş kolunda olduğu için dokunulmadı. İzmir de öteki şehirler gibi `Task.Run` ile kurulabilir.
