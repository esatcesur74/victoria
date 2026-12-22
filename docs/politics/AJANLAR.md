# Ajanlar (POL-25)

Vali haftalık ücretle en çok iki ajan tutar. Komut: `agent` (`Target` = ajan, `Choice` = `dismiss` ile çıkar). Tutarken bir kez kurulum bedeli, sonra her hafta ücret ödenir. Ücret ödenemezse ajan ayrılır. Etkiler mevcut yollardan gider ve saklanmaz: haftalık yenilenen kısa ömürlü modifier (`agent:<id>:<n>`), zümre görüşü terimi, `Diplomacy.Standing` duruş terimi. Çıkarılan ajanın etkisi hemen düşer.

| Ajan | Kurulum / hafta | Etki | Bedel |
|---|---|---|---|
| Simsar | 150 / 15 | ticaret ×1.03, tüccar +2 | – |
| Kervanbaşı | 200 / 20 | İran ve İstanbul hatları ×1.08 | yeniçeri −1 |
| Tercüman | 120 / 12 | Amsterdam ve Venedik duruşu +5, frenk +3 | ulema −1 |
| Kapı kethüdası | 300 / 25 | ulema +3, yeniçeri +3 | – |
| Kaçakçı ağı | 100 / 10 | ticaret ×1.06, frenk +3, tüccar +2 | Haftada %1 yakalanma: itibar −8, ulema 52 hafta −6, ağ 104 hafta kurulamaz |

Yakalanma yalnız kaçakçı ağı tutulduğunda rastgele sayı çeker; ağ yokken oyunun rastgele dizisi değişmez.

## Ekonomi bağlantısı (ECO)

Kullanıcının istediği "fiyat artıran ajan" için bugün okunan bir fiyat çarpanı yok. Simsar ve kervanbaşı bu yüzden hat kapasitesi üzerinden çalışır. ECO kolu bir `price:<mal>` ya da hat fiyatı çarpanını tek yoldan okursa, simsara "ihracat fiyatı ×1.03" etkisi eklenebilir; o zaman kapasite etkisi kaldırılmalı ki iki kez sayılmasın.

## Tarih ve varsayım

- Tarihsel dayanak: Levant limanlarında simsarlar (aracılar) ve tercümanlar (dragomanlar) Avrupa tüccarlarıyla Osmanlı yönetimi arasında çalışırdı; valiler ve sancak beyleri İstanbul'da kapı kethüdası bulundururdu; memnu mallar (buğday, barut vb.) kaçakçılığı yaygındı (Goffman 1990; İnalcık 1980).
- Oyun varsayımı: ücretler, çarpanlar, %1 risk ve cezalar denge içindir.

## Doğrulama

`AgentTests` (5): tek kurulum ve haftalık ücret, iki ajan sınırı ve ücretsiz ayrılma, tercümanın saklanmayan duruşu, kaçakçının bir kez yakalanması ve cezanın süresi, kayıt devamı ve eski kayıt. Tam takım 477/477. Bölgesel 5 tohum POL-20 ile aynı.

## Elçi vekâleti (POL-33)

- Elçi yola çıkarken kâğıtlarını yanında taşır: tek yön yol süresi (`Treaty.Leg`) ve ajanların duruşu (`Treaty.Credentials`) o anda sabitlenir.
- Yoldaki elçi için tercüman tutmak ya da çıkarmak hiçbir şeyi değiştirmez: varış haftası, dönüş süresi ve karşı tarafın gördüğü duruş aynı kalır.
- Fark yalnız yeni görevlerde: tercüman varken yeni elçi ve kabul mektupları bir hafta erken ulaşır (en az 1 hafta), duruş +5.
- Karşı tarafın teklif süresi (son tarih) tercümandan etkilenmez; süresi geçen teklif eskisi gibi düşer, geç kabul reddedilir.
- Eski kayıtlarda `Leg=0`, `Credentials=null`: canlı değerler kullanılır, davranış aynı.
- Oyun varsayımı: bir haftalık kazanç tarihsel kayda dayanmaz.
