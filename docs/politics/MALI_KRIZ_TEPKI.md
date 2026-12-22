# Mali krizde siyasi tepki (POL-36)

Defter (ekonomi / entegrasyon) olanı salt okunur bir olayla bildirir; siyaset yalnız zümre görüşüne çevirir, deftere yazmaz.

`FiscalEvent(DebtId, Kind, Lender, Guarantor, Amount, WeeksLate)`, `s.Fiscal.React(s, e)`.

| Olay | Tepki | Süre |
|---|---|---|
| `late` | Alacaklı zümre −4 (13+ hafta gecikme ya da ≥3000 akçe: −6) | 26 hafta |
| `guarantor_lost` | Kefil zümre −6, tüccarlar −3 (kredi daralması) | 52 hafta |

- Sahip → zümre: `merchant` → tüccarlar, `vakif` → ulema, diğerleri → tüccarlar.
- Aynı borç ve aynı tür için ikinci tepki yok (`Seen`, kayıtla saklanır). Aynı borçta kefil kaybı ayrı olaydır.
- Bir zümrede toplam mali tepki −10'un altına inmez.
- Eski kayıtlarda `Fiscal.Enabled` kapalı; olay yok sayılır.
- Oyun varsayımı: rakamlar denge içindir. Tarihsel dayanak genel: vakıf ve sarraf alacaklarının gecikmesi yerel ileri gelenlerle ilişkiyi bozardı; ölçü kayda dayanmaz.

## Aşamalar ve örnek girişler (POL-40)

Bir borç aşamalarla bildirilir; her aşama aynı `DebtId` ile ve bir kez sayılır.

| Aşama | Ne zaman | Tepki |
|---|---|---|
| `late` | Vade geçti | −4 / −6, 26 hafta |
| `partial` | Bir kısmı tahsil edildi (`Collected`) | Yarısı ve fazlası: −2; azı: −4; 26 hafta |
| `written_off` | Kalan kesin kayıp | −8, 52 hafta; alacaklının bu borçtaki önceki tepkilerini siler, borcu kapatır |
| `guarantor_lost` | Kefil ödedi ve çekildi | Kefil −6, tüccar −3, 52 hafta |

Kısmi tahsilat kayıp değildir. Kesin kayıp yazılan borca sonradan gelen aşama yok sayılır.

Örnek girişler (INT bağlantısı için; `TermCredit` ve ekonomi dosyaları değiştirilmedi):

```csharp
// Vade geçti, 6 hafta gecikme
s.Fiscal.React(s, new("vakif-1620-1", "late", "vakif", "merchant", 2000, 6));
// 1500 akçe tahsil edildi
s.Fiscal.React(s, new("vakif-1620-1", "partial", "vakif", "merchant", 2000, 10, Collected: 1500));
// Kalan 500 akçe silindi
s.Fiscal.React(s, new("vakif-1620-1", "written_off", "vakif", "merchant", 2000, 20, Collected: 1500));
// Kefil tüccar borcu ödeyip çekildi
s.Fiscal.React(s, new("merchant-1631-2", "guarantor_lost", "merchant", "vakif", 2500, 0));
```

`DebtId` kalıcı olmalı (ör. alacaklı-yıl-sıra). Aynı haftada birden çok aşama gelebilir; sıra önemli değildir, yalnız `written_off` sonrası gelenler düşer.

## Borç sonrası güven (POL-47)

| Kapanış | Koşul | Alacaklı zümre |
|---|---|---|
| `settled` | Tamamı ödendi (kefil ödemesi dahil) | +2, 26 hafta; borçtaki eski küskünlük silinir |
| `written_off`, kayıp ≤ yarı | `Loss = Amount − Collected − GuarantorPaid` | −4, 52 hafta |
| `written_off`, kayıp > yarı | | −8, 52 hafta |
| `written_off`, kayıp 0 | Kefil kalanı ödedi | `settled` gibi, +2 |

- Kefilin ödediği tutar kesin zarar sayılmaz (`GuarantorPaid`).
- Kapanış borcu kapatır: aynı kapanış ya da sonraki aşama ikinci kez ödül/ceza vermez.
