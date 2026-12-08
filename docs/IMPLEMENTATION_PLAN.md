# İzmir 1600 implementation plan

Historical plan; the current round leaves changes uncommitted and does not push. Period terms: millet (religious community), cizye (non-Muslim poll tax).

Goal: implement the supplied economic simulation as a deterministic .NET 8 engine, command-line runner and Godot 4 C# application.

Architecture: Sim owns all mutable state and accepts serializable player commands. The CLI and Godot consume the same definitions and tick runner. Content resides in JSON; saves include random state, pending events and commands.

Design reference: ../SPEC.md. Execute in milestone order, validating each milestone before proceeding. M8 artwork requires a separate approved art brief as stated in the specification; this implementation uses the M6 placeholder city view.

## Repository and toolchain

- Connect origin to the requested victoria repository. Preserve any existing history; the remote currently has no refs.
- Use the user's existing Git identity. Commit and push to main as explicitly requested in the follow-up; use ordinary author metadata.
- Exclude generated binaries, editor caches, secrets and machine-specific paths. Keep project files and commit metadata free of branding.
- Install or locate .NET 8 and Godot 4 .NET before claiming executable validation. Neither executable is currently available on PATH.

## M0: solution and deterministic state

Create Victoria.sln, src/Sim, src/Sim.Cli, src/Sim.Tests and game. Enable C# 12 and nullable; Sim must not reference Godot. Add typed definition loading with snake_case JSON names, reference validation and actionable file errors. Add seedable serializable SimRandom, SimState and TickRunner with the fourteen explicitly ordered systems. Monetary balances use long; calculations use double.

Verification: loader rejects duplicate IDs and broken references; equal seeds produce equal sequences; a one-year CLI run performs 52 ticks. Malformed CLI values return a nonzero exit code with usage.

## M1: six-good economy

Populate all section 14 definitions exactly, including the seven population cohorts, building levels and the 40 percent workforce ratio. Implement employment, production, needs substitution, market pricing, settlement, wages and four-week wealth updates as separate Step systems. Prevent negative population, nonfinite prices and spending money twice. Preserve rounding remainders when converting monetary calculations to long.

Test the price formula at balance, zero-sided orders and both clamps; ten-percent weekly smoothing; substitution shares and rich preferred-good floor; two-week and four-week wealth updates and 1–99 bounds. Run ten years and export invariant-culture prices.csv and pops.csv. Check oil scarcity, grain supply, fish supply and poor household substitution against the acceptance criteria. Report disagreements in the supplied calibration rather than silently changing section 14.

## M2: balance runner

Implement balance --years 100 --seeds 20 with per-seed and aggregate output, elapsed time and failure exit status. Stream statistics so century-long runs do not retain every cohort snapshot. Check finite values, price bounds, population survival and treasury overflow. Record explicit diagnostic thresholds where the specification does not quantify population collapse or treasury explosion.

Verification: two runs with the same seed and commands yield byte-identical reports; different seeds can diverge when random systems are active; deliberately invalid states fail the balance report.

## M3: storage and trade

Add owned warehouses, capacity, storable-good validation, spoilage, harvest scheduling and buy/sell commands. Implement price ceilings, reduced legal supply and untaxed black-market demand. Add Istanbul and Venice routes with freight, customs, export prohibitions, winter capacity and owned ships. Declare provisional external price tables in data, with TODO(spec) notes for unanswered historical calibration.

Test conservation of stock, warehouse overflow, spoilage, zero-capacity routes, trade direction, winter capacity, ceilings and export restrictions. Run M2 and preserve its report.

## M4: population and government

Add fourteen professions, five millets and six estates from the specification. Implement exemptions, customs treaty overrides, tithe, annual cizye, guild dues, tax farming, annual remittance, debt and army procurement. Estate power derives from weighted population wealth plus institutional power. Satisfaction moves at most two points per week. Implement migration, ownership and monthly investment forecasts with permit commands; a player may directly commission only public works.

