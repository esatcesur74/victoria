# İzmir 1600: Economic Simulation Design Specification (v0.1)

## 0. Invariants

1. **Historical fidelity:** Goods, occupations, institutions and events must fit the Ottoman Aegean of 1600–1700. Do not add anachronisms such as joint-stock corporations, the later ayan class or railways.
2. **Engine independent of Godot:** `Sim` is a pure C# (.NET 8) library without Godot references. Godot handles display and input.
3. **Data driven:** Goods, buildings, production methods, occupations, cities and events live in JSON. New content means new JSON, without code changes.
4. **Deterministic:** The same seed and player inputs produce the same result. All randomness passes through `SimRandom(seed)`.
5. **Headless execution:** A CLI must run 100 simulation years in seconds for balance testing.

## 1. Overview

- **Genre:** A deep Victoria 3-style economic simulation at single-city scale.
- **City:** İzmir, starting in 1600 as a town of about 2,000 people. The period ends in 1700. Later cities can be added as data.
- **Player role (v1):** City administrator combining kadı (judge) and voyvoda (fiscal administrator) powers. Guide the economy through taxes, narh (official price ceilings), customs, permits, public investment and guild rules. Merchants and vakıf (endowment) owners establish businesses.
- **Player role (v2, later):** Merchant mode replaces one simulated investor. Every building and ship therefore carries an `OwnerId` from v1 onward; the player becomes an `Owner`.
- **Platform:** PC / Steam. **Engine:** Godot 4 (C#).
- **Visual direction:** Victoria-style panels and tables with a fixed-camera painted/pre-rendered city view. No free 3D camera. Building sprites occupy slots in the city image.

## 2. Repository layout

```
/SPEC.md
/src/Sim/                 pure C# engine, no Godot
  Core/                   SimState, Tick, SimRandom, Ids
  Data/                   JSON loaders and definition classes (Def)
  Economy/                Market, Pricing, Production, Consumption, Wages
  Population/             Pop, Needs, Migration
  Politics/               Zumre (estates), Laws/Policies
  Events/                 EventEngine, condition evaluation
  Trade/                  TradeRoute, ExternalMarket
  Save/                   JSON save/load
/src/Sim.Tests/           xUnit tests
/src/Sim.Cli/             headless runner and CSV balance reports
/game/                    Godot 4 C# project referencing Sim
/data/
  goods.json
  buildings.json
  production_methods.json
  professions.json
  millets.json
  needs.json
  zumre.json
  events/*.json
  cities/izmir_1600/city.json
  cities/izmir_1600/slots.json
```

## 3. Time

- **Base tick: one week.** Calculate the economy weekly.
- **Month (4 weeks):** Check events; at most one crisis card.
- **Season (13 weeks):** Harvest and sea trade season; sea routes have 50% winter capacity.
- **Year (52 weeks):** Close the budget, send irsaliye (annual tax remittance) to Istanbul and process major historical events.
- Speeds: paused, 1×, 2×, 4×. Previews work while paused.

## 4. Data definitions (JSON schemas)

All IDs use English `snake_case`; display names are Turkish `name` fields. The following examples preserve data keys; their explanatory text is English.

### 4.1 Good (`goods.json`)

```json
{ "id": "wheat", "name": "Wheat", "category": "food_raw",
  "base_price": 12, "storable": true, "spoil_rate_weekly": 0.002,
  "substitution_group": "staple_grain", "substitution_weight": 1.0 }
```

`category`: food_raw, food_processed, textile, craft, construction, export_luxury, import, service.

### 4.2 Building (`buildings.json`)

```json
{ "id": "flour_mill", "name": "Mill", "sector": "food",
  "build_cost": { "timber": 40, "stone": 30 }, "build_weeks": 12,
  "slot_types": ["riverside", "urban"], "workforce": { "kalfa_cirak": 4, "esnaf_ustasi": 1 },
  "production_methods": ["water_mill", "wind_mill"], "owner_types": ["merchant", "vakif", "state"] }
```

### 4.3 Production method (`production_methods.json`)

Like Victoria 3: weekly inputs, outputs and workforce changes per building level.

```json
{ "id": "water_mill", "name": "Water mill",
  "inputs": { "wheat": 10 }, "outputs": { "flour": 9 },
  "workforce_mult": 1.0, "requires": { "slot_type": "riverside" } }
```

### 4.4 Occupation (`professions.json`)

Fourteen occupations: `ciftci, irgat, coban, balikci, hamal, gemici, kalfa_cirak, esnaf_ustasi, tuccar, frenk_tuccar, sarraf, ulema, asker, multezim`.

Period terms: çiftçi (farmer), irgat (laborer), çoban (shepherd), balıkçı (fisher), hamal (porter), gemici (sailor), kalfa/çırak (journeyman/apprentice), usta (master artisan), tüccar (merchant), Frenk (Western European), sarraf (money changer), ulema (religious scholars), asker (soldier), mültezim (tax farmer).

```json
{ "id": "hamal", "name": "Porter", "legal_status": "reaya", "base_wage": 2,
  "tax_exempt": false, "zumre_weights": { "koyluler": 0.3, "loncalar": 0.2 } }
```

`legal_status`: askeri (service estate), reaya (tax-paying subjects), mustemen (protected foreign resident).

### 4.5 Millet (`millets.json`)

Millet (religious community): `muslim, rum, ermeni, yahudi, frenk` (Muslim, Greek Orthodox, Armenian, Jewish, Western European). Fields: `pays_cizye` (boolean; cizye is the non-Muslim poll tax), `customs_rate_override` (Frenk ahidname, or commercial treaty, customs rate), `trade_network_bonus` (for example, Armenian Persian caravans and Greek Aegean shipping).

### 4.6 Needs (`needs.json`)

Three wealth-based tiers; each need consumes a substitution group.

```json
{ "id": "staple_food", "tier": "basic", "group": "staple_grain",
  "per_capita_weekly_by_wealth": [[1, 0.9], [30, 1.0], [70, 1.1]] }
```

- **basic:** staple_grain (bread/barley/bulgur/millet), clothing_basic (cloth/aba, a coarse woolen cloth), fat (olive oil/tallow), salt, fuel.
- **daily:** soap, footwear, fish_cheese, coffeehouse, bathhouse, candles.
- **luxury:** silk_cloth, broadcloth, carpet, sugar, spices, glass.

### 4.7 Zümre (`zumre.json`)

Zümre (estate or interest group): `ulema, yeniceri, loncalar, tuccarlar, frenk_konsolosluklari, koyluler` (scholars, janissaries, guilds, merchants, foreign consulates, peasants).

```json
{ "id": "yeniceri", "name": "Janissary corps",
  "power_sources": ["pop:asker"], "likes": ["wages_paid_on_time", "low_bread_price"],
  "dislikes": ["coin_debasement", "guild_competition"],
  "bonus_if_satisfied": { "order": 0.2, "corsair_defense": 0.3 },
  "cost": { "mubayaa_discount": 0.25, "mubayaa_goods": ["wheat", "flour", "cloth"] },
  "revolt_threshold": 20 }
```

### 4.8 City (`cities/<id>/city.json`)

Opening date, population cohorts, buildings, slots, external markets and routes, city-specific events and map/background asset path.

### 4.9 Event (`events/*.json`)

```json
{ "id": "celali_migration", "title": "Celali refugees",
  "date_window": ["1600-01", "1610-12"], "mtth_months": 18,
  "conditions": [ { "type": "date_in_window" } ],
  "text": "Peasants fleeing Anatolia arrive at the city gates.",
  "options": [
    { "label": "Admit them; open an inn and endowment kitchen",
      "effects": [ { "add_pop": { "profession": "irgat", "millet": "muslim", "size": 300, "wealth": 8 } },
                   { "treasury": -800 }, { "zumre": { "ulema": 5 } } ] },
    { "label": "Close the gates",
      "effects": [ { "zumre": { "koyluler": -10, "ulema": -5 } } ] } ] }
```

Condition types (v1): `date_in_window`, `price_above`, `price_below`, `zumre_below`, `treasury_below`, `stock_below`, `pop_wealth_below`, `season_is`, `flag_set`. Effects: `treasury`, `zumre`, `add_pop`, `remove_pop_pct`, `modifier` (timed multiplier), `set_flag`, `destroy_buildings_pct`, `ban_good`, `route_capacity`.

## 5. Economic engine (hybrid model)

**Core idea:** Victoria 3's weekly snapshot market plus city-specific storage, seasonal harvests and price ceilings.

### 5.1 Weekly tick order (fixed)

1. **Modifiers and seasons:** Remove expired effects.
2. **Production:** Selected methods create input demand and output supply, scaled by occupancy (workers / required workers). Input shortages reduce output proportionally (5.4).
3. **Harvest:** Agricultural buildings produce seasonal output at once in harvest weeks; it enters warehouses (5.5).
4. **Consumption:** Cohorts calculate wealth-based baskets and allocate within substitution groups by price and availability (5.3).
5. **Warehouse flows:** Add player-selected buy/sell orders.
6. **Foreign trade:** Determine route imports/exports from local/external price gaps (5.6). Customs accrue to the treasury.
7. **Prices:** Calculate prices from buy/sell orders (5.2), then apply price ceilings (5.7).
8. **Settlement:** Buildings receive output revenue and pay for inputs.
9. **Wages:** Buildings pay workers. Wages adjust with profit by at most ±2% weekly.
10. **Taxes:** Customs, öşür (agricultural tithe), cizye, guild dues and tax-farm proceeds reach the treasury (6).
11. **Population:** Income minus expenses changes wealth (5.8); update satisfaction, migration and occupational mobility.
12. **Estates:** Recalculate power and satisfaction (7).
13. **Investment:** Merchants and endowments propose profitable buildings (8).
14. **Statistics:** Record prices, population and treasury for charts and CLI reports.

### 5.2 Price formula (Victoria 3 structure)

```
ratio = (buy - sell) / max(min(buy, sell), ε)
price = base_price * (1 + 0.75 * clamp(ratio, -1, 1))
```

Prices stay within 25–175% of base. Applied prices move at most ±10% weekly to avoid sudden jumps (`price_smoothing = 0.1`).

### 5.3 Substitution

Each good's weight in a need group is `w = substitution_weight * availability / price`. Divide demand by these weights. Poor cohorts substitute freely; wealth ≥50 requires at least 50% of the preferred good, such as bread rather than barley.

### 5.4 Input shortages

`supply_ratio = sell / buy`. Below 0.5, output of buildings using that input is multiplied by `supply_ratio / 0.5`. Otherwise scarcity only raises prices, as in Victoria 3.

### 5.5 Warehouses and stocks

- State and endowment warehouses have capacities and owners.
- Storable goods decay weekly by `spoil_rate_weekly`.
- Harvest enters storage and is released through weekly sell orders at the player's chosen rate.
- Open, close or fill warehouses to manage scarcity crises.

### 5.6 Foreign trade

- External markets live in `city.json` (full list in section 15), with fixed or slowly fluctuating good prices and capacities.
- Weekly volume: `volume = capacity * clamp((external_price - local_price) / local_price, -1, 1)`; positive means exports. Freight and customs reduce the gap.
- Route capacity depends on ships, seasons, corsair risk and war/blockade modifiers.
- Export bans can close a good's exports, such as wheat during famine. Merchants and foreigners dislike them.

### 5.7 Narh (price ceilings)

- The player sets ceilings on bread, flour, meat, olive oil, soap and coffee in v1.
- If `price > ceiling`, apply the ceiling. Willing supply falls by `ceiling / price`; 30% of unmet demand enters the untaxed black market at the free price, angering guilds and scholars.
- Lower artisan profits anger guilds. Low prices please peasants and janissaries.

### 5.8 Population wealth

- Wealth is an integer from 1 to 99. Divide weekly net income (wages minus needs and taxes) by cohort size.
- Positive net income raises wealth by one every four weeks, within its cap; negative income lowers it by one. Baskets grow with wealth (`needs.json`).
- Satisfaction (0–100) weights basic fulfillment 60%, daily fulfillment 25% and estate effects 15%.
- Persistently sub-30 satisfaction causes 0.5% weekly emigration. Well-paid jobs attract migration in addition to Celali migration events.

## 6. Taxes and treasury (period institutions)

- **Customs:** A share of import/export value. Frenk merchants pay a low fixed treaty rate that the player cannot change.
- **Öşür:** Agricultural output share in kind or cash.
- **Cizye:** Fixed annual charge per non-Muslim adult male.
- **Guild dues / ihtisap (market levy):** A small share of artisan sales.
- **İltizam (tax farming):** Auction a revenue stream, such as customs, to a mültezim for three years. Receive cash up front; the farmer keeps surplus and pressures subjects, reducing satisfaction. This connects to merchant mode.
- **İrsaliye:** Originally a fixed year-end remittance to Istanbul. Nonpayment triggers inspection and possible dismissal. Later fiscal revisions below supersede the fixed amount.
- **Akçe (Ottoman silver coin) debasement:** Period events reduce currency value and affect prices and wage expectations.
- Borrow from money changers at interest; interest crises can occur.

## 7. Estates

- **Power:** Weighted sum of affiliated cohorts' size × wealth, plus institutional power such as janissary arms or scholars' courts.
- **Satisfaction:** Weekly evaluation of likes/dislikes and events, changing by at most ±2 per week.
- **Benefits and costs:** Satisfied, powerful estates apply `bonus_if_satisfied`; costs persist. Janissaries demand mübayaa (compulsory procurement) at a 25% discount on selected army goods. Artisans bear the loss unless the treasury subsidizes it. Scholars pressure coffeehouses and wine trade. Guilds require satisfaction ≥50 to change methods. Foreigners bring low customs but strong export demand.
- Below `revolt_threshold`, relevant crisis events become eligible.

## 8. Investment (merchants and endowments)

- Monthly, owners with sufficient cash evaluate buildings.
- Candidate score = forecast weekly profit / construction cost. Recalculate formula 5.2 with the building's added supply/demand, like Victoria 3 previews.
- The player approves, rejects or conditionally permits proposals, for example with tax exemption. Public works (port, warehouse, caravanserai, waterway) are built directly.
- Community networks weight preferences: Armenian silk/caravans, Greek shipping/soap, Jewish money changing/credit/dyeing. Weights live in data.

## 9. Content scope

### 9.1 Goods (66 originally targeted, in waves)

- **Agriculture/raw materials (15):** wheat, barley, millet, olives, grapes, figs, cotton, wool, sesame, tobacco, opium, valonia, madder, hemp, honey.
- **Livestock/marine (6):** sheep, raw hides, fish, milk, beeswax, tallow.
- **Natural resources (5):** timber, stone, clay, salt, charcoal.
- **Food processing (9):** flour, bread, bulgur, olive oil, raisins, dried figs, wine, pekmez (grape molasses), cheese.
- **Textiles (8):** cotton yarn, cloth, wool yarn, aba, silk cloth, dye, rope, sailcloth.
- **Crafts (8):** tanned leather, shoes, soap, candles, bricks/tiles, pottery, tools, copperware.
- **Heavy/state (2):** ships, gunpowder (state monopoly).
- **Imports/luxuries (10):** raw silk, rice, coffee, sugar, pepper/spices, English broadcloth, Venetian glass, paper, iron, Uşak carpets.
- **Services (3):** transport, coffeehouse, bathhouse.

### 9.2 Event pool (v1 target about 40; first 8)

Celali migration (1595–1610), recurring plague, Tuscan/Maltese corsairs, akçe debasement after 1585, Murad IV's tobacco/coffeehouse ban (1633), Cretan War and Venetian blockade (1645–1669), major İzmir earthquake (1688), drought/locusts/bad harvests (seasonal).

## 10. Interface (Godot)

- **Top bar:** Date/season, treasury/weekly change, currency value, population, six estate satisfaction icons and speed controls.
- **Left tabs:** Market (goods, prices, twelve-week sparklines, supply/demand), Budget, Decisions (taxes, ceilings, export bans, warehouses).
- **Center:** Fixed painted city view with building sprites in slots. Overlays: prices, communities, satisfaction, ownership.
- **Right panel:** Selected building/cohort/estate details: owner, workers, method, profit and wages.
- **Bottom:** Event cards and notifications; crises pause the game.
- **Previews:** Decision controls show estimated price/estate effects using calculation 5.2.

## 11. Milestones

**M0 · Skeleton**
.NET solution with `Sim`, `Sim.Tests`, `Sim.Cli`; Godot `game/`; JSON loader, `SimState`, `SimRandom`, empty weekly steps. CLI `sim run --city izmir_1600 --years 1` works.

**M1 · Market core (six food goods)**
Wheat, barley, flour, bread, fish, olive oil; farms, mills, bakeries, fishing, oil presses; farmers, fishers, apprentices/journeymen, master artisans and porters. Use section 14 data. Steps 2, 4, 7, 8, 9, 11 (5.2, 5.3, 5.8). Test pricing, substitution and wealth. A ten-year CLI run writes `prices.csv` and `pops.csv`.

**M2 · Balance runner**
`sim balance --years 100 --seeds 20` reports prices within 25–175% of base, population survival and bounded treasury. Every later milestone must pass.

**M3 · Hybrid layer**
Storage/decay, seasonal harvests, ceilings/black markets, Istanbul/Venice routes, export bans and customs.

**M4 · Society and politics**
Fourteen occupations, five communities, poll and other taxes, six estates, procurement, tax farming, migration, investment and permits.

**M5 · Events**
Condition/effect types, eight historical events and monthly crisis cards.

**M6 · Godot interface (placeholder art)**
Top bar, side panels, event cards, overlays, flat-color city background, slot rectangles and save/load.

**M7 · Content waves**
Textiles → crafts → construction → exports/luxuries → services; run M2 after each wave.

**M8 · Art**
Painted city background, building sprites and interface skins; separate work with a later design board.

## 12. Code conventions

- C# 12, nullable enabled. Use `double`, not `float`, in `Sim`. Store akçe as integer `long`.
- Each system has one class and `Step(SimState s)` method; `TickRunner` lists the order explicitly.
- Godot reads simulation state and sends `PlayerCommand` objects for decisions, supporting merchant mode and replay.
- Unit-test every new formula.

## 13. Open design questions

- Complete prose and numerical effects for forty events.
- Complete price tables for eleven foreign markets; Istanbul/Venice suffice for M3.
- Detailed art and audio direction.

## 14. M1 data: opening İzmir 1600 (approved)

Historical small town, initially paused without a crisis, following Victoria's model.
Unit: one grain unit supplies one person's weekly bread need (about 3.5 kg). Prices are akçe per game unit.

### 14.1 Goods

| id | name | base_price | substitution group | weekly per capita |
|---|---|---|---|---|
| wheat | Wheat | 6 | — (input) | — |
| barley | Barley | 4 | staple_grain | within group |
| flour | Flour | 8 | staple_grain | within group |
| bread | Bread | 10 | staple_grain (preferred) | group total 1.0 |
| fish | Fish | 12 | fish_cheese | 0.15 |
| olive_oil | Olive oil | 15 | fat | 0.10 |

### 14.2 Buildings (per level, weekly)

| id | workers | inputs | outputs |
|---|---|---|---|
| wheat_farm | 10 ciftci | — | 40 wheat |
| barley_farm | 10 ciftci | — | 50 barley |
| olive_grove_press | 10 ciftci | — | 25 olive_oil |
| water_mill | 4 kalfa_cirak | 200 wheat | 180 flour |
| bakery | 1 esnaf_ustasi + 4 kalfa_cirak | 90 flour | 100 bread |
| fishing_boat | 5 balikci | — | 15 fish |
| port | 76 hamal (fixed; no M1 production; treasury pays wages) | — | — |

### 14.3 Opening cohorts (40% worker ratio)

| occupation | community | people | workers | wealth |
|---|---|---|---|---|
| ciftci | muslim | 800 | 320 | 18 |
| ciftci | rum | 475 | 190 | 20 |
| balikci | rum | 250 | 100 | 22 |
| hamal | muslim | 190 | 76 | 12 |
| kalfa_cirak | muslim | 180 | 72 | 25 |
| esnaf_ustasi | muslim | 18 | 7 | 45 |
| esnaf_ustasi | rum | 12 | 5 | 45 |
| **total** | | **1,925** | **770** | |

### 14.4 Opening buildings (levels)

wheat_farm 30, barley_farm 16, olive_grove_press 5, water_mill 6, bakery 12, fishing_boat 20, port 1.

### 14.5 Expected balance (test targets)

- Grain: 1,200 bread + 800 barley = 2,000 against about 1,925 demand: small surplus, bread near base price.
- Fish: 300 / 289, balanced.
- Olive oil: 125 / 193, deliberately scarce: price above base and first investment an oil press.
- Farmer workers earn about 22–24 akçe/week; feeding a family bread costs about 25, encouraging poorer farmers to substitute barley.

M1 acceptance: these four behaviors appear in ten-year CLI reports.

## 15. External markets (approved)

Eleven markets. Distant markets have no direct ship route: goods pass through intermediaries, arrive after `delay_weeks` and incur `markup` at each intermediary.

| id | market | route | buys from İzmir | sells to İzmir | special |
|---|---|---|---|---|---|
| istanbul | Istanbul | sea | wheat, barley, olive oil, raisins, soap | coffee, sugar, rice, gunpowder | provisioning quota, procurement |
| venice | Venice | sea | cotton, raisins, raw silk, valonia, beeswax | glass, paper, silk cloth | closed 1645–1669 |
| marseille | Marseille | sea | cotton, yarn, raw silk, valonia | wool cloth, dye | treaty customs |
| london | London (Levant Company) | sea | raisins, raw silk, yarn | English broadcloth | treaty customs |
| amsterdam | Amsterdam | sea | raw silk, cotton, valonia | spices, wool cloth | opens 1612 |
| alexandria | Alexandria | sea | soap, timber, dried figs | rice, coffee, sugar, flax | high corsair risk |
| persia | Persian caravan | land | cloth, wool cloth, silver | raw silk | Armenian network bonus; interrupted by war |
| india | India | indirect via Red Sea–Cairo or Basra–Aleppo, 8–16 weeks | silver, wool cloth, coffee | Indian cotton cloth, indigo, pepper | intermediary markup |
| china | China | indirect via Persia/India | silver | porcelain, rhubarb | expensive, irregular |
| north_africa | Algiers, Tunis, Tripoli | sea | timber, cloth, gunpowder | grain, hides, oil, booty | corsair activity |
| sub_saharan | Sub-Saharan Africa | indirect via Cairo | cloth, copperware, glass beads | gold, ivory, gum arabic | gold affects money supply |

- Prices: weekly ±1% random walk, historical annual inflation trend of 1–2%, event shocks.
- Sea routes run at 100% March–October and 50% in winter.
- Catalogue: 71 goods, adding hint_cloth, indigo, porcelain, gold and ivory to section 9.1.

M3 opening external prices:

| good | İzmir base | istanbul | venice |
|---|---|---|---|
| wheat | 6 | 8 | 12 (prohibited → smuggled) |
| barley | 4 | 5 | — |
| flour | 8 | 10 | — |
| fish | 12 | 13 | — |
| olive_oil | 15 | 16 | 19 |

## 16. Rules (approved, provisional and subject to later revision)

**The law is fixed; enforcement belongs to the player.** Choose `lax`, `normal` or `strict` for each rule. Lax enforcement raises income/satisfaction but accumulates `inspection_risk`; strict enforcement improves order at the cost of revenue and estate satisfaction.

Each rule is a jurisdiction-specific file: `data/rules/<jurisdiction>/*.json`, initially `ottoman`, with future `venice`, `mughal`, etc.

```json
{ "id": "memnu_meta", "jurisdiction": "ottoman", "name": "Prohibited goods",
  "goods": ["wheat","barley","gunpowder","timber"], "applies_to_millets": ["frenk"],
  "enforcement": {
    "lax":    { "smuggling_share": 0.6, "bribe_income_pct": 0.05, "inspection_risk_weekly": 0.004, "zumre": {"tuccarlar": 2, "frenk_konsolosluklari": 3} },
    "normal": { "smuggling_share": 0.25, "inspection_risk_weekly": 0.001 },
    "strict": { "smuggling_share": 0.05, "enforcement_cost_weekly": 40, "zumre": {"frenk_konsolosluklari": -3, "tuccarlar": -2} } } }
```

The twelve v1 rules: memnu_meta (prohibited goods; smuggling proportional to price gaps), istanbul_iase (annual grain/oil quotas and fixed prices), narh_ihtisab, ahidname_customs (fixed), lonca_izni (guild permits), para_vakfi_faiz (legal 10–15% endowment lending), cizye, sarap (wine), ciftbozan_resmi (slows peasant migration), vakif_mali (inalienable endowment property), darphane_yabanci_gumus (lion-dollar inflows affect currency), iltizam.

Event pool (about 40): Nature (1688 earthquake, plague, drought, locusts, hard winter, bazaar fire); War (Persia 1603–1612/1623–1639, Crete 1645–1669, Dardanelles blockade 1648–1656, Holy League 1683–1699); Politics (Celali 1595–1610, janissary revolt, inspector, grand vizier's tax pressure, judge's dismissal); Economy (debasement, lion-dollar inflow, consulates, Dutch treaty 1612, silk price crash, Indian cloth imports); Society (Kadızadeli religious movement 1630s–1680s, 1633 tobacco/coffeehouse ban, Sabbatai Zevi 1665–1666); Maritime (Maltese/Tuscan raid, North African booty, storm, quarantine).

## 17. Winning and losing (approved)

- **The period ends in 1700** with population, wealth, trade, reputation and goal scores, a city narrative and charts. Free play is available afterward.
- **Reputation (0–100):** Standing with Istanbul. Missed remittances/quotas, major revolt, inspections and powerful estate complaints lower it. Successful fiscal/provisioning outcomes, goals and crisis management raise it.
- **Tenure:** Review every three years. Reputation <30 at review means dismissal and game over; reputation <10 causes immediate dismissal.
- **Goals:** Optional concurrent reward cards: attract a foreign consulate, reach 5,000 population, survive a plague year without famine, build a caravanserai plus bedesten (covered market), maintain provisioning during the Cretan War. Data: `data/goals/*.json`.
- **Modes:** Normal reloads the last review after dismissal; Iron makes dismissal final. Sandbox mode is deferred.

## Balance score revision

Score uses population + household wealth sum / 10 + settled trade quantity / 100 + reputation * 100 + goals + 1200 * log10(1 + max(0, treasury - debt) / 10000), truncated once. All numerical weights are provisional. Grain harvest damage applies to the next wheat and barley harvest at week 25, then expires. Save version 3 migrates earlier active damage.

## Fiscal difficulty revision

Remittance uses trailing assessed tax revenue, initially 55% and subsequently tuned to 10%, minimum 500 akçe. Wartime avarız (extraordinary cash levy), nüzul (grain requisition), relief, arrears, inspections and rebuilding follow the provisional formulas and revision history in docs/BALANCE_PATHS.md. Save version 4 migrates older fiscal ledgers at zero, preserving existing inspection findings as probation. Event option position never grants reputation.

## Workforce and demographic revision

Investors retain four ranked alternatives. Staffing checks expected occupied jobs, with at least half of candidate jobs staffable; forecasts account for wages, input shortages, sales and prospective export demand. Occupational training, apprenticeship and fractional vital/migration rates follow the provisional formulas in docs/BALANCE_PATHS.md. Save version 5 migrates state and checkpoints and supports the previous catalogue through an exact fingerprint upgrade. Disaster relief and inspection restitution are exposed in city decisions. Current measured survival and diversity results are recorded in BALANCE_PATHS.md; implemented rules alone do not establish that balance targets are met.
