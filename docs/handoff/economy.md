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

Sıradaki iş ECO-02. Maaş ve diğer kamu borçlarını düşerek serbest nakdi hesapla, otomatik kararları beş başlangıçla karşılaştır.
