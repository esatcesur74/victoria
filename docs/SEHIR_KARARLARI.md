# İzmir ve çevre şehirler

Bu rehber 1600–1700 senaryosundaki oyun kurallarını anlatır. Sayılar denge denemesi için seçildi. Tarihsel vergi oranları veya nüfus sayımları olarak okunmamalı.

## Bir yatırımı denemek

1. Şehir istişaresinde zahire kapanı veya kervansarayı seç. Dört hafta sonra zümrelerin o haftaki nüfuzu ve memnuniyetiyle hesaplanan destek en az 60 olmalı.
2. Bir vergi sözü vermeden önce tahmini desteği kontrol et. Öşür tavanı köylülerle loncaları, gümrük tavanı tüccarlarla konsoloslukları etkiler. Söz, karar olumsuz çıksa bile 52 hafta sürer ve aynı verginin iltizama verilmesini engeller.
3. Kabulden sonra 13 hafta içinde ödeneği ayır. Süre geçerse yeniden destek toplaman gerekir.

| Proje | Tam bedel | İnşaat | Sonuç | Olası ortak |
|---|---:|---:|---|---|
| Zahire kapanı | 1.800 akçe | 13 hafta | Şehir ambarında buğday ve arpa kaybı %25 azalır | Vakıf |
| Kervansaray | 2.400 akçe | 26 hafta | İzmir ile diğer şehirler arasında sefer kapasitesi 5 birim artar | Tüccar |

Ortak maliyetin yarısını üstlenir. Karşılığında açılıştan itibaren 104 hafta boyunca ilgili verginin tahsilatından %20 pay alır. Tahsilat sermayesinin %115’ine ulaşırsa ortaklık erken kapanır. Açıkta kalan sermaye ortağın siyasi nüfuzunu artırır. Süre dolduğunda tahsil edemediği tutarı üstlenmezsin.

## Merkez ödemesi aksarsa

Ertelenen borcu yıl içinde kısmen veya tamamen ödeyebilirsin. En az 500 akçe aksayan borç, 30 itibar ve kampanyada bir yıllık süre varsa yapılandırmayı da değerlendir. Peşinat %20, kalan borç her 13 haftada bir dört taksitte alınır. Yeni yılın ödemesi ayrıca tahsil edilir. Bir taksit aksarsa bakiye yıl sonuna döner ve 5 itibar kaybedersin. Yeniden yapılandırma için imzadan itibaren üç yıl geçmesi gerekir.

## Tekrarlanabilir deneme

Depo kökünde .NET 8 ile çalıştır. Çıktı için boş bir klasör seç.

```powershell
dotnet run --project src/Sim.Cli -c Release -- balance --scenario full --years 100 --seed 1 --seeds 5 --policy regional --output reports/bolgesel-deneme
```

`balance.csv` kampanyanın nasıl kapandığını, `regions-*.csv` şehirlerin üç aylık durumunu, `works-*.csv` proje ve ortaklıkların seyrini gösterir. Şehir satırlarındaki merkez bakiyesi ortaktır. Şehirler arasında toplama.

6846d56 sürümünde beş denemenin hepsinde iki yatırım da açıldı. 1, 3, 4 ve 5 numaralı denemeler 1700’e ulaştı. İkinci denemede 1676’da itibar 9’a indi ve yönetici azledildi. Bu nedenle komut başarısız çıkış kodu verdi. Otomatik denemeler insan oyuncunun kampanya süresini ölçmez.
