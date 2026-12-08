# T3: why the four paths converge

Measured 2026-12-08 on `analysis/balance-t3`, full Izmir scenario, historical events, 1600–1700. No fixes were applied. Changes to executable source are optional, read-only diagnostics in `src/Sim.Cli`.

The principal causes are **gross receipts favoring the existing food chain; a very small fixed remittance with reliable reputation recovery; investment proposals blocked by occupation-specific labor; and a score with zero treasury weight**. There is no population cap at 2163. These conclusions describe this simulation, not measured historical prices or population.

## Evidence and reproduction

Read together with [BALANCE_PATHS.md](BALANCE_PATHS.md) and its four per-seed CSVs. Traced and control batches each ran seeds **1–20 for all four policies**, 5200 weeks per seed. Seed **6** supplies the detailed matched examples below; it was selected because flour leads on every path for that seed. Cross-seed claims use all 80 runs, not that example alone.

From the repository root in PowerShell:

```powershell
.tools/dotnet/dotnet.exe build Victoria.sln -c Release --no-restore
foreach ($p in @('grain','trade','craft','smuggler')) {
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --city izmir_1600 --scenario full --years 100 --seeds 20 --seed 1 --policy $p --event-mode historical --trace true --output "reports/t3/$p"
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --city izmir_1600 --scenario full --years 100 --seeds 20 --seed 1 --policy $p --event-mode historical --output "reports/t3-control/$p"
}
foreach ($p in @('grain','trade','craft','smuggler')) {
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --years 100 --seeds 1 --seed 6 --policy $p --event-mode historical --save "reports/t3-control/$p/seed6.json" --output "reports/t3-save/$p"
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --years 100 --seeds 1 --seed 6 --policy $p --event-mode historical --trace true --save "reports/t3-final/$p/seed6.json" --output "reports/t3-final/$p"
}
.tools/dotnet/dotnet.exe test Victoria.sln --no-restore
```

The actual batch invocations omitted `--city` and `--scenario`, whose defaults are exactly those shown. Independent batches ran concurrently. The final seed-6 runs additionally verify the completed instrumentation, including permit counters. All numbers use invariant decimal points.

Retained evidence, so the findings do not depend on ignored `reports/` files:

- [goods.csv](t3-evidence/goods.csv): all 71 goods × four policies, means over 20 complete seeds; price/base ratios, gross receipts, household/production/export/warehouse orders and supply. Zero rows are retained.
- [buildings.csv](t3-evidence/buildings.csv): cumulative revenue, input cost and operating profit by building type for every seed/path. Profit is **after paid wages and procurement, before guild tax**, capital spending and depreciation; it is not owner cash or treasury income. Harvest receipts include producer-owned warehouse lots.
- [recipes.csv](t3-evidence/recipes.csv): every production method, base-price processing spread and base-wage labor cost at full employment, before tax, shortages, seasonality and unsold output. This is a static comparison, not a counterfactual run.
- [fiscal.csv](t3-evidence/fiscal.csv), [decades.csv](t3-evidence/decades.csv), [events.csv](t3-evidence/events.csv): per-seed fiscal extrema and burdens, decade medians and individual event observations.
- The four `*-goods-6.csv`, `*-buildings-6.csv`, `*-states-6.csv` and `*-permits-6.csv` files retain the detailed seed-6 examples. [score-6.csv](t3-evidence/score-6.csv) retains score components.
- [byte-checks.csv](t3-evidence/byte-checks.csv): SHA-256 equality for **84/84 files** (four balance summaries and 80 annual CSVs). [final-byte-checks.csv](t3-evidence/final-byte-checks.csv): **12/12** additional equalities for final seed-6 balance, annual and save files. Identical saves include RNG, commands, pending events and final state.

The trace never executes a command, invokes RNG or changes state. It observes policy passes and completed weeks. `Program.cs:70` integrates it beside the unchanged earnings calculation; `AnalysisTrace.cs` implements it. Fiscal observations are after each whole tick. Event deltas cover the policy pass resolving that event, including any coincident commands; integer treasury deltas can differ from the nominal effect by one because `AddTreasury` carries fractional money (`src/Sim/Core/SimState.cs:107`). They exclude indirect future economic damage. Summed tax is gross assessed/collected tax recorded in `TaxIncome`, not net public income after payroll/enforcement; these policies create no tax farms.

