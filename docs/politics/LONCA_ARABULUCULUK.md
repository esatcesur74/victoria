# Lonca arabuluculuğu (POL-31)

Yerel zümreleri olan bir şehirde loncalar ile tüccarların memnuniyeti 12 puandan fazla ayrışırsa anlaşmazlık açılır (Bursa ve Selanik'te ikisi de temsil edilir; İstanbul'da yok). Vali 8 hafta içinde üç yoldan birini seçer. Komut: `guild_mediation` (`Target` = şehir, `Choice` = yol).

| Yol | Loncalar | Tüccarlar | Süre | Bedel |
|---|---|---|---|---|
| narh — fiyatı loncalar korur | +6 | −3 | 52 hafta | – |
| ortaklik — tüccara pay | −3 | +6 | 26 hafta | – |
| kadi — kadı hakemliği | +3 | +3 | 78 hafta | 200 akçe |
| yanıtsız | −4 | −4 | 26 hafta | – |

Etki yerel zümre hedefine tek terim olarak eklenir (`LocalEstates.Step`). Taraflardan birinin memnuniyeti 25'in altına inerse uzlaşma erken bozulur. Bir anlaşmazlık bitince şehirde 104 hafta yenisi açılmaz (POL-38 sonrası kullanıcı kararıyla 52 → 104).

Ölçüm (20 hafta sonra yerel destek hedefi): Bursa'da (tüccar ağırlığı .45, lonca .35) ortaklık en yüksek desteği verir; Selanik'te (lonca .30, tüccar .10) narh. Kadı her iki şehirde dengeli ama pahalı ve uzun.

Tarihsel not: Osmanlı şehirlerinde esnaf ile tüccar arasındaki narh ve tekel anlaşmazlıkları kadı mahkemesinde çözülürdü; sayılar oyun varsayımıdır.

Doğrulama: `GuildMediationTests` (6). Bölgesel 5 tohum: anlaşmazlıklar yanıtsız kalıp ceza ürettiği için sonuçlar değişti; 4/5 geçer durumu korundu (tohum 2 azli 1677 → 1678).
