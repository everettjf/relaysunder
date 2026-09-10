# Native cached-drone interaction acceptance

The native drone-detail audit now clicks the visible rotor area of friendly Wisp and Hornet units at zoom 0.75, 1 and 2.5, then sends real right-click movement through Main._UnhandledInput and checks selection, manual source, action and destination. It restores Hold between cases. The final max-zoom screenshot requires actual cache hits; both teams are rendered.

`python3 tools/verify_macos_archive.py --native` extends the independent archive suite with this real renderer/input test. It extracts outside the repository, writes captures to a temporary directory outside the signed app using `--capture-dir=...`, retains the native log/image, and verifies the bundle signature again afterward. Default invocation remains usable for headless checks. This is scripted event-level acceptance, not physical-pointer or human gameplay certification.

Final exported archive passed the extended --native suite. Actual exported-app capture was retained and inspected; cached bodies rendered at native 4K/max zoom, and the app signature remained valid after testing. Evidence: drone-input-archive.log and drone-input-packaged-native.log/.png.
