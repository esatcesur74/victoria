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

## Kayıt büyümesi (dal `perf/save-growth`, taban `feature/ui-screens` 4839bc1)

QA-07 bulgusu: komut geçmişi sınırsız büyüyor, dönem kaydı da onu ikinci kez taşıyordu.

- `GovernanceSystem.Checkpoint` komut geçmişini yazmaz. Göreve dönüşte geçmiş, dönülen haftaya kadar korunur.
- Oyunun kendi kaydı son 1000 komutu tutar (`SaveGame.CommandsKept`). `SaveGame.Write` varsayılan olarak hepsini yazar, bellekteki geçmiş de tamdır. Sim.Cli raporları ve birebir kayıt testleri etkilenmez.
- `SimState.Copy` geçmişi ve dönem kaydını metne çevirmeden paylaşır. Sonuç aynı içeriktedir.
- Eski kayıtlar açılır, ilk yeni kayıtta küçülür. Kayıt sürümü 5 kalır.

Ölçüm (İzmir, caretaker botu, tohum 2, 95 yıl): dosya 17,4 MB yerine 1,2 MB, yazma 72 ms yerine 7 ms, okuma 171 ms yerine 10 ms, kopya 132 ms yerine 4 ms. Oyunun 40. yılından sonraki en uzun hafta 83 ms yerine 9–18 ms. 95 yılın sonunda hazine, nüfus, itibar ve rastgele sayı durumu önceki kodla aynı.

Testler: ilk tam koşuda 1086 testin 4 tanesi (birebir kayıt karşılaştırması) kaldı. Kısaltma yalnız oyunun kaydına alındı, kalanlar ve ilgili 74 test geçti. `--smoke-test` geçti.
