# Kampanya temposu · İlk 10 yıl için uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Amaç** — 1600–1610 arasında aynı ekonomik koşullarda iki farklı akış hızını deneyip hangi kararların oyuncunun zamanına değdiğini belirlemek.

**Mimari** — Haftalık simülasyon sırasını koru. Geçen gerçek zamanı Godot tarafında tüket, ekonomi ve kararları haftalar üzerinden çalıştır. Zamanlayıcıyı saf C# ile test et ve oyuncu süresini ekonomi kaydının dışında ölç.

**Teknoloji** — .NET 8, C# 12, Godot 4.5.1 .NET, xUnit, JSON ve CSV.

**Tasarım** — [Kampanya hedefi](../../KAMPANYA.md) ve [mevcut simülasyon kuralları](../../../SPEC.md). Bu plan yalnızca ilk ölçüm ve 10 yıllık prototip içindir. 250 yıllık içerik ayrı teslimatlara bölünmüştür.

## Değişmez kurallar

- Çekirdek Godot'a bağımlı olamaz. Ekonomi haftalık, mevsim 13 hafta, yıl 52 hafta. 1×, 2×, 4× ve duraklatma korunur.
- Aynı başlangıç verisi, tohum ve aynı haftalarda verilen komutlar aynı sonucu üretir. Duvar saati, test profili ve oyuncu ölçümleri `SimState` içine yazılmaz.
- İzmir'in 1600–1700 kaydı ve mevcut tarihsel sınırlar korunur. Bu test için `city.json` değiştirilmez. 10 yıl sadece ölçüm penceresidir.
- Komutlar depo kökünden çalışır. Dosya yolları depo köküne göredir. Yalnız göreve ait dosyaları veya değişiklik bloklarını seç. Mevcut görsel çalışmayı topluca hazırlama alanına alma.

## En önemli beş hata olasılığı

| Girdi veya durum | Beklenti | Denetim |
|---|---|---|
| Bir haftanın ortasında hız değişikliği | Biriken ilerleme korunur | 1 |
| Kriz, pencere odağını kaybetme veya duraklama | Kapalı sürede hafta eklenmez | 1, 2 |
| Farklı bir kayıt yükleme veya son değerlendirmeye dönme | Önceki kaydın kısmi haftası taşınmaz | 1, 2 |
| Aynı komut dizisi farklı hızlarda oynanır | 520. haftada simülasyon durumu aynıdır | 3 |
| Otomatik retler, boşta bekleme ve erken görevden alınma | Oyun süresi ile karar sayısı yapay olarak yükselmez | 4 |

## Dosya sorumlulukları

| Dosya | İş |
|---|---|
| `src/Sim/Core/WeekClock.cs` | Yeni, bağımsız zaman dönüştürücü. Simülasyonu kendisi çalıştırmaz. |
| `src/Sim.Tests/WeekClockTests.cs` | Yeni, sınır ve hız testleri. |
| `game/Scripts/Main.cs` | Mevcut `_Process`, `Load` ve `Act` noktalarında deneme profilini kullanır. |
| `src/Sim.Tests/CampaignPaceTests.cs` | Yeni, test projesinin mevcut CLI referansıyla 520 hafta karşılaştırması. |
| `docs/tempo/oyuncu-testi.md` | Yeni, anonim oturum formu ve kabul sonuçları. |
| `reports/tempo/` | Yerel koşu çıktıları. Sürüm kontrolüne eklenmez. |

## Başlangıç doğrulaması

13 Aralık 2026 tarihinde çalışma klasöründe `0f1fb51` ve o sırada diskte bulunan arayüz değişiklikleriyle ölçüldü. İlk çözüm düzeyi komut sonuç üretmeden 1 ile kapandı. Test projesi doğrudan tek MSBuild işçisiyle çalıştırıldığında **210 geçti, 0 başarısız, 1 atlandı**. Godot derlemesi temiz, kısa test başarılı. CLI, `caretaker` ve tohum 1 ile 520 haftayı tamamladı. Bu sonuçlar aşağıdaki önerilerin henüz uygulandığı anlamına gelmez.

```powershell
dotnet test src/Sim.Tests/Sim.Tests.csproj -c Release -m:1
dotnet build game/Victoria.csproj
.\Izmir-1600.cmd --smoke-test
dotnet run -c Release --project src/Sim.Cli -- run --scenario full --years 10 --seed 1 --policy caretaker --output reports/tempo/base --save reports/tempo/base.json
```

[Bilinen BH1-04 hatası](../../BUGHUNT1.md) nedeniyle yüklenen oturumdaki birikimli CLI katma değer hesapları eksiktir. Bu raporu tempo veya ekonomi karşılaştırmasının tek kanıtı olarak kullanma.

