# Aile, miras, hastalık ve rakip evler: plan

Durum: 1. ve 2. aşama ile hastalık kodda (POL-59, `Household.cs`). Kullanıcı kararları: miras şehre göre tarihsel kural; kızlara görücü gelir, oğullar için oyuncu dünürcü gönderir ve kabul itibar, hediye, yaş ve özelliklerle puanlanır; eşlerin ve çocukların özellikleri olur; çocuklar büyürken olaylarla özellik kazanır; hastalıkta tedaviye ne kadar harcanacağı seçilir. Kullanıcı isteği (2026-12-22): vali çocuk sahibi olur, ölünce yerine çocuğu geçer, mal çocuklara bölünür; evlilik, rastgele hastalık ve ölüm (çocuklar dahil), diğer ailelerin ve şirketlerin olayları.

Bağlantılı pano görevleri: POL-59 (siyasi aileler), POL-61 (komplo), POL-66 (yabancı müdahalesi), POL-70 (kişisel servet). Bugünkü vali kodu: `Governor.cs` (yaş, ölüm olasılığı, `heir ogul|atama`, `Line`).

Tarih notu: aşağıdaki miras kuralları tarihsel uygulamaya dayanır. Bütün oranlar, olasılıklar ve tutarlar oyun varsayımıdır.

## 1. Kişiler ve hane
- Yeni `Household`: vali, eş(ler), çocuklar, ölmüşlerin kaydı. Her kişi: kimlik, ad, doğum yılı, cinsiyet, sağlık, özellikler, din, ebeveynler, eş, yaşıyor mu.
- Vali bugünkü `Governor` olarak kalır. Hane onun ailesidir. Eski kayıtlar boş haneyle açılır (kayıt uyumu).
- Çocuklar 16 yaşında yetişkin olur. Yetişkin çocuk özellik kazanır: eğitim seçimi (Enderun, medrese, ticaret yanında çıraklık) gelecekteki kökeni belirler.

## 2. Evlilik (kodda)
- Kız: yılda ortalama bir kez görücü gelir. Görücü sayısı aile itibarına bağlı (itibar + kese/200, en çok 30): 1, 60'tan 2, 90'dan 3. Her görücünün adı, yaşı, özellikleri ve hediyesi (200 + itibar×8, ±%20) var. Kabul: bağ +4, hediye keseye; reddedilenler 3 yıl −2.
- Oğul (ve dul vali): oyuncu en hoşnut üç zümrenin ailesine 500 ya da 1500 akçe hediyeyle dünürcü gönderir. Kabul olasılığı = (itibar×0,5 + hediye/50 + yaş puanı [18–30: +10, 31–40: 0, 40 üstü: −15, 18 altı: −10] + cazibeli 10 + zeki 5 + zümre hoşnutluğu−50 /2 + mevcut bağ 5) / 100, %5–95 arası. Hediye yalnız kabulde ödenir; ret o aileyi 1 yıl kapatır.
- Eski metin:
- Vali ve yetişkin çocuklar için evlilik teklifi olayı. Aday aileler şehrin zümrelerinden gelir: ulema ailesi, tüccar evi, yeniçeri ağası, yerel âyan. Yabancı şehirlerde o şehrin zümreleri (Venedik patrisyenleri, Amsterdam naipleri, İsfahan Kızılbaş emirleri, Surat sarrafları).
- Etki: bağlı zümreyle kalıcı görüş artışı (ölünce yarıya iner), mehir/çeyiz kişisel servetten, rakip zümrede küçük kıskançlık.
- Din kuralı `Religion.cs` ile: Müslüman erkek gayrimüslim kadınla evlenebilir; tersi olmaz. Venedik ve Amsterdam'da kendi kuralları.
- Ret de bir seçenek: teklif eden aile küser (zümre görüşü düşer).

## 3. Doğum ve çocukluk (kodda)
- Kişisel özellikler: Zeki, Sağlam, Zayıf bünye, Cazibeli, Muttaki, Tutumlu, Mirasyedi. Çocuk anne ve babasından Zeki/Sağlam/Zayıf'ı %25 olasılıkla alır.
- 5–15 yaş arası her yıl %25 olasılıkla büyüme olayı (özel hoca, kavga, cömertlik, borç, sık hastalanma); iki seçenek, her biri bir özellik verir, bazıları keseden ödenir.
- Zeki oğul vali olursa gündem %10 kısa sürer.
- Eski metin:
- Evli çift için yıllık doğum olasılığı annenin yaşına bağlı (20–35 yüksek, 40 sonrası düşük).
- Çocuk ölümleri: ilk 5 yıl yüksek risk, veba yıllarında artar. Oyun varsayımı: 5 yaşa kadar yaklaşık üçte bir.
- Bir çocuğun ölümü vali için kısa bir yas modifikatörü verir (gündem yavaşlar, itibar değişmez).

## 4. Hastalık (kodda)
- Yıllık hastalanma: 5 yaş altı %20, çocuk %6, yetişkin %5, 50 üstü %10; Sağlam ×0,5, Zayıf ×2. 4 hafta içinde tedavi seç: ev ilacı (0) %55/%70, şehrin hekimi (300) %75/%85, saray hekimi (1000) %90/%95 (çocuk/yetişkin iyileşme). Karar verilmezse ev ilacı. Vali de hastalanabilir ve ölebilir.
- Eski metin:
- Her kişide sağlık durumu: sağlıklı, hafif hasta, ağır hasta, müzmin. Haftalık küçük risk; veba olayı, kıtlık ve yaş riski artırır.
- Ağır hastalıkta karar kartı: hekim çağır (kişisel servetten ücret, iyileşme şansı artar), dua ve vakfa bağış (ulema görüşü, küçük şans), bekle.
- Müzmin hastalık valinin gündemini yavaşlatır, halef hazırlığını öne çeker.
- Bugünkü ölüm eğrisi (`DeathChance`) korunur; hastalık onun üzerine eklenir, iki kez ölüm riski sayılmaz.

