# Implementation ledger

Plan: IMPLEMENTATION_PLAN.md. Design authority: ../SPEC.md.

Ruling: use the supplied empty workspace without a secondary worktree; there is no existing code or history to isolate. The follow-up authorizes commits and pushes with the configured user identity and ordinary descriptive messages.

Ruling: M8 remains the separate artwork task described in the specification. M6 uses generated-in-code slot rectangles and a flat painted-color background.

Ruling: external price calibration, unspecified numerical event effects, promotion rules and other open design parameters remain explicitly identified as provisional data instead of historical claims.

Pre-flight: systems share SimState and definition IDs; only the simulation may mutate them. Every front end uses PlayerCommand. CLI automatic event/permit choices are explicit policies, not the interactive default.

Started: toolchain bootstrap and economy acceptance tests.

Implemented: definition loading, deterministic state/RNG, fourteen-step loop, production, employment, substitution baskets, market clearing, wages, wealth, migration, seasonal storage, trade, policies, taxes, estates, permits, eight events, versioned saves and CLI reports. Added all 66 goods and content recipes. Godot project compiles and imports; headless smoke advanced one week, changed bread ceiling and saved/loaded successfully.

Review: fixed unfunded harvest money creation, capacity-limited warehouse settlement, inconsistent price-ceiling settlement and household basket recalculation. Added regressions for all four and delayed warehouse availability until construction completion.

Validation: Release solution/game builds have zero warnings. Standard testhost/CLI execution is blocked by this machine's Smart App Control; Godot's .NET headless host runs successfully. Linux CI provides independent xUnit and CLI validation. Full-scenario fiscal calibration remains explicitly provisional.

First CI: all initial xUnit tests, M1 ten-year run and M1 twenty-seed century balance passed; Godot Linux build/import/smoke passed. Full century scenario failed the population survival diagnostic (roughly 130–180 population after 100 years). Traced one causal storage problem: public warehouses were compulsory harvest buyers, exhausting treasury and preventing physical harvest storage. Revised custody accounting retains producer-owned lots and pays producers when stock clears.

Revised spec accepted from updated attachment: implemented 71 goods, eleven directional markets, seeded external prices/inflation, indirect transit cargo and intermediary markup, historical closures, twelve jurisdiction rules, enforcement commands, smuggling/inspection, provisioning, legal foundation loans, reputation/tenure, six optional goals, checkpoint retry modes, score/annual histories and explicit free play. New Godot smoke passes with eleven markets and twelve rules saved/loaded.

Second CI: revised xUnit suite and game checks passed. Full runs now preserve population but reveal early tenure loss. Corrected repeated monthly resampling of accumulated inspection hazard, compulsory quota dispatch during unprofitable markets, and capacity priority for provisioning over discretionary arbitrage. Added accounting fixes for shared owners, exporter black-market purchases, and destroyed producers' stored property.

Follow-up diagnostic: annual quota ratio was 0.999996–0.999999, but exact quota comparison penalized that fractional shortfall every year. Added a 0.1% dispatch reserve to cover final market rationing instead of weakening quota success checks. First-year integration regression asserts actual quota fulfillment.

Completed verification: application commit 373b831, CI run 47828935148. 64/64 xUnit tests; M1 ten-year run; M1 twenty-seed century balance 20/20; full twenty-seed century balance with explicit caretaker policy 20/20 (47.76s); Linux Godot build/import/smoke passed. Windows Godot smoke and visual frame inspection also passed. User Git identity and remote main SHA verified; tracked content contains no excluded branding.

Caretaker is an explicit CLI policy, implemented with normal player commands: rejects workforce-overcommitting permits, varies warehouse releases by time to harvest, enforces prohibited exports strictly, limits migration only while peasant satisfaction permits it, avoids debasement and selects optional goals. Baseline remains available. No gameplay dismissal threshold or balance assertion was bypassed.

2026-12-08 — T1/T2: added CLI grain, trade, craft and smuggler paths using only PlayerCommand, and per-seed score/dismissal/earnings reporting. All four full historical 20-seed century runs reached 1700 (80/80); median score spread 1.1053×. Results, definitions and commands are in BALANCE_PATHS.md with retained per-seed CSVs. No balance tuning. Added missing state event conditions, loader validation and JSON schema, seeded text/severity variants, configurable historical/alternative event scheduling and skip chance, saved pending variants/schedules, version-2 saves with version-1 historical defaults, and Godot variant text. Release solution and Godot builds: zero warnings/errors. dotnet test: 100/100 passed; testhost and CLI ran normally here, so the old Smart App Control fallback was not needed. Alternative-mode CLI/save smoke also passed. Changes remain uncommitted on the existing branch as requested.

2026-12-08 — T3 analysis: added T3_ANALYSIS.md, retained diagnostic CSVs and optional read-only CLI `--trace true`. Reproduced all four historical paths for seeds 1–20 with and without tracing: 80/80 survivors per batch, 84/84 existing CSVs byte-identical; final seed-6 runs add 12/12 matching output/save hashes. Causes: flour's household-plus-bakery gross turnover and inherited scale; tiny remittance/recoverable reputation plus bad-harvest timing missing grain harvests; workforce-vetoed investment and stalled occupational replacement; zero treasury score weight. Documented 4–5 historically grounded candidate fixes per question, none applied. Final Release build: zero warnings/errors. Initial Release dotnet test: 100/100 passed; after final instrumentation, Windows Application Control (0x800711C7) blocked Release test discovery and Debug Sim.dll loading (100 load failures), preventing a fresh passing final test run. No gameplay data/Sim changes, branch switch, commit or push.

Package 1: separate local producer receipts/value added/profit reports, reserve score and next grain harvest damage implemented. Compilation checked; tests and local balance blocked by 0x800711C7. Historical four-policy CI artifacts added. Targets await CI.

Package 2 implemented: annual revenue-based irsaliye, wartime avarız/nüzul, negotiated disaster relief, persistent payroll arrears, escalating findings/restitution/probation, outcome-based reputation and five-year earthquake rebuilding. Save version 4 migration added. Tests compile but execution remains blocked by 0x800711C7; balance targets await CI. Package 1 commit/push could not be made: .git write denied; elevated request rejected.

Package 3 implemented and reviewed: ranked proposals, occupied-job staffing, delayed guild-mediated training, apprenticeship, fractional births/deaths/migration, craft calibration, wage/shortage/sell-through/export forecasts, game decisions and save version 5 with supported prior-content migration. Final test result: 142/142 passed; Release solution and game builds: zero warnings/errors. Earlier Application Control blocks cleared during later normal executions; no Windows setting was changed.

Final historical balances: 20 seeds per path, 100-year requested horizon. All 80 administrations were dismissed early (0% survival). Median scores grain 18387.5, trade 17232, craft 16525, smuggler 16455. Ratio 1.1174 meets the score target, survival and diversity do not: wheat wins every seed and building mixes remain largely unchanged. See BALANCE_PATHS.md for terminal population/treasury medians and retained evidence. Earlier package measurements were blocked and were not reconstructed.

Delivery remains incomplete: .git is read-only in the sandbox, elevated command request rejected, remote credentials unavailable in sandbox. No commits or successful pushes; branch remains balance/fixes-v1. Changes are present in the working tree. No merge or pull request.
