# Armored drone visual pass

Replaced the simple colored cross/diamond drone body with layered metallic armor, a recessed sensor bay, enclosed rotor housings, inner fan details, structural struts, navigation lights and team accents. Hornet's large orange directional bar/ring became a pair of directional weapon rails with amber tips. Wisp retains the clean scout silhouette.

Both high-density startup caching and direct fallback call the same DrawDroneBody definition, preventing visual drift between paths. The footprint remains within the established selection envelope. No gameplay statistics, movement, targeting or AI changed. This pass uses code-defined geometry, not externally sourced assets.

Native maximum-zoom 4K inspection and rotor-area click/manual-move checks passed for both friendly drone kinds at three zoom levels, with both team color variants rendered. See drone-art-native.log and drone-art-detail.png. This improves drone presentation but does not complete the whole game's final art acceptance.

Matched native 4K dense-defense workload, 1,800 samples: frame median 16.66 ms / P95 17.21 ms / max 23.44 ms, unit drawing phase mean 3.723 ms. Hornet mean draw submission 0.1956 ms/frame (9.09 microseconds/instance), Wisp 0.1279 ms/frame (8.15 microseconds/instance), with prior visible counts preserved. Prior cached-body P95 was 17.55 ms; this single sequential sample supports retaining the art pass, not a guaranteed frame rate. Audio/model concurrency and full live-play acceptance remain outside this benchmark.

Final independently extracted Mac package passed 614 self-tests, UI/tutorial/naval flows, and native cache/selection/order/signature checks. Native source/export RGB frames match exactly for this fixture; the exported screenshot is drone-art-packaged.png. See drone-art-archive.log and drone-art-packaged-native.log.
