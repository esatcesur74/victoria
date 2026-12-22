# Karşı tarafın bağımsız kararları (POL-18)

Eşikler ve sıklık sınırları oyun dengesi varsayımıdır.

## Ne görürler

`PartnerView` karşı tarafın bildiği her şeydir: kendi ihtiyacı (Amsterdam pamuk açığı, Venedik tahıl açığı ya da tok ve dost Senato için iskele isteği), İzmir'e güveni (Amsterdam `Trust`, Venedik nüfuz), nüfuz, yaptırım, kendi bağlılıkları (açık teklif, yoldaki haber, yürürlükteki antlaşma, bekleme süresi), son 104 haftadaki kendi teklif sayısı, son tekliften geçen süre ve kendi zümrelerinin ağırlıklı memnuniyeti. İzmir'in hazinesi, zümreleri, depoları ve rastgele sayıları görünüme girmez.

## Karar (her 13 haftalık oturumda)

1. **Reddet:** yaptırım sürüyorsa, nüfuz 30'un ya da güven 25'in altındaysa. 26 hafta görüşmeler askıda; İzmir'in o sürede gelen elçisi geri çevrilir. Askıya alma bir kez bildirilir.
2. **Bekle:** bağlıysa, ihtiyacı yoksa, 104 haftada 2 teklif yapmışsa, son tekliften 26 hafta geçmediyse, güven ya da nüfuz 40'ın altındaysa, zümre desteği 35'in altındaysa ("meclis bölünmüş").
3. **Teklif ver:** aksi halde. Teklif elçiyle yola çıkar (POL-16).

Her karar `Diplomacy.Decisions` içinde (hafta, taraf, tür, seçim, gerekçe) tutulur; son 60 kayıt.

## Gösterilenler (testler `CounterpartTests`, 5)

- Karar fonksiyonu saf: aynı görünüm hep aynı sonucu verir; teklif, bekle ve reddet yolları tek tek sınandı.
- Altı yıl boyunca pamuksuz kalan Amsterdam'ın teklifleri hiçbir 104 haftalık pencerede 2'yi aşmaz ve aralarında en az 26 hafta vardır.
- İzmir'in hazinesi, zümreleri ve depoları her hafta değiştirildiğinde diplomasi durumu JSON olarak birebir aynı kalır.
- Aynı başlangıç bölgesel politikayla 1620'ye kadar iki kez koşulunca karar kaydı aynıdır.
- Görüşmeleri askıya alan Senato, aç olsa da İzmir elçisini geri çevirir.

## Ölçüm

438/438 test. Bölgesel koşu bütün CSV dosyalarında POL-17 ile birebir aynı.
