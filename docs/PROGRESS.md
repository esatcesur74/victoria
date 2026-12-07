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
