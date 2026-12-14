# Mimari rehberi

- `src/Sim/Core/SimState.cs` oyun durumunu, `CommandHandler.cs` oyuncu komutlarını ve `TickRunner.cs` haftalık sırayı tanımlar. Yeni davranışların oyun arayüzü ile başsız koşuda aynı komut üzerinden çalışmasını sağla.
- `src/Sim/Economy` üretimi ve şehir pazarlarını, `Trade` sevkiyatları ve ticari senetleri, `Politics` zümreler ile mali yükümlülükleri içerir. Merkez tahsilatında yerel ödeme ile merkez geliri eşleşmelidir.
- `src/Sim/Save/SaveGame.cs` kayıt geçişlerini yönetir. Yeni alanlar için eski kayıt varsayılanlarını ve kayıt sonrası deterministik devamı sınamak gerekir. `data/` değişiklikleri içerik parmak izini etkileyebilir.
- `src/Sim.Cli` tekrarlanabilir kampanyalar ve raporlar üretir. [Bölgesel deneme](SEHIR_KARARLARI.md). `game/Scripts/Main.cs` Godot arayüzünün ortak girişidir.

## Doğrulama

.NET 8 ile kök dizinde `dotnet test src/Sim.Tests -c Release -m:1` çalıştır. Yeni çalışma ağacında ilk çalıştırma paket geri yüklemesi gerektirir. Bu bilgisayarda SDK PATH üzerinde yoksa `scripts/Test-Simulation.ps1` ana çalışma ağacındaki taşınabilir SDK'yı bulur. Hedefli örnek:

```powershell
.\scripts\Test-Simulation.ps1 -Filter 'FullyQualifiedName~RegionalRunTests'
```

Godot değişikliklerinde ayrıca `dotnet build game/Victoria.csproj` ve Godot .NET ile `--headless --path game -- --smoke-test` çalıştır. Ana çalışma ağacındaki yerel başlatıcı yeni ağaçlarda bulunmayabilir.
