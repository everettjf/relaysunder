# Signing and notarizing the macOS build

The local package is **ad-hoc signed and not notarized**. That is fine for the machine that builds it and for
anyone who right-clicks and chooses Open, but Gatekeeper refuses it on a clean machine. This is the runbook
for closing that gate; it needs an Apple Developer account, which is why it is documentation plus a tool
rather than something the build does by itself.

`tools/sign_and_notarize_macos.py` performs the steps below. It refuses to run without credentials and prints
what is missing, and `--dry-run` prints every command without running anything:
`docs/playtests/signing-dry-run.log` records both behaviours.

## Prerequisites

1. Membership in the Apple Developer Program, and a **Developer ID Application** certificate in the login
   keychain. Check with:

   ```
   security find-identity -v -p codesigning
   ```

   The line you need looks like `Developer ID Application: Your Name (TEAMID)`.
2. An **app-specific password** for your Apple ID (appleid.apple.com → Sign-In and Security → App-Specific
   Passwords) or an App Store Connect API key. Store it once, in the keychain, under a profile name — the
   password never goes into the repository:

   ```
   xcrun notarytool store-credentials signal-front-notary \
       --apple-id "<your Apple ID>" --team-id "<TEAMID>" --password "<app-specific password>"
   ```

## Build, sign, notarize

```
# 1. Build and package exactly as the local flow does (this also runs the asset gate)
godot --headless --path . --export-release "macOS Local Test" "dist/Signal Front.app"
python3 tools/package_macos.py

# 2. Sign inside-out with the hardened runtime and a timestamp, submit, staple, re-check
python3 tools/sign_and_notarize_macos.py \
    --identity "Developer ID Application: Your Name (TEAMID)" --profile signal-front-notary
```

The tool signs the bundled dylibs and .NET host binaries **before** the bundle (a `--deep` signature is not
accepted by notarization), signs the bundle with `--options runtime --timestamp`, verifies it, zips it with
`ditto --keepParent`, waits for `notarytool submit`, staples the ticket, and finishes by running
`tools/check_macos_release.py`, which prints the five distribution checks.

`tools/macos_entitlements.plist` is deliberately **empty**: the game needs no JIT, camera or accessibility
entitlement, and an empty list keeps a future need a deliberate, reviewable change.

## What "done" looks like

`tools/check_macos_release.py` should report all five checks true:

```
bundle_signature_valid, developer_id_signature, hardened_runtime,
notarization_ticket_stapled, gatekeeper_accepts
```

Then re-verify the archive itself, which extracts it outside the repository and runs the packaged app's own
audits: `python3 tools/verify_macos_archive.py` → `ARCHIVE_OK`.

## Still not covered by this runbook

- **Clean-machine install**: copying the notarized app to a Mac that has never run it, without right-click →
  Open. That is the acceptance test notarization exists for and needs a second machine.
- **Intel execution**: the bundle is universal (`x86_64` + `arm64`), but only Apple Silicon has been run
  natively. Rosetta or a real Intel Mac is needed to confirm.
- **Windows**: cross-exported and structurally verified, never executed natively.
- **Steam**: no integration; a Steam build would add its own wrapper and depot checks.

Record the result in `docs/RELEASE.md` and update `docs/BUILD_CHECKPOINT.json` and `dist/BUILD.json` (the
packaging step refreshes the latter) so the package identity in the repository matches the artifact.