## 1. Flour dominates receipts, not necessarily profit

### The measured ranking

Flour is the **modal** winner on all four paths, not the winner in every run: grain 14/20, trade 19/20, craft 18/20, smuggler 18/20; bread wins the other 11 runs. The original metric sums `LegalSold * Price + BlackMarket * FreePrice` weekly (`src/Sim.Cli/Program.cs:90`). This counts imports and warehouse sales and does not subtract inputs or wages. A bushel's value can appear in wheat receipts, flour receipts and bread receipts successively. It cannot establish the most profitable good or production chain.

Seed 6, cumulative receipts in millions of akce; prices and quantities are arithmetic weekly means over 5200 weeks:

| Path | Flour receipts | Flour price / base 8 | Household flour orders/week | Bakery flour orders/week | Export flour orders/week | Bread receipts |
|---|---:|---:|---:|---:|---:|---:|
| Grain | 58.081 | 11.242 / 1.4053× | 874.95 | 694.11 | 3.74 | 52.069 |
| Trade | 50.936 | 9.663 / 1.2078× | 631.79 | 694.11 | 6.13 | 44.595 |
| Craft | 51.029 | 9.658 / 1.2072× | 634.16 | 694.11 | 5.95 | 44.582 |
| Smuggler | 50.910 | 9.658 / 1.2072× | 630.95 | 694.11 | 6.14 | 44.704 |

For trade seed 6, flour demand is 47.43% household, 52.11% production and 0.46% exports; warehouse buy orders are zero. These are **orders**, not necessarily delivered quantities. Wheat has no household demand; bread has no intermediate demand. Flour has both. `goods.json:29` places flour in the same staple substitution group as bread and barley; `ConsumptionSystem.cs:14` places population-sized orders irrespective of income or cash, and `Consumption.cs:17` distributes them by availability/price. Even an unemployed, wealth-1 cohort keeps ordering staple food. Wealth ≥50 reserves half its basket for preferred bread (`Consumption.cs:15`), which explains some bread winners rather than an unconditional flour monopoly.

Other active goods demonstrate that flour is not simply the highest-priced or most scarce good:

| Trade seed 6 good | Receipts, million akce | Mean price | Price/base | Household orders/week | Production orders/week | Export orders/week |
|---|---:|---:|---:|---:|---:|---:|
| Wheat | 34.500 | 6.881 | 1.1469× | 0 | 1145.92 | 26.08 |
| Barley | 15.821 | 4.719 | 1.1798× | 810.30 | 0 | 13.26 |
| Flour | 50.936 | 9.663 | 1.2078× | 631.79 | 694.11 | 6.13 |
| Bread | 44.595 | 13.243 | 1.3243× | 1071.99 | 0 | 0 |
| Fish | 22.598 | 15.174 | 1.2645× | 377.13 | 0 | 10.45 |
| Olive oil | 13.853 | 26.035 | 1.7356× | 248.83 | 0 | 23.61 |

Prices follow the symmetric 0.25–1.75× base clamp and ±10% weekly smoothing (`src/Sim/Economy/Pricing.cs:9`, `:12`); grain additionally caps bread (`HeadlessPolicy.cs:55`; ceiling effects in `MarketSystems.cs:15`). Flour has no special price multiplier. Its high **volume**, inherited capacity and two demand sources matter more than its moderate markup. Olive oil sits almost at the upper price bound but sells far less volume.

### Margins and chains

The initial city has 30 wheat-farm, 16 barley-farm, 5 oil-press, 6 mill, 12 bakery and 20 fishing levels (`data/cities/izmir_1600/city.json:119`). A mill transforms 200 wheat into 180 flour with four workers; a bakery transforms 90 flour into 100 bread with five workers (`data/production_methods.json:33`, `:47`; `data/buildings.json:98`, `:124`). Most craft recipes instead process single-digit or tens of units with a similar five-worker establishment. At base prices/wages, mill operating surplus is 144/week and bakery 154, versus cotton spinner −109, weaver −118, tannery −100, cobbler −98, soapworks −121 and raisin dryer −116. Full comparisons, including inactive and joint-output recipes, are in `recipes.csv`; unbuilt producers have **no observed margin**, rather than a fabricated zero-profit observation. Imports likewise have no domestic producer margin; gross goods receipts do not reveal importer profit after external purchase, freight and customs.

