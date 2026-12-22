# Elçiler ve haber gecikmesi (POL-16)

Yol süreleri oyun dengesi varsayımıdır: Venedik 4 hafta, Amsterdam 8 hafta, diğerleri 6 hafta (tek yön). 17. yüzyılda Akdeniz ve Kuzey Denizi yazışmalarının haftalar sürdüğü genel bağlamdır; buradaki sayılar ölçülmüş tarihsel süreler değildir.

## Akış

| Durum | Anlamı | Sonraki |
|---|---|---|
| `travelling` | Karşı tarafın teklifi yolda. İzmir bilmiyor, bildirim yok. | Varınca `offered`; 8 haftalık yanıt penceresi varıştan başlar. |
| `accepting` | İzmir'in kabul mektubu yolda. | Varınca `active`; süre varıştan sayılır. |
| `pitched` | İzmir'in elçisi yolda. | Varınca karşı taraf **o günkü** durumuna göre karar verir, `answering`. |
| `answering` | Karşı tarafın yanıtı dönüyor. | Varınca `active` ya da `rejected`. |

- Pencere içinde gönderilen kabul, son tarihten sonra ulaşsa da geçerlidir.
- Karşı taraf karar anında yalnız kendi durumunu görür; elçi yola çıktığında Venedik açtıysa ama elçi vardığında tahıl gelmişse ret gelir (test).
- Varışta koşullar yeniden denetlenir. Hat kapandıysa ya da Hollanda ayrıcalığı için liman imtiyazı başka yere verildiyse antlaşma `lost` olur, 26 hafta bekleme.
- Yolda iken hat kapanırsa (Girit Savaşı) haber kaybolur. İzmir'in bildiği durumlarda tek bir bildirim gelir.
- Yoldaki teklif varken aynı tarafa yeni teklif yapılamaz ve karşı taraf yeni teklif göndermez.

## Bir kez uygulanma

Her durum yalnız ileri gider; varış etkisi (imtiyaz, ruhsat, bildirim) durum değişikliğiyle bir kez uygulanır. Yolda iken kaydedip yüklenen oyun, kesintisiz oyunla aynı JSON'a ulaşır ve tek antlaşma etkinleşir (test).

## Uyum

`Diplomacy.Envoys` yalnız yeni oyunlarda açık. Eski kayıtlarda haber anında ulaşır (test). POL-06/07/15 testleri anlık haberle kalır; gecikme `EnvoyTests` (6 test) içinde.

## Ölçüm

427/427 test. Bölgesel koşu bütün CSV dosyalarında POL-15 ile birebir aynı (bot diplomasiye yanıt vermiyor).
