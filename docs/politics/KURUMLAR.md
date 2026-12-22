# Tarihsel kurumlar (POL-08)

## Tarihsel dayanak (doğrulanmalı)

| Kurum | Dönem | Dayanak | Durum |
|---|---|---|---|
| Avarız vakfı | 17. yüzyıl, oyunda 1620 | Osmanlı şehirlerinde mahalle sakinlerinin avarız vergisi ve ortak giderler için kurduğu para vakıfları; şer'iyye sicillerinde örnekleri bulunduğu bilinir. | Belirli şehir ve yıl için birincil kaynakla doğrulanmadı. 1620 oyun yılıdır. |
| Malikâne | 1695 | Ömür boyu iltizam sistemi 1695'te yaygınlaştırıldı. | Yıl genel kabul gören bilgidir; satellit şehirlerdeki uygulama oyun varsayımıdır. |

## Oyun varsayımları

| Kurum | Destekçi zümre | Temel bedel | Etki | Gider |
|---|---|---|---|---|
| Avarız vakfı | Ulema | 500 | Yeniçerinin hizmet borcu tepkisi −15 → −5, ulema +5 | 4 akçe/hafta |
| Malikâne | Tüccarlar | 900 | Tüccarın vergi tepkisi yarıya, tüccar +6, lonca −6 | – |

- **Hazırlık** = (destekçi ağırlığı / 0,30, en çok 1) × (memnuniyet / 50, en çok 1).
- **Bedel** = temel × (2 − hazırlık) × (1 + 0,05 × erken yıl) × yönetim biçimi çarpanı.
- **Erken benimseme** tarihsel yıldan en çok 20 yıl önce. Erken kurulunca ulema 52 hafta −8 (yenilik tepkisi).
- Komut: `city_institution` (şehir, kurum).

## İki şehirde erken benimseme (1600, avarız vakfı)

| | İstanbul | Selanik |
|---|---|---|
| Ulema ağırlığı | 0,30 | 0,10 |
| Bedel | 1.000 akçe | 1.667 akçe |
| Fayda | Yeniçeri hizmet borcunda 10 puan daha az küser | Aynı; yeniçeri ağırlığı 0,50 olduğu için destek etkisi daha büyük |
| Bedel (siyasi) | Ulema 52 hafta −8; ağırlığı yüksek olduğundan destek kaybı daha büyük | Aynı ceza, ulema hafif olduğu için destek kaybı küçük |

İstanbul ucuza kurar ama ulema tepkisini daha çok hisseder; Selanik pahalıya kurar ama net kazancı daha büyüktür.

## Senet sicili

Kurumlar `BillBook` ve İzmir hazinesine dokunmaz (test `FoundingLeavesTheBillRegistryAndIzmirAlone`). 390/390 test; bölgesel `balance.csv` POL-07 ile aynı.

## Yerel itiraz (POL-37)

Kurum parası ayrılınca çıkarı zarar gören zümre itiraz eder; kurum itiraz çözülmeden açılmaz ve etkisi (vergi ölçeği, zümre eğilimi, hizmet borcu tepkisi, bakım gideri, erken kuruluş tepkisi) açılış haftasına kadar yoktur.

| Kurum | Kaybeden | Neden (oyun varsayımı) |
|---|---|---|
| Avarız vakfı | Yeniçeri | Hizmet borcu üzerinden baskı aracını yitirir |
| Malikâne | Loncalar | Vergi kaynakları tüccar mültezimlere geçer |

| Seçim (`institution_objection`) | Açılış | Maliyet | Destek |
|---|---|---|---|
| Müzakere | 8 hafta | +%25 tazmin | Kaybeden −2, açılıştan sonra 26 hafta |
| Erteleme | 26 hafta | yok | Kaybeden 0, kurucu zümre açılana dek −4 |
| Yanıt yok (6 hafta) | hemen | yok | Kaybeden −8, 52 hafta |

- Bir itiraz sürerken yeni kurum kurulamaz. Kaybeden zümre şehirde yoksa kurum hemen açılır.
- Eski kayıtlarda `Objections` kapalı: kurum eskisi gibi hemen açılır.
