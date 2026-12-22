# Bölgesel ekonomi komutları

Komutlar CommandHandler.Execute üzerinden verilir. Seçimsiz kayıtlar önceki davranışı sürdürür. Bunlar INT-10 kapsamında arayüze bağlanabilecek simülasyon işlemleridir.

| PlayerCommand | Etki |
|---|---|
| `new("regional_management", "bursa", 1)` | Başlangıç haftasında yerel yönetimi açar. 0 kapatır. 13 haftada bir yerel nakit, destek ve stokla karar verir. İzmir deposundan alım için oyuncunun satış emri yine gerekir. |
| `new("city_technique", "bursa", Choice: "persia")` | Başlangıçta şehre teknik ve haber hattı tanımlar. Dört açık hat haftasından sonra haber gelir. Dört hafta sonra deneme, 13 hafta sonra yaygın kullanım başlar. |
| `new("city_training", "bursa")` | Haber geldiğinde, deneme başlamadan 200 akçe araç ve 100 akçe eğitim gideriyle %10 malzeme tasarrufunu denemeye çeker. Yaygınlaşınca herkes aynı avantajı alır. |
| `new("automation_limit", Value: 80)` | Sürekli şehir ikmal emirleri ve otomatik senet iskontolarına ortak haftalık sınır koyar. 0 durdurur. Siparişin kendi tavanı ayrıca geçerlidir. |

Ödenmemiş kamu maaşı, vadesi geçmiş senet veya karar bekleyen olay otomatik ikmal ve iskontoyu durdurur. Manuel komutlar kendi nakit ve geçerlilik koşullarıyla çalışır. Maaş ve zorunlu borç ödemeleri bu sınırdan etkilenmez.

Şehirler arası krediler IntercityCredit.Issue ve Repay ile bölgesel yönetimler arasında akçe cinsinden kaydedilir. Kur sözleşme birimi başına akçedir. Kur kaynağını ve kullanıcı yetkisini belirleme işi entegrasyona aittir. Venedik, Amsterdam, İsfahan ve Surat senaryoları için [ilk on yıl ölçümüne](ECO43.md) bak.
