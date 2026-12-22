# Çatışan anlaşmalar (POL-17)

Sayılar oyun dengesi varsayımıdır.

## Ayrıcalık anahtarı

Her antlaşma İzmir'in verdiği bir ayrıcalığa bağlıdır (`Diplomacy.Privilege`):

| Antlaşma | Ayrıcalık | Tek tarafa mı? |
|---|---|---|
| `dutch_berth` (Amsterdam) | iskele önceliği | evet |
| `venice_berth` (Venedik, yeni) | iskele önceliği | evet |
| `grain_license` (Venedik) | tahıl ihracı | kendi başına; iskele ile çatışmaz |

Venedik iskele önceliği: 104 hafta, Venedik hattı kapasitesi +%15 (`route:venice` çarpanı), çeyrek başına 150 akçe kira. Senato tahıl açığı yokken ve nüfuz en az 55 iken ister; İzmir de `offer:venice_berth` ile önerebilir.

## Aynı ayrıcalığı ikinci tarafa verme

Kabul, teklif ve varış anında aynı ayrıcalığı tutan başka bir taraf aranır (yürürlükte ya da kabulü yolda). Varsa işlem durur ve oyuncu şunu görür:

> Venedik iskele önceliği venice ile 104 hafta daha sürüyor. Bozmak: nüfuz −8, 26 hafta %50 hat yaptırımı. Seçenekler: vazgeç (yeni teklifi reddet) ya da yeniden müzakere (600 akçe, nüfuz −4).

- **Vazgeç:** yeni teklifi reddet (`diplomacy` + `reject`). Mevcut antlaşma ve etkisi aynen sürer.
- **Yeniden müzakere:** `diplomacy` hedef mevcut taraf, seçim `renegotiate`. Kalan süreyle orantılı bedel (600 × kalan/104, en az 150 akçe), nüfuz −4, yaptırım yok. Etkiler (liman imtiyazı ya da hat çarpanı) hemen kalkar. Sonra yeni teklif kabul edilebilir.
- Elçi yoldayken ayrıcalık başkasına verildiyse elçi varınca antlaşma `lost` olur, tek bildirim.

## Süresi dolmuş anlaşmalar

Çatışma yalnız yürürlükteki (`week < Until`) ya da kabulü yolda olan antlaşmalara bakar. Süresi dolan, iptal edilen ya da yeniden müzakere edilen antlaşma yeni teklifi engellemez (test).

## Ölçüm

433/433 test (`TreatyConflictTests`, 6). Bölgesel koşu bütün CSV dosyalarında POL-16 ile birebir aynı.
