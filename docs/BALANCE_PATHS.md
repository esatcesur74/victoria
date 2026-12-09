# Strategy path balance report

Current tuning round: see [Round 4](#round-4) below. Earlier sections are historical measurements. The acceptance band is 40-80% survival for every path and a best/worst median score ratio no greater than 1.5.

Period terms: akçe (Ottoman silver coin), avarız (extraordinary cash levy), nüzul (grain requisition), irgat (laborer), çiftçi (farmer), hamal (porter), kalfa/çırak (journeyman/apprentice), usta (master artisan).

Historical target (report only): every path should reach at least 50% survival to 1700, and no path should score more than 2× another. No economy, dismissal threshold, event content or balance parameters were tuned to meet this target.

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

## Balance fixes — package 1

Score = truncate(population + household wealth sum / 10 + settled trade quantity / 100 + reputation × 100 + goal points + 1200 × log10(1 + max(0, treasury − debt) / 10000)). Currency is akçe (Ottoman silver coin). The reserve term has diminishing returns (about 361 points at 10,000 and 2,405 at 1,000,000 net akçe); these are provisional design weights.

Balance output now writes accounts-{seed}.csv with gross_receipts, value_added (receipts minus purchased inputs), and profit_after_wages for each local producer good and building type. Multi-output inputs and operating profit are allocated in proportion to realized output receipts, falling back to recipe output value in zero-sale weeks. Imports and unowned warehouse sales are excluded from local production accounts. Profit includes procurement discounts and actual paid wages, before producer taxes. Public works with no outputs appear only as building costs. The summary top_value_added_good uses cumulative local value added. Grain damage persists through the next week-25 wheat/barley harvest, including both grains, and leaves other crops unchanged. Save version 3 migrates active old harvest modifiers.

Local test and CLI execution are blocked by Windows Application Control (0x800711C7). Compilation succeeds; test exit zero with no discovered tests is not a pass. The balance-paths CI matrix runs all four historical policies and uploads per-seed accounts and summaries for each commit. The table must be filled from CI; previous baseline figures above do not measure this package.

| Path | Survival % | Median score | Top value-added good | Final population median | Treasury median (akçe) |
|---|---|---|---|---|---|
| grain | CI pending | CI pending | CI pending | CI pending | CI pending |
| trade | CI pending | CI pending | CI pending | CI pending | CI pending |
| craft | CI pending | CI pending | CI pending | CI pending | CI pending |
| smuggler | CI pending | CI pending | CI pending | CI pending | CI pending |

Targets: 40–80% survival, score median ratio ≤1.5, distinct value-added winners and building mixes: unverified until CI reports are available.

## Balance fixes — package 2
Annual remittance is recalculated from the trailing year's assessed tax receipts (including farmed tax receipts): max(500, ceiling(55% × revenue)). In 1645–1669 and 1683–1699 avarız (extraordinary cash levy) adds 15% of revenue and nüzul (grain requisition) demands 0.1 grain units per person, using unencumbered state stocks then cash at wheat price. Unpaid demands carry forward. These are provisional simulation rates, not historical estimates.
Disasters open one 52-week negotiation: halve the next ordinary remittance or defer it one year, at 6 reputation cost. Arrears to public workers persist by occupation and are repaid before current wages; estate targets fall by up to 35, and reviews deduct up to 20 reputation. Findings cost 12 + 4 per prior finding, add restitution of 2000 × finding count plus 5% of last annual receipts, and impose three years of probation. Successful remittance, provisioning and goals restore reputation only after restitution, probation and payroll settlement. Choosing the first event option no longer grants reputation. Earthquake relief and rebuilding cost 25 + 0.02 × post-disaster population akçe weekly for five years, scaled by severity. All new coefficients are provisional.
Save version 4 adds fiscal ledgers with zero opening balances for older saves and a three-year probation for an existing inspection report. Managed policies request relief when reserves are low and pay restitution when affordable.
Compilation succeeded; local tests and balance remain blocked by 0x800711C7. CI table pending; no target result is inferred.
| Path | Survival % | Median score | Top value-added good | Final population median | Treasury median (akçe) |
|---|---|---|---|---|---|
| grain | CI pending | CI pending | CI pending | CI pending | CI pending |
| trade | CI pending | CI pending | CI pending | CI pending | CI pending |
| craft | CI pending | CI pending | CI pending | CI pending | CI pending |
| smuggler | CI pending | CI pending | CI pending | CI pending | CI pending |

## Balance fixes — package 3 (final combined measurement)

Investors retain four proposals per owner, ranked by expected return with ordinal tie breaking. Policies can reject unstaffable projects and select another proposal; slot and cash checks also apply to baseline play. Staffing projects the occupied jobs of existing and constructing buildings using the same occupation bottleneck as production, then requires enough remaining workers for at least half of the candidate's jobs. It does not reserve every nominal vacancy. Forecasts include actual observed wages (profession wage fallback), input shortages, annualized harvest output, sell-through and prospective legal export demand constrained by open routes, effective capacity, competing export goods, merchant cash and export restrictions. Prospective prices and export demand are solved together with 24 bounded bisection steps, allowing new supply to open a market below the current local price. Forecasting consumes no random draws and never mutates the live state.

Irgat (laborers) can train into çiftçi (farmers) or hamal (porters) in 13 weeks, or kalfa/çırak (journeymen/apprentices) in 26; kalfa can progress to usta (master artisans) in 104 weeks. A batch moves at most 2% of its source cohort (minimum one person, capped at one quarter and vacancies). Guild satisfaction must be at least 45, or 55 under strict permits, for craft training. Persistent training targets prevent switching from bypassing delays. Cohorts retain fractional demographic and signed migration changes. Weekly births are 0.00055 per person; deaths are 0.0005 plus 0.0003 × unmet basic-needs fraction. Migration responds continuously to satisfaction around 55 and household net income, at up to +0.0002 or −0.001 per week (farm migration friction still applies). Event deaths share the demographic remainder, eliminating the minimum-one-death-per-cohort artifact. All rates, gates and delays are provisional simulation assumptions.

Provisional craft calibration keeps physical conversion ratios: spinning and weaving batches are 4× larger; soap and fruit drying batches 3×. Base unit prices become cotton/wool yarn 16, cloth 25, aba 27, soap 18, raisins 18 and dried figs 20 akçe. Every changed data object is marked provisional. Full sales at base prices cover inputs and base wages in the covered chains; this is a viability condition, not proof of century-long path diversity.

Save version 5 migrates prior demographic/training fields through defaults, resets the old one-sided migration remainder and upgrades both main state and review checkpoints. It narrowly accepts the prior catalogue fingerprint into this exact recalibrated catalogue, clamps old prices to the new bounds, and still rejects unrelated content. The decisions panel exposes disaster negotiations, restitution, payroll arrears, deferred remittance, probation and rebuilding costs.

Final verification: 142/142 xUnit tests passed using the requested command. Earlier package checks encountered Windows Application Control 0x800711C7; the later runs loaded successfully without changing any system setting. Release solution and game builds succeeded with zero warnings/errors. Four historical-policy batches each completed all 20 seeds, stopping at dismissal. The CLI returns 1 because its existing completion diagnostic requires reaching the requested horizon. These are balance failures, not successful survival runs. No seed reached either late war or the earthquake; boundary and fiscal unit tests cover those rules, but century-scale interaction remains unobserved.

The following medians include all 20 terminal states, mostly early dismissals, not a common 1700 endpoint. Earlier package 1/2 tables remain unmeasured because execution was blocked at those package boundaries; this combined result must not be attributed to either earlier package in isolation.
| Path | Survival % | Median score | Top value-added good | Final population median | Treasury median (akçe) |
|---|---|---|---|---|---|
| grain | 0 | 18387.5 | wheat (20/20) | 2971 | 2242.5 |
| trade | 0 | 17232 | wheat (20/20) | 2418.5 | 59477 |
| craft | 0 | 16525 | wheat (20/20) | 2424.5 | 50231 |
| smuggler | 0 | 16455 | wheat (20/20) | 2271 | 256957.5 |

Targets: survival 40–80% is missed by all four paths (0/20 each). Best/worst median score = 18387.5 / 16455 = 1.1174, meeting ≤1.5. Every path's value-added winner is wheat (20/20); substantive building-mix separation is not achieved. Thus the diversity target is missed. This implementation needs a further calibration pass; the requested rules alone did not achieve the desired outcomes.

Evidence: per-seed summaries are in docs/balance-fixes/package3/{grain,trade,craft,smuggler}.csv; terminal median levels and occupied jobs are in building-mix.csv. Detailed accounts and annual files remain under ignored reports/package3/{policy}/. The CI matrix remains available once the changes can be pushed.

Repository delivery is blocked: the sandbox denies .git/index.lock creation and the elevated commit/push request was rejected. No package commit was created, no push succeeded, and CI has not run these changes. The working branch remains balance/fixes-v1. Main, merges and pull requests were not touched.

## Two-step tuning round

Measured on 2026-12-08 on branch balance/fixes-v1, starting at 74f385a. Hard cap: two parameter changes, each followed by all four historical policies, seeds 1–20, requested horizon 100 years. No dismissal threshold, policy behavior, random sampling or scoring formula changed. All coefficients below are provisional simulation assumptions for Ottoman Izmir around 1600, with monetary obligations in akçe; they are not estimates of historical fiscal rates.

### Baseline diagnosis

Retained package-3 terminal states and summaries provide all 80 baseline observations. A fresh grain baseline batch reproduced its summary byte for byte. The only direct dismissal triggers are reputation below 10 and reputation below 30 at a three-year review. Remittance shortfalls, arrears, findings and levies affect reputation and fiscal capacity rather than directly dismissing an administration. The following terminal medians identify the observed burdens, not isolated causal treatment effects.

| Path | Immediate / review dismissals | Dismissal weeks (range; median) | Median findings | Median consecutive missed remittances | Median payroll arrears (akçe) | Median deferred remittance (akçe) | Observed dominant burden |
|---|---:|---|---:|---:|---:|---:|---|
| grain | 5 / 15 | 780–884; 780 (1615) | 0 | 3 | 38955 | 111978 | Remittance shortfall plus payroll arrears; recovery blocked |
| trade | 9 / 11 | 1092–1248; 1092 (1621) | 0 | 7 | 0 | 305766 | Remittance shortfall and carried debt |
| craft | 12 / 8 | 936–1092; 1092 (1621) | 0 | 7 | 0 | 325437.5 | Remittance shortfall; some seeds also have payroll arrears |
| smuggler | 7 / 13 | 260–624; 442 (1608.5) | 3 | 0 | 0 | 0 | Escalating inspection penalties and blocked recovery |

War levies do not explain any baseline dismissal: all occur before 1645, the first war window. Inspection findings are zero for grain, trade and craft; missed remittances and arrears are zero for smuggler. Payroll arrears also depress estates, causing quarterly complaint penalties. Successful provisioning and remittance can restore reputation only after arrears, restitution and probation clear. Other event and estate effects remain active; terminal ledgers alone do not allocate every lost reputation point to a cause.

### Step 1

Ordinary remittance share 55% → 30%, retaining the 500 akçe floor. Inspection base penalty 12 → 6, repeat increment 4 → 2 with at most two increments, restitution 2000 × lifetime findings + 5% revenue → 1000 × min(3, findings) + 2.5% revenue, and probation 156 → 26 weeks. Restitution remains cumulative and recovery still requires settlement. War levies and payroll sanctions were unchanged in this step.

| Path | Survival % | Median score | Top value-added good | Median final population | Median treasury (akçe) |
|---|---:|---:|---|---:|---:|
| grain | 0 | 16435 | wheat (20/20) | 2891 | 2216 |
| trade | 0 | 18279.5 | wheat (20/20) | 2401 | 60252 |
| craft | 0 | 17473 | wheat (20/20) | 2406 | 29943 |
| smuggler | 0 | 18786 | wheat (20/20) | 2406.5 | 117116 |

All paths remain at 0% survival. Median dismissal weeks rise to 1092 / 2028 / 1690 / 1404 (grain / trade / craft / smuggler). Best/worst median score ratio is 18786 / 16435 = 1.1430. The survival target is missed. Detailed per-seed ledgers and summaries are retained under balance-tuning/step1/.

### Step 2

Ordinary remittance share 30% → 10%; war cash levy 15% → 5% of assessed annual receipts and grain demand 0.1 → 0.05 units per person. Inspection base penalty 6 → 4 and repeat increment 2 → 1 (still at most two increments); restitution and probation retain step-1 settings. Payroll review penalty changes from min(20, 5 + arrears/1000) to min(10, 2 + arrears/2000); estate grievance changes from min(35, 5 + arrears/500) to min(20, 2 + arrears/1000). Unpaid wages remain payable in full and still block recovery. These changes test remaining fiscal pressure and the long-run inspection loss/recovery imbalance.

| Path | Survival % | Median score | Top value-added good | Median final population | Median treasury (akçe) |
|---|---:|---:|---|---:|---:|
| grain | 0 | 16369 | wheat (20/20) | 2706.5 | 2128 |
| trade | 100 | 30027.5 | wheat (20/20) | 2351 | 294467.5 |
| craft | 40 | 20811 | wheat (20/20) | 2356.5 | 17856.5 |
| smuggler | 95 | 27513 | wheat (20/20) | 2352.5 | 348793.5 |

Final assessment: only craft meets the 40–80% survival band. Grain remains below it, while trade and smuggler exceed it. Best/worst median score = 30027.5 / 16369 = 1.8344, exceeding 1.5. The combined target is not met. Stop after two tuning steps as required; no further parameter change was made. Wheat remains the value-added winner in every seed, an observed lack of path separation rather than a new acceptance criterion for this round.

Final dismissal evidence: grain has 9 immediate and 11 review dismissals in weeks 1404–1820 (median 1716, year 1633), with median payroll arrears 82412.3 akçe, five consecutive missed remittances and deferred demand 26328.5 akçe. Craft has 7 immediate and 5 review dismissals in weeks 3692–4992 (median 4732 among its 12 dismissals), median five missed remittances and deferred demand 63598 akçe. Trade has no dismissals. Smuggler's sole dismissal is a review at week 4836 (1693), with 48 findings and no remittance or payroll arrears. War and earthquake years are now reached by several paths; these terminal observations do not isolate their marginal effects.

Verification: Release solution build succeeded with zero warnings/errors; all 142 tests passed locally. Fiscal expectations retain producer-owned grain protection, cash purchase of uncovered war demand, deferred obligations and assessed-revenue accounting; annual inspection sampling remains unchanged. Updated fiscal/audit expectations failed against the preceding coefficients before implementation. The original grain baseline and its fresh reproduction have byte-identical balance.csv files. Every retained path summary has 20 unique seeds. No execution block required a settings change. No commit or push was run.
### Evidence and reproduction

Each table uses all 20 terminal states, including early dismissals; medians are not common-year economic comparisons. Survival means reached_1700 is true. The top good is the modal per-seed winner by cumulative local value added, with its count in parentheses. Median score ratio is the largest path median divided by the smallest. Seed-level CSVs are in balance-tuning/{baseline,step1,step2}/; dismissals.csv records English triggers and terminal fiscal burdens. Full annual series, producer accounts, building mixes, failed saves and console logs remain under ignored reports/tuning-step{1,2}/{policy}/ and reports/tuning-step{1,2}-{policy}.log. Baseline full evidence remains under reports/package3/{policy}/.

Run from the repository root with the locally installed host:

```powershell
./.tools/dotnet/dotnet.exe build src/Sim.Cli -c Release --no-restore
./.tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --years 100 --seeds 20 --seed 1 --policy grain --event-mode historical --output reports/recheck/grain
```

Repeat the balance command for trade, craft and smuggler with separate output directories. The command is the built sim-cli balance entry point. Its nonzero exit for a batch containing early dismissal reflects the existing requested-horizon completion diagnostic; it does not mean execution was blocked. No Windows setting was changed. For that earlier two-step round, the retained coefficients were step 2; step-1 coefficients above reproduce its intermediate measurement. Round 3 below supersedes those coefficients.

## Round 3 — step 1

Grain baseline dismissals occurred in 1627–1635, with 4–6 missed remittances, 58,648–120,516 akçe of payroll arrears and no inspection findings. Its 7% tithe and unconditional procurement subsidy drained the reserve. Grain now uses the ordinary 10% tithe and suspends procurement support while payroll is unpaid or treasury falls below one year of current public payroll plus two remittances. These policy reserve coefficients are provisional, historically plausible fiscal choices, not historical estimates. Dismissal thresholds and scoring are unchanged.

All four historical policies were rerun for seeds 1–20, 100 years requested. Grain survival rises to 90%; trade 100%, craft 40%, smuggler 95%. Median score ratio is 1.4560. Wheat wins every seed. Full table and terminal building medians: [round3-step1/summary.md](balance-tuning/round3-step1/summary.md), [building-mix.csv](balance-tuning/round3-step1/building-mix.csv). Terminal medians include early dismissals. No survival or diversity target is inferred from the score ratio.

## Round 3 — step 2

Foreign quotes previously walked upward with inflation without responding to local shipments. Quotes now respond to the previous week's settled net shipment, bounded at 0.2% per route-capacity equivalent: exports lower prices, imports raise them. The same seeded random draw is retained for every quote. Inspection base reputation loss rises from 4 to 6, retaining the capped 0–2 repeat increment, restitution and 26-week probation. These are provisional simulation coefficients; thresholds are unchanged.
| Path | Survival % | Median score | Top value-added good | Median population | Median treasury (akçe) |
|---|---:|---:|---|---:|---:|
| grain | 85 | 29056.5 | wheat (20/20) | 2323.5 | 100722 |
| trade | 100 | 29106 | wheat (20/20) | 2358 | 209552 |
| craft | 10 | 18887 | wheat (20/20) | 2380.5 | 17923.5 |
| smuggler | 5 | 19915 | wheat (20/20) | 2398.5 | 510712.5 |

Median score ratio: 1.5411.
All four 20-seed batches completed. Craft and smuggler are now below the survival band; step 3 moderates the pressure. Seed evidence and building medians are in balance-tuning/round3-step2/.

## Round 3 — step 3

Final retained settings, after the third and last tuning step:

- Export price response is moderated from 0.2% to 0.1% per route-capacity equivalent per week. Imports no longer push the world quote upward. Closed routes and disabled trade still clear settled-volume state correctly. No random draws are added.
- Inspection base reputation loss is 5, with the existing capped 0–2 repeat increment. Restitution and probation remain unchanged. This moderates step 2's smuggler overshoot while remaining harder than the starting 4–6 total penalty.
- Trade chooses strict treaty-customs enforcement, costing a provisional 40 akçe/week rather than the former 5. Protected treaty tariff rates remain fixed. This represents a funded customs office rather than a tariff change or altered dismissal threshold.
- Craft uses the ordinary 2% guild levy, rather than its previous 1% concession. Permits favor textile workshops for craft, fruit drying for trade and timber for smuggler, while preserving affordability, ownership, staffing and slot checks. Grain keeps step 1's fiscal behavior.
- Cotton/wool spinning, cloth/aba weaving, soap and both fruit-drying methods have 25% larger input and output batches at the same workforce. Physical conversion ratios are unchanged. Every changed data object is marked provisional. These represent modest workshop productivity assumptions, not historical measured yields or prices.
- The exact previous version-5 catalogue and the previously supported older catalogue can migrate into the new content fingerprint. Unknown catalogues remain rejected; review checkpoints migrate too. Save schema remains version 5.

All four policies were rerun for historical seeds 1–20, with 100 years requested. Survival uses `reached_1700`, not the CLI `passed` flag: one trade seed is dismissed at the final tick and still completes the requested horizon. Terminal medians include dismissed administrations and do not compare every economy at a common year.
| Path | Survival % | Median score | Top value-added good | Median population | Median treasury (akçe) |
|---|---:|---:|---|---:|---:|
| grain | 90 | 29827 | wheat (20/20) | 2327.5 | 142777.5 |
| trade | 75 | 24029.5 | wheat (20/20) | 2356 | 30929 |
| craft | 45 | 20458.5 | wheat (20/20) | 2367 | 20982.5 |
| smuggler | 50 | 23227.5 | wheat (20/20) | 2388 | 420004.5 |

Median score ratio: 1.4579.

Three paths meet the 40–80% survival band; grain at 90% does not. The score ratio 1.4579 meets the 1.5 limit. Diversity is not met: wheat wins all 80 runs. The combined target is not met, and the three-step tuning cap is exhausted.

Wheat's lead comes from inherited scale and the value-added definition: opening farms total roughly 30 wheat levels, require no purchased inputs, and supply the food chain, whereas new specialized workshops generally remain around one level. Step 1 median wheat value added is 33.47–35.95 million akçe across paths, compared with flour at 22.61–26.48 million. Physical input costs are correctly deducted from processing; imports and warehouse-owned resale do not become local manufacturing value added. Modest recipe improvements do not overcome the initial scale and occupational/slot constraints.

Building mixes now show some differences, but retain the large shared food base. Median weaver levels are grain 0, trade 0, craft 1, smuggler 0; fruit dryers are 0 / 1 / 0.5 / 0; craft retains a bedesten (covered market). Median wheat levels remain 27 / 28 / 28 / 29.5. This is partial specialization, not four distinct leading chains. Further investment scale or occupational reallocation work would exceed this round's tuning cap; no extra tuning was applied.

Evidence: [final summary](balance-tuning/round3-step3/summary.md), the four seed CSVs in the same directory, and [terminal building medians](balance-tuning/round3-step3/building-mix.csv). Each step retains 20 distinct seeds for every path. Full annual/account/building output remains under ignored `reports/round3-step{1,2,3}/{policy}/`; only aggregate summaries were inspected for tuning. Grain's original dismissal diagnosis uses the existing retained dismissal table.

Reproduce final measurements from the repository root:

```powershell
.tools/dotnet/dotnet.exe build Victoria.sln -c Release --no-restore
foreach ($policy in @('grain','trade','craft','smuggler')) {
    .tools/dotnet/dotnet.exe src/Sim.Cli/bin/Release/net8.0/sim-cli.dll balance --years 100 --seeds 20 --seed 1 --policy $policy --event-mode historical --output "reports/round3-recheck/$policy"
}
.tools/dotnet/dotnet.exe test Victoria.sln
```

Translation covers README.md, SPEC.md and the remaining prose in docs/, with short English glosses for period terms. Existing English documents and code comments were retained. The fiscal comment now glosses avarız and nüzul. Runtime messages displayed by the game, all data strings and all game files are preserved in Turkish. No commit or push was run.

Final verification for round 3: `.tools/dotnet/dotnet.exe test Victoria.sln` passed 145/145 tests after restoring protected runtime UI text. Release solution build succeeded with zero warnings and errors. The grain reserve and export-price regressions failed before implementation; the version-5 compatibility regression failed with its allowlist branch disabled and passed when restored. Deterministic replay and unchanged-random-draw tests pass. Data strings, runtime UI strings and every game file match HEAD; language/prohibited-name scans pass. All twelve retained batches have twenty unique seeds. `git diff --check` passes. Branch remains balance/fixes-v1, HEAD 8469639, with no commit or push.

## Round 4

Measured from 432aefd on balance/fixes-v1. Four tuning steps, each followed by a Release solution build and all four historical paths, seeds 1-20, 100 years requested (320 runs total). No further tuning was applied after step 4.

Wheat base price becomes 5.85 (from 6), cloth 300 (from 25). Cotton farming outputs 80 (from 20); cotton spinning uses 100 cotton for 90 yarn (from 50/45), and weaving uses 80 yarn for 70 cloth (from 40/35), at unchanged workforce and conversion ratios. Clothing quantities are 4x; foreign cotton quotes are 25 and cloth quotes 375. These are provisional simulation coefficients, not historical estimates. The large cloth price/margin is a material calibration limitation. Cotton/yarn prices remain 10/16; other recipes and tariffs are unchanged.

Craft and trade favor weavers and cotton suppliers. Craft, trade and smuggler issue a temporary 80-unit cotton warehouse purchase order while no cotton farm exists, closing it once one is permitted, including construction. This uses ordinary player commands and treasury/capacity settlement, without creating private buildings or grants. Smuggler retains its existing timber/export permit priorities and lax enforcement.

| Path | Survival % | Median score | Top value-added good | Median population | Median treasury (akçe) |
|---|---:|---:|---|---:|---:|
| grain | 75 | 27999 | wheat (20/20) | 2270.5 | 46568 |
| trade | 85 | 24787 | cloth (12/20) | 2224.5 | 1746135 |
| craft | 50 | 23612.5 | cloth (10/20) | 2236.5 | 1172586.5 |
| smuggler | 20 | 21371.5 | wheat (16/20) | 2291.5 | 336141.5 |

Median score ratio: 1.3101.

Grain (75%) and craft (50%) meet survival; trade (85%) and smuggler (20%) do not. Trade meets the foreign-trade good target with exported cloth in 12/20 seeds: cloth is an eligible export on Persia, North Africa and trans-Saharan routes. Imported resale remains excluded from production value added. Craft cloth ties wheat at 10/20, missing the required 11/20. The score ratio meets 1.5, but the combined target is unmet.

Trade textile profitability accompanies an upper-band survival overshoot. Craft supply/investment timing leaves some chains small or absent. All 16 dismissed smuggler states have 18-49 inspection findings; 13 retain restitution and 13 remain in probation, often despite substantial cash. These terminal diagnostics do not isolate every coefficient or reputation effect. No inspection or dismissal rules were adjusted to force a pass.

Step evidence: [step 1](balance-tuning/round4-step1/summary.md), [step 2](balance-tuning/round4-step2/summary.md), [step 3](balance-tuning/round4-step3/summary.md), [final step 4](balance-tuning/round4-step4/summary.md). Each directory includes four per-seed CSVs, building-mix.csv and assessment.md documenting settings and outcomes. Full local outputs are under reports/round4-step{1,2,3,4}/{policy}/. Reproduce summaries with node reports/round4-summary.cjs N, and batches with the round-4 brief command using the corresponding output directory.

Save schema remains version 5. The exact round-3 fingerprint and previously supported older catalogues migrate into the exact final fingerprint, including review checkpoints; unknown content remains rejected. Policy regressions failed before implementation and passed afterwards. Final dotnet test Victoria.sln -c Release: 152 passed, 0 failed; Release build: zero warnings/errors. Dismissal thresholds, scoring, RNG, in-game Turkish strings and game/ are unchanged. No commit, push, branch creation or system-setting change.

## Round 5

From a2b2daf on balance/fixes-v1, strict treaty-customs office cost increased from 40 to 77 akce/week. Only trade selects this enforcement setting. Step 1 used 250 (5% trade survival); the requested resume replaced step 2 at the midpoint 145 (25% survival), then step 3 used 77 (55% survival). Inherited 75/80 observations informed the final coefficient; the resumed outputs replace those directories. Treaty tariff rates are unchanged; office costs are provisional calibration values.

| Path | Survival % | Median score | Top good (count) |
|---|---:|---:|---|
| grain | 75 | 27999 | wheat (20/20) |
| trade | 55 | 24701 | cloth (11/20) |
| craft | 50 | 23612.5 | cloth (10/20) |
| smuggler | 20 | 21371.5 | wheat (16/20) |

Median score ratio: 1.3101. All round-5 targets met: trade survival 45-55%, trade export-good leadership at least 11/20, grain/craft survival 40-80%, score ratio at most 1.5, and smuggler survival at least 20%. Cloth is an eligible export on three routes. All nine non-trade balance tables match round 4 exactly. Survival uses reached_1700; terminal score medians include early dismissals.

Evidence: [step 1](balance-tuning/round5-step1/summary.md), [resumed step 2](balance-tuning/round5-step2/summary.md), [final step 3](balance-tuning/round5-step3/summary.md). Each has four seed tables, building-mix.csv and assessment.md. Full outputs are under reports/round5-stepN/<policy>/, logs at reports/round5-stepN-<policy>.log; reproduce summaries with node reports/round5-summary.cjs N. Every batch contains exactly seeds 1-20, historical mode, 100 years requested. Stop at step 3.

Save schema remains version 5; round-4 and previously supported catalogues migrate to the exact final fingerprint, including review checkpoints. Unknown content remains rejected. Final Release tests: 157 passed, zero failed; Release build: zero warnings/errors. Read-only review found no correctness issues. Dismissal thresholds, scoring, random draws and Turkish display strings are unchanged. No commit, push, branch creation, game-file change or system-setting change.

## Round 6

From 95857ec on balance/fixes-v1; resumed changes were kept for a fresh step 1. Grain tithe changed from 10% to 9%, then halfway back to 9.5% and 9.75%. Lax prohibited-export inspection base reputation loss changed from 5 to 4.75, then halfway back to 4.875 and was retained. Only smuggler selects lax prohibited-export enforcement among the four paths; other settings retain loss 5. Repeat penalties, restitution, probation and inspection draws are unchanged. Coefficients are provisional calibration values.

| Path | Survival % | Median score | Top good (count) |
|---|---:|---:|---|
| grain | 15 | 19176 | wheat (20/20) |
| trade | 55 | 24701 | cloth (11/20) |
| craft | 50 | 23612.5 | cloth (10/20) |
| smuggler | 25 | 21378 | wheat (16/20) |

Median score ratio: 1.2881. Trade survival/export-good leadership, craft survival/modal cloth, smuggler's accepted 25-35% band and ratio meet round-6 requirements. Craft cloth ties wheat at 10/20; round 6 has no minimum craft count. Grain misses 55-60%: the tithe cut overshot, and two halfway-back adjustments yielded survival 0/0/15%, versus the inherited 75% at 10%. The three-step cap is exhausted; combined target remains unmet. Final grain dismissals cite reputation, with median terminal treasury 3237; no unmeasured intermediate rate is claimed to pass.

Evidence: [step 1](balance-tuning/round6-step1/summary.md), [step 2](balance-tuning/round6-step2/summary.md), [final step 3](balance-tuning/round6-step3/summary.md), each with four seed tables, building-mix.csv and assessment.md. All four historical policies ran after each Release build, seeds 1-20, 100 years requested (240 runs). Full outputs remain under reports/round6-stepN/<policy>/; summaries use node reports/round6-summary.cjs N. Survival uses reached_1700 rather than CLI PASS; score medians include early dismissals. Trade/craft seed tables match round 5 across all steps; final smuggler matches step 2.

Release builds: zero warnings/errors. Final Release tests: 164 passed, 0 failed, including migration, command replay and unchanged-random-draw checks. Updated coefficient regressions failed before the corresponding production changes and passed afterwards. Save schema/content unchanged. Dismissal thresholds, scoring, RNG, Turkish display strings and game/ unchanged. No directories deleted, commit, push, branch creation or system-setting change.

## Round 7

Four steps, historical seeds 1-20, 100 years requested. Grain tithe restored to 10%; round-6 tithe tests updated. Steps 1/2 tried reserves of 1.00/0.95 public-payroll years plus one remittance: both yielded 75% survival with identical seed tables. Procurement requires soldier workers, absent from this scenario; the original reserve (one payroll year plus two remittances) is restored. Steps 3/4 instead set the grain-only ordinary bread ceiling to 1.35/1.75 times base price (formerly 1.40); the emergency ceiling remains 1.10. These provisional controls use the existing price-cap mechanism and change economic outcomes, but all four measured survival rates remain 75%; a gradual survival response is unproven.

| Path | Survival % | Median score | Top good (count) |
|---|---:|---:|---|
| grain | 75 | 27934 | wheat (20/20) |
| trade | 55 | 24701 | cloth (11/20) |
| craft | 50 | 23612.5 | cloth (10/20) |
| smuggler | 25 | 21378 | wheat (16/20) |

Median score ratio: 1.3067, within 1.5. Grain misses both 55-60% and accepted 50-65%; the smooth-survival objective remains unmet after the four-step cap. All 217 final non-grain output files match round 6 step 3 byte for byte. No other path lever changed.

Evidence: [step 1](balance-tuning/round7-step1/summary.md), [step 2](balance-tuning/round7-step2/summary.md), [step 3](balance-tuning/round7-step3/summary.md), [final step 4](balance-tuning/round7-step4/summary.md). Grain ran each step; all four paths ran in step 4 (140 runs total). Summaries, per-seed tables, building mixes and assessments are retained; reproduce with node reports/round7-summary.cjs N grain for steps 1-3, or N=4 without the policy argument. Full outputs: reports/round7-stepN/<policy>/.

Release builds: zero warnings/errors. Final Release tests: 174 passed, 0 failed, including migration, replay, reserve boundaries, unchanged random draws and emergency ceiling coverage. Tithe and bread-ceiling regressions failed before their changes and passed afterwards. Data/save schema, dismissal thresholds, scoring, RNG and game/ unchanged. No directory deletion, commit, push, branch creation or system-setting change.

## Round 8

Added a seeded annual drought crisis with exposure based on wheat/barley recipe output value share. Granary support, purchased imports and Istanbul relief use existing markets/cargo and fiscal relief. Four measured steps tried annual harvest replacement, lower severity, output-based exposure, then a separate climate draw preserving the original summer harvest event. Final annual risk is 22.12%; crop loss is 0.02 + 1.5 * exposure squared and granary expense is 300 + 120 * grain farm jobs * exposure squared.

| Path | Survival % | Median score | Top good |
|---|---:|---:|---|
| grain | 75 | 27386.5 | wheat (20/20) |
| trade | 45 | 21476 | wheat (12/20; cloth 8/20) |
| craft | 55 | 24482 | cloth (10/20; tied with wheat) |
| smuggler | 35 | 20955 | wheat (18/20) |

Ratio 1.3069 meets <=1.5. Craft and smuggler meet survival bands; craft has joint cloth leadership. Grain misses 55-60% and accepted 50-65%; trade misses 50-60% and trade-good leadership >=11/20. The combined target remains unmet at the four-step cap. Economic responses and changed event timing did not yield a smooth grain survival reduction.

Evidence: [step 1](balance-tuning/round8-step1/summary.md), [step 2](balance-tuning/round8-step2/summary.md), [step 3](balance-tuning/round8-step3/summary.md), [final step 4](balance-tuning/round8-step4/summary.md), with assessments, per-seed tables and building mixes. All four historical paths ran seeds 1-20 for 100 requested years after each Release build: 320 runs. Full outputs remain in reports/round8-stepN/<policy>; reproduce summaries with node reports/round8-summary.cjs N. Survival is reached_1700; score medians include dismissals.

Final Release tests: 185 passed, zero failed. Explicit migration retains previous content and checkpoints; climate seed defaults to 1 for older saves. Dismissal thresholds and scoring are unchanged.
