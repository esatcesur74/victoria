# Yeni siyasi katmanların dengesi (POL-38)

Koşu: `politics --seed 1 --seeds 5` (5 tohum × 6 mod, bölgesel politika). Karşılaştırma: aynı kod, botun yeni kararları kullanmadığı hali (önce) ile `PoliticsReport.Decide` eklenmiş hali (sonra). Pasif "on" ve "off" satırları birebir aynı.

| Mod | Puan ort. | Hazine ort. | Kriz ort. | Azil | Söz |
|---|---|---|---|---|---|
| active | 25 569 → 22 291 | 174 979 → 61 861 | 14.2 → 4.0 | 1 → 2 | pay: tutuldu |
| liman | 29 608 → 29 823 | 340 635 → 525 116 | 14.2 → 17.6 | 2 → 1 | trade: tutuldu |
| iaşe | 22 762 → 24 840 | 315 942 → 52 851 | 14.0 → 4.2 | 2 → 3 | bread: bozuldu (5/5) |
| lonca | 30 526 → 23 587 | 227 354 → 64 492 | 14.0 → 1.2 | 1 → 3 | guild_rate: tutuldu |

Tekrarlanan seçenekler (ortalama, yüzyıl): lonca arabuluculuğu 108–199, diplomatik onarım 2–8, kurum 4–6, temsilci tutma 0–1, Sakız paktı 0 (çekim hiç güçlenmedi), dayatılan kurum 0.

Kayıt tutarlılığı: 1650'de kaydedip sürdürme, düz ve liman stratejisinde birebir aynı.

## Bulgular

1. **Kriz sayısı belirgin düştü** (lonca 14 → 1, iaşe 14 → 4): arabuluculuk ve kurumlar yerel memnuniyeti yükseltiyor. Hedeflenen etki.
2. **Arabuluculuk çok sık açılıyor.** Lonca–tüccar farkı neredeyse hep 12'nin üstünde; şehir başına ~2 yılda bir aynı karar. Oyuncu için tekrar eden iş. Kullanıcı kararıyla bekleme süresi 52 → 104 hafta yapıldı. Bölgesel: tohum 1 hazine 45 485 → 8 927, tohum 4 1 445 820 → 717 963 (dokuma duyarlılığı), 4/5 geçer korunur.
3. **Temsilci tutma döngüsü düzeltildi.** İlk ölçümde iaşe botu aynı başarısız temsilciyi yılda bir tutuyordu (tek koşuda 51 kez, her biri itibar −6). Artık tutulan temsilci yalnız bir dönem şans alır; ikinci başarısızlıkta eski ceza hemen uygulanır (`Stewardship.KeptTerm`).
4. **Bot temsilci için gereksiz para harcıyordu.** İtibar 100'deyken ödül işe yaramıyor; bot artık itibar 80'in altındayken atıyor. Ayrıştırma koşusunda lonca tohum 2'nin azlini tek başına bu harcama belirliyordu.
5. **Kalan azillerin kaynağı hazine erimesi.** Lonca ve iaşe azilleri 1688–1699 arası, hazine 2 600 akçe civarındayken kamu borcu ve üç yıllık değerlendirmeyle geliyor. Hiçbir yeni karar tek başına sebep değil; 1630 sonrası bölgesel hazine erimesi (ECO açık sorusu, POL-27) ile birleşiyor.
6. **İaşe sözü hiç tutulamıyor.** Ekmek sözü (%90 karşılama) iaşe stratejisinde 5/5 bozuldu: köylü −10 (156 hafta), itibar −4. Eşik ya da bot seçimi gözden geçirilmeli; şimdilik oyuncuya gerçek risk olarak bırakıldı.

## Tarihsel dayanak ve oyun varsayımı

- Dayanak (genel): lonca–tüccar narh anlaşmazlıklarında kadı hakemliği; vakıf ve sarraf alacaklarının siyasi ağırlığı; avarız vakıflarının ve malikânenin yerel çıkar dengelerini değiştirmesi; konsolosluk ilişkilerinde hediye ve tazminatla onarım.
- Oyun varsayımı: tüm süreler, tutarlar, eşikler, Sakız paktı ve tercümanın bir haftalık kazancı. Hiçbiri kayda dayalı ölçü değildir.