## 1 · Haftalık saati bağımsız doğrula

**Girdi** — Gerçek kare süresi, seçilen hız, ilerleme izni. **Çıktı** — `WeekClock.Step(double seconds, int speed, bool running)` tek karede en fazla bir hafta için `true` döndürür. `Reset()` kısmi süreyi siler.

- [ ] `src/Sim.Tests/WeekClockTests.cs` içine sınır testlerini ekle.

```csharp
using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class WeekClockTests
{
    [Theory]
    [InlineData(1, 6)]
    [InlineData(2, 3)]
    [InlineData(4, 1.5)]
    public void ExactWeek(int speed, double seconds)
    {
        var clock = new WeekClock(6);
        Assert.False(clock.Step(seconds / 2, speed, true));
        Assert.True(clock.Step(seconds / 2, speed, true));
        Assert.False(clock.Step(0, speed, true));
    }

    [Fact]
    public void PauseKeepsProgressAndLoadClearsIt()
    {
        var clock = new WeekClock(6);
        Assert.False(clock.Step(2, 1, true));
        Assert.False(clock.Step(90, 4, false));
        Assert.True(clock.Step(1, 4, true));
        Assert.False(clock.Step(5, 1, true));
        clock.Reset();
        Assert.False(clock.Step(1, 1, true));
    }

    [Fact]
    public void LargeFrameDoesNotSkipAnInterveningDecision()
    {
        var clock = new WeekClock(6);
        Assert.True(clock.Step(3, 4, true));
        Assert.False(clock.Step(5, 4, false));
        Assert.True(clock.Step(0, 4, true));
        Assert.False(clock.Step(0, 4, true));
    }
}
```

- [ ] `dotnet test src/Sim.Tests -c Release -m:1 --filter FullyQualifiedName~WeekClockTests` çalıştır. İlk çalıştırmada sınıf henüz bulunmamalı.
- [ ] `src/Sim/Core/WeekClock.cs` oluştur. Bu prototipte yalnız 1 veya 6 saniye profili dışarıdan seçilebilir.

```csharp
namespace Sim.Core;

public sealed class WeekClock
{
    private readonly double period;
    private double elapsed;

    public WeekClock(double secondsPerWeek)
    {
        if (secondsPerWeek is not (1 or 6))
            throw new ArgumentOutOfRangeException(nameof(secondsPerWeek));
        period = secondsPerWeek;
    }

    public bool Step(double seconds, int speed, bool running)
    {
        if (!running) return false;
        if (speed is not (1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        elapsed += seconds * speed;
        if (elapsed < period) return false;
        elapsed -= period;
        return true;
    }

    public void Reset() => elapsed = 0;
}
```

- [ ] Aynı filtreyle beş testin geçtiğini doğrula. Değişikliği iki dosyayla sınırla ve `Add a testable weekly game clock` başlığıyla kaydet.

## 2 · Süre profilini gerçek oyunda dene

**Dosya** — `game/Scripts/Main.cs`. **Arayüz** — Önceki adımın `WeekClock` sınıfını kullan. Varsayılan profil 1 saniyedir. Deneme yalnız `--pace-trial` ile açılır.

- [ ] Kontrol grubunda oyunu 2× başlat. Olay çıkmadığı sürece 10 hafta yaklaşık 5 saniye sürer. Değişiklik öncesi aynı süreyi deneme bayrağıyla da görmelisin.
- [ ] `private double accumulator;` alanını değiştir. `_Ready` içinde `Build()` öncesi profili seç.

```csharp
private WeekClock clock = new(1);
```

```csharp
if (OS.GetCmdlineUserArgs().Contains("--pace-trial")) clock = new WeekClock(6);
```

- [ ] `_Process` içindeki önizleme ve kısa test dallarını koru. Normal akışta eski biriktirici bloğunun yerine aşağıdakini koy.

```csharp
bool running = GetWindow().HasFocus() && !state.Paused && !state.GameOver
    && state.PendingEvent is null;
if (clock.Step(delta, speed, running) && runner.Advance(state)) Refresh();
```

- [ ] Başarılı `Load()` sonrasında ve `Act(PlayerCommand c)` içindeki başarılı `CommandHandler.Execute(state,c)` çağrısından sonra ilgili satırı ekle. Başarısız yükleme saati silmemeli.

```csharp
// Load
clock.Reset();
```
```csharp
// Act
if (c.Type == "restore_review") clock.Reset();
```

