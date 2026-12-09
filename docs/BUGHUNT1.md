# Historical simulation correctness audit

Scope: revision 424dc29, existing balance/fixes-v1 checkout. Only tests and audit artifacts were added. Simulation sources and content were not edited.

## Reproduction

The bundled runtime is `.tools/dotnet/dotnet.exe`. The retained PowerShell scripts can be run with a process-local script execution option; they do not change persistent settings.

For each of grain, trade, craft and smuggler, run the Release command:

`balance --policy <policy> --seed 1 --seeds 100 --years 100 --scenario full --event-mode historical --output reports/bughunt1/<policy>`

The command requests 5,200 weeks. Dismissal terminates a run according to the existing rules; no run is extended by disabling governance or historical events. A nonzero exit from this sweep denotes at least one dismissal or failed existing balance criterion, rather than a process crash. Analyze the completed files with `reports/bughunt1/analyze.ps1`; it rejects incomplete sweeps. `summary.csv` contains policy-level medians and completion counts. `flags.csv` contains individual seeds, metrics, years and comparison values.

`reports/bughunt1/determinism.ps1 -Policy <policy>` retains complete CLI outputs for two uninterrupted 60-year runs and a 30-year save followed by a 30-year continuation. Annual segments are joined with their original header and newline format before byte comparison. SHA-256 comparisons are recorded per policy. Files are compared before any presentation rounding beyond the CLI's own formatting.

## Confirmed defects

1. **BH1-01, medium — lifting a low ceiling breaks the free-market floor.** `src/Sim/Economy/MarketSystems.cs:11` smooths from the prior capped `Price`. After a bread ceiling of 1 is removed, price becomes 1.1, below the required base-price floor of 2.5. The target is bounded, but smoothing is not bounded against the good's base price. Suggested fix: apply the free-market bounds after smoothing, or maintain an independent uncapped smoothing state.

2. **BH1-02, medium — destruction deletes producer cash.** `src/Sim/Events/EventEngine.cs:181` removes the building and its cash/remainder without transferring funds to the surviving owner or recording a monetary loss. A one-building reproduction loses 12,345.5 units: aggregate owner/producer money falls from 252,345.5 to 240,000. Suggested fix: transfer the balance to the owner before removal, or explicitly define and record a disaster cash-loss flow if destruction of money is intended. This finding concerns cash; physical building and stock destruction are expected disaster effects.

3. **BH1-03, medium — mandatory spending can overdraw treasury.** `src/Sim/Politics/RuleSystem.cs:16` pays enforcement costs without an affordability or arrears check; rebuilding and procurement also have unconditional treasury debits. Weekly post-tick examples include grain seed 2/week 4480 = -12, grain seed 8/week 4528 = -3, craft seed 3/week 4183 = -2 and trade seed 8/week 3248 = -57. Stage traces in `reports/bughunt1/ledgers/` identify the actual debits. For example, craft seed 1/week 4064 starts at 41.7437166 and enforcement spends 45, producing -3.2562834 before tax receipts. Suggested fix: use an explicit unpaid-obligation/debt ledger or cap payments at available cash. The arithmetic reconciles; the nonnegative-treasury invariant does not hold.

4. **BH1-04, low — resumed balance reports reset cumulative accounts.** `src/Sim.Cli/Program.cs:78` constructs new `BalanceAccounts` after loading a save. At seed 1/year 60, uninterrupted grain wheat value added is 20,870,524.97, versus 10,526,040.51 after loading at year 30; craft is 20,998,238.58 versus 10,598,920.30, and trade cloth is 42,258,579.11 versus 42,235,479.11. Annual output, final state and score agree. Smuggler's top-good summary happens to match, but its account files still cover only the resumed segment. Suggested fix: persist/restore reporting accumulators or explicitly label segment-only totals. The report discrepancy is independent of simulation determinism.

## The repeated grain stock is a seasonal result

The historical round7-step4 reports used a 10% tithe. Wheat's recipe produces 40 units per level, harvested once at week 25 with multiplier 52. The seed-2 saved terminal state confirms a level-27 wheat farm at occupancy 1 and stock 23,485.7283278981. Weekly wheat spoilage is 0.002. `HeadlessPolicy.BeforeWeek` schedules releases as opening stock divided by weeks until the next harvest, before spoilage is applied. Where those offers clear, the stock multiplier for each remaining interval `k` is therefore `(0.998 - 1/k)`.

At the annual snapshot, the resulting reserve is:

`40 * 52 * 27 * (1 - 0.10) * product(k=26..51, 0.998 - 1/k) = 23485.7283278981`

It prints as **23485.73**. The same calculation with 30 levels gives **26095.25**, also repeated in the older reports. The exact 23485.73 value occurs in seed 2 for 1690–1699 and seed 8 for 1689–1697; seed 3 has no annual wheat row with that exact value. The terminal seed-3 state contains 30 total wheat-farm levels and 26095.2536976645 stock. `reports/bughunt1/historical-stock-evidence.csv` records these observations. Earthquake damage changes farm levels; full occupancy and repeatable seasonal release restore the recurring annual endpoint. This is neither a hard-coded stock cap nor frozen accounting, and the annual snapshot is not evidence that weekly stock is constant. The wheat amount is below the public warehouse's 200,000 capacity. Reports with the current 9.95% grain tithe need not reproduce the old exact number.

