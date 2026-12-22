# Görev başında taahhüt (POL-29)

Vali görevin ilk 52 haftasında bir zümreye bir kez ölçülebilir söz verebilir. Komut: `pledge` (`Choice` = söz). Söz üç yıllık değerlendirme süresinde (156 hafta) bir kez yargılanır; açıkça bozulursa hemen.

| Söz | Zümre | Ölçü | Bozulma |
|---|---|---|---|
| bread | Köylüler | 156 haftada temel ihtiyaç karşılanma ortalaması ≥ %90 | süre sonunda |
| trade | Tüccarlar | Söz sonrası haftalık ticaret, söz anına kadarki haftalık ortalamanın ≥ 1.2 katı | süre sonunda |
| guild_rate | Loncalar | Lonca resmi söz anındakinden yüksek olmaz | resmi artırdığı hafta |
| pay | Yeniçeriler | Kamu ücret ve yükümlülük gecikmesi olmaz | gecikme olduğu hafta |

Sonuç: **tutulan söz** zümre görüşüne kalıcı +8, itibar +3; **bozulan söz** 156 hafta −10, itibar −4. Söz vermeyen vali hiçbir etki almaz. Etki tek yoldan (`EstateSystem` görüş terimi) gelir, sonuç bir kez yazılır.

Tarihsel not: yeni atanan valilerin yerel ileri gelenlerle görev başında uzlaşması yaygındı; bu mekaniğin sayıları oyun varsayımıdır.

Doğrulama: `PledgeTests` (5): tutulan, bozulup bir kez yargılanan ve sönen söz, iki ölçülü söz, tek söz ve ilk yıl sınırı, söz vermeme, kayıt devamı ve eski kayıt.
