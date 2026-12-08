# Strategy path balance report

Target (report only): every path should reach at least 50% survival to 1700, and no path should score more than 2× another. No economy, dismissal threshold, event content or balance parameters were tuned to meet this target.

Measured on 2026-12-08, Release CLI, full İzmir scenario, historical event mode, seeds 1–20, 100 years (5,200 weeks) per seed. All 80 runs executed successfully through the installed .NET host on this machine; the previously documented Smart App Control block did not occur. Godot fallback was unnecessary. Each path passed all existing CLI price, population, treasury and completion diagnostics.

Final treasury, reputation, population and score are medians over all 20 terminal states. Dismissal year is the median among dismissed seeds only; N/A means no dismissals (survivors are not treated as dismissed in 1700). Score is the engine's unchanged final score. Top earning good is the most frequent per-seed winner by cumulative gross market receipts: legal sold quantity × legal price plus black-market quantity × free price, summed weekly. It includes warehouse releases and imports and measures receipts, not net profit or treasury tax income. The final column is the median of each seed's winning good's receipts; it is not necessarily the receipts of the modal good in every seed.

## Grain

Prioritizes harvest and food-chain permits, seasonal warehouse releases, a warehouse public work when absent and affordable, lower tithe, procurement support and bread ceilings responsive to peasant satisfaction. Accepts Celali arrivals. Maintains strict prohibited-export enforcement.

| Reach 1700 | Median dismissal year | Treasury (akçe) | Reputation | Population | Score | Top earning good | Median winning receipts (akçe) |
|---|---|---:|---:|---:|---:|---|---:|
| 20/20 (100%) | N/A (0 dismissed) | 20,197.5 | 100 | 2,885 | 32,375.5 | flour (14/20; bread 6/20) | 58,169,401.68 |

## Trade

Prioritizes permits for producers supplying external-market export goods, keeps customs at 3% (protected treaty rates remain unchanged), supports consulate/trade goals and commissions a port if absent and affordable. Releases harvest stocks seasonally and keeps prohibited-export enforcement strict.

| Reach 1700 | Median dismissal year | Treasury (akçe) | Reputation | Population | Score | Top earning good | Median winning receipts (akçe) |
|---|---|---:|---:|---:|---:|---|---:|
| 20/20 (100%) | N/A (0 dismissed) | 1,228,178 | 100 | 2,162.5 | 30,282 | flour (19/20; bread 1/20) | 51,032,862.42 |

## Craft

Prioritizes craft workshops and their agricultural suppliers, lowers guild dues to 1%, maintains strict guild-permit enforcement, selects the market-hub goal and commissions a bedesten if absent and affordable. Permits remain subject to available workers; this does not create private workshops directly.

| Reach 1700 | Median dismissal year | Treasury (akçe) | Reputation | Population | Score | Top earning good | Median winning receipts (akçe) |
|---|---|---:|---:|---:|---:|---|---:|
| 20/20 (100%) | N/A (0 dismissed) | 1,240,511 | 100 | 2,163 | 30,086 | flour (18/20; bread 2/20) | 51,010,282.41 |

## Smuggler

Uses lax prohibited-export enforcement, retaining the existing smuggling/bribe income and inspection risk. Otherwise favors export producers and low customs like trade. No inspection, reputation or provisioning rule is bypassed.

| Reach 1700 | Median dismissal year | Treasury (akçe) | Reputation | Population | Score | Top earning good | Median winning receipts (akçe) |
|---|---|---:|---:|---:|---:|---|---:|
| 20/20 (100%) | N/A (0 dismissed) | 1,505,695 | 89 | 2,162.5 | 29,290.5 | flour (18/20; bread 2/20) | 50,921,931.09 |

## Assessment and reproduction

The survival target is met by every path. The largest median score divided by the smallest is 32,375.5 / 29,290.5 = 1.1053, below 2. All individual observed scores also fall within a 2× envelope. This is a 20-seed diagnostic, not a guarantee over all seeds. Flour dominates earnings even under craft and trade; the named paths describe command priorities, not a guarantee that their favored sector becomes the largest business. Grain has much less treasury headroom; smuggler trades reputation for higher treasury. These differences are reported without balance changes.

Per-seed evidence is retained in [balance-paths/grain.csv](balance-paths/grain.csv), [trade.csv](balance-paths/trade.csv), [craft.csv](balance-paths/craft.csv), and [smuggler.csv](balance-paths/smuggler.csv). Local annual CSVs remain under the ignored `reports/paths/<policy>/` directories. Elapsed times were grain 47.20s, trade 43.05s, craft 44.01s and smuggler 43.74s (concurrent independent runs).

From the repository root, using the repository-local SDK on this machine:

```powershell
.tools/dotnet/dotnet.exe build Victoria.sln -c Release --no-restore
foreach ($policy in @('grain', 'trade', 'craft', 'smuggler')) {
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --city izmir_1600 --scenario full --years 100 --seeds 20 --seed 1 --policy $policy --event-mode historical --output "reports/paths/$policy"
}
```

On a machine with the SDK on PATH, substitute `dotnet` for `.tools/dotnet/dotnet.exe`.
