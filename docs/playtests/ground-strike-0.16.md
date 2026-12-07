# Balanced opponent ground strikes in 0.16

The original Red Alert team logic tracks membership by unit type and reforms after casualties.
Orbiraze uses its standing-order ownership, the paid factory queue and existing formation slots for the
Balanced rules opponent. [EA Red Alert `TeamClass`, 0dc09bb](https://github.com/electronicarts/CnC_Red_Alert/blob/0dc09bb1d6188d1ec79ab4765b22a48b75ffee32/CODE/TEAM.CPP#L536-L680)

Run `--ground-strike-audit` from the standalone diagnostic scene. In each paired fixture the original and revised
rules launch an artillery group. The audit removes its three front-line units at the same stage, and checks the
response using normal orders, recruitment and 30 Hz simulation. The opposition does not require a human player
or an external model service. The baseline retains the advance order after the scripted loss. The revised
battery regroups, the factory queues and produces paid armor, and the resumed strike includes a newly
produced front-line unit. The guard count below is the number of the original six who remained armed and
ready within ten cells of the home core when the strike resumed.

| Army | Scenario | Regroup and resume | Stayed near core | New front-line unit reached far bank |
| --- | --- | --- | ---: | --- |
| Bastion | Land | Pass | 5 | |
| Bastion | 0.14 imported bridge | Pass | 5 | Pass |
| Veil | Land | Pass | 5 | |
| Veil | 0.14 imported bridge | Pass | 5 | Pass |
| Resonance | Land | Pass | 5 | |
| Resonance | 0.14 imported bridge | Pass | 5 | Pass |

Every case preserved a player guard order and a separate model hold order. The fixture isolates the effect of
front-line losses and does not measure win rate or whether the same squad survives competitive human play.
