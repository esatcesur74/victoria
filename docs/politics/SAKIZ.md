# Rakip liman Sakız (POL-26)

Sakız, Batı ticareti için İzmir'in rakibidir (yalnız `izmir_1600`). Gücü (`Sakiz.Pull`, başlangıç 30 = nötr) her çeyrek bir puan, odak seçimlerinin belirlediği hedefe kayar. Güç tek bir haftalık modifier olarak Venedik, Amsterdam, Marsilya ve Londra hatlarına yansır: çarpan = 1 + (30 − güç) / 300, sınır 0.90–1.10. Nötrde hiçbir modifier yazılmaz; bu yüzden odak seçmeyen oyun (ve bölgesel bot) değişmez. Venedik tahıl ruhsatı, Amsterdam güveni ve nüfuz hesapları ayrı kalır.

| Odak | Hedefe etkisi |
|---|---|
| İskeleyi genişlet | −3 |
| Konsoloslara kapı aç | −4 |
| Korsana karşı kadırga | −3 |
| Levant'ın kapısı | −6 |
| **Sakız tüccarlarını çek** (yeni, İskele sonrası, 300 akçe / 26 hafta, frenk +2, ulema −2, Venedik duruşu −3) | −10 |
| Gedikleri tanı | +4 |
| Narhı sıkılaştır | +2 |
| Tütün yasağını sıkı uygula | +3 |
| Zanaatkârlar şehri | +3 |

Durum etiketi: 40 ve üstü **güçlü**, 20 ve altı **sönük**; etiket değişince bildirim gelir. Açık liman oynayan vali Batı hatlarında %4–10 pay kazanır, kapalı lonca ve narh düzeni ise payı Sakız'a kaptırır.

## Tarih ve varsayım

- Tarihsel dayanak: 17. yüzyılın başında Batılı tüccarlar ve konsoloslar Sakız'dan İzmir'e geçti; İzmir'in yükselişi Sakız'ın aracılık rolünü azalttı (Goffman 1990).
- Oyun varsayımı: puanlar, çeyrek hızı ve çarpan sınırları denge içindir.

## Doğrulama

`RivalPortTests` (5): odaksız nötr kalma, açık limanla adım adım sönme, kapalı düzenle güçlenme ve sınır, Venedik/Amsterdam hesaplarının korunması, kayıt devamı, eski kayıt ve başka şehir. Tam takım 482/482. Bölgesel 5 tohum POL-20 ile aynı. Politics kol puanları: Liman 33 439, İaşe 30 770, Lonca 32 424 (%8.7). Bu koşuda "gölgede" son eşiği itibar 40'tan 30'a (üç yıllık değerlendirme eşiği) indirildi; 38 itibarla biten bir İaşe tohumu ×1.25 ile ×0.9 arasında savrulunca ölçüm gürültüye boğuluyordu.

## Geçici mutabakat (POL-35)

- `sakiz_pact` (Choice `sign` / `break`). İmza 400 akçe, 104 hafta.
- Süre boyunca Batı hatlarındaki Sakız çarpanı ×0.98–×1.02 bandında kalır: Sakız güçlüyse İzmir'i korur, İzmir güçlüyse kazancını kısar.
- Çekim (`Pull`) altta işlemeye devam eder; süre bitince çarpan hemen olağan değere döner. Yeni pakt için 52 hafta beklenir.
- Bozmak: çekim −5 (gemiler hemen döner), itibar −4, Sakız 156 hafta görüşmez.
- Etki aynı `rival:sakiz:<hat>` değiştiricisinden bir kez geçer; ayrı katman yoktur.
- Oyun varsayımı: limanlar arası resmî pakt tarihsel kayda dayanmaz; rakamlar denge içindir.

## Yaptırımla kesişme (POL-41)

- Bir hat ortağın yaptırımı altındaysa (×0.5) Sakız o hatta ek kesinti yapmaz: kayıp yaptırımda zaten sayılı. Sakız'ın İzmir lehine çarpanı (>1) yaptırımlı hatta da geçerlidir.
- Yaptırım tazminatla kalkınca Sakız etkisi sonraki haftadan itibaren döner.
- Pakt ve Venedik tahıl ruhsatı aynı hafta yürürlüğe girebilir; Venedik hattında tek Sakız değiştiricisi (pakt bandı) kalır.
