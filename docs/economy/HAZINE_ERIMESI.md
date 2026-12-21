# Hazine erimesi (ECO-34)

Ölçüm: f0f16a7 + ECO-26 defteri, `balance --policy regional`, tohum 1–5. Kaynak `treasury-<tohum>.csv`.

## Ne zaman

| Tohum | Hazinenin zirvesi | İlk eriyen yıl | İlk ödenmeyen kamu maaşı | Sonuç |
|---|---|---|---|---|
| 1 | 1627 | 1628 | yok | 1700 |
| 2 | 1603 (182. hafta) | 1604 | 1670 (3665. hafta) | 1696 azil |
| 3 | 1603 | 1603 | yok | 1700 |
| 4 | 1603 | 1603 | yok | 1700 |
| 5 | 1603 | 1603 | yok | 1700 |

İlk yıl yaklaşık 316 bin akçelik açılış stoku satılıyor ve hazine 566 bine çıkıyor. Sonra hazine her yıl birkaç bin akçe eriyor. Tohum 2'de 1670'te kamu maaşı ödenemiyor. 1691'den sonra nakit sıfıra yakın kalıyor. İtibar 1692–1696 arasında 100'den 14'e düşüyor ve azil geliyor.

## En büyük üç gider (yıllık ortalama, akçe)

| Kalem | 1601–1649 | 1650–1699 | Kaynak |
|---|---|---|---|
| wages | −79.000 | −79.000 | Limanın 76 hamalı devlet işçisi (`port`, `public_works`), üretimi yok |
| obligations:year | −9.000 | −12.000 | Merkeze %10 havale + savaş yıllarında %5 avarız ve zahire |
| network | −4.900 | −5.800 | Şehirler arası yük ve geçiş ücretleri |

Gelir: vergiler 84–90 bin, settlement 5–6 bin. Fark yılda yaklaşık −2 ile −8 bin arasında. Gidişat tohumun bir hatası değil, yapısal bir açık. 566 bin akçelik başlangıç birikimi yaklaşık 70 yılda tükeniyor.

## Düzeltme: hamaliye (kullanıcı seçti, 2026-12-21)

Tüccar, limandan yasal olarak geçen her yük birimi için hamaliye öder (`Policies.Porterage`, yeni oyunda 1 akçe; eski kayıtta 0). Ücret rota sahibinin kasasından hazineye gider. Kaçak mal ödemez. Liman yoksa alınmaz. Merkezin %10 havalesi hamaliyeyi saymaz, çünkü bu bir vergi değil, hamal ücreti karşılığıdır. Tarihte hamal ücretini tüccar öderdi. Oran oyun varsayımıdır.

## Önce ve sonra (regional, 5 tohum)

| Tohum | Önce: 1700 hazinesi | Sonra: 1700 hazinesi | Önce: ilk ödenmeyen maaş | Sonra |
|---|---|---|---|---|
| 1 | 41.284 | 389.830 | yok | yok |
| 2 | azil 1696, 2.319 | 249.218 | 1670 | yok |
| 3 | 49.556 | 557.254 | yok | yok |
| 4 | 282.353 | 839.708 | yok | yok |
| 5 | 126.591 | 600.823 | yok | yok |

- Regional 4/5 → 5/5, finance 4/5 → 5/5.
- Hamaliye yılda ortalama 4.674 akçe getiriyor (liman maaşının yaklaşık %6'sı). Defterde artık vergiler kalem kalem: öşür 79.001, hamaliye 4.674, gümrük 2.409, cizye 2.336, lonca 1.579.
- Tohum 2'de hazine hâlâ 1604'ten sonra yavaşça eriyor ama 1700'e 249 bin akçeyle varıyor. Erime artık azil sebebi değil, yönetilebilir bir baskı.
- Ayar önerisi: oyun fazla kolay gelirse oran 0,5'e indirilebilir. Bu değer tek bir sabitte duruyor (`Policies.DefaultPorterage`).
