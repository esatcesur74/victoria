# Round 5, step 1

Strict treaty-customs enforcement costs a provisional 250 akçe/week, up from 40. Only the trade administrator selects this setting; all other policy choices, tariffs, recipes, scoring, dismissal thresholds and random draws are unchanged. The catalogue migration target was updated with the exact round-4 catalogue added to its supported sources.

Release solution build: zero warnings/errors. Release tests: 157 passed, zero failed. All four historical paths completed seeds 1-20 with 100 years requested. Early-dismissal batches return exit code 1 normally; survival uses reached_1700.

Trade survival is 5%, wheat leads 19/20 seeds, and the median score ratio is 1.5734. These miss the trade survival, trade-good leadership and ratio targets. Grain 75%, craft 50% and smuggler 20% match round 4; their balance CSVs remain unchanged. The office expense exhausts trade reserves before most textile chains mature. This coefficient is superseded by step 2.

Resume: step 2 repeats all four batches at 145 akce/week, halfway between 40 and 250 as requested. Inherited reports at 80 and 75 were inspected before replacement; they showed trade survival of 50% and 60%, with cloth leading 10 and 11 seeds respectively. They support selection of the last coefficient but are superseded by the resumed evidence.

Evidence: summary.md, four policy CSVs and building-mix.csv here; complete reports under reports/round5-step1/ and console logs at reports/round5-step1-<policy>.log. Reproduce summaries with node reports/round5-summary.cjs 1.
