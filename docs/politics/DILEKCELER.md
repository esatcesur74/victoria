# Mahalle dilekçeleri (POL-09)

Sayılar oyun dengesi varsayımıdır.

- **Kaynak göstergeler.** Ekmek: `DistrictRelief` içindeki mahalle kıtlık sayacı (4 hafta üst üste teslim < %90). İş: mahallenin çalışan/sakin oranı, 13 haftalık yavaş ortalamasının 8 puan altına 4 hafta düşerse.
- **Tekrar yok.** Her mahalle ve dert için tek açık dilekçe. Kapandıktan sonra 13 hafta aynı dert yeniden açılmaz.
- **Kendiliğinden kapanma.** Sorun 2 hafta üst üste görülmezse dilekçe "çözüldü" olur, ceza yazılmaz.
- **Yanıt** (`petition`, hedef `port:bread` gibi): `promise` (8 hafta içinde çözülürse zümre +3, çözülmezse −6) veya `dismiss` (−4). Yanıtsız kalırsa −4. Etkiler 26 hafta sürer.
- **Kim etkilenir.** Ekmek dilekçesi ulemayı, iş dilekçesi loncaları etkiler (İzmir `EstateSystem` hedefi). İtibar doğrudan değişmez.
- Aşevi (`district_relief`) ekmek açığını kapatarak dilekçeyi kendiliğinden çözebilir.

## Kayıt ve ölçüm

`SimState.Petitions` yeni alan; eski kayıtta kapalı (`Enabled = false`). 395/395 test. Bölgesel koşu: 1 numaranın kasası 31.703 → 31.731; diğer dördü aynı.

## Ortak dilekçe (POL-30)

İskele ve İç Mahalle aynı hafta aynı sıkıntıyla (ekmek ya da iş) eşiği aşarsa iki ayrı dilekçe yerine tek **ortak dilekçe** açılır (`District = "both"`). Zaten açık olan mahalle dilekçesi cezasız olarak ortak dilekçeye katılır ("merged"); verilmiş söz korunur. Ortak dilekçenin süresi 12 hafta, sonucu ×1.5 ağır basar: söz verilip çözülürse ulema/lonca +5, söz tutulmazsa −9, yanıtsız ya da reddedilirse −6 (26 hafta). Ortak dilekçe kapanınca iki mahalle de 13 hafta sessiz kalır; aynı hafta ikinci ceza oluşmaz. Ortak dilekçe herhangi bir mahallede sorun sürdükçe açık kalır.

Doğrulama: `PetitionTests` 3 yeni test (tek ortak dilekçe, cezasız birleşme ve korunan söz, erken çözüm +5 ile süresi dolan −6 karşılaştırması ve tek ceza). Bölgesel koşuda tohum 5 nüfus 2288 → 2289, hazine 159 574 → 159 481; diğer tohumlar aynı, 5/5 geçer durumu değişmedi.
