# Step 1 assessment

Release build; full scenario; historical events; all four policies; seeds 1-20; 100 years requested (5,200 weeks). Each batch contains exactly 20 distinct seeds, verified before summarizing. Survival is reached_1700; medians include dismissed runs. Dismissal, events and governance remain enabled. CLI exit 1 reflects dismissals in the completed batch.

Survival is grain 60%, trade 55%, craft 50%, smuggler 25%. All requested bands are met, including grain's preferred 55-60%. Median scores are 25,751 / 24,745 / 23,612.5 / 21,378; maximum/minimum ratio 1.2046 meets 1.5. No second or third step is needed. Existing calibration is retained: grain tithe 9.95%, treaty customs enforcement cost unchanged, lax inspection loss 4.875.

Wheat leads grain in 20/20 runs, cloth leads trade in 11/20, craft ties cloth and wheat at 10/20 each, and wheat leads smuggler in 16/20. Summary and building mix follow the round 7/8 method. Per-seed summaries are copied alongside this assessment; dismissals.csv records final arrears and fiscal/reputation causes. All 80 terminal price-bound checks pass.

BH1-01 clamps the smoothed free price before applying a ceiling. BH1-02 transfers destroyed producer cash and its fractional remainder to the owner's persisted balance. BH1-03 pays only available treasury funds for enforcement, rebuilding, procurement subsidy and negative event effects. Unpaid obligations are persisted by category, repaid at the next weekly enforcement stage when cash is available, and included with payroll arrears in the existing recovery, estate, review and support checks. Payroll repayment remains a separate worker payment ledger.

New fields have zero/empty defaults, so existing save versions remain readable with the unchanged content fingerprint. No data recalibration or migration allowlist change is needed. Ordinary remittances, interest, restitution, construction, loan repayments and warehouse orders already have affordability/reservation checks; their existing rules are retained.

Verification evidence is retained in reports/bugfix1-tests/. The three original regression failures are in red.trx and their passing reproduction is in green.trx. BH1-04 remains the separate, skipped report-accumulator defect outside this task.
Final combined suite: 211 total, 210 passed, zero failed, one skipped (BH1-04). Evidence: reports/bugfix1-tests/final-suite.trx. The six added obligation/save checks pass, including legacy field defaults and existing arrears consequences.
