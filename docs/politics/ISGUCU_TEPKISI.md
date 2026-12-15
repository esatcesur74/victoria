# Zümre ve meslek hareketi (POL-46)

Zümreler mahalle içindeki çırak/kalfa mezuniyetini şehir dışından gelen ya da giden insanlardan ayırır. Defter salt okunur `WorkforceEvent(Id, Kind, District, Count)` gönderir; siyaset yalnız görüşü değiştirir, nüfusa dokunmaz (yeni işçiyi yalnız ekonomi sayar).

| Olay | 5–19 kişi | 20+ kişi | Süre |
|---|---|---|---|
| `graduation` (aynı mahallede usta olma) | loncalar +2 | loncalar +4 | 26 hafta |
| `arrival` (dışarıdan gelen) | loncalar −2, tüccar +1 | loncalar −4, tüccar +2 | 26 hafta |
| `departure` (dışarı giden) | ulema −2, loncalar −1 | ulema −4, loncalar −2 | 26 hafta |

- 5 kişinin altı sessiz. Bir zümrede toplam ±8 ile sınırlı. Aynı `Id` ikinci kez sayılmaz (kayıtla saklanır). Eski kayıtlarda kapalı.
- Oyun varsayımı: rakamlar denge içindir. Dayanak genel: lonca düzeni ustalığı içeriden yetiştirmeyi korur, dışarıdan gelen emeğe direnirdi.

INT: ekonomideki `WorkforceTransitions` mezuniyette `s.Labour.React(s, new(id, "graduation", district, count))`, göç adımı gelen/giden için `arrival`/`departure` çağırmalı. `Id` olay başına kalıcı olmalı (ör. hafta-mahalle-tür).
