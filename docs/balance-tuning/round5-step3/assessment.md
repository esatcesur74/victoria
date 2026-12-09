# Round 5, step 3 (final)

Strict treaty-customs enforcement costs a provisional 77 akce/week, compared with round 4's 40, step 1's 250 and resumed step 2's 145. Only trade selects strict enforcement for this rule. The final coefficient uses the inherited 75/80 observations recorded in the step-1 assessment; their output directories were replaced during the resumed steps. This is the last permitted tuning step.

All four historical policies completed exactly seeds 1-20 with 100 years requested. Release build: zero warnings/errors. Final Release tests: 157 passed, zero failed. Batch exit code 1 represents early dismissals, not execution failure. Survival uses reached_1700; score medians include dismissed administrations.

| Path | Survival % | Median score | Top good (count) |
|---|---:|---:|---|
| grain | 75 | 27999 | wheat (20/20) |
| trade | 55 | 24701 | cloth (11/20) |
| craft | 50 | 23612.5 | cloth (10/20) |
| smuggler | 20 | 21371.5 | wheat (16/20) |

Median score ratio: 1.3101. All round-5 targets are met: trade survival is inside 45-55%, exported cloth leads 11/20 seeds, grain/craft survival stays inside 40-80%, and smuggler remains at 20%. Cloth is exported on Persia, North Africa and trans-Saharan routes. All nine non-trade balance tables across the three steps are byte-identical to round 4.

Save schema remains version 5. Exact round-4 and previously supported catalogue fingerprints migrate to the final catalogue, including review checkpoints; unknown content is rejected. Cost tests cover all four policies, unchanged treaty tariff rates and ordinary-week random state. Read-only review found no correctness issues. Dismissal thresholds, scoring, random draws and Turkish display strings are unchanged.

Evidence: summary.md, four per-seed tables and building-mix.csv here; full reports and overwritten logs under reports/round5-step3/ and reports/round5-step3-<policy>.log. Reproduce with node reports/round5-summary.cjs 3 and the brief's simulation command. No commit, push, branch creation, game-file change or system-setting change.
