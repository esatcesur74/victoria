# Numerical assumptions and content limits

This implementation targets SPEC.md milestones M0–M7 and the M6 placeholder city view. Final M8 artwork, building sprites, audio and interface skins await a separate art design.

- TODO(spec): External prices are not finalized. City JSON prices for Istanbul and Venice are provisional balance values.
- TODO(spec): Unapproved numerical effects for the eight events remain provisional JSON data. Celali migration population/treasury effects come from the design. The rest of the roughly forty-event pool is unwritten.
- TODO(spec): The unspecified opening treasury uses 250,000 akçe (Ottoman silver coin). Opening business cash and owner wealth are also provisional.
- TODO(spec): Adult male cohorts were not supplied; cizye (non-Muslim poll tax) uses 25% of total population. Exemptions and Frenk müstemen (foreign protected merchant) status are evaluated separately.
- TODO(spec): The original design omitted numerical promotion/demotion rules. Wealth, wages and migration are calculated; subsequent workforce revisions add explicit training, as recorded in BALANCE_PATHS.md.
- TODO(spec): Guild competition and pressure on coffeehouses are supported; the exact law tree is unspecified.
- TODO(spec): The original irsaliye (annual remittance) assumption was 500 akçe. Later revenue-based calibration supersedes it; see BALANCE_PATHS.md. The new reputation and three-year review rules replace the old two-year dismissal assumption.
- TODO(spec): Grain harvests use week 26 and olives week 41 in calendar notation. Annual yields are 52 times weekly yields. Opening stocks supply the city until the first harvest.
- TODO(spec): Additional recipes, scales and prices make no historical measurement claim. Gunpowder requires state ownership; tobacco is available from 1610. Raw silk, coffee and some luxuries come from external markets.

## Tensions in the acceptance data

1. Bakeries consume 1,080 flour. Financing farmers, millers and bakers from one chain does not automatically guarantee the 22–24 akçe farmer wage in section 14. Wages adjust at most 2% weekly with profit; reports show the calibration outcome.
2. Substitution also makes flour and barley available to households. The acceptance calculation of 1,200 bread, assuming all flour reaches bakeries, must be retested with household flour demand.
3. The treasury pays the port's 76 hamal (porters). Full-system runs may have deficits until the tax base, opening wealth and remittance are calibrated. The balance runner does not report dismissal as success.

## Asset contract

Every building and ship has an `owner_id`. City slots have normalized `x/y` coordinates and types. Final backgrounds must use the same fixed camera. Building sprites align with slot centers; dates, prices and decisions are not embedded in image files. Replacing artwork therefore does not change simulation or interface logic.

## Verification environment

Windows Smart App Control blocked locally compiled unsigned DLLs during earlier verification. No security setting was changed. Build and runtime verification are reported separately; GitHub Actions runs xUnit and CLI checks on Linux. Later successful local executions are recorded in PROGRESS.md.

## Assumptions for the revised specification

- There are 71 goods and 11 markets. Flax, silver, rhubarb, gum arabic and glass beads mentioned in section 15 are outside the 71-good catalogue; no recipe or route references were invented for them. Expansion requires a design decision.
- TODO(spec): M3 Istanbul/Venice prices are used exactly. Other unapproved tables are provisional derivatives of base prices. Annual inflation is 1.5%, within the approved 1–2% range.
- TODO(spec): India uses a 12-week delay, China 24 and the trans-Saharan route 20. India's delay is within the approved 8–16 weeks; other delays and intermediary margins are provisional.
- TODO(spec): The three `memnu_meta` enforcement levels originally copied the supplied example. Other laws' costs, satisfaction, quotas and inspection numbers were unspecified and remain provisional. Later tuning is documented separately.
- TODO(spec): Provisioning quotas and fixed prices, reputation rewards/penalties and score weights are provisional. Dismissal thresholds 10/30 and the three-year term are approved values.
- At most three goal cards may be active; the cap and numerical rewards are adjustable. The full forty-event pool still needs prose and numbers; the existing eight events are retained.
- Harvests are not compulsorily sold to warehouse owners. Producer lots remain in physical custody; producer sales go to the producer and sales of warehouse-owned stock go to the warehouse owner. Custody does not force an advance treasury payment or create an artificial shortage.
- Balance calibration: initial annual quotas of 2,000/1,000/200 units nearly exhausted Istanbul's roughly 3,414-unit annual route capacity and became unsustainable after market rationing. With no approved numbers, provisional opening quotas were set to 1,000 wheat, 500 barley and 100 oil. Annual CSVs report quota fulfillment separately.
