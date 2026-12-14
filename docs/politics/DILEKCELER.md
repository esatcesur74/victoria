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
