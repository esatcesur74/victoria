# Göç ve yerel temsil (POL-14)

Oyun dengesi varsayımıdır.

- **Kaynak.** Mevcut çeyreklik göç kaydı `CityNetwork.Moves`. Nüfus yalnız orada taşınır; zümre sistemi kaydı okur, nüfusu değiştirmez (test).
- **Tepki (kişi sayısı n):**

| Şehir | Zümre | Etki |
|---|---|---|
| Göç alan | Loncalar | −min(10, 0,4n) (rekabet) |
| Göç alan | Tüccarlar | +min(5, 0,2n) (ucuz emek) |
| Göç veren | Ulema | −min(10, 0,4n) (boşalan mahalle) |
| Göç veren | Loncalar | −min(6, 0,25n) (çırak kaybı) |

- **Geçici.** Etki her hafta %5 azalır (yarı ömür ≈ 13,5 hafta); 0,05'in altında silinir. Zümre başına toplam ±15 sınırı.
- **Küçük hareket.** 5 kişiden az göç tepki ve bildirim üretmez.
- **Bir kez.** Her kayıt yalnız bir kez okunur (`SeenMigration`).

## Ölçüm

414/414 test. Bölgesel koşu 4/5: 2 numaranın azli 3.900. haftadan 4.004. haftaya (1677) kaydı; 1, 4, 5 numaraların kasaları küçük farkla değişti (31.731 → 31.662; 706.277 → 706.290; 158.881 → 159.421).
