# Vali karakteri ve din

Bu belge Codex ve arayüz tarafı için yazıldı. Kod: `src/Sim/Politics/Governor.cs`, `src/Sim/Politics/Religion.cs`.
Testler: `src/Sim.Tests/GovernorTests.cs`, `src/Sim.Tests/ReligionTests.cs`.
Tarihsel çerçeve Osmanlı uygulamasından alındı. Bütün sayılar oyun dengesi varsayımıdır.

## Oyuncu akışı

Vali yalnız yeni oyunda ve ilk 4 hafta içinde (`Governor.SetupWeeks`) oluşturulur. Onaydan sonra kilitlenir.
Komut: `governor`. `Target` işlemdir, `Choice` kimliktir.

| Target | Choice | Anlamı |
|---|---|---|
| `name` | metin (1–40) | Valinin adı |
| `background` | köken kimliği | Tek köken, zorunlu |
| `faith` | din seçeneği kimliği | Seçilmezse `sunni` |
| `add` / `remove` | özellik veya kusur kimliği | 3 puan bütçe, en çok 1 kusur |
| `confirm` | boş | Kilitler, etkileri başlatır |

Arayüz her seçenek için `s.Governor.Blocker(s, action, id)` çağırmalı. `null` dönerse seçilebilir, metin dönerse o metin gösterilir.
Katalog: `Governor.Backgrounds`, `Governor.Traits`, `Governor.Flaws`, `Governor.Earned`, `Religion.Choices`. Her kayıtta `Title` ve `Summary` hazır.
Kalan puan: `s.Governor.PointsLeft`. Şehrin kabulü: `s.Governor.Acceptance(s)` (0–1).

## Kökenler (0 puan)

| Kimlik | Etki |
|---|---|
| enderun | Başlangıç itibarı +10, yeniçeri +3 |
| tuccar_ailesi | Tüccar +5, ulema −2, ticaret ×1.03 |
| medrese | Ulema +6, köylü +2 |
| sipahi | Hasat ×1.03, köylü +3, tüccar −2 |
| levent | Korsan savunması ×1.15, Frenk konsolosları +2 |

## Özellikler

| Kimlik | Puan | Etki |
|---|---|---|
| comert | 1 | Bütün zümreler +2 |
| dindar | 1 | Ulema +5, Frenk −2 |
| halk_adami | 1 | Köylü +4, loncalar +2 |
| gozupek | 1 | Korsan savunması ×1.2, yeniçeri +3 |
| tuccar_dostu | 1 | Ticaret ×1.04, loncalar −2 |
| diplomat | 2 | Bütün ortaklarla duruş +5 |
| hesapli | 2 | Valinin siyasi harcamaları ×0.85 |
| isbilir | 2 | Gündem odakları %15 kısa |

## Kusurlar (−1 puan, en çok 1)

| Kimlik | Etki |
|---|---|
| huysuz | Bütün zümreler −2 |
| savurgan | Siyasi harcamalar ×1.15 |
| kuskucu | Duruş −5 |
| rusvetci | Tüccar +3, her yıl itibar −2 |

## Oyunda kazanılan sıfatlar

| Kimlik | Koşul | Etki |
|---|---|---|
| sozunun_eri | Göreve başlarken verilen söz tutuldu | Bütün zümreler +1 |
| savas_gazisi | Girit Savaşı donanma bedeli en az 5 kez ödendi | Yeniçeri +4, itibar +3 |
| arabulucu | En az 5 lonca–tüccar uzlaşması | Loncalar +2, tüccar +2 |

## Din

Üç katman var.

1. **Ülke kabulü** (`Religion.Countries`, şehir `Jurisdiction` ile seçilir). Osmanlı tablosu:
   - Sünni İslam: devlet dini. Makam açık, cizye yok.
   - Ortodoks, Ermeni Gregoryen, Yahudi: zimmî. Korunur, cizye öder, valilik yok.
   - Katolik (Frenk): müstemin. Ahidnameyle korunan yabancı, makam yok.
   - Kızılbaş (Alevî): sapkın. Ancak gizlenerek makam tutulur.
   Zimmî dinler `data/millets.json` içindeki `pays_cizye` ile birebir aynıdır. Test bunu denetler. Gayrimüslim ahalinin fazladan vergisi (cizye) zaten `TaxSystem` içinde yıllık alınıyor.
2. **Şehir kabulü**: nüfusun (pop büyüklüğüyle) valinin diniyle aynı olan payı. Mühtedinin doğduğu cemaat yarım sayılır. %50 altı köylü −2, %75 ve üstü köylü +2. İzmir 1600: %62 Müslüman, %38 Rum.
3. **Valinin dini** (`faith`):

| Kimlik | Etki |
|---|---|
| sunni | Ulema +2 |
| muhtedi_rum | Ulema −2, Venedik yolu ×1.03. Rum payı ≥%20 ise tüccar +2 ve Rum cizyesi ×1.10 |
| muhtedi_ermeni | Ulema −2, İran ve Çin yolları ×1.03. Ermeni payı ≥%20 ise tüccar +2 ve Ermeni cizyesi ×1.10 |
| muhtedi_yahudi | Ulema −2, tüccar +3. Yahudi payı ≥%20 ise tüccar +2 ve Yahudi cizyesi ×1.10 |
| alevi | Yeniçeri +4, köylü +2, ulema −1. Her yıl %5 ihtimalle ortaya çıkar: itibar −15, ulema kalıcı −10 |

