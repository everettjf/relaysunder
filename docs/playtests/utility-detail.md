# Utility vehicle detail pass

Harvesters and repair rovers now have segmented crawler treads, sloped armored cabins, divided glazing, lights, hull seams and team-colored details. Harvesters use a recessed hopper with discrete mineral pieces proportional to cargo rather than a single raised gold block. Repair rovers retain the repair cross and articulated service arm, with additional joint/tool detail. The established procedural art remains; no new third-party assets or gameplay/stat changes were introduced.

Native 3840 × 2160 inspection covers both teams, empty/half/full cargo, eight headings at maximum zoom and the normal opening zoom. A nonplanar cabin outline in the first candidate failed polygon triangulation; separate planar cabin faces fixed it. Thin box sides projected edge-on also exposed a diagonal-heading failure; explicit batched box triangles now avoid that triangulation path. The final native log has UTILITY_RENDER_OK and zero ERROR entries. The viewport screenshots use a deliberately compact legacy fixture, not the expanded new-match terrain.

The final accepted source captures include utility-detail-loaded.png, utility-detail-heading-4.png and utility-detail-game-zoom.png, with utility-detail-before.png retained for comparison. Additional headings were captured in the native audit. This is visual spot checking, not proof of sustained performance, final art coherence or complete input acceptance. The original selection and movement logic is unchanged.

The macOS package reruns the complete 777-rule suite and independent extracted-archive UI/lifecycle, six guided tutorial cases and naval training; see utility-detail-export.log and utility-detail-archive.log. Release gates remain open in RELEASE.md.
