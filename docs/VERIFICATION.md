# Doğrulama sonuçları

Doğrulanan uygulama commit’i: `373b831fe58b68b3852be85fdafd07d1ca22405f`.

[Başarılı Linux CI koşusu](https://github.com/esatcesur74/victoria/actions/runs/47828935148), 7 Aralık 2026:

| Kontrol | Sonuç |
|---|---|
| xUnit | 64 geçti, 0 başarısız, 0 atlanan |
| M1, 10 yıl | 520 hafta tamamlandı |
| M1, 20 seed × 100 yıl | 20/20 geçti; 3,83 saniye |
| Tam senaryo, 20 seed × 100 yıl | `caretaker` politikasıyla 20/20 geçti; 47,76 saniye |
| Godot .NET | Linux derleme, içe aktarma ve smoke testi geçti |
| Yerel Release derlemesi | Çözüm ve Godot: 0 uyarı, 0 hata |
| Yerel Godot smoke | 1 hafta, narh, kanun uygulaması, hedef, kaydet/yükle geçti |
| Git kimliği | Yazar ve committer: `esatcesur74` |

Tam senaryonun seed 1 koşusu 1700’e 2.536 kişi ve 1.296.098 akçe hazineyle ulaştı. Bu bir oynanabilirlik veya tarihsel kalibrasyon garantisi değildir; denge aracı fiyat sınırlarını, nüfusun %25 eşiğinin altına düşmemesini, hazinenin sonlu sınırını ve sürenin tamamlanmasını denetler. `baseline` ile her başvuruyu onaylayan politika farklı sonuç verir ve görevden alınabilir. Başarı eşikleri bu kayıpları saklamak için değiştirilmemiştir.

M1’in 10 yıllık CSV raporunda son yıl ortalamaları: ekmek 8,59, balık 12,33, zeytinyağı 22,41 akçe; çiftçi işçi geliri yaklaşık 24,36 akçe/hafta. Yağ kıtlığı ve ucuz tahıla ikame görülür. Başarılı CI koşusunun `simulation-reports` artifact’i fiyat, nüfus, yıllık stok/itibar/iaşe ve denge tablolarını içerir.

Şehir arayüzü Windows’ta gizli render ile incelendi. Standart yerel testhost ve CLI, Windows Smart App Control nedeniyle imzasız DLL yükleyemedi; güvenlik ayarı değiştirilmedi. Çalışma zamanı testleri Linux CI ve Godot .NET host’unda yapıldı.

Açık tasarım sayıları, meslek geçişlerinin henüz tanımlanmamış kuralları, geniş olay havuzu ve nihai sanat kapsamı için DESIGN_NOTES.md ve SPEC.md’ye bakın.
