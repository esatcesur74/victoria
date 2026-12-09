# Event authoring and game settings

The event JSON contract is [schemas/event.schema.json](schemas/event.schema.json). The loader validates event settings, variant counts and severity, condition types, numeric thresholds and referenced goods/estates. Existing event files need no changes.

Conditions are ANDed and use strict comparisons. Reuse `price_above` / `price_below` (`good`, `value`), `zumre_below` (`zumre`, `value`), and `treasury_below` (`value`). New counterparts are `zumre_above` and `treasury_above`. Population uses `population_above` / `population_below` and `value` in people.

`granary_fill_above` / `granary_fill_below` compare total stock against total capacity of completed warehouses, including producer-owned stock. Warehouses without an associated building are available immediately. An empty warehouse system has fill ratio zero. `frankish_trade_share_above` / `frankish_trade_share_below` compare the Frenk routes' absolute settled import plus export quantities against all routes' absolute settled quantities for the latest week. No settled trade means share zero. Both ratio thresholds range from 0 to 1.

An optional `variants` array has two or three objects such as `{"text":"A severe shortage.","severity":1.5}`. The engine selects uniformly with `SimRandom` when the crisis opens, saves the index, displays that text and applies the severity to whichever option the player selects. Severity defaults to 1 and must be positive. Treasury, estate opinions, added population size, loss percentages and building destruction scale by severity. Percentages clamp to 0–1; population sizes truncate to whole people. Multipliers scale their distance from 1 (`1 + (multiplier - 1) * severity`, floored at zero). Durations, flags, bans, and population attributes stay as authored. Events without variants use their original text/effects and consume no extra random draw.

`PlayerCommand("event_mode", Value: N, Choice: "alternative")` selects alternative history before play; `historical` is the default. N is an integer from 0 through 100, default 5 in the CLI. Historical-event schedules are drawn once in ordinal ID order through `SimRandom`: a uniform integer offset from -N through +N shifts both date-window bounds, and a separate draw skips the event when below its `skip_chance` (default 0). Skipping is permanent for that playthrough, including recurring historical events. A shifted window outside the simulated century may never occur. Nonhistorical events retain their original windows and probability. Historical mode ignores shifts and skip probabilities. Route opening/closure dates remain the existing independent economic data.

CLI example: `dotnet run -c Release --project src/Sim.Cli -- run --years 100 --policy trade --event-mode alternative --event-shift-years 10`. Loading a save retains its event settings; CLI event-setting overrides with `--load` are rejected. Event history mode is separate from the existing normal/iron retry setting. The Godot event card renders the saved variant text.

Save envelope version 2 persists event mode, N, one-time schedules and pending variant index, alongside RNG state. Version 1 migrates using historical defaults without consuming randomness. Review checkpoints also retain these fields.

## Round 8

The new drought event draws once in spring (week index 15), before grain harvest (25), in historical and alternative modes. Annual probability is 1-exp(-12/48), approximately 22.12%. Saved DroughtSeed and year determine the draw without advancing legacy/economic randomness. A pending earlier crisis skips that year's draw.

Exposure is wheat/barley base-price recipe output value divided by all completed-building recipe output value, avoiding seasonal zeros. Crop damage is 0.02 + 1.5 * exposure squared (maximum 95%); provisioning costs scale with grain farm jobs and exposure squared. Grain harvest damage expires after the next harvest; the bounded price shock expires thirteen weeks later. Original bad_harvest effects stack independently; other crops are unaffected.

Turkish choices open stocked granaries, buy imports (four-week arrival), or petition Istanbul (thirteen-week arrival, lower expense, reputation cost). Insufficient granary stocks cause peasant unrest and reputation loss. Existing cargo settlement and disaster relief apply. Save version 5 remains supported: older saves default the climate seed to 1, with explicit content/checkpoint migration.
