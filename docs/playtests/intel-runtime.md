# Bundled Intel runtime — 2026-09-10

Package a203331, built 2026-09-10T10:32:01.188168+00:00. This is an x86_64 execution check through Rosetta on Apple M3 Pro, not a physical Intel Mac or clean OS image. The game bundle itself was unchanged.

`arch -x86_64` successfully ran all 846 exported C# rule checks from outside the repository. The independent archive verifier now accepts `--architecture arm64|x86_64`; every game invocation uses that architecture, a system-only PATH and no inherited DOTNET_/COREHOST_ variables. Translated processes receive a 180-second audit ceiling because startup/JIT and simulation are slower.

While the extracted x86_64 tutorial process was live, a read-only lsof inspection confirmed libhostfxr, libhostpolicy and libcoreclr loaded from `Signal Front.app/Contents/Resources/data_RA7_macos_x86_64/`; Rosetta AOT cache entries were also visible. It did not load those host/runtime libraries from a developer-installed .NET location. Static otool inspection of 27 bundled native files found zero non-system absolute library dependencies. This does not prove every dynamically loaded dependency or a clean machine.

The forced-x86_64 independent verification covers all 846 rules, UI/system quit, music/clean shutdown, three immediate exits, twelve map/faction tutorials, naval training, cached/direct native drone controls, all-heading geometry and six native map previews. All checks passed and the verifier exited 0 with ARCHIVE_OK; execution result is retained in `intel-archive.log`. The x86_64 native run used Vulkan 1.2.334 / Forward Mobile on Apple M3 Pro, while earlier arm64 runs used Metal. The 4K Tempest preview was visually inspected. No frame-rate claim is made for translated execution.

Run: `python3 tools/verify_macos_archive.py --architecture x86_64 --native`. No Rosetta installation was performed; the host already supported translated execution. Windows work and notarization remain deferred.

Limits: no physical Intel GPU/CPU performance measurement, no independent OS install, and no assertion that old macOS releases work. Current bundle metadata permits arm64 12.0 and x86_64 11.00, but those systems were not tested. Microsoft's current [.NET 8 supported OS list](https://github.com/dotnet/core/blob/main/release-notes/8.0/supported-os.md) lists macOS 14, 15 and 26 and supports Rosetta; reconcile the intended OS support policy and minimum-version metadata before public distribution.
