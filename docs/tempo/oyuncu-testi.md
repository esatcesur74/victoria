# İzmir 1600–1610 · Oyuncu denemesi

**Durum** — İnsan denemesi henüz yapılmadı. [Kampanya hedefleri](../KAMPANYA.md) ve [teknik plan](../superpowers/plans/2026-12-13-kampanya-temposu.md).

## Başlatma

Depo kökünde Godot 4.5.1 .NET ve .NET 8 ile önce `dotnet build game/Victoria.csproj` çalıştır. Godot komutu PATH üzerinde değilse yerel yürütülebilir dosyanın tam yolunu kullan. Her satır ayrı bir oyun açar.

```powershell
godot --path game
godot --path game -- --pace-trial
```

İlk satırda 1× hızda hafta 1 saniye, ikinci satırda 6 saniye sürer. İki koşuda da 2× ile başla. Kesintisiz 10 haftayı kontrol için yaklaşık 5, deneme için 30 saniyede görmelisin. Ardından hız serbest. Otomatik testler bu süreleri sanal karelerle sınar. Gerçek kare hızını ve pencere odağını ayrıca kontrol et.

## Uygulama

1. Altı oyuncuya P01–P06 kodlarını ver. İlk üç kişi kontrol, son üç kişi deneme profiliyle aynı başlangıcı oynar. Herkes 520. haftada veya daha önce oyun bittiğinde durur.
2. İkinci tur için farklı ve zorluk açısından karşılaştırılabilir bir hasat başlangıcı hazır olduğunda grupların hız profillerini değiştir. Senaryo ve tohumu kayıttan doğrula. Her turda aynı kayıt kimliğini yalnızca aynı oyuncunun aynı kampanyasına ait oturumlar için kullan.
3. Gözlemci her hız değişiminde yeni satır açar. Otomatik veri toplama yoktur. Ad veya iletişim bilgisi alma. Formu yerel `reports/tempo/` altında UTF-8 CSV olarak tut. İlk karar süresini yalnızca bir kez, kayıt başlangıcına göre yaz.
4. Kritik seçimde oyuncudan diğer uygulanabilir yolu, maliyeti ve kimin etkilendiğini anlatmasını iste. Tekrarlanan aynı izinler rutin iştir. Bir kararın sonuçlarını incelerken geçen zamanı aktif duraklama olarak say.

## Boş oturum formu

```csv
oyuncu_kodu,kayıt_kodu,oturum_kodu,senaryo,tohum,profil_saniye,hız,başlangıç_haftası,bitiş_haftası,akış_dk,aktif_duraklama_dk,mola_dk,yükleme_dk,tekrar_dk,ilk_karar_dk,en_uzun_boş_bekleme_dk,anlamlı_seçim,rutin_iş,bitiş_nedeni
```

Bitiş nedenleri için hız değişimi, oturum sonu, 520 hafta, azil veya terk yaz. Eksik gözlemi boş bırak. Süreleri dakika cinsinden ondalık noktayla kaydet.

| Hafta | Karar | İkinci yol | Kim kazandı ve kim kaybetti? | Sonucun görüldüğü hafta |
|---|---|---|---|---|
| | | | | |

## Değerlendirme

Aktif süre = akış + aktif duraklama. Mola, pencere arka plandayken geçen zaman ve yükleme hariç tutulur. Tekrar oynanan gerçek dakikalar aktif sürenin içinde bir kez sayılır. Örneğin 26 dakika akış, 20 dakika karar, 8 dakika mola ve 1 dakika yükleme toplam 55 dakika, aktif 46 dakika eder.

Her kayıt için satırları birleştir. Aynı oyuncunun iki profilini yan yana karşılaştır. Profillerin süre medyanlarını, ilk karara kadar süreyi, en uzun boş beklemeyi, seçim ve rutin sayılarını raporla. Azil ve terkleri tamamlananlardan ayrı göster.

| Profil | Başlayan | Tamamlayan | Azil | Terk | Medyan aktif dk | Medyan seçim | Medyan rutin |
|---|---|---|---|---|---|---|---|
| 1 sn | | | | | | | |
| 6 sn | | | | | | | |

İlk hedef 10 yılda 40–55 aktif dakika ve 10–20 önemli seçim fırsatı. Süre bekleme yüzünden uzuyorsa profili kabul etme. Rutinler baskınsa izinleri ve satış emirlerini sadeleştir. İki profilde de seçim azsa iaşe senaryosunu ekleyip tekrarla. Bu kısa denemeden tam kampanya süresi çıkarma.
