# Döneme bağlı olay zincirleri (POL-19)

Her zincirde iki oyuncu seçimi ve iki seçime bağlı gecikmeli bir sonuç var. Bütün sayılar, süreler ve sonuçlar oyun varsayımıdır. Tarihsel olan yalnız aşağıda "bağlam" olarak işaretlenen olgulardır.

## 1. Konsoloslar İzmir'e taşınıyor (1619–1624)

**Bağlam (tarihsel):** 17. yüzyılın ilk on yıllarında Avrupalı tüccar toplulukları ve konsoloslar Sakız'dan İzmir'e kaydı; İzmir Levant ticaretinin ana iskelesi haline geldi. Kaynak: Daniel Goffman, *Izmir and the Levantine World, 1550–1650*, University of Washington Press, 1990.

**Oyun varsayımı:** Hollanda konsolosunun ev isteği, Venedik balyosunun şikâyeti ve sonuçlar kurgudur; tarihsel bir olayın birebir modeli değildir.

| Adım | Seçenekler (varsayılan kalın) | Etki |
|---|---|---|
| 1. Hollanda konsolosu ev istiyor | `grant` (200 akçe) / **`refer`** | grant: Frenk konsoloslukları +6, ulema −4 (52 hafta), Amsterdam güveni +5. refer: Frenk −3 (26 hafta). |
| 26 hafta sonra: 2. Venedik balyosu şikâyet ediyor | `venice` / `gifts` (300 akçe) / **`silent`** | venice: Venedik nüfuzu +6, Amsterdam güveni −6. gifts: ikisine +2. silent: Venedik −4. |
| 52 hafta sonra: sonuç | – | Venedik kollandıysa Venedik hattı +%10 (52 hafta), Frenk +3. Değilse ve ev verildiyse Amsterdam hattı +%15. Hiçbiri değilse iki hat −%5. |

## 2. Viyana seferi ve Kutsal İttifak (1683–1686)

**Bağlam (tarihsel):** Osmanlı ordusu 1683'te Viyana'yı kuşattı ve yenildi; 1684'te Venedik, Avusturya ve Lehistan ile Kutsal İttifak'a katıldı. Sefer masrafları için taşraya imdâd-ı seferiyye gibi olağanüstü vergiler yüklendi. Kaynaklar: Kenneth M. Setton, *Venice, Austria, and the Turks in the Seventeenth Century*, American Philosophical Society, 1991; Caroline Finkel, *Osman's Dream*, John Murray, 2005; Halil İnalcık, "Military and Fiscal Transformation in the Ottoman Empire, 1600–1700", *Archivum Ottomanicum* 6 (1980).

**Oyun varsayımı:** İzmir'den istenen 1200 akçe, Venedik ticaretinin kesilip kesilmemesi kararı ve İstanbul'un sonradan "öğrenmesi" kurgudur. Veri dosyasında Venedik hattı 1684–1699 arasında kapalı değildir; zincir hattı kapatmaz, yalnız oyuncu keserse zayıflatır.

| Adım | Seçenekler (varsayılan kalın) | Etki |
|---|---|---|
| 1. İmdâd-ı seferiyye | `treasury` (1200 akçe) / **`estates`** | treasury: itibar +2, yeniçeri +4 (52 hafta). estates: tüccarlar −6, loncalar −6, köylüler −4 (52 hafta). |
| 52 hafta sonra: 2. Venedik ittifakta | `cut` / **`quiet`** | cut: Venedik hattı ×0,3 (156 hafta), Venedik nüfuzu −15, yeniçeri +4, Frenk −6, itibar +2. quiet: hemen etki yok. |
| 26 hafta sonra: sonuç | – | cut: Venedik nüfuzu −5 daha. quiet: İstanbul öğrenir, itibar −4; vergi hazineden ödendiyse yalnız −1. |

## Kurallar

- Komut: `event_chain`, hedef zincir (`consuls`, `holy_league`), seçim seçenek kimliği. Her karar için 8 hafta; yanıt yoksa varsayılan uygulanır ve bildirilir.
- **Çifte tetiklenme yok:** zincir bir kez başlar; başladıktan sonra pencereye bir daha bakılmaz. Alternatif olay kipinde kayma bir kez çekilir, saklanır ve pencere 1600–1697 içinde kalacak şekilde sınırlanır. Tarihsel kipte kayma 0. Tarihsel, alternatif ±5 ve ±30 yıl kiplerinde her zincirin ilk adımı tam bir kez açılır (test).
- Eski kayıtlarda zincirler kapalı. Bekleyen karar kayıttan sonra aynı sonucu verir (test).
- Zümre etkileri `EstateSystem` içinde `s.Chains.Opinion` ile tek yoldan gelir; hat etkileri `Modifier` ile, kimlikleri sabit olduğundan iki kez eklenmez.

## Ölçüm

447/447 test (`EventChainTests`, 9). Bölgesel koşu 4/5, aynı koşu düşüyor (2 numara, 1677). Bot zincirlere yanıt vermediği için varsayılanlar uygulanıyor ve sonuçlar değişti:

| Koşu | POL-18 | POL-19 |
|---|---|---|
| 1 hazine | 31662 | 9083 |
| 3 itibar | 56,09 | 75,00 |
| 4 hazine | 706290 | 717933 |
| 5 hazine | 159421 | 159574 |

1 numaradaki düşüş doğrudan bir ceza değil: fark 1623'te birkaç yüz akçeyle başlıyor (konsolos zincirinin varsayılan sonucu iki Frenk hattını bir yıl %5 zayıflatıyor) ve botun sonraki yatırım kararlarıyla 1680'e kadar ~26 bin akçeye büyüyor. Koşu yine geçiyor.
