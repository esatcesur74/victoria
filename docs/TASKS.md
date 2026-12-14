# Görev panosu

Ortak planı entegrasyon sorumlusu günceller. Canlı durum her dalın kendi devir notunda tutulur. [İki notu birlikte oku](HANDOFF.md).

| Sıra | Dal | Görev ve kabul ölçütü |
|---|---|---|
| ECO-01 | feature/economy | 2 numaralı bölgesel koşuda 1676 azlini yeniden üret. İtibar kayıplarını yıl ve neden bazında ayır. 1 ve 3 ile karşılaştır. Oyun kuralını değiştirmeden kanıt ve regresyon testi hazırla. |
| POL-01 | feature/politics | Mevcut zümre, temsilci ve merkez ilişkilerini incele. Aynı kararın iki şehirde farklı sonuç vermesi için iki özgün öneri sun. Veri gereksinimini ve kayıt riskini belirt. İlk aşama yalnız analiz. |
| ECO-02 | feature/economy | ECO-01 sonuçlarına göre ödeme ve alım politikasını değerlendir. Beş koşunun öncesini ve sonrasını karşılaştır. Her koşunun kazanmasını zorunlu tutma. |
| POL-02 | feature/politics | Seçilen siyasi öneriyi ayrı bir kural sınıfında ve testlerde dene. Kabul şartları iki şehir, iki zıt sonuç ve kayıt sonrası aynı davranış. POL-01 seçimine bağlı. |
| INT-01 | balance/fixes-v1 | İki incelemeyi karşılaştır, ortak veri sözleşmesini kararlaştır ve çakışmaları çöz. Birleşik sürümü temiz alanda test et. |

## Yazma sınırları

- Ekonomi kolu finans, ticaret, ekonomik simülasyon ve CLI raporlarından sorumlu. İlk incelemede `src/Sim.Cli/`, `src/Sim.Tests/RegionalRunTests.cs` ve `docs/handoff/economy.md` kullanılır.
- Siyaset kolu yeni siyasi kurallar, diplomasi, olay tasarımı ve ülke farklılıklarından sorumlu. İlk yazılı çıktı `docs/handoff/politics.md` veya `docs/politics/` altında tutulur. `src/Sim/Politics/` içinde finans sınıfları da bulunduğundan klasörün tamamı bu kola ait değildir.
- Ortak noktalar `SimState.cs`, `CommandHandler.cs`, `TickRunner.cs`, kayıt biçimi, veri kataloğu, proje dosyaları ve Godot arayüzüdür. Bunlara dokunmadan önce ilgili dosyaya bir sorumlu ata. Ortak plan, mimari ve karar kayıtlarını aynı anda iki dalda düzenleme.