Zimmî veya Katolik din seçilirse komut reddedilir ve ülkenin kuralını açıklayan metin döner. Tarihte zimmî vali olamazdı, ama devşirme ve mühtedi kökenli valiler yaygındı. Bu yüzden gayrimüslim köken mühtedi seçeneğiyle oynanır.

## Yaş, ölüm ve halef

- Başlangıç yaşı kökene bağlı: enderun 35, tüccar ailesi 32, medrese 40, sipahi 30, levent 33. Her yıl 1 artar.
- Yıllık ölüm ihtimali: 40 yaşında %1, her yıl ×e^0.085 (50'de %2.3, 60'ta %5.5, 70'te %12.8). Bir yüzyılda ortalama 5 vali gelir.
- Ölüm: itibar −5, bütün özellik ve kazanılmış sıfatlar gider, `governor:` çarpanları silinir, `Line` listesine "Ad (doğum–ölüm)" yazılır. Makam 4 hafta açık kalır.
- Halef aynı komutlarla kurulur, önce `heir`:

| Target | Choice | Anlamı |
|---|---|---|
| `heir` | `ogul` | Ölen vali en az 38 yaşındaysa. Yaş = baba − 25 (en az 18), 2 puan bütçe, itibar +3 |
| `heir` | `atama` | İstanbul ataması. 40 yaşında, 3 puan |

- 4 hafta içinde onaylanmazsa İstanbul rastgele bir köken ve 1 puanlık bir özellikle atama yapar.
- "Sözünün eri" yalnız ilk valiye verilir. "Savaş gazisi" valinin kendi döneminde ödediği bedelleri sayar.
- Rastgelelik: valinin kendi `Fate` sayı akışı. İlk onayda `s.Random` durumundan tohumlanır ama ondan sayı çekmez.
- Arayüz alanları: `Age`, `Generation`, `Succession` (`pending` iken halef ekranı açılmalı), `SetupUntil`, `Line`, `BudgetNow`.

## Özelliğe bağlı olay seçenekleri

Girit Savaşı olaylarında (`WarYears`) bazı seçenekler yalnız belli köken veya özelliği olan valiye açılır. `WarOption.Requires` listesindekilerden biri yeterlidir.
Arayüz `s.War.Options(s)` ile yalnız açık seçenekleri göstermeli. Kapalı seçenek seçilirse `Blocker` hangi özelliğin gerektiğini söyler. Yanıtsız kalan olay hiçbir zaman özel seçeneği almaz.

| Olay | Seçenek | Gerekli | Etki |
|---|---|---|---|
| levy (donanma bedeli) | negotiate | diplomat | Bedelin yarısı, itibar +1, ödenmiş sayılır |
| levy | crew | levent | Bedelsiz, itibar +2, yeniçeri +2, korsan savunması ×0.9 (1 yıl) |
| levy | elders | halk_adami | Bedelsiz, itibar +1, köylü −2, loncalar −1 (salmaktan hafif) |
| ragusa | toll | tuccar_ailesi veya tuccar_dostu | +200 akçe gelir, ticaret ×1.02, Frenk +1, ulema −1 |
| french | terms | diplomat | Marsilya yolu ×1.05, Frenk +1, Amsterdam cezası yok |
| dardanelles | fetva | dindar veya medrese | İtibar +3, ulema +2, köylü −1, hasat ×0.98 |
| dardanelles | convoy | gozupek veya levent | 150 akçe, itibar +5, köylü −2, hasat ×0.98 |

Gelir (eksi bedel) hesaplı veya savurgan özelliğiyle ölçeklenmez. Rapor botu açık bir karakter seçeneği varsa ve hazinesi yetiyorsa onu seçer.

## Etkilerin tek yolları

- Zümre görüşü: `EstateSystem` hedefindeki `s.Governor.Opinion(s, id)` terimi.
- Çarpanlar: her hafta yenilenen `governor:<özellik>:<i>` ve `governor:faith:<i>` modifier kayıtları.
- Diplomatik duruş: `Diplomacy.Standing` içindeki `Governor.Stance`.
- Fiyat: `Governor.Price(cost)`. Kâhya, ajan, diplomatik onarım, Girit Savaşı bedeli ve gündem odağında kullanılır.
- Gündem süresi: `Governor.AgendaWeeks(weeks)`.
- Cizye: `TaxSystem` yıllık cizyede `s.Governor.CizyeFactor(s, millet)` ile çarpar. Mühtedi değilse 1.
- Rastgelelik: yalnız gizli Kızılbaş vali yılda bir `s.Random` çeker. Diğer bütün oyunlarda sayı akışı değişmez.

## Kayıt uyumluluğu

Eski kayıtlarda `Governor.Enabled = false` gelir. Hiçbir etki çalışmaz. `PoliticalLayer.Disable` valiyi sıfırlar ve `governor:` çarpanlarını siler.

## Arayüz için notlar

- Karakter oluşturma ekranı (Figma "Character creation", sol kimlik, sağ özellikler) bu kataloğa bağlanabilir. Din seçimi kimlik bölümüne girer.
- Rapor botu: liman dalı `tuccar_ailesi` + `muhtedi_rum` + diplomat + tüccar dostu; iaşe `sipahi` + halk adamı + hesaplı; lonca `medrese` + halk adamı + işbilir; diğerleri `enderun` + cömert + hesaplı. Liman dışı botlar Sünni.

## Ortak dosya notu

`SimState`, `CommandHandler`, `TaxSystem` içine birer satır eklendi (vali alanı, `governor` komutu, cizye çarpanı). INT sahibi birleştirirken bunları görmeli.
