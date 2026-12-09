# Round 8 step 4

Final calibration: the original bad_harvest data and its summer draws are restored. A separate drought event is appended after the existing events. Its spring annual draw uses a saved city seed mixed with the year and does not advance the economic/legacy event random stream; an independence regression failed before implementation. Older saves default this seed to 1.

Annual probability remains 1-exp(-12/48), approximately 22.12%. Exposure uses base-price weekly recipe output value share for wheat/barley. Harvest loss: clamp(0.02 + 1.5 * exposure squared, 0, 0.95); price basis increase: 0.8 * loss, within original price bounds. Granary expense: 300 + 120 * grain farm jobs * exposure squared. Existing summer harvest damage stacks independently. All four historical paths use seeds 1-20 and 100 requested years after the Release build.

Final survival: grain 75%, trade 45%, craft 55%, smuggler 35%; median scores 27386.5/21476/24482/20955; ratio 1.3069. Trade wheat leads 12/20 (cloth 8/20); craft cloth and wheat tie 10/20. Grain exceeds both preferred 55-60% and accepted 50-65%; trade is below 50-60% and misses trade-good leadership >=11/20. Craft, smuggler and ratio targets meet their bands. The four-step cap is exhausted; the combined balance target remains unmet. All 80 final runs pass price bounds, population-survival and finite-treasury checks; dismissals remain in score medians.

Final Release suite: 185 passed, zero failed. Coverage includes annual trigger/retrigger, seeded variation, independent draw stream, economic scaling, real harvest loss, price shock/expiry, stocked-versus-empty granaries, both cargo arrival delays, saved crisis continuation and previous-content/checkpoint migration. All four paths ran at every step (320 runs total).
