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
