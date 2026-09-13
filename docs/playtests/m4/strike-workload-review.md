# Strike-aircraft workload coverage

`--strike-air-workload` augments the full-army fixture with four each of Hornet, Skyhammer, Marauder and Lifter per team in place of the original 16 Hornets. Other interceptor/scout/ground/naval populations remain, initial total 128 mobile. This is an additional mixed-role workload, not a direct performance comparison with the original combat mix. Transport passenger handling is not exercised by empty transports.

The runtime performance audit now requests focus before warmup and periodically thereafter, and records focused samples. The attempted run completed but the environment never gave focus: 0/1800 samples, actual fullscreen 1600×1000. P95 20.54 ms and maximum 41.93 ms therefore do not establish focused native performance. The earlier attempt was similarly unfocused. Neither closes M4. All requested models are disabled; quiet live audio and normal runtime cadence remain active.

Build passed after fixing an initial modulo/switch-expression syntax error; run exited 0. Evidence: `strike-workload-unfocused.log`. Re-run in a focusable display environment before making a performance acceptance claim. This environment limitation does not block remaining art, balance or package work.