## 5. Kişisel servet (POL-70 ile)
- Valinin kesesi şehir hazinesinden ayrı: maaş/has geliri, hediyeler, rüşvet (POL-60), ticari ortaklık payı. Şehir hazinesine dokunmaz.
- Keseden: mehir, hekim, düğün, rüşvet, siyasi harcama (isteğe bağlı).

## 6. Ölüm, halef ve miras
- Kodda (POL-70 ilk kısım): ölünce aile kesesi şehrin hukukuna göre bölünür, paylar kişilerin `Wealth` alanına yazılır; halef olan oğul kendi payıyla (Venedik'te ortak keseyle) yeni keseyi açar. Feraiz: dul 1/8 (çocuksuzsa 1/4), oğul 2 pay kız 1; çocuk yoksa kalan aileden çıkar. Venedik fraterna: dul 1/8 çeyiz (oyun varsayımı), kalan kardeşlerin ortak kesesi; atanmış vali gelirse en büyük oğula geçer. Amsterdam: dul yarı, çocuklar eşit. Surat zabt: mal padişaha döner, oğullar dörtte birini geri alır (oran oyun varsayımı). Evli kızlar (başka haneye geçmiş) pay almaz: oyun sadeleştirmesi, tarihsel feraizde alırlardı.
- Vali ölünce bugünkü 4 haftalık halef penceresi kalır. Seçenekler: yetişkin oğullardan biri (artık hangi oğul olduğu seçilir, yalnız "oğul" değil) ya da merkez ataması.
- Halef görev ve sözleri miras almaz (POL-59 kabul ölçütü): açık taahhütler `TermEnd` ile devredilir, zümre bağları yarıya iner, kişisel görevler sıfırlanır.
- Miras şehre göre:
  - Osmanlı şehirleri ve İsfahan: şer'i feraiz. Eşe 1/8 (çocuk varsa), kalan oğullara 2, kızlara 1 pay. Vali olan oğul yalnız kendi payını alır. Tarihsel: devlet görevlisinin terekesine müsadere de uygulanırdı; olay olarak gelir (merkez terekeye el koyar, rüşvetle azaltılır).
  - Venedik: kardeşler ortak mülk (fraterna); servet bölünmez, ortak kesede kalır, kardeşlerin rızası gerekir.
  - Amsterdam: eşit paylaşım (kız ve erkek eşit), eşe yarısı (ortak mal).
  - Surat (Babür): ölen görevlinin malı padişaha döner (zabt); aile ancak bir kısmını geri alabilir.
- Sonuç: çok çocuk = güçlü bağlar ama bölünmüş servet. Halef keseyle değil kendi payıyla başlar.

## 7. Rakip evler ve şirket olayları
- Şehirde 3–4 rakip aile/şirket: tüccar hanedanı, ulema ailesi, âyan; yabancılarda Levant Company, VOC, Venedik patrisyen evi, Culfa Ermeni tüccarları.
- Olaylar (karar kartı): evlilik teklifi veya kaçırılan nişan, miras davası (kardeşler kadıya başvurur), rakip evin halef adayını desteklemesi (POL-61 komplo), şirketin çocuğa ticaret ortaklığı önermesi (POL-66 yabancı müdahalesi), zehirlenme söylentisi (POL-68 söylenti), rakip evin kendi varisi ölür ve ittifak arar.
- Her rakip evin valiye bakışı ve gücü vardır. Evlilik bağı olan ev komploya katılmaz.

## 8. Arayüz (önce taslak, onaydan sonra kod)
- Soy ağacı ekranı: vali, eş, çocuklar, ölenler; her kişide yaş, sağlık, özellik.
- Hane paneli: kese, bağlı aileler, bekleyen teklifler.
- Bütün kararlar mevcut karar kartı (`Prompts`) üzerinden gelir.

## 9. Aşamalar ve testler
1. Hane modeli, doğum, çocuk ölümü, kayıt uyumu. Test: aynı tohumla aynı aile; eski kayıt açılır; 100 yılda nesil sayısı makul.
2. Evlilik ve aile bağları (POL-59). Test: iki halef değişiminde görev ve söz miras kalmaz; bağ ölümle yarıya iner.
3. Kişisel servet ve miras (POL-70). Test: pay toplamı terekeye eşit; şehir hazinesi değişmez; dört miras kuralı.
4. Hastalık. Test: ölüm riski iki kez sayılmaz; hekim kararı bir kez ücretlenir.
5. Rakip evler ve olaylar (POL-61, 66, 68 ile). Test: evlilik bağı komployu engeller; her olay bir kez uygulanır.
6. Arayüz: taslak, onay, sonra kod.

## Açık sorular
- Kadın halef: tarihsel olarak dört şehirde de vali/yönetici erkek. Oyunda yalnız oğul halef olur, kızlar evlilikle bağ kurar. Değiştirilebilir.
- Çok eşlilik: tarihsel olarak Osmanlı ve İsfahan'da mümkün ama valiler arasında yaygın değildi. Plan tek eşle başlıyor.
