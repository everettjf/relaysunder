# Player economic guidance

Sidebar economy guidance now distinguishes a missing harvester, a paid replacement waiting to launch, no known ore within current harvesting reach, and confirmed depletion of every deposit. It uses explored/remembered ore information, never hidden actual quantities. Available cargo suppresses the global-depletion warning until delivery. Confirmed depletion takes priority over suggesting another miner or refinery. Power warnings remain higher priority because they also affect remaining production and defenses.

The UI audit checks missing/queued miners, absence of hidden depletion disclosure, confirmed depletion, no useless miner recommendation after depletion, and carried cargo. The check is required by the independent archive verifier under ECONOMY_GUIDANCE_OK. No player economy numbers or world state are modified by the hint itself.

Final archive verification passed the new guidance assertions, 614 rules tests, six guided tutorial cases, naval training, native drone selection/orders and post-run signature check. See economy-guidance-archive.log and economy-guidance-packaged-ui.log.