Provisioning is also deliberately targeted: `src/Sim/Trade/TradeSystem.cs:72-77` repeatedly orders the outstanding annual quota plus a 0.1% shipping reserve, adjusted for remaining seasonal capacity and expected fill. Settlement credits delivered quantity at lines 157-158; `RuleSystem.CloseProvisioningYear` divides by quota/compliance and clears the annual ledger. A recurring ratio near 1.001, such as 1.000975 at six decimals, is expected. It is not clamped to that value. No fix is suggested for these plateaus. Freeze flags remain in the sweep output for review, including expected reputation and price clamps.

## Coverage and limits

Weekly invariant theories cover seeds 1, 2, 3 and 8 under all four policies, with historical events and normal dismissal. They check warehouse stocks/lots, nonnegative population and jobs, price bounds, market receipt/payment equality, treasury deltas, fractional money remainders, and finite scalar state. Complete-state serialization additionally checks all persisted numerical fields annually. The negative-treasury reproduction is retained separately as a known-bug skipped fact.

Six stage-by-stage money cases cover all four policies and additional grain seeds 2 and 8. They independently reconstruct treasury inflows/outflows and producer balance changes, including warehouse custody sales, wages, dividends, taxes, procurement, bribes, annual obligations and goal rewards. Tolerance is 0.00001 currency units with fractional remainders retained; market clearing uses relative tolerance 0.000001. External trade, fiscal remittances and household spending mean this is an open economy, so global raw cash sums alone are not a valid closed-system invariant. Disaster removal is checked separately because event choices happen before each tick.

The save/load tests compare serialized state immediately after reload and after week 3120, plus annual bytes and final balance fields. A third uninterrupted run checks same-seed repeatability. The separate CLI script checks the complete emitted balance/annual files, including cumulative report fields.

The source review covered tick and annual boundaries, construction, production, storage custody, settlement, wages, fiscal flows, migration/training, trade dispatch/arrival, events, governance and persistence. Integer month conversion and household-worker rounding are explicit model conventions. No additional off-by-one, sign or quantity/currency defect was confirmed beyond the findings above. This is a bounded audit, not a proof over arbitrary player commands or malformed save files.

## Verified results

The complete suite finished with **205 total, 201 passed, 4 skipped, 0 failed**. The four skipped facts identify BH1-01 through BH1-04. Earlier failing runs are retained as reproduction evidence; `reports/bughunt1/tests/verified-suite.trx` is the final green run. The 31 added test cases comprise 20 state/invariant/determinism cases, six money-ledger cases, four known-bug facts and one construction/workforce boundary case.

All four sweeps contain exactly 100 distinct seeds, with 400 annual files in total. Normal end-of-period completion counts are grain **54**, trade **55**, craft **56** and smuggler **38**; the other **197** runs ended in dismissal. All 400 existing CLI price-bound checks passed. The final treasury medians, including dismissed runs, are 16,709.5, 733,263.5, 1,139,858.5 and 410,856.5 respectively. There are **66** treasury flags above three times the policy median (22/20/6/18), **0** score flags above three times median, **0** annual population drops exceeding 20%, and **4,556** constant-decimal streaks lasting five or more annual observations. A streak is a metric/interval, not a distinct seed. The largest grain treasury is seed 67 at week 5200: 1,064,229, against median 16,709.5. These are review candidates, not automatically correctness defects; terminal medians mix different dismissal dates, and many repeated decimals are expected clamps or seasonal endpoints.

Actual CLI same-seed annual and balance files are byte-identical for all four policies. Joined save/load annual output matches all four uninterrupted runs. Full resumed balance files match only smuggler because of BH1-04; the other three differ solely in the cumulative top-good amount. Serialized simulation states match after reload and at year 60 in all four state-level tests.

## Fix verification (December 2026)

BH1-01 now bounds the smoothed free price before applying a ceiling (`src/Sim/Economy/MarketSystems.cs:11`). BH1-02 transfers a removed building's cash and fractional remainder to its surviving owner (`src/Sim/Events/EventEngine.cs:185`), with a default-zero persisted owner remainder. BH1-03 caps mandatory payments at available treasury funds and records unpaid enforcement, rebuilding, procurement and event costs by category (`src/Sim/Politics/FiscalObligations.cs:20`). Obligations are repaid weekly and combined with payroll arrears for the existing consequences; no new dismissal rule was added. Old saves initialize the additive ledger and owner fraction to empty/zero.

All three regression facts are unskipped. Historical seeds 1-20 over 100 requested years give grain/trade/craft/smuggler survival of 60/55/50/25%, median scores 25751/24745/23612.5/21378, and median-score ratio 1.2046. Every target is met in step 1 with no retuning. Full per-seed outputs are in `reports/bugfix1-step1/`; summaries, building mix and dismissal details are in `docs/balance-tuning/bugfix1-step1/`. Release build has zero warnings/errors. Test evidence is in `reports/bugfix1-tests/`. BH1-04 remains outside this fix and its fact remains skipped.
Final combined suite: **211 total, 210 passed, 0 failed, 1 skipped (BH1-04)**. All three requested regressions pass; the six added obligation/save checks pass. Evidence: `reports/bugfix1-tests/final-suite.trx`.
