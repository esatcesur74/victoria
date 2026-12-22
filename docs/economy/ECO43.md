# İlk on yıl · karşılaştırmalı ekonomi senaryoları

`dotnet run -c Release --project src/Sim.Studies -- openings docs/economy/ECO43.csv`

Beş şehir, 1–5 ortak tohum, 520 hafta, her yıl sonu bir satır. Nakit ve borç 1609 sonu ortalaması. Gıda, satılan ekmeğin talebe oranının 50 şehir-yıl gözlemi üzerinden şehir başına ortalaması.

| Şehir | Nakit | Gıda | Ödenmemiş gider |
|---|---:|---:|---:|
| İzmir | 5319,4 | %97,11 | 0 |
| Venedik | 6048,6 | %93,66 | 0 |
| Amsterdam | 2103,4 | %94,53 | 664,2 |
| İsfahan | 5194,6 | %98,77 | 0 |
| Surat | 3705,4 | %96,25 | 0 |

Bu çalışma bölgesel CityEconomy modelini kullanır. İzmir dahil her örnekte başlangıç 2.000 kişi, 2.400 akçe, 150 birim buğday, haftalık 100 ekmek talebi, 110 kapasite. Ortak mal fiyatları İzmir veri paketinden alınır. Haftalık kuraklık olasılığı %20, hat kesintisi %15. Her 13 haftada bir normalde 500, kesintide 750 akçe tedarik gideri doğar. Defterdeki borç ödenmemiş hizmet ve tedarik giderlerini ve karşılanamayan faaliyet kayıplarını içerir. Ticari kredi bakiyesi ölçülmez.

İzmir hamaliye, Venedik deniz ortaklığı, Amsterdam karşılıklı senet, İsfahan ipek, Surat avanslı dokuma kullanır. Kontrollü karşılaştırmada işletme sonucu yerel bütçeye yazılır. Amsterdam takası son yılda etkinleştirilir. Maliyetler, kapasiteler, mevsim pencereleri, şok sıklıkları ve açılışlar denge varsayımlarıdır.

Amsterdam üçüncü ve beşinci tohumlarda sırasıyla 2763 ve 558 akçe ödenmemiş giderle bitirdi. Venedik en yüksek nakde rağmen en düşük gıda karşılama oranına sahip. İsfahan gıda kesintilerine en dayanıklı çıktı. Bu sonuçlar ilk ayar içindir. INT-20 ve INT-21 sonrasında gerçek başlangıç verileri ve yerel siyasi olaylarla yeniden ölçülmeli. Bu deneyden oynanabilirlik veya insan oyun süresi sonucu çıkarılamaz.
