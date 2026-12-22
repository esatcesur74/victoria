# Yabancı saraylar (POL-52..56)

Kod: `src/Sim/Politics/ForeignCourts.cs`. Test: `src/Sim.Tests/ForeignCourtTests.cs`.

İzmir'in dört büyük ticaret ortağı aynı derinlikte bir iç siyasete sahip. Her sarayda şunlar var:
- 3 zümre
- Birbirine karşı iki zümre grubunu çatıştıran 2 tekrar eden iç karar
- Bir yerel hedef
- Zamanla değişen bir yönetici
- İzmir'le bir pazarlık yolu

İzmir kararları izler. Her karara bir kez aracı gönderebilir (`court_lobby`, 200 akçe). Sonucu kendi yollarındaki tek bir çarpanla (104 hafta) hisseder. Saraylar yalnız İzmir'le kendi ticaretlerini görür; İzmir'in hazinesini ve zümrelerini görmez.

| Saray | Zümreler | Karar 1 | Karar 2 | Yerel hedef | Yönetici | İzmir'le pazarlık |
|---|---|---|---|---|---|---|
| Venedik | patrizi, mercanti, arsenale | Ekmeğe tavan (patrizi+arsenale) / serbest fiyat (mercanti) | Kadırga (korsan savunması ×1.05) / tüccar konvoyu (Venedik yolu ×1.04) | Lagünde tahıl açığı yok | Doge | POL-15 tahıl ruhsatı ve iskele önceliği |
| Amsterdam | regentler, tuccarlar, loncalar | Levant müdürlüğü ayrıcalığı (naipler) / açık ticaret (tüccar+lonca) | Pamuk resmi artar (naip+tüccar) / indirilir (lonca) | Pamuk açığı yok | Raadpensionaris | POL-05 iskele ayrıcalığı |
| İsfahan | saray, esnaf, kervan | İpek yükümlülüğü → itiraz: uygulanır (saray) / boyun eğilir (esnaf+kervan) | Körfez yolu (saray, İran yolu ×0.94) / Halep–İzmir kervanı (×1.06) | İzmir'le kervan ticareti taban yılın %110'u | Şah | Aracı ve hedef duruşu |
| Surat | liman, tuccar, sarraf | İzmir'e imtiyaz teklifi (liman+sarraf) / teklif yok (tüccar) | Avrupa hac koruması (tüccar+sarraf) / liman kendi korur | Hint ticareti taban yılın %110'u | Mütesellim (6 yılda bir) | `surat_concession`: kabul (300 akçe, Hint yolu ×1.08, 104 hafta), ret (duruş −2), süre dolumu |

## Kurallar

- Karar, lehine olan zümrelerin ağırlık × memnuniyet toplamıyla verilir. Aracı +0,15 ekler. Kazanan taraf +6, kaybeden −6 memnuniyet alır. Aracı kazanan taraftaysa duruş +2, kaybedendeyse −1.
- Kararlar yılın ilk çeyreğinden sonra açılır, 8 hafta sürer, `Every` yılda bir tekrar eder.
- Yerel hedefe ulaşılırsa: zümreler +5, İzmir'le duruş +3. Tabanlı hedeflerde taban o yılın hacmi olur.
- Yönetici değişince (POL-56) hedef, bekleyen karar ve imtiyaz korunur, yalnız `Ruler` sayacı artar.
- Osmanlı olayları (savaş, dilekçe, söz, cizye) sarayların karar listesinde yok. Saraylar yalnız İzmir senaryosunda çalışır.
- Eski kayıtlar: `Courts` boş gelir, hiçbir şey çalışmaz. `PoliticalLayer.Disable` sarayları ve `court:` çarpanlarını siler.

## Tarih ve varsayım

- Tarih: Venedik dojları, Hollanda raadpensionaris değişim yılları ve Safevi şahlarının tahta çıkış yılları (1629, 1642, 1666, 1694). Ayrıca 1625'te Levant ticaret müdürlüğünün kuruluşu, Safevi ipek tekeli ve Yeni Culfa Ermeni kervancıları, 1622 sonrası Körfez yolu, Surat'ta mütesellim idaresi ve hac gemisi koruması meselesi.
- Varsayım: Surat yöneticisinin 6 yılda bir değişmesi, karar konularının tam biçimi, bütün sayılar ve ağırlıklar.

## Ölçüm

Regional 5 tohum (saraylar açık): 5/5 tamamlandı (önce 4/5). Saray kararları yol çarpanlarıyla ±%3–6 oynuyor; tohumlar arası hazine farkı büyüdü (11 bin – 846 bin).
