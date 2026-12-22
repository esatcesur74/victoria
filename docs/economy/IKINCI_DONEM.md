# Bölgesel ekonomi · ECO-44–55

Bu özellikler ekonomi dalındadır. Ortak dala taşıma ve oyuncu arayüzüne bağlama entegrasyon sorumlusundadır. Eski kayıtlar boş koleksiyonlarla açılır. Buradaki oranlar oyun dengesi varsayımlarıdır.

## Senaryo ayarları

- ECO-44 için POL-08 kaynakları bulunduğunda CityNetwork.OpenBank açılmış yerel kurumu kontrol eder. Banka başına tek toplu mevduat ve tek borçlu hane izlenir. Rezerv eşiği %20. INT-33 söylentiyi kullanarak toplu çekim başlatabilir. Aynı kuyruğu yeniden yüklemede sıfırlama.
- ECO-45 için PublicNote.Issue açılış yılını ve yetki kararını senaryodan alır. Merkez hesabı Council.Balance kullanır. 52 haftalık vadede %6 faiz tahakkuk eder. Settle çağrısı tahsilatı, eski borç açığını ve yenilenen anaparayı ayırır. INT-34 aynı senet kimliğini kullanmalı.
- ECO-46 için MarinePolicy.Bind tek sefer kimliğine sözleşme yazar. Close prim ve tazminatı içeren net sonucu döndürür. Muhasebeye ikinci kez prim ekleme. Sigorta ve ortaklık sonuçları hesaplanır, otomatik nakit aktarımı yoktur.
- ECO-47 için SpeculativeStock.Trade pozitif miktarda yerel stok alır, negatif miktarda geri satar. NetworkStock toplamında özel stok zaten vardır. Spot fiyatı gösterge, işlem fiyatı son gerçekleşmiş piyasa fiyatıdır.
- ECO-48 için CityNetwork.Succeed bir ölüm bildirimi başına tek nesil kaydeder. Hane hesapları işletmede kalır. Mirasçılar parasal hakları, mevduatı, senet alacağını, banka borcunu ve bildirilen ortaklık payını devralır. INT-32 nesil ve hane anahtarlarını kullanmalı.
- ECO-49 için CreditChain.Evaluate mevcut iki vadesi geçmiş akçe kredisinin ve son merkezdeki mevduat kuyruğunun stres hesabını kopyada yürütür. Destek üst sınırını merkez bakiyesi belirler.
- ECO-50 için CityNetwork.Smuggling içine rota bazında aracı ve 0–1 arası yakalanma ihtimali verilir. Yalnız kaçak yüklerden aracı %4 ücret alır. Yakalamada %20 ceza uygulanır ve yük dış pazara ulaşmaz. INT-35 aynı malları ikinci kez düşmemeli.
- ECO-51 için CartelMarket.Clear üyelerin ortak fiyatı ile bağımsız satıcıların tekliflerini sıralar. Aynı fiyattaki satışlar kapasiteye göre paylaştırılır. INT-36 ihale denetimi için hane kimliğini kullanabilir.
- ECO-52 için Rivals listesi etkin olduğunda fiyat haberleri ikmal sırasında gönderilir. Yol açıksa bir hafta, diğer durumda üç hafta sonra ulaşır. 13 haftadan eski fiyatla sipariş verilmez.
- ECO-53 için CityNetwork.Roads ve Port alanlarına TransportAsset eklenir. 13 aşınma puanından itibaren bakım yapılabilir. Yol puan başına 4, liman 8 akçe harcar. Defer seçeneği harcamayı erteler.
- ECO-54 için Trades alanındaki Masters, Residents toplamının alt kümesidir. Ücret artışı, açık konut ve gıda yeterliliği olduğunda dönem başına en çok beş usta taşınır.
- ECO-55 için BookPort tek manifesto başına bir kez armatörden limana hizmet ücreti aktarır. Malı ayrıca üretmez veya taşımaz. Süre maliyeti ve beklenen kayıp yalnız teklif karşılaştırmasında kullanılır. INT-37 gelir kaynağı PortCalls üzerinden izlenebilir.

## Birleşik doğrulama

Ortak dalın 6ecc1f5 anlık kopyasında yeni ekonomi testleri ve mevcut kurum, şehir kimliği ve ikmal testlerinden 38 tanesi geçti. Ekonomi dalının tam Release sonucu 490/490. CityNetwork.InvitationBlocker içinde dinamik şehir adı korunmalı. Birleşim sonrası TradeSystem.Settle içinde izinli ticaret ile kaçak yükü ayrı sınayın. Tam birleşik sürümün testi INT sorumlusundadır.
