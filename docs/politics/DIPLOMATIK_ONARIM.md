# Diplomatik itibarın onarımı (POL-34)

Bir antlaşma ikinci ihlalle bozulunca (yaptırımla birlikte) karşı taraf onarım kapısını açık bırakır.

| Kural | Değer |
|---|---|
| Teklif süresi | 26 hafta |
| Nişane | 300 akçe (`diplomacy`, Choice `repair`) |
| Geri dönüş | 4 çeyrek × nüfuz +3 = +12 (iki ihlalin −16'sının çoğu) |
| Süre geçerse | Kapı kapanır, ceza yok |

- Yaptırımı kaldırmak ayrı iştir (`compensate`, 600 akçe). Onarım yalnız nüfuzu geri getirir.
- Her taraf kendi onarımını taşır; Venedik onarımı Amsterdam nüfuzunu oynatmaz.
- Taksitler `Repair.Paid` sayacıyla kayda yazılır; yeniden yükleme taksiti ikinci kez ödemez.
- Eski kayıtlarda `RepairOffers` kapalı: bozulma eskisi gibi, teklifsiz.
- Oyun varsayımı: süre ve tutarlar denge içindir. Tarihsel dayanak yalnız genel uygulamadır: konsolosluk ilişkilerinde hediye ve tazminatla ilişkiyi düzeltmek yaygındı; rakamlar kayda dayanmaz.
