# Oynanış devri

Dal: `feature/gameplay` (taban `balance/fixes-v1`, df79fc7). Ortak dala birleştirilmedi; kullanıcının onayı gerekir. Panoda satırı yok.

## Kullanıcı kararları (2026-12-22)

- İnşaat odaklı döngü, önce İzmir'in ilk yılı denenir. Ekonomi dosyalarına ayrı dalda dokunmak onaylandı.
- Oyun tek düze olmayacak, siyaset dengeyi kuracak, her seçimin küçük ve büyük etkisi olacak, bazı kararlar geri alınamayacak.
- Ekran kodundan önce taslak onayı gerekir. Arayüz metni İngilizce.

## Çalışma biçimi

`src/Sim/Economy/CityWorks.cs` (`s.Works`). Kapalı başlar; yalnız yeni İzmir oyununda, 0. haftada `construction_start` komutu açar. Açılmadıkça eski kayıtlar, diğer şehirler ve denge botları değişmez.

| Konu | Kural |
|---|---|
| Para | 40.000 akçe. Ambardaki açılış tahılı üreticinin emanetidir, satışı hazineye girmez. |
| İnşaat | `build <bina> --choice city/merchants/vakif`. Aynı anda 2 iş. Her iş sonrakini pahalılaştırır, biten iş haftada 30 akçe bakım ister. |
| Üretim | Atölye yalnız malzemesi kadar üretir. Zarar eden atölye vardiyasını kısaltır; fırın artık sınırsız borca batmaz. |
| Kıtlık | `Shortages` darboğazı ve hangi binanın onu gidereceğini tahmin eder. |
| Talep | Finansör 1. ve 4. işinden 26 hafta sonra bedel ister. Kabul kalıcıdır, cevapsızlık kabul sayılır. |
| Rıhtım | 8–52. haftalar arasında `quay venice/amsterdam/local`. Geri alınamaz. |
| Görevler | İlk yıl için 5 görev, her biri 2 itibar. Bir yıl hiç iş başlatmamak ve ağır kıtlık 6 itibar götürür. |

Bütün sayılar oyun dengesi varsayımıdır, tarihî veri değildir.

## Ölçüm

Tohum 1–3, 6 yıl, olay kartında ilk seçenek, dilekçeler cevapsız:

- Boş oyun: hazine ilk yıl sonunda yaklaşık 37.000 akçe (tohum 1). Tohum 1'de 6. yılda azil, diğer ikisi 31 ve 45 itibarla sürüyor.
- Değirmen ve buğday tarlası (şehir parası): ilk yıl gıda karşılanması %65 yerine %70. Tohum 2 ve 3 sürüyor, tohum 1 azledildi (dilekçeler cevapsız).
- Fırının kasası 2. yıl sonunda yaklaşık −240.000 yerine −29.000 akçe (tohum 1, boş oyun).

## Testler

`CityWorksTests` 19 test. Tüm takım: 946 geçti, 0 başarısız.

## Kalan

- İnşaat ekranı taslağı, onay, sonra ekran kodu. Yeni oyun akışı `construction_start` çağırmalı.
- Sonraki adımlar (bu denemede yok): kereste ve taş tüketen inşaat ekipleri, uzun hedef.
