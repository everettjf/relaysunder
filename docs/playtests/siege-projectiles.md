# Siege firing readability

Artillery previously displayed an impact warning and impact flash, with no visible shell in flight. Siege shells now start at the crawler's barrel tip, rise along a short arc and land at the simulation's unchanged target. A 120 ms muzzle flash identifies firing. The crawler barrel cap and projectile origin share the muzzle-offset calculation for every heading.

The renderer uses the existing immutable shell launch/impact positions and timestamps. It does not follow a moving or destroyed shooter, alter save data, damage, flight duration, warning rings or evasion timing. Cruise missiles retain their separate rendering. Shells and trail endpoints require current player visibility; the muzzle flash additionally requires visibility of the firing location.

Native source rendering was inspected for both teams and four headings at launch and mid-flight. Screenshots: `siege-projectile-launch.png`, `siege-projectile-flight.png`; transcript: `siege-projectile-native.log`. This is a static rendered fixture, not full-battle performance or human visual acceptance.

Packaged build 2026-09-09T21:22:26.674089+00:00: native 3840 × 2160 launch and flight captures passed and launch was visually inspected. Independent extraction passed 625 simulation checks, UI interactions, six tutorial cases, naval training, integrity and signature checks. Exported evidence: `siege-projectile-packaged.log`, `siege-projectile-archive.log`.
