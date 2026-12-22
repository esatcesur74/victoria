# Aile, miras, hastalık ve rakip evler: plan

Durum: plan, kod yok. Kullanıcı isteği (2026-12-22): vali çocuk sahibi olur, ölünce yerine çocuğu geçer, mal çocuklara bölünür; evlilik, rastgele hastalık ve ölüm (çocuklar dahil), diğer ailelerin ve şirketlerin olayları.

Bağlantılı pano görevleri: POL-59 (siyasi aileler), POL-61 (komplo), POL-66 (yabancı müdahalesi), POL-70 (kişisel servet). Bugünkü vali kodu: `Governor.cs` (yaş, ölüm olasılığı, `heir ogul|atama`, `Line`).

Tarih notu: aşağıdaki miras kuralları tarihsel uygulamaya dayanır. Bütün oranlar, olasılıklar ve tutarlar oyun varsayımıdır.

## 1. Kişiler ve hane
- Yeni `Household`: vali, eş(ler), çocuklar, ölmüşlerin kaydı. Her kişi: kimlik, ad, doğum yılı, cinsiyet, sağlık, özellikler, din, ebeveynler, eş, yaşıyor mu.
- Vali bugünkü `Governor` olarak kalır. Hane onun ailesidir. Eski kayıtlar boş haneyle açılır (kayıt uyumu).
- Çocuklar 16 yaşında yetişkin olur. Yetişkin çocuk özellik kazanır: eğitim seçimi (Enderun, medrese, ticaret yanında çıraklık) gelecekteki kökeni belirler.

## 2. Evlilik
- Vali ve yetişkin çocuklar için evlilik teklifi olayı. Aday aileler şehrin zümrelerinden gelir: ulema ailesi, tüccar evi, yeniçeri ağası, yerel âyan. Yabancı şehirlerde o şehrin zümreleri (Venedik patrisyenleri, Amsterdam naipleri, İsfahan Kızılbaş emirleri, Surat sarrafları).
- Etki: bağlı zümreyle kalıcı görüş artışı (ölünce yarıya iner), mehir/çeyiz kişisel servetten, rakip zümrede küçük kıskançlık.
- Din kuralı `Religion.cs` ile: Müslüman erkek gayrimüslim kadınla evlenebilir; tersi olmaz. Venedik ve Amsterdam'da kendi kuralları.
- Ret de bir seçenek: teklif eden aile küser (zümre görüşü düşer).

## 3. Doğum ve çocukluk
- Evli çift için yıllık doğum olasılığı annenin yaşına bağlı (20–35 yüksek, 40 sonrası düşük).
- Çocuk ölümleri: ilk 5 yıl yüksek risk, veba yıllarında artar. Oyun varsayımı: 5 yaşa kadar yaklaşık üçte bir.
- Bir çocuğun ölümü vali için kısa bir yas modifikatörü verir (gündem yavaşlar, itibar değişmez).

## 4. Hastalık
- Her kişide sağlık durumu: sağlıklı, hafif hasta, ağır hasta, müzmin. Haftalık küçük risk; veba olayı, kıtlık ve yaş riski artırır.
- Ağır hastalıkta karar kartı: hekim çağır (kişisel servetten ücret, iyileşme şansı artar), dua ve vakfa bağış (ulema görüşü, küçük şans), bekle.
- Müzmin hastalık valinin gündemini yavaşlatır, halef hazırlığını öne çeker.
- Bugünkü ölüm eğrisi (`DeathChance`) korunur; hastalık onun üzerine eklenir, iki kez ölüm riski sayılmaz.

## 5. Kişisel servet (POL-70 ile)
- Valinin kesesi şehir hazinesinden ayrı: maaş/has geliri, hediyeler, rüşvet (POL-60), ticari ortaklık payı. Şehir hazinesine dokunmaz.
- Keseden: mehir, hekim, düğün, rüşvet, siyasi harcama (isteğe bağlı).

## 6. Ölüm, halef ve miras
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
