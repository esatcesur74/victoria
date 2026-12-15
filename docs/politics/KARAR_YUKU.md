# Siyasi karar yükü (POL-48)

Kaynak: `politics-decades.csv` (her tohum ve mod için on yılda bir satır). Yalnız oyuncuya dönük siyasi kararlar sayılır (söz, temsilci, arabuluculuk, kurum, itiraz, diplomasi, Sakız, gündem, ajan, kriz, olay zinciri, dilekçe, himaye); rutin ekonomi emirleri dışarıda. "Tekrar": aynı türdeki bir önceki kararla aynı hedef ve seçim.

Ortalama karar / tekrar (5 tohum):

| On yıl | active | liman | iaşe | lonca |
|---|---|---|---|---|
| 1600 | 16 / 5 | 39 / 8 | 32 / 6 | 33 / 5 |
| 1610 | 17 / 3 | 22 / 5 | 17 / 4 | 18 / 4 |
| 1620 | 20 / 6 | 27 / 7 | 21 / 6 | 23 / 5 |
| 1630 | 16 / 7 | 25 / 10 | 18 / 7 | 21 / 7 |
| 1640 | 10 / 1 | 15 / 2 | 11 / 1 | 11 / 1 |
| 1650 | **9** / 0 | 13 / 0 | 10 / 0 | 11 / 0 |
| 1660 | **7** / 0 | 12 / 0 | **7** / 0 | 11 / 0 |
| 1670 | 14 / 3 | 19 / 3 | 14 / 3 | 16 / 3 |
| 1680 | 16 / 2 | 23 / 3 | 23 / 4 | 25 / 8 |
| 1690 | 20 / 3 | 27 / 6 | 19 / 7 | 18 / 8 |

Eşikler (oyun varsayımı): 10–35 saatlik bir yüzyılda on yılda 10'dan az karar **seyrek**, 60'tan fazla **yoğun**. Bot süresi insan süresi yerine kullanılmadı; yalnız sayılar.

## Okuma

- **Seyrek dönem: 1645–1669.** Girit Savaşı Venedik hattını kapatıyor; diplomasi kararları kayboluyor, tekrar da sıfıra iniyor. Aktif ve iaşe oyuncusu on yılda 7–9 kararla kalıyor.
- **Yoğun dönem yok.** En yüksek değer gündemin açıldığı 1600'ler (liman 39). Sınır 60'ın altında.
- **Tekrar oranı** 1630'larda en yüksek (%30–40): diplomasi kabul ve arabuluculuk aynı seçimle tekrarlanıyor.
- Öneri (karar bekliyor, kod değişmedi): savaş yıllarına özgü siyasi olay (Girit savaşı yükleri, Venedik yerine Ragusa/Fransız hattı) seyrek dönemi doldurabilir.
