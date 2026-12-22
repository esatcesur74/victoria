# Teftiş ve kayırmacılık (POL-13)

Oyun dengesi varsayımıdır.

- **Kayıt.** Yerel himaye (`city_patron`) ve İzmir temsilci ataması (`appoint_steward`) aynı gruba (şehir:zümre) verilen ayrıcalık olarak 104 hafta tutulur.
- **Risk.** İki yılda aynı gruba n'inci ayrıcalık teftiş riskini +0,05 × (n−1) artırır.
- **Şikâyet.** Üçüncü ayrıcalıkta rakip zümre şikâyet eder; 8 hafta içinde `favor_review` (hedef `Bursa:tuccarlar` gibi):

| Seçenek | Hemen | Sonra |
|---|---|---|
| Şeffaf inceleme (`transparent`) | 300 akçe, itibar −1, risk −0,05, grubun kaydı silinir | Ek ceza yok |
| Örtbas (`coverup`) | 150 akçe, itibar değişmez, risk +0,10 | Yıllık teftiş bir bulgu yazarsa her gizli örtbas için +500 akçe tazmin |
| Yanıtsız | – | İtibar −2, risk +0,05 |

- **Tek ceza.** Bir şikâyet yalnız bir kez sonuçlanır. Örtbas ilk bulguda "ortaya çıktı" olarak işaretlenir ve bir daha tazmin yazılmaz (test).
- Mevcut teftiş (`RuleSystem`) değişmedi; yalnız bulgu anında `Favoritism.Expose` çağrılır.

411/411 test; bölgesel `balance.csv` POL-12 ile birebir aynı.