The wheat→flour→bread chain at base prices illustrates the scale: five wheat-farm levels plus one mill plus two bakeries turn 200 wheat into 180 flour into 200 bread. Final bread value is 2000; total base labor is 1200 + 96 + 252 = 1548, leaving 452 before tax/losses. Summing intermediate gross sales would instead report 1200 + 1440 + 2000 = 4640. A cotton→yarn→cloth chain using one spinner and 1.125 weaver levels turns 10 cotton into 7.875 cloth: 126 final value less 100 raw input and 267.75 labor gives −241.75. This is a recipe comparison, not a claim that those facilities exist in the runs.

Realized trade seed-6 operating results:

| Domestic producer | Revenue, million akce | Input cost, million akce | Post-wage operating profit, akce | Profit / revenue |
|---|---:|---:|---:|---:|
| Wheat farms | 34.315 | 0 | 949 | 0.0028% |
| Barley farms | 15.745 | 0 | −19605 | −0.1245% |
| Oil presses | 13.381 | 0 | 50909 | 0.3804% |
| Mills | 50.936 | 33.717 | 225632 | 0.4430% |
| Bakeries | 44.595 | 26.582 | 4304 | 0.0097% |
| Fishing | 22.598 | 0 | 16728 | 0.0740% |
| Public port | 0 | 0 | −7445680 | N/A |

For the wheat/mill/bakery portfolio, summed operating profits are grain 372606, trade 230885, craft 996072 and smuggler 709735 akce. These are sums of establishment profits, not a single vertically integrated final-loaf margin: some wheat/flour is sold outside that portfolio. Grain mill profit is 289687 on 58.081 million receipts; craft mill profit is 221435, while **craft bakery profit is 773606**, despite flour winning gross receipts. Wages adjust ±2% according to profit and are distributed across the profession (`MarketSystems.cs:78`, `:89`), absorbing much of the apparent surplus. Guild tax is subsequently cash-constrained and not subtracted from the stored `Profit` field (`TaxSystem.cs:16`).

Production requests full recipe inputs but only scales output once the **previous** sell/buy ratio is below 0.5 (`ProductionSystem.cs:28`; `Production.cs:5`). Settlement pays for the current fulfilled input fraction (`MarketSystems.cs:42`). Thus this is not strict physical input conservation: moderate input shortages can reduce payment without reducing output. This supports processing margins but is a general mechanic, not a flour-only bonus. It should be evaluated separately from the ranking definition.

**Main cause:** a pre-existing, large milling sector sells into household staples **and** bakery inputs, while the investment/labor mechanism prevents alternative chains emerging (§3). The ranking then rewards gross turnover. Neither foreign flour demand nor a uniquely high flour price explains the result.

### Candidate fixes — not applied

