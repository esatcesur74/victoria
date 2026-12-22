# 20 tohumda ekonomik dayanıklılık

Depo kökünde `dotnet run -c Release --project src/Sim.Cli -- stress docs/economy/ECO32.csv`. Her politika aynı 1–20 tohumlarında İzmir 1600 ile başlar. Azil veya dönem sonuna kadar çalışır. Tablodaki haftalar 20 koşunun toplamıdır.

| Politika | Haftalar | Temel ihtiyaç %80 altı | Maaş borçlu hafta | En yüksek meslek gelir payı ort. | Ortalama puan | Birincilik |
|---|---:|---:|---:|---:|---:|---:|
| regional | 103324 | 86198 | 50 | %50,08 | 27303 | 9 |
| finance | 103324 | 86131 | 52 | %50,02 | 27699 | 1 |
| grain | 103428 | 101939 | 303 | %45,80 | 28095 | 10 |

Her grupta iki azil, sıfır fiyat sınırı ihlali ve sıfır senet temerrüdü (ECO-24 iflas göstergesi, late kaydı) gözlendi. Borç kullanmayan koşular da sayıldığı için sıfır temerrüt, kredi riskinin yokluğunu göstermez. Fiyat sınırı tabanın %25–175 arasıdır. Narh uygulanan üründe alt sınır aranmaz.

Kıtlık göstergesi nüfus ağırlıklı temel ihtiyaç karşılanma oranıdır, yalnız tahıl tüketimini ölçmez. Meslek payı birikimli ücret geliri üzerinden hesaplanır. Üç strateji içinde her tohumda kazanan yok. Tahıl politikası daha çok puan kazansa da ihtiyaç açığı ve gecikmiş maaşlar yüksek. %80 eşiği tanısaldır. Gıda dengesini ayrıca incelemeden varsayılanları değiştirmedik.