Test treaty customs immunity to ordinary rate changes, annual tax timing, three-year tax-farm expiry, remittance failure chain, money conservation, migration rounding and investment forecasts without mutating the real state. Run M2.

## M5: events

Implement all nine condition types and ten effect types, date windows, monthly selection and at most one crisis card per month. Pending crises pause advancement until an option command resolves them. Effects that expire must persist correctly through saves. Encode the eight specified historical events, with explicit TODO(spec) markers for unsupplied numeric tuning; do not invent forty events.

Test each condition/effect, inclusive date windows, deterministic selection, crisis pause and resume, repeated selection prevention and modifier expiry. Run M2.

## M6: Godot interface and persistence

Build a fixed-camera placeholder city with selectable slots. Add Turkish top-bar date, season, treasury delta, currency, population, estates and pause/1x/2x/4x controls. Add market, budget and decisions tabs, twelve-week price histories, detail panel, overlays, investment permits and modal crisis cards. Send all actions through PlayerCommand. Start paused without an initial crisis. Decision forecasts use copied simulation state.

Add versioned JSON save/load, definition compatibility checks and atomic file replacement. Test save/load continuation against an uninterrupted run, including random state, pending crises, effects, ownership and outstanding permits. Build the Godot C# project and exercise the scene in the editor before claiming UI validation.

## M7: content waves

Expand JSON in order: textiles, crafts, construction, export/luxury, services. Validate all IDs, recipes, workers, substitution groups, slots and owner types after each wave. Keep period-sensitive unlocks in dated data. The category list claims 66 goods but its counts total 66 while the listed raw-material entries need individual auditing; the canonical catalogue must be checked before claiming completeness.

Run M2 after each wave. Preserve the original six-good scenario as an acceptance fixture.

## M8: artwork boundary

Deliver the functional placeholder scene in M6. Record the city-background, building-sprite and interface-skin asset contract, including slot alignment and resource paths. Final painted artwork and sound require the separate art brief explicitly deferred by the supplied design.

## Final review

Run dotnet test, Release builds, one-year smoke run, ten-year acceptance run and the hundred-year twenty-seed balance run. Check Godot import/build and save/load interaction. Scan tracked content and proposed commit messages for prohibited branding and local paths. Review git diff and list any unverified checks accurately. Commit and push using the user's configured identity, as requested in the follow-up.

## Revised specification: external markets, law and tenure

1. Extend definitions with jurisdiction-specific rules and goal cards. Validate rule enforcement levels, goods, estate references and goal rewards. Add five goods to reach 71; add eleven external market records with directional goods, opening years, transit delays, intermediary markup, fixed historical closures and the approved M3 prices. Keep unspecified price tables explicitly provisional.
2. Extend route state with random-walk external prices, deterministic annual inflation, transit cargo and legal/smuggled volumes. Indirect routes use no direct ships and deliver only after their delay. Record realized customs only on legal cleared trade and preserve cargo/random state in saves. Test seeded prices, inflation, deadlines, closure dates and the 1612 opening.
3. Add rule enforcement state: lax/normal/strict commands adjust enforcement only. Run configurable costs, opinion effects, inspection risk, smuggling, fixed-price provisioning quotas, migration friction and legal lending rates. Restrict protected treaty customs and inalienable foundation property. Add rule controls and inspection/quota summaries to decisions. Test immutable treaty rates, illicit trade tax exemption, costs/risk and quota accounting.
4. Add reputation, three-year tenure reviews, immediate dismissal below ten, review dismissal below thirty, optional simultaneous data-driven goal cards and score components. Persist review checkpoints for Normal mode; Iron mode cannot reload dismissal. End in 1700 with score/history and allow an explicit free-play command. Test thresholds, exactly-once rewards, checkpoint continuation and save/load.
5. Replace the old two-remittance dismissal rule and tests with the revised reputation rules. Run the complete suite and full CI; distinguish calibration failures from technical failures without weakening the balance assertions.