| Candidate | Expected effect | Period justification |
|---|---|---|
| Report gross receipts, value added and post-wage/post-tax profit separately; rank “earning” explicitly by the intended one. | Removes intermediate-sale double counting from assessments; may make bakeries or other sectors lead without changing play. | Distinguish a miller's processing return from the value of the grain entrusted or sold through the mill; retain akce-denominated establishment accounts. |
| Separate household flour used for home baking from food eaten directly, with a modest household fuel/processing requirement and a calibrated bread preference. | Reduces effortless direct competition between raw flour and finished bread while preserving home preparation. | Grain, flour and baked bread were distinct stages of provisioning; narh regulated food prices and distribution. [Narh study](https://www.jstage.jst.go.jp/article/jorient1962/45/2/45_2_75/_article/-char/en). |
| Add funded household purchasing/credit limits and link milling output to delivered grain, testing a 1.0 rather than 0.5 input sufficiency threshold. | Stops unfunded staple orders and partially unpaid input recipes sustaining excessive turnover; requires retuning to avoid starvation. | Represent household means, merchant credit and grain actually milled, rather than unlimited purchasing power or missing physical grain. |
| Recalibrate craft throughput, labor and input/output values together, and make investment forecasts account for actual sales, shortages and wages. | Gives textiles, soap and dried-fruit chains viable alternatives to the inherited food establishments. | Izmir's hinterland agriculture and transit silk trade support several plausible sectors, not a permanently food-only town. [UNESCO](https://whc.unesco.org/en/tentativelists/6471/). |

## 2. Why nobody is dismissed

The dismissal rules do execute: immediate below 10, and every 156 weeks below 30 (`GovernanceSystem.cs:40`). All **80/80** runs survive; none misses a remittance or an annual provisioning quota. The lowest observed smuggler weekly closing reputation is **30**, including at a review (seed 13); equality is legal. Inspections run before annual tax/provisioning recovery and governance, so an intra-tick inspection value need not equal the value tested for removal (`TickRunner.cs:13`, `:23`, `:27`). This is not a disabled dismissal check or an automatic checkpoint retry.

All-seed medians at each decade, shown as **treasury akce / reputation**. Initial state is 250000 / 60 for all paths (`city.json:6`; `SimState.cs:58`). These are marginal medians, not one representative seed's trajectory.

| Year | Grain | Trade | Craft | Smuggler |
|---|---:|---:|---:|---:|
| 1610 | 498824 / 100 | 652459 / 100 | 638001 / 100 | 685172 / 79.5 |
| 1620 | 330716.5 / 100 | 736054 / 100 | 717481 / 100 | 810422.5 / 88.5 |
| 1630 | 164379.5 / 100 | 806586.5 / 100 | 783850.5 / 100 | 908043 / 89.5 |
| 1640 | 21808 / 100 | 862488.5 / 100 | 848220 / 100 | 993208 / 94.5 |
| 1650 | 20752.5 / 100 | 917936.5 / 100 | 907335.5 / 100 | 1072949.5 / 92 |
| 1660 | 20290.5 / 100 | 961467 / 100 | 951678.5 / 100 | 1154845 / 89.5 |
| 1670 | 20227 / 100 | 1005109.5 / 100 | 995147.5 / 100 | 1231101.5 / 92.5 |
| 1680 | 19967 / 100 | 1052782.5 / 100 | 1043883 / 100 | 1310171 / 93.5 |
| 1690 | 19721 / 100 | 1095527 / 100 | 1128196.5 / 100 | 1388583 / 94 |
| 1700 | 20197.5 / 100 | 1228178 / 100 | 1240511 / 100 | 1505695 / 89 |

| All-seed diagnostic | Grain | Trade | Craft | Smuggler |
|---|---:|---:|---:|---:|
| Median annual gross tax, akce | 61522.94 | 82355.83 | 83284.62 | 83004.34 |
| Fixed remittance / that income | 0.8127% | 0.6071% | 0.6004% | 0.6024% |
| Minimum weekly closing treasury | −555 | 256062 | 255859 | 256220 |
| Minimum weekly closing reputation | 60 | 60 | 60 | 30 |
| Minimum review-tick reputation | 78 | 81 | 81 | 30 |
| Missed remittances / failed quota-years | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| Minimum estate satisfaction | 42 | 30 | 30 | 30 |

Annual remittance is **500**, fixed in nominal akce, only 50000 over a century; the starting treasury alone equals 500 remittances. Tax is not all surplus: seed-6 port wages alone total 6.469 million under grain and 7.446 million under each other path. Nevertheless the annual obligation is tiny compared with gross flow. Grain's brief negative weekly balances do not coincide with unpaid year-end remittances. A lack of money mostly rations public wage payments (`MarketSystems.cs:73`), rather than creating automatic public wage debt or a direct reputation penalty. Initial state-owned warehouse stock generates early treasury sales; later harvest custody keeps proceeds with producers (`StorageSystems.cs:51`, `:143`; `city.json:188`). This is another reason to distinguish initial buffers from recurring net income.

Reputation pressures and recovery:

- Payment adds **2/year** (`TaxSystem.cs:49`); meeting the iaşe (provisioning) quota adds **4/year** (`RuleSystem.cs:35`): 600 potential points over a century, clipped at 100. Quotas have dispatch priority, expected-fill compensation and a 0.1% shipping reserve (`TradeSystem.cs:65`, `:87`). All 8000 path/seed/year observations meet them. This removes both the −15 missed-remittance and −8 failed-quota penalties.
- A successful inspection subtracts 12, reduces accumulated inspection risk to one quarter, and leaves no escalating conviction count (`RuleSystem.cs:20`). Lax prohibited exports add 0.004 hazard/week versus strict enforcement costing 40/week (`data/rules/ottoman/memnu_meta.json:17`). Two ordinary compliant years can repair a 12-point loss, before events/goals. Smuggling also saves **208000** enforcement akce over 5200 weeks and adds bribes; that saving alone explains a substantial part of its fiscal advantage.
- Every resolved option 0 adds **1 reputation**, even plague, war or earthquake relief (`EventEngine.cs:109`). Goals add their own rewards (`GovernanceSystem.cs:33`). Crisis damage therefore does not necessarily cause political damage.
- Estate targets start at 60 plus rule/event opinions and ±8 condition weights, converging by up to 2/week (`EstateSystem.cs:13`). Governance only penalizes estates **below** their individual revolt threshold, 2 points per quarter (`GovernanceSystem.cs:37`). The observed low satisfactions do not produce a sustained removal spiral. Grain peasant opinion benefits from accepting refugees; other policies reopen acceptance when peasant satisfaction drops below 45 (`HeadlessPolicy.cs:41`).

Seed-6 crisis ledger is identical in event counts across paths: five Celali arrivals offered, nine bad harvests, fifteen corsair threats, eleven plagues, and one each consulate, debasement, Murad ban, Cretan war and earthquake. Grain accepts all five arrivals (1500 people); the others accept two (600). Net event population changes are +994 versus +220; this includes 506 versus 380 people lost through plague and earthquake cohort rounding. Nominal relief costs are harvest 500, corsairs 400, plague 500, earthquake 2000, Cretan war 600; preserving old coinage costs 1500. Total observed direct event-policy treasury change is −24559 grain and −22162 for each other path, only about **0.40% / 0.27%** of their century gross tax. The 1688 earthquake actually removes nine building levels and 100 grain-path people versus 73 on the other paths; its nominal 2000-akce charge is 4% of one remittance-century, not a prolonged reconstruction bill. Bad harvest modifiers and trade closures cause additional indirect losses; these direct totals do not pretend to measure them.

**A timing defect further weakens harvest pressure.** Bad harvest only triggers in summer (`data/events/bad_harvest.json:5`), defined as weeks 26–38 (`SimState.cs:17`). Its chosen effect lasts 13 weeks at ×0.75 harvest. Wheat and barley harvest at week **25**, oil at **40** (`data/buildings.json:25`, `:53`, `:81`; harvest application in `StorageSystems.cs:36`). Seed-6 resolutions occur at week-of-year 28, 32 or 36, after the grain harvest; the modifier expires by week 49, long before next year's week 25. Thus those nine “bad harvests” never reduce wheat/barley harvest output at all, though they can reduce the oil harvest at 40. This is supported by the event-week ledger and calendar code, not an assumption that the event name guarantees grain damage. Plague relief removes 1% per cohort; the earthquake removes 3% and 10% of building levels, while corsair relief buys a 1.3× defense modifier for 26 weeks (`data/events/plague.json`, `izmir_earthquake.json`, `corsairs.json`).

**Main cause:** the policies reliably earn inexpensive recurring legitimacy while most crises cost small lump sums, estates remain manageable and inspections are repairable. Weekly insolvency alone is not a dismissal condition. The smuggler result is close to the boundary in one seed, so 100% survival here is not proof that dismissal is impossible.

### Candidate fixes — not applied

| Candidate | Expected effect | Period justification |
|---|---|---|
| Reassess remittance against a trailing taxable-revenue estimate, with explicit wartime avarız (extraordinary cash levy)/nüzul (grain requisition) demands and negotiated relief after disasters. | Makes fiscal growth carry obligations and creates meaningful year-end shortfall risk; a fixed 500 no longer becomes negligible. | Seventeenth-century avarız/nüzul became regular cash/in-kind burdens; calibrate Izmir separately rather than copying provincial figures. [Demirci](https://www.belleten.gov.tr/eng/full-text/3488/eng). |
| Make unpaid public payroll accumulate arrears, with estate complaints and review consequences after persistent nonpayment. | Stops reduced payroll expenditure automatically stabilizing a near-empty treasury without equivalent political cost. | Garrison and port-service obligations should require payment or negotiation under the spec's Ottoman administration model; avoid modern unemployment insurance or payroll institutions. |
| Track repeated adverse inspection findings; require restitution, stricter enforcement or a probation period before reputation recovery. | Makes recurrent prohibited-export toleration capable of causing removal even when ordinary quotas are met. | Use imperial inspection, prohibited-goods enforcement and kadı (judge) accountability already specified in SPEC §§16–17, not a modern corruption agency. |
| Replace automatic +1 for every first crisis option with outcome-based recovery; carry relief/rebuilding costs over several years and connect sustained scarcity to complaints. | Makes good crisis handling depend on delivered recovery and prevents disasters mechanically restoring legitimacy. | Relief, grain provision and rebuilding after the 1688 destruction fit Izmir; the period event warrants continuing disruption rather than only a cheap one-off payment. [Izmir history study](https://levantineheritage.com/pdf/Levantine%20Heritage_in_Izmir-Onur_Inal_2006.pdf). |
| Schedule grain harvest damage before the affected harvest, or attach it to the next crop-specific harvest instead of a 13-week summer timer. | Makes drought/locust events actually reduce grain reserves and threaten provisioning, rather than mostly touching oil. | Crop-specific seasonal damage and subsequent granary relief fit the agrarian calendar; keep wheat and olive harvest seasons distinct. |

## 3. The population medians are near-equal, not a cap

The exact medians are **trade 2162.5, craft 2163, smuggler 2162.5**. Seeds 6 and 18 straddle those medians: 2157/2168, 2158/2168 and 2157/2168. All 20 trade terminal populations range from 1615 to 2572; grain's median is 2885. This alone refutes a hard 2163 cap. [Per-seed source](balance-paths/trade.csv).

They are not identical economic states. For seed 6:

| Measure at 1700 / cumulative as indicated | Grain | Trade | Craft | Smuggler |
|---|---:|---:|---:|---:|
| Population | 2919 | 2157 | 2158 | 2157 |
| Treasury | 20429 | 995730 | 1197466 | 1513787 |
| Cumulative trade units | 301451.81 | 326326.09 | 320830.17 | 367189.58 |
| Flour receipts, million akce | 58.081 | 50.936 | 51.029 | 50.910 |
| Permit decisions / approvals | 6495 / 0 | 6495 / 0 | 6495 / 0 | 6495 / 0 |
| New public works | 0 | 0 | 0 | 0 |

All four finish seed 6 with exactly the same building **levels**: wheat 27, barley 15, oil 5, mill 5, bakery 10, fishing 18, port 1. Occupancy can still differ: final fishing occupancy is 0.9333 under grain versus 0.9667 under trade; bakery occupancy is 0.2 for both. The seed-6 state snapshots record realized employment; do not infer it from total city population alone. Across all 80 traces, only the original seven building types ever record activity—no textile, soap, bedesten or new export chain appears.

The mechanisms explaining the similarity:

1. **Policy priority sorts proposals; it cannot request a different proposal.** Each investor submits just its highest forecast profit/cost application (`InvestmentSystem.cs:35`, `:44`). Forecast ignores worker availability, actual wages, shortages, seasonal selling and market sell-through. `HeadlessPolicy.cs:44` merely reorders those applications. A craft path therefore cannot approve a workshop never proposed. In final trade seed-6 saves, all five pending applications are again bakeries, forecast 856.36 profit against 640 construction cost, despite being unstaffable.
2. **Workforce veto uses fully committed levels, not current occupancy.** `HeadlessPolicy.cs:99` subtracts all existing levels' profession requirements. Initially farmers have 510 workers against 510 committed, apprentices 72 against 72, masters 12 against 12 and porters 76 against 76. This prevents extra farms, mills, workshops and bedesten. Every observed seed-6 application is workforce-blocked: grain bakery 3375 / oil 3112 / mill 8; trade 2410 / 4081 / 4; craft and smuggler each 2415 / 4076 / 4. Sorting them differently changes nothing. The existing port also makes the trade public-work action a no-op (`HeadlessPolicy.cs:90`); the bedesten needs four additional hamal, blocked by that gate.
3. **No births, ordinary deaths, promotion or occupation switching.** Population changes only through the migration rules and events (`PopulationSystem.cs:15`; `EventEngine.cs:127`). Incoming Celali refugees have profession `irgat`; their workers do not become `ciftci`, apprentices or porters. On seed 6, trade/craft/smuggler retain two 258-person irgat cohorts at wealth 1 and negative net income; grain retains five. That is 774 of the 762-person grain/trade final difference, with the remaining −12 from other cohorts. Refugees enlarge consumer demand without staffing the bottleneck professions.
4. **Broad migration dead band.** Emigration needs satisfaction <30 for four weeks, immigration needs >75 **and** income >1.2× expense and positive worker count (`PopulationSystem.cs:15`, `:24`). Between 30 and 75, even positive incomes cause no population growth. Arrivals are only 0.0001× size/week; event losses and rounding easily outweigh this. Need fulfillment, not monetary shortfall directly, determines satisfaction (60 basic +25 daily +15 estate opinion). Treasury never enters it. Common household needs, starting occupations, warehouse rules, event sequence and refugees thus dominate the small tariff/guild changes.

Small-cohort rounding amplifies this lock. `EventEngine.cs:135` floors **each cohort** after percentage deaths; even a 1% plague kills one person from a small cohort. Seed 6's original master-craftsman cohorts of 18 and 12 end at **6 and 0** on every path. Their two remaining workers explain bakery occupancy 2/10 = 0.2; an empty cohort cannot receive wage-led migrants because immigration requires `Workers > 0`. This is a profession-specific labor collapse, not a total-population carrying capacity, and it also helps flour keep selling outside bakeries.

There is **no explicit hard or carrying-capacity population clamp** in that update. There is an emergent **soft stagnation** from food/employment/estate satisfaction, migration thresholds and fixed occupational capacity, plus discrete event losses. Wealth does have a separate 1–99 clamp (`PopulationUpdate.cs:10`), which compresses later income differences. Seed-6 trade employed producers mostly finish at wealth 99, while porters/refugees remain at 1. The economic policies still change fiscal flows, trade and operating profits; it is **structural diversification and demographic response** that largely collapse to the same path, not all state variables.

### Candidate fixes — not applied

| Candidate | Expected effect | Period justification |
|---|---|---|
| Rank only staffable investor alternatives, or retain a short proposal list and try the next viable project after rejection. | Breaks the repeated bakery/oil application loop; craft/trade priorities can select a different feasible chain. | Merchants and vakıfs (endowments) could compare establishments and seek permits; no need for central industrial planning or anonymous joint-stock firms. |
| Add gradual irgat→farmhand/apprentice/porter transitions and apprenticeship progression, with wages, training delays and guild restrictions. | Lets refugee labor relieve specific bottlenecks instead of permanently expanding only demand. | Celali displacement, seasonal work and craft apprenticeship fit the period; preserve lonca mediation rather than unrestricted instant job swapping. |
| Evaluate proposed staffing against expected occupied jobs and negotiated labor movement, while keeping vacancy and wage costs visible. | Allows expansion/replacement where nominal committed levels are underfilled; policies can create different establishment mixes. | Competing workshops recruiting labor and guild resistance fit Izmir better than a permanent reservation of every worker by existing buildings. |
| Add housing/food/job-sensitive in-migration and modest cohort vital dynamics; use a smooth wage/need response around the migration dead band. | Gives trade and craft success demographic consequences and makes any capacity limit observable and policy-sensitive. | A growing port attracting hinterland migrants and accommodation investment fits Izmir's seventeenth-century commercial expansion. [UNESCO](https://whc.unesco.org/en/tentativelists/6471/). Avoid treating historically uncertain rates as measured constants. |
| Carry fractional event mortality across cohorts/time and allow trained replacement of extinct small occupational cohorts. | Prevents repeated 1% shocks from mechanically eliminating masters and permanently blocking bakeries/workshops. | Preserve real epidemic losses while permitting apprenticeship and recruitment to restore trades; a craft community need not disappear forever when a small bookkeeping cohort rounds to zero. |

## 4. Treasury has exactly zero score weight

`src/Sim/Politics/GovernanceSystem.cs:51` computes:

```text
score = truncate_to_long(
    population
  + sum(cohort_size * cohort_wealth) / 10
  + cumulative_settled_trade_quantity / 100
  + reputation * 100
  + completed_goal_points)
```

Weights are **1/person, 0.1/person-wealth point, 0.01/traded quantity unit, 100/reputation point**, plus each goal's configured reward. Treasury, debt, business cash, owner cash, fiscal surplus and establishment capital have **weight 0**. “Wealth” is the bounded household index, not accumulated money. Trade counts cumulative physical units on imports and exports, not value, profitability or annual throughput (`TradeSystem.cs:131`, `:154`). Hence materially different public reserves can produce the same score directly; their only route into score is indirect effects on the listed variables.

Seed-6 score decomposition; component points before the final truncation:

| Path | Population | Wealth / 10 | Trade / 100 | Reputation ×100 | Goals | Final score |
|---|---:|---:|---:|---:|---:|---:|
| Grain | 2919 | 16256.1 | 3014.5181 | 10000 | 400 | 32589 |
| Trade | 2157 | 14709.9 | 3263.2609 | 10000 | 350 | 30480 |
| Craft | 2158 | 14719.8 | 3208.3017 | 10000 | 150 | 30236 |
| Smuggler | 2157 | 14709.9 | 3671.8958 | 10000 | 350 | 30888 |

The median trade/grain treasury ratio is **1228178 / 20197.5 = 60.8084×**, but score is **30282 / 32375.5 = 0.9353×**. Grain's population/refugee and household-wealth points outweigh trade's small additional trade score; hoarding treasury earns nothing. Seed-6 trade wealth contributes 48.26% and reputation 32.81% of its untruncated total, while goals contribute only 1.15%. A 12-point inspection loss is 1200 score points—equivalent to 1200 people or 120000 additional traded units—while saving a million treasury akce is zero points. Median score components cannot be recovered by adding separate component medians; the matched seed table avoids that mistake.

### Candidate fixes — not applied

| Candidate | Expected effect | Period justification |
|---|---|---|
| Add a modest diminishing-return score for net public reserve, e.g. a capped/log function of treasury minus debt measured in years of obligations. | Rewards fiscal resilience without allowing enormous hoards to swamp population or provision. | A well-provisioned treasury able to meet imperial demands is administratively meaningful; avoid modern GDP or sovereign credit ratings. |
| Score cumulative fulfilled remittances/provisioning and absence of arrears, with wartime service bonuses, instead of relying mostly on terminal reputation. | Distinguishes sustained service from cheap reputation recovery and makes fiscal management visible. | An Ottoman administrator's record of deliveries, payments and wartime provisioning fits the game's role and avarız/nüzul context. [Demirci](https://www.belleten.gov.tr/eng/full-text/3488/eng). |
| Measure a capped multi-year real trade value or locally retained trading/processing surplus instead of lifetime mixed quantity units. | Distinguishes valuable textile/silk commerce from repeatedly handling low-value bulk goods; reduces pure accumulation effects. | Izmir linked hinterland produce and transit silk with maritime markets; use deflated akce and merchant/customs records as abstractions. [UNESCO](https://whc.unesco.org/en/tentativelists/6471/). |
| Rebalance reputation versus welfare and verified local achievements: reduce the 100-point reputation coefficient, add delivered need fulfillment and completed han (inn)/bedesten (covered market)/repair projects. | Makes healthy households and a diversified functioning town matter beyond the saturated 1–99 wealth index; gives craft/grain distinct achievements. | Public provision, market buildings and vakıf (endowment) services suit seventeenth-century Izmir. This is a proposed design weighting, not a historical numerical score. |

## Verification and limits

Both 80-run batches completed with the existing diagnostics passing. Their 84 existing CSVs are byte-identical; the final seed-6 matched runs also have identical saves and outputs (12 checks). The final Release solution build reports **0 warnings, 0 errors**. An initial Release `dotnet test` run executed **100/100 passing** tests. Subsequent Release discovery encountered Windows Application Control blocking the rebuilt test assembly (`0x800711C7`); its exit code 0 and “no tests available” were **not** treated as a passing test run. A default Debug `dotnet test Victoria.sln --no-restore` discovered all 100 but failed to execute them because the same policy blocked `Sim.dll` (100 assembly-load failures). A final Release `--no-build --no-restore` retry remained blocked at discovery. Consequently a fresh passing test run against the final instrumentation could not be completed; no OS security setting or external file was changed to bypass that restriction.

The final trace adds permit counts and replaces an unused approximate wage diagnostic with the exact `Revenue − Costs − Profit` residual, labeled `labor_and_procurement`. That residual is not used to infer wages from the already-adjusted next-week wage. The retained all-seed building file deliberately uses only revenue, costs and actual stored profit, so the initial trace's unused wage estimate does not affect any finding.

No gameplay JSON or `src/Sim` file was edited. No branch switch, commit or push was performed. Candidate effects are directional hypotheses, not tested fixes. Historical references justify mechanisms and institutions, not numerical calibration. Twenty seeds in historical mode do not establish outcomes for arbitrary seeds, alternative event modes, baseline play or a human administrator. No full counterfactual balance tuning was attempted, as requested.
