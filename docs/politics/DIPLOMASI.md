# Diplomasi ve ticari ayrıcalıklar (POL-06)

Sayılar oyun dengesi varsayımıdır. Hollanda'ya 1612 ahidnamesiyle verilen ticari haklar tarihsel bağlamdır; buradaki iskele ayrıcalığı onun birebir modeli değildir.

## Akış

1. **Teklif.** Amsterdam meclisi pamuk primine geçtiğinde ve güven en az 40 ise `dutch_berth` teklif eder: 104 hafta iskele önceliği karşılığında pamuğa %8 ek fiyat.
2. **Yanıt.** `diplomacy` komutu (hedef `amsterdam`, seçim `accept`/`reject`), 8 hafta süre.
3. **Kabul.** Mevcut liman imtiyazı (`PortCharter`) 104 hafta `dutch` olarak kurulur, 400 akçe iskele masrafı alınmaz. Etki tek yoldan gelir: gemi kapasitesi ve güven kazancı imtiyazdan, zümre tepkisi (tüccar +6, lonca −6) `PortCharter.Opinion`'dan. Ayrıca ek bonus yok. Amsterdam'da tüccarlar +8.
4. **Ret.** 52 hafta yeni teklif yok. Yanıtsız teklif düşer, 26 hafta bekleme.
5. **Bitiş.** 104 hafta sonra imtiyaz ve prim biter, 26 hafta bekleme. Teslim edilen pamuk ve tahmini prim bildirilir.

## Çakışma

Liman imtiyazı (lonca veya Hollanda) sürerken teklif kabul edilemez: "aynı etki iki kez uygulanamaz". Ayrıcalık sürerken lonca pamuk önceliği verilemez. Bu oyuncunun asıl bedelidir.

## Kazanç

- İzmir: pamuğa %8 ek teklif, iskele masrafı yok, tüccar memnuniyeti.
- Amsterdam: iskele önceliği ve güvence; tüccar zümresi memnun.
- Kaybeden: İzmir loncaları (pamuk ihracata gider) ve lonca önceliği seçeneği.

## Kayıt ve ölçüm

`SimState.Diplomacy` ve `AmsterdamMarket.LastReceived` yeni alanlar. Eski kayıtta Amsterdam meclisi boş olduğu için teklif gelmez. 381/381 test. Bölgesel koşu `balance.csv` POL-05 ile birebir aynı (bot teklife yanıt vermiyor, teklif düşüyor).

# Nüfuz ve yaptırımlar (POL-07)

- **Taahhüt.** Hollanda ayrıcalığı sürerken İzmir her 13 haftada en az 78 birim pamuk teslim eder (haftada 6).
- **Nüfuz.** Ortak başına 0–100, başlangıç 50. Tutulan çeyrek +3, bozulan −8. Nüfuz 40'ın altındaysa yeni teklif gelmez.
- **Yaptırım.** Aynı anlaşmada ikinci ihlal anlaşmayı iptal eder, liman imtiyazını o hafta bitirir ve 26 hafta `route:amsterdam` kapasitesini yarıya indirir (mevcut `Modifier` sistemi). Başka hatlar etkilenmez.
- **İki tarafın bedeli.** İzmir ihracat kapasitesini kaybeder. Amsterdam daha az pamuk alır; tüccar zümresi yaptırım sürerken −10.
- **Kaldırılma.** 26 hafta sonunda kendiliğinden biter, ya da 600 akçe tazminatla (`diplomacy`, seçim `compensate`) hemen kalkar ve nüfuz +5 olur.
- Ölçüm: 386/386 test; bölgesel `balance.csv` POL-06 ile birebir aynı.
