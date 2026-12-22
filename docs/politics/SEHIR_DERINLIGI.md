# Şehir derinliği: beş başlangıç

Amaç: Venedik, Amsterdam, İsfahan ve Surat oynanabilir olduğunda İzmir ile aynı siyasi katmanlara sahip olsun. Kod `src/Sim/Politics/CityProfiles.cs`, test `CityDepthTests`. Şehir kimlikleri: `venice_1600`, `amsterdam_1600`, `isfahan_1600`, `surat_1600`.

## Karşılaştırma

| Katman | İzmir | Venedik | Amsterdam | İsfahan | Surat |
|---|---|---|---|---|---|
| Zümreler | 6 (Osmanlı) | 5: patrizi, mercanti, arsenale, popolani, chiesa | 5: regentler, tuccarlar, loncalar, predikanten, oranjistler | 5: saray, kizilbas, sii_ulema, esnaf, kervan | 5: liman, tuccar, sarraf, fabrikalar, dokumaci |
| Gündem dalları (her biri bir doruk) | liman, iaşe, lonca | laguna, arsenal, terraferma | kumpanya, gracht, vroedschap | meydan, harir, dergah | bandar, dokuma, sarraf |
| Dönem odakları | 7 | 5 | 5 | 5 | 5 |
| Miras sonları | 3 dal | 3 dal | 3 dal | 3 dal | 3 dal |
| Savaş yılları | Girit 1645–69 | Girit 1645–69, Mora 1684–99 | İngiliz savaşları 1652–74 | Osmanlı-Safevi 1623–39 | Maratha 1664–72, şirket savaşı 1686–90, Gunsway 1695 |
| Savaş olayı / özellik seçeneği | 4 / var | 4 / var | 4 / var | 4 / var | 4 / var |
| Rakip liman | Sakız | Livorno | Londra | Basra | Bombay (1668'den) |
| Yabancı saray kararları (POL-52..56) | 4 saray | — | — | — | — |
| Olay zincirleri | 2: konsoloslar 1619, Kutsal İttifak 1683 | 2: Papalık yasağı 1606, Kutsal İttifak 1684 | 2: Remonstrant 1617, lale 1636 | 2: Culfa 1604, Süleyman'ın cülusu 1666 | 2: İngiliz fabrikası 1612, Şivaji sonrası sur 1670 |
| Dilekçe zümresi (ekmek / iş) | ulema / loncalar | popolani / arsenale | predikanten / loncalar | sii_ulema / esnaf | liman / dokumaci |

## Tarih ve varsayım

Tarihsel olanlar: Banco del Giro (1619), Fondaco dei Turchi (1621), Papalık yasağı (1606), Bedmar komplosu (1618), Salute adağı (1630), Kandiye'nin teslimi (1669). VOC (1602), Wisselbank (1609), Beurs (1611), kanal kuşağı (1613), Dordrecht sinodu (1618–19), WIC (1621), lale çılgınlığı (1636–37), Seyrüsefer Kanunu (1651), Felaket yılı ve De Witt'lerin öldürülmesi (1672). Yeni Culfa (1605), Hürmüz (1622), Bağdat (1623, 1638), Kasr-ı Şirin (1639), Kandahar (1648–53). Swally (1612), Dekken kıtlığı (1630–32), Şivaji yağmaları (1664, 1670), Bombay'ın şirkete geçişi (1668), Child savaşı (1686–90), Gunsway (1695).

Oyun varsayımı olanlar: zümre ağırlıkları, bütün bedeller, süreler, çarpanlar, görüş değerleri, rakip itişleri ve seçenek kümeleri.

## Ortak dosya ihtiyaçları (INT)

- `data/cities/<şehir>_1600/` ve şehre özel zümre listesi: `CityProfiles.Estates` buna öneri. Şimdilik `zumre.json` tek ve Osmanlı'dır.
- `Population/Districts.cs`, `DistrictRelief` ve `WorkforceTransitions` İzmir'e bağlı. Dilekçeler artık her şehirde açık, ama ekmek ve iş sıkıntısını bu sistemler ölçtüğü için başka şehirde tetiklenmeleri bunlara bağlı.
- Yabancı saray kararları (POL-52..56) İzmir'den görülen saraylardır. Venedik ya da Surat oynanırken karşı sarayların (İstanbul, öbür ortaklar) nasıl görüneceği INT-27..30 ile birlikte kararlaştırılmalı.
- `SimState.Create` mevcut çağrılarla yeni şehirleri zaten tanır: `FocusTree.Create`, `WarYears.Create`, `RivalPort.Create`, `EventChains.Catalogue` ve `Petitions.Covers` şehir kimliğini kullanır. Eski kayıtlar değişmez.
