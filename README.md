# İzmir 1600

A single-city economic simulation set in the Ottoman Aegean, 1600–1700. As city administrator, you guide the economy through taxes, narh (official price ceilings), customs, warehouses and building permits. Merchants and vakıf (endowment) owners establish private businesses. Currency is akçe (Ottoman silver coin).

The pure C# engine is independent of Godot. Content loads from JSON; all randomness uses one saved seed. The simulation advances weekly and starts paused.

## Getting started

Requirements: .NET SDK 8 and Godot 4.5.1 **.NET** edition.

```powershell
dotnet build Victoria.sln --configuration Release
dotnet test Victoria.sln --configuration Release
dotnet build game/Victoria.csproj
```

Open `game/project.godot` in Godot and run the scene with F6/F5. Distributions need a `data/` directory beside the executable. The standard Godot edition cannot run C# projects.

The game offers 1×, 2× and 4× speed, Space to pause, F5 to save and F9 to load. Saves use Godot's application-specific user directory. Click a city slot for building or public investment details; market rows show the selected good. Hover over price ceiling buttons in Decisions to see estimated price and estate effects. Crises pause time; resume after choosing an option.

## Headless execution

```powershell
dotnet run --project src/Sim.Cli -- run --city izmir_1600 --years 1
dotnet run --project src/Sim.Cli -- run --years 10 --scenario m1 --output reports/m1
dotnet run --project src/Sim.Cli -- balance --years 100 --seeds 20 --scenario m1 --output reports/balance-m1
dotnet run --project src/Sim.Cli -- balance --years 100 --seeds 20 --output reports/balance-full
dotnet run --project src/Sim.Cli -- run --years 1 --save saves/city.json
dotnet run --project src/Sim.Cli -- run --years 1 --load saves/city.json
```

`run` streams prices and population to `prices.csv` and `pops.csv`. Every command writes `balance.csv`. Decimal separators are periods. `--seed` selects the first seed; `--seeds` sets the batch size. Invalid options return 2, unsuccessful balance batches return 1 and successful batches return 0.

`m1` uses the six approved food goods and core economic systems. `full` enables seasonal storage, foreign trade, politics, investment and events. The CLI defaults to `baseline` for `run`: first crisis option and permit approval. `balance` defaults to `caretaker`: rejects investments exceeding workforce capacity, manages seasonal warehouse releases, strictly enforces prohibited exports, limits migration while peasant satisfaction is at least 45, rejects debasement and selects three optional goals. Policies use player commands and record decisions in the command log. Override with `--policy`. Interactive decisions belong to the player.

Balance checks require free prices within 25–175% of base, population at least 25% of its initial value, absolute treasury below one trillion akçe and completion of the requested horizon. Dismissal is a failed run and remains visible. `annual-<seed>.csv` records population, stocks, reputation, provisioning and need fulfillment. Failed states are saved in the report directory.

## Laws, trade and tenure

Eleven markets use land, sea or intermediary routes. Indirect cargo arrives after a delay; intermediaries add markups. Foreign prices follow a seeded weekly ±1% walk and 1.5% annual trend, with provisional export price pressure of up to 0.1% per week from the previous settled shipment. The Dutch route opens in 1612; Venice closes during 1645–1669. The supplied M3 Istanbul/Venice opening prices are used.

The twelve laws in `data/rules/ottoman/` are fixed. Decisions select lax, normal or strict enforcement; ahidname (commercial treaty) rates remain fixed. These rules govern smuggling, inspections, provisioning quotas and endowment credit. Warehouses provide custody: harvest lots remain the producer's property until sale, without compulsory advance purchase by the treasury.

Reputation below 10 causes immediate dismissal; below 30 at a three-year review also ends tenure. Normal mode offers a return to the last review; Iron mode makes dismissal final. Select up to three optional goals. In 1700, the game shows a score based on population, wealth, trade, reputation, goals and net reserves, a city narrative and annual charts, then offers free play.

## Structure

| Directory | Contents |
|---|---|
| `src/Sim` | Definitions, weekly engine, commands and saves |
| `src/Sim.Cli` | CSV reporting and multi-seed balance runner |
| `src/Sim.Tests` | xUnit formula and integration tests |
| `game` | Turkish Godot interface and fixed city view |
| `data` | 71 goods, 54 buildings, 11 markets, 12 laws, 6 goals and 9 events (8 historical/crisis events and 1 consulate application) |

Design: [SPEC.md](SPEC.md). Numerical assumptions and open questions: [docs/DESIGN_NOTES.md](docs/DESIGN_NOTES.md). GitHub Actions runs tests and balance reports on each push. Final art and audio are a separate design stage; the current city view uses placeholders.

Recorded verification: [docs/VERIFICATION.md](docs/VERIFICATION.md). Current policy measurements: [docs/BALANCE_PATHS.md](docs/BALANCE_PATHS.md).
