# Dokuma tezgâhı · tohum 4

`dotnet run -c Release --project src/Sim.Studies -- loom docs/economy/ECO33.csv`

Ekonomi dalında regional yönetimiyle her iki haftada da başvuru ve boş arsa var. 3444. haftada sermaye 47.818, maliyet 886, 4364. haftada 46.878 ve 796 akçe. İki tarihte de personel koşulu sağlanmadığı için yatırım gerçekleşmedi. POL-27 ile aynı tarihlerde kurulum gözlenmedi. firstObserved sıfırsa henüz bir tezgâh görülmedi.

Her tarihte ayrı kopyalara tek deneme tezgâhı eklendi. Mevcut koşullarda 52 haftada sıfır satış. Kontrollü senaryoda ayrıca iş başına beş kişilik nüfus ve 5.200 birim iplik stoku eklendi. Stok tüketimi açılış fiyatıyla değerlendi. Satın alma ve ücret ayrı. Lonca resmi yasal hasılat üzerinden hesaplanan tutardır, fiili tahsilat ayrıca izlenmedi.

| Hafta | Bez / iplik | Stok maliyeti | Ücret | Satış | Lonca resmi |
|---|---|---:|---:|---:|---:|
| 3444 | 70 / 80 | 66560 | 10802 | 1512659 | 30253 |
| 3444 | 56 / 80 | 66560 | 10802 | 1289769 | 25795 |
| 3444 | 70 / 100 | 83200 | 10802 | 1512659 | 30253 |
| 4364 | 70 / 80 | 64151 | 10338 | 1583944 | 31679 |
| 4364 | 56 / 80 | 64151 | 10338 | 1295550 | 25911 |
| 4364 | 70 / 100 | 80188 | 10338 | 1583944 | 31679 |

İplik bolken daha yüksek girdi ihtiyacı maliyeti artırıyor, lonca gelirini düşürmüyor. Çıktı azalınca iki dönemde de lonca geliri azalıyor. 300 akçe taban fiyat ve varsayılan reçete korundu.
