## Final assessment

Historical mode, seeds 1-20, 100 years requested; all 80 final seeds executed. All four tuning steps retain summaries, seed CSVs and terminal building medians. Terminal medians include early dismissals; survival is reached_1700, not the CLI passed flag. Early dismissals explain the nonzero CLI batch exits.

Final settings relative to round 3:

- Wheat price 6 -> 5.85; cloth 25 -> 300. Cotton and yarn remain 10 and 16. Cotton farm output 20 -> 80; spinner inputs/output 50/45 -> 100/90; weaver 40/35 -> 80/70. Workforce and conversion ratios are unchanged.
- Clothing quantities are 4x; foreign cotton quotes 12.5 -> 25 and cloth quotes 20 -> 375. These are provisional model calibration coefficients, not historical estimates. The large cloth-price change is a material limitation of this calibration.
- Craft favors weavers, cotton spinning/farming, then other crafts; trade now favors weavers and cotton spinning/farming above fruit dryers. Smuggler retains timber/export priorities.
- Craft, trade and smuggler issue an 80-unit state warehouse cotton buy order while no cotton farm exists, closing it once a farm is permitted, including construction. Normal command, budget, ownership and settlement rules apply.

Targets met: grain survival 75% (aim approximately 70%); craft survival 50%; median score ratio 1.3101; trade exported-cloth leadership 12/20. Cloth is a legal export on Persia, North Africa and trans-Saharan routes; this is the foreign-trade interpretation used here, not a claim that imported resale creates production value added.

Targets unmet: trade survival 85% exceeds 80%; textile profitability and higher reserves accompany the survival overshoot. Craft cloth leadership is 10/20, tied with wheat, one seed below the required 11; supply/investment timing leaves some chains small or absent. Smuggler survival is 20%, below 40%; its 16 dismissed states have 18-49 inspection findings, 13 retain unpaid restitution, and 13 are still in probation. Most have no missed remittance or payroll arrears, so richer trading does not remove the inspection/reputation burden. These are terminal-state diagnostics, not an isolated causal attribution. The four-step cap is exhausted; the combined target is unmet.

Save schema stays version 5. The exact round-3 catalogue and both previously supported older catalogues migrate into the exact final catalogue, including review checkpoints; unknown content remains rejected. Tests cover proposal order, cotton-order closure/replay, deterministic runs, unchanged trade RNG, and save continuation. Final Release suite: 152 passed, 0 failed. No scoring, dismissal, RNG, game files, system settings or git history/branches were changed.
