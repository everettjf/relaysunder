# Source asset inventory and package notices

September 9, 2026. Indexed all nine source PNG/SVG assets with size, SHA256 and retained evidence paths. Added missing index entries for barracks, vehicle factory and drone bay; their adjacent prompt records already existed. The icon has repository source but no separate creation log. Procedural C# drawings/audio and engine fallback fonts are described separately in PROJECT_ASSETS.md. No third-party rights clearance or exclusivity is inferred from generation notes.

verify_asset_inventory.py checks exact source coverage, duplicates, byte lengths, hashes and evidence-file existence. Mac packaging invokes it before copying the existing application. Project asset inventory and explanatory notice ship under Licenses, and archive verification rejects absent/stale copies. Godot COPYRIGHT and both .NET runtime THIRD-PARTY-NOTICES are now explicitly required as well as the license files. The final ZIP was inspected for all three existing notice files (100108, 67638 and 67638 bytes respectively).

The current application binary is unchanged. Archive packaged 2026-09-09T17:01:43.871579+00:00; SHA256 39a4f850cfc2f2028e71f73457145dcd9de85cf01e0d4b127085a30fd9eae64d. Independent verification passed 601 tests, UI lifecycle, six complete training cases, checksum/CRC/signature and project asset records. See asset-inventory-archive.log. The additional third-party-notice presence checks were added after that run and directly checked against the same final ZIP without rerunning unrelated game tests.

This improves distribution traceability. It does not close legal clearance, generated-content platform disclosure, final art, signing or complete human-play release gates.