- [ ] `dotnet build game/Victoria.csproj` ve `.\Izmir-1600.cmd --smoke-test` çalıştır. Ardından `godot --path game -- --pace-trial` ile 2× hızda 10 kesintisiz haftayı 30 ± 1 saniye içinde gözle. Godot .NET yürütülebilir dosyasını kullan.
- [ ] Odağı 30 saniye kaybettir, sonra kriz kartı açıkken 30 saniye bekle. İki durumda da hafta sabit kalmalı. Yarım hafta ilerlemişken eski kayıt yükle, devam edince tam hafta beklenmeli. Yalnız bu değişiklik bloklarını `Add an opt-in campaign pacing trial` başlığıyla kaydet.

## 3 · Hızın ekonomik sonucu değiştirmediğini kanıtla

- [ ] `src/Sim.Tests/CampaignPaceTests.cs` oluştur. Aşağıdaki deney gerçek zaman beklemeden çeyrek saniyelik kareler verir. Otomatik yönetici her hafta aynı sırayla karar alır.

```csharp
using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Xunit;

namespace Sim.Tests;

public class CampaignPaceTests
{
    [Fact]
    public void TenYearsAgreeAcrossSpeeds()
    {
        var control = Run(1, 1);
        Assert.Equal(control, Run(6, 1));
        Assert.Equal(control, Run(6, 2));
        Assert.Equal(control, Run(6, 4));
    }

    private static string Run(int period, int speed)
    {
        var s = SimState.Create(SimulationTests.Data(), 1);
        var policy = new HeadlessPolicy("caretaker");
        policy.Initialize(s);
        var runner = new TickRunner();
        var clock = new WeekClock(period);
        int frames = 0;
        while (frames < 13000 && s.Week < 520 && !s.GameOver)
        {
            frames++;
            if (!clock.Step(0.25, speed, true)) continue;
            policy.BeforeWeek(s);
            s.Paused = false;
            Assert.True(runner.Advance(s));
        }
        Assert.Equal(520, s.Week);
        Assert.Equal(520 * 4 * period / speed, frames);
        return JsonSerializer.Serialize(s, Definitions.Json);
    }
}
```

- [ ] Testin hatayı yakaladığını görmek için geçici olarak `new WeekClock(1)` kullan. `dotnet test src/Sim.Tests -c Release -m:1 --filter FullyQualifiedName~CampaignPaceTests` çalıştır. İlk deneme profilinde 12.480 yerine 2.080 kare ölçülmeli ve test başarısız olmalı.
- [ ] Parametreyi tekrar `period` yap. Aynı komutu tekrarla. 6 saniyelik profilde sırasıyla 12.480, 6.240, 3.120 kare ve tamamen aynı kayıt içeriği beklenir. Fark çıkarsa ilk ayrışan haftaya dön, ekonomi kurallarını hızla telafi etme.
- [ ] Başlangıç doğrulamasını tekrar çalıştır. Yeni testler dahil tüm etkin testler geçerse yalnız test dosyasını `Verify ten years of economic results across game speeds` başlığıyla kaydet.

## 4 · Oyuncunun zamanını ve kararını ölç

- [ ] `docs/tempo/oyuncu-testi.md` içinde bu başlıklarla boş bir oturum tablosu hazırla. Kişisel bilgi toplama. Doldurulmuş formlar yerel `reports/tempo/` klasöründe kalır.

```text
oyuncu_kodu,kayıt_kodu,oturum_kodu,senaryo,tohum,profil_saniye,hız,başlangıç_haftası,bitiş_haftası,akış_dk,aktif_duraklama_dk,mola_dk,yükleme_dk,tekrar_dk,ilk_karar_dk,en_uzun_boş_bekleme_dk,anlamlı_seçim,rutin_iş,bitiş_nedeni
```

- [ ] Zaman aralıklarını çakıştırma. Aktif dakika = akış + oyuncunun okuyup karar verdiği duraklama. Akışa arka plan ve yükleme dahil edilmez. Tekrar edilen bölümde harcanan gerçek süreyi bir kez say, tekrar sütunu bunun alt kümesidir. 26 dakika akış, 20 dakika karar, 8 dakika mola, 1 dakika yükleme için aktif sonuç 46, toplam 55 dakikadır.
- [ ] Temel koşunun izin dağılımını PowerShell ile doğrula.

```powershell
$s = (Get-Content -Raw -Encoding UTF8 reports/tempo/base.json | ConvertFrom-Json).state
$s.command_log | Where-Object { $_.command.type -eq 'permit' } |
    Group-Object -Property { $_.command.choice } | Select-Object Count, Name
```

