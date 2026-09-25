# Blackout power-grid behavior

2026-09-09. Disabled generators now stop contributing supply until their blackout expires. This extends the previous implementation, which disabled weapons and production but explicitly retained generator supply. It makes attacks on power infrastructure affect the rest of the enemy base and matches the visible disabled-generator state. README faction guidance was updated accordingly.

Supply excludes generators with DisabledUntil later than simulation time. Demand remains reserved, preventing disabled consumers from granting power to unrelated systems. Paid building repairs retain their previous behavior. No prices, durations, resource grants, save fields, or direct damage changed.

New regression scenario casts actual Veil support on an observed enemy power plant, verifies the remote factory is outside the field but slows to 35%, saves and restores mid-blackout, measures actual queued-production progress, and checks expiry restores full speed. Destroyed generators cannot recover supply at expiry. Seven new assertions; complete suite: 580 passed. Build: zero warnings/errors.

Mac package rebuilt at 2026-09-09T16:19:59.325330+00:00 with all current UI changes and this simulation change. Exported app self-tests passed. Independent archive verification recorded separately in blackout-grid-macos-archive.log. This is still a development build, not a completed release. Full-match faction balance needs further testing because infrastructure disruption increases Blackout's strategic effect.

Independent archive verification exited 0: CRC, checksum, required files, deep signature validation, 580 standalone self-tests, and actual application UI lifecycle audit passed. SHA256: 0089a7f9d040a17beab6efd9c671aa40efc699721d8fac3233710b03f7ce443d.
