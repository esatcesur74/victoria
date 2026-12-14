# Ekonomi devri

## ECO-01 tamamlandı

`src/Sim.Cli/AnalysisTrace.cs` ve `ReputationTrace.cs` haftalık kayıpları gözlüyor. `src/Sim.Tests/RegionalRunTests.cs` eşzamanlı yaptırımları denetliyor. Simülasyon kuralları değişmedi.

```powershell
dotnet run -c Release --project src/Sim.Cli -- balance --years 100 --scenario full --policy regional --seed 1 --seeds 5 --trace true --output reports/eco01
```

fa2482e tabanında 1, 3, 4, 5 tamamlandı. 2 numaralı koşu 3952. haftada azille kapandı. Rapor eklenmeden önceki ve sonraki balance.csv aynı. 1 ve 3 için aşağıdaki dört yılın her biri 100 itibarda başlayıp bitti.

| 2 numaralı koşu, yıl kapanışı | Başlangıç | Merkez | Köylü şikâyeti | Üç yıllık inceleme | Diğer net | Son |
|---|---:|---:|---:|---:|---:|---:|
| 1673 | 100 | −15 | −4 | 0 | +1 | 82 |
| 1674 | 82 | −15 | −4 | 0 | 0 | 63 |
| 1675 | 63 | −15 | −6 | −10 | 0 | 32 |
| 1676 | 32 | −15 | −8 | 0 | 0 | 9 |

`trace-reputation-2.csv` çeyrek kapanışlarını ve ara değişimleri içerir. Kesintiler nominaldir. Diğer net sütunu telafileri, sınırları ve ayrıştırılmamış etkileri kapsar. Son hafta kasada 2.364, ertelenen ödeme 8.241 ve maaş borcu 23.335 akçeydi. İaşe oranı 1,001. Hasat haftası gelen nakit bekleyen maaşlar ödenmeden harcanabiliyor.

## ECO-02 tamamlandı

`src/Sim.Cli/RegionalBudget.cs` ve `HeadlessPolicy.cs` sadece regional yöneticisinin kararlarını etkiler. Oyuncu komutları aynı kaldı. Maaş borcu, kamu yükümlülükleri, sıradaki taksit ve açık alımlar nakitten düşülür. En az 500 akçe kamu borcu veya aksayan merkez ödemesi varsa yönetici çeyrek başında öşrü %10'dan %12'ye çıkarabilir. Ekmek fiyatı tabanın %125'ini aşarsa, iltizam veya sınır sözü varsa artış yapılmaz.

| Koşu | İlk kapanış | Yeni kapanış | İlk kasa | Yeni kasa |
|---|---:|---:|---:|---:|
| 1 | 1700 | 1700 | 19.665 | 18.761 |
| 2 | 1676 | 1696 | 2.364 | 37.385 |
| 3 | 1700 | 1700 | 2.738 | 18.089 |
| 4 | 1700 | 1700 | 519.538 | 519.538 |
| 5 | 1700 | 1700 | 54.131 | 54.131 |

2ff432b ile beş koşunun dördü tamamlandı. 2 numarada maaş rezervi tek başına 1678'e, geçici öşürle beraber 1696'ya ulaştı. Azil bu kez üç yıllık itibar incelemesinde gerçekleşti. Ek kısmi ödeme deneyinde aynı yılda kasa eksi ertelenen borç −14.158 akçeden −14.166 akçeye indi, itibar bir puan geriledi. Otomatik kısmi ödeme tutulmadı. Farklı bitiş yıllarındaki kasalar doğrudan performans karşılaştırması değildir.

Açık riskler arasında uzun süreli nakit açığı ve oyuncu süresinin henüz ölçülmemiş olması var. Sırada özel depo ve ticaret tahsilatlarında kesirli akçe kontrolü var.
