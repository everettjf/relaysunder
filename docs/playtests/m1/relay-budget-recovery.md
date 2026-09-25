# Relay recovery budget

The fresh Tempest Coast / Veil fortified-player run remained unfinished at 900 game seconds. Its computer had one credit, two wounded retreating rocket troops (9 and 17 HP), no income, and no relay rights. The 17 HP troop exceeded the 25% emergency retreat threshold (16.25 HP), but could not leave recovery until 60% HP. Counting it as available prevented replacement recruitment.

`tests/fixtures/tempest-wounded-capturer-stall.json` preserves that actual failure. The recovery budget now counts retreating capturers against the recovery threshold. With no usable or queued capturer, insufficient funds and available population space, it sells an unthreatened specialist facility and pays normal infantry cost. The ordinary relay mission and expansion rules then restore construction rights and ore delivery.

The saved failure recovered relay ownership after 60–90 seconds and delivered at least 320 new credits before 120 seconds. See `coast-wounded-budget-recovery.log`. This is actual simulated income, not merely a changed order. No free resources or forced victory were added.

Focused tests cover real refund accounting, no duplicate sale, healthy capturers, wounded retreating capturers, population cap, returning cargo, unexplored resources and observed attacks. Whole-match acceptance is recorded separately; snapshot recovery alone does not close M1.
