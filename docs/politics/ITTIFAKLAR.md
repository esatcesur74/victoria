# Zümreler arası ittifak (POL-10)

Oyun dengesi varsayımıdır.

- Yalnız açık bir İzmir istişaresinde (`compact`, zahire kapanı veya kervansaray) kurulur. Komut `estate_alliance` (hedef: projeyi destekleyen zümre, seçim: karşı çıkan zümre), 150 akçe.
- Şart: biri projeyi destekler (`Interest > 0`), diğeri karşı çıkar (`Interest < 0`); ikisinin memnuniyeti en az 40.
- Etki: karşı çıkan ortak projeye itirazını bırakır ve +4 dayanışma alır; destekleyen ortak taviz verdiği için −4. Ağırlıklar (zümre gücü) değişmez, her zümre oylamada bir kez sayılır.
- Dağılma: ortaklardan birinin memnuniyeti 35'in altına düşerse ittifak dağılır, oylama eski haline döner. Karar haftasından sonra ittifak kendiliğinden biter.
- Örnek (test): destek 59,5 iken loncalar–tüccarlar ittifakı zahire kapanını kabul ettirir; tüccarlar küserse aynı oylama ertelenir.

399/399 test; bölgesel `balance.csv` POL-09 ile birebir aynı.