- [ ] Mevcut veriyle 1.883 ret ve 2 onay beklenir. Bunlar otomatik komutlar. İnsan testinde her büyük karar için uygulanabilir ikinci yolu ve izlenebilir sonucunu yaz. Aynı koşullarla geri gelen izinleri rutin iş say.
- [ ] Altı kişiyi iki gruba ayır. İlk senaryoda üç kişi kontrolü, üç kişi denemeyi oynar. İkinci eşdeğer senaryoda profilleri değiştir. İki grup da 2× ile başlar, sonra hız serbesttir. Hız değişince yeni satır aç. İlk anlamlı kararın zamanını kayıt başlangıcından ölç.
- [ ] 12 denemenin sürelerini, kesintileri ve terkleri ayrı göster. Deneme grubunda 10 yıl için medyan 40–55 dakika ve 10–20 anlamlı seçim fırsatı hedefle. Bekleyerek süreyi dolduran profili ele. Her iki profil de boş kalıyorsa önce iaşe senaryosunu ekle ve aynı deneyi tekrarla. Bu örneklem tam kampanya süresini kanıtlamaz.
- [ ] Boş formu ve değerlendirme yöntemini `Document the ten-year playtest protocol` başlığıyla kaydet. Sonuçlar elde edildiğinde anonim toplu değerlendirmeyi ayrı kaydet.

## İlerleyen aşamalar için test sırası

Aşağıdaki işler ilk tempo denemesinin kapsamı dışında. Her satırın ön koşulunu karşılamadan o özelliği varsayılan oyuna açma.

| Sıra | Kod alanı | Geçiş koşulu |
|---|---|---|
| 1 · Kayıt ve rapor | `src/Sim/Save/SaveGame.cs`, `src/Sim/Data/Definitions.cs`, `src/Sim.Cli/Program.cs` | Mevcut v5 kayıt ve değerlendirme noktasını veri değişmeden örnekle. Tanınan eski sürüm ve veri özetleri açık geçişle açılır. Bilinmeyen veri reddedilir. BH1-04 için 60 yıl ile kaydedilip yüklenen 30 + 30 yılın toplamları eşit olmalı. |
| 2 · Iaşe ve borç | `data/rules/ottoman/istanbul_iase.json`, `src/Sim/Trade/TradeSystem.cs`, `src/Sim/Economy/StorageSystems.cs` | Sevkiyatın çıkış, yoldaki yük, kayıp ve varış miktarlarını uzlaştır. Varıştan önce kayıt yükle. İstanbul stoklarına, tahsilata ve kefilin yükümlülüğüne çift kayıt düşmemeli. |
| 3 · Kurumlar | `CommandHandler`, `InvestmentSystem`, üretim ve hasat sistemleri | Aynı şehir, tarih, bilgi, yetki ve sermaye koşullarında tahmin, emir ve gerçekleşme aynı uygunluk kararını vermeli. Bir şartı değiştirip gerekçeyi doğrula. |
| 4 · Fiyatlar | `TradeSystem.cs`, `Pricing.cs` | Tek başına yıllık %1,5 bileşik artış 250 yılda yaklaşık 41,4 kat eder. Yerel hedef sınırları tabanın 0,25–1,75 katı. Ortak fiyat birimini ve taşıma maliyetlerini doğrula. Sürekli risksiz kazanç oluşmadığını farklı dönemlerde sınamadan kampanyayı uzatma. |
| 5 · Takvim | `src/Sim.Cli/Program.cs`, `GovernanceSystem.FinishPeriod`, olay verisi | 100 yıl sınırını senaryoya bağla. CSV'ye `end_year` ve `reached_end` ekle, eski `reached_1700` alanını geçişte koru. 5.200 ve 13.000 haftayı, son değerlendirmeyi, azli ve serbest devamı ayrı sına. Dokuz mevcut olayın tarihleri 1700'ü aşmıyor. Sonraki her dönemde yeni karar örnekleri gerekli. |
| 6 · Sürekli doğrulama | `.github/workflows/verify.yml`, denge raporları | Mevcut dört politika × 20 tohumu koru. Beklenen azilleri rapor satırlarıyla doğrula. Çıkış kodu 1'i tek başına başarı kabul etme. Eksik tohum, hesap ihlali, beklenmedik bitiş veya bozuk rapor denetimi durdurur. 1850 için ayrı eşik ölç. |

Tam sürüm kararı için [oynanış testi ve karar kurallarına](../../KAMPANYA.md#oynanış-testi-ve-karar-kuralları) dön. 1700 ve 1825 kesitlerini, ardından en az 20 bağımsız tamamlanmış kaydı değerlendir. Erken terk ve azilleri ayrı say.
