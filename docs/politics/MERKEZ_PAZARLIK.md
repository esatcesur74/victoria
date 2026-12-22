# Merkezle pazarlık (POL-12)

Oyun dengesi varsayımıdır.

Merkez payı itirazı açıkken (`%30` pay, destek < 50, 13 hafta) oyuncu `city_counter` ile karşı teklif verir: **26 hafta %25 merkez payı**.

- Şehir 2 hafta görüşür. Destek en az 40 ise **kabul**: itiraz kapanır, 26 hafta %25 uygulanır, aynı süre pay değiştirilemez ve yeni itiraz başlamaz. Sonra pay %30'a döner.
- Destek 40'ın altındaysa **ret**: itiraz sürer, aynı itiraza ikinci teklif verilemez. Oyuncu payı düşürebilir (`city_concede`) veya desteği 55'e çıkarmayı deneyebilir.
- **Süre dolması:** İtiraz karar haftasından önce kapanırsa (taviz, destek toparlanması) teklif düşer.
- Teklif son 2 haftada verilemez.
- **Tahakkuk:** Önceki haftalarda biriken merkez payı (`AccruedHundredths`) değişmez; yalnız kabulden sonraki haftalar %25 ile hesaplanır (test).
- `CentralShare` alanı 30 kalır; yerel zümre tepkileri bu süre boyunca %30'a göre hesaplanır (bilinçli sadelik, INT incelemesine not).

406/406 test; bölgesel `balance.csv` POL-11 ile birebir aynı.
