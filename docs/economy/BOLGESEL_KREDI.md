# ECO-27 · Bölgesel kredi karşılaştırması

POL-08 açılış, hazırlık ve maliyet kurallarını yönetir. POL-37 kapsamında ödeme yapılıp itiraz sürerken teklif çıkmaz. Yalnız şehrin açılmış kurumları sayılır. Avarız vakfı yerel vakıf teklifini, malikâne ise tüccar finansmanını etkinleştirir. Malikâne bir kredi kuruluşu olarak modellenmez. Bu bağlantılar ve sayılar oyun dengesi varsayımıdır.

| Kaynak | 26 haftalık masraf | Olağan limit | Krizde limit | 500 akçe için geri ödeme |
|---|---:|---:|---:|---:|
| Vakıf | %3 | 1000 | 800 | 515 |
| Tüccar | %6 | 2500 | 1000 | 530 |

Risk ölçüsü kriz halinde kaybedilen kapasitedir. Vakıfta %20, tüccarda %60. Kriz olasılığı tahmin edilmez. Masraf, istek ve limitin küçüğü üzerinden tam akçeye yukarı yuvarlanır.

RegionalCredit.Compare iki senaryoyu salt okunur hesaplar. Siyaset kaynakları bulunduğunda RegionalCredit.Offers gerçek şehir ve kriz verisini kullanır. Sözleşme imzalama, tahsilat ve arayüz bu karşılaştırmanın kapsamı dışındadır. Mevcut İzmir senedi ve kayıt biçimi değişmez.

Birleşik kaynaklarda dotnet test src/Sim.Tests --filter FullyQualifiedName~RegionalCredit komutu beş test çalıştırmalı. Yalnız ekonomi dalında üç hesap testi bulunur.
