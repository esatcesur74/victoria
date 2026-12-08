# Verification results

Historical verified application commit: `373b831fe58b68b3852be85fdafd07d1ca22405f`.

[Successful Linux CI run](https://github.com/esatcesur74/victoria/actions/runs/47828935148), 7 December 2026:

| Check | Result |
|---|---|
| xUnit | 64 passed, 0 failed, 0 skipped |
| M1, 10 years | 520 weeks completed |
| M1, 20 seeds × 100 years | 20/20 passed; 3.83 seconds |
| Full scenario, 20 seeds × 100 years | 20/20 passed with `caretaker`; 47.76 seconds |
| Godot .NET | Linux build, import and smoke test passed |
| Local Release build | Solution and Godot: 0 warnings, 0 errors |
| Local Godot smoke | One week, narh (official price ceiling), enforcement, goal, save/load passed |
| Git identity | Author and committer: `esatcesur74` |

Full-scenario seed 1 reached 1700 with 2,536 people and 1,296,098 akçe (Ottoman silver coin). This does not guarantee playability or historical calibration. The runner checks price bounds, population above 25% of opening population, bounded treasury and horizon completion. The permit-approving `baseline` policy gives different results and may be dismissed. Success thresholds were not changed to conceal losses.

M1 ten-year CSV final-year averages: bread 8.59, fish 12.33 and olive oil 22.41 akçe; farmer worker income about 24.36 akçe/week. Oil scarcity and substitution toward cheaper grain appear. The successful CI run's `simulation-reports` artifact contains prices, population, annual stock/reputation/provisioning and balance tables.

The city interface was inspected with hidden rendering on Windows. At that stage, local testhost and CLI could not load unsigned DLLs under Windows Smart App Control; security settings were unchanged. Runtime checks used Linux CI and Godot's .NET host.

See DESIGN_NOTES.md and SPEC.md for open design numbers, the originally unspecified occupational transition rules, the larger event pool and final art scope. These are historical results; current tuning and later local test results are in BALANCE_PATHS.md and PROGRESS.md.
