# Microsoft Store MSIX candidate

`tools/package_windows_store.ps1` wraps the production Windows x64 export in an MSIX using the Windows SDK's MakeAppx. It includes the game executable, PCK, self-contained .NET runtime and license notices, plus Windows tile icons. The script independently unpacks the MSIX and compares every staged file by SHA256 before writing `dist/SHA256SUMS-Windows-Store.txt`.

Run this after exporting and verifying `dist/windows/`:

```powershell
& tools/package_windows_store.ps1 `
  -IdentityName '<Partner Center package identity name>' `
  -Publisher '<exact Partner Center publisher distinguished name>' `
  -PublisherDisplayName '<publisher display name>' `
  -Version '0.1.0.0'
```

Output: `dist/RelaySunder-Windows-x64-store-candidate.msix`. Package identity **must** match the app reserved in Partner Center. A package built with a local placeholder identity is useful for structure tests but cannot be submitted as that reserved app. This candidate is unsigned; Partner Center handles Store signing for accepted MSIX submissions. Before submission, install and launch the correctly identified package on a clean Windows machine and run the Windows App Certification Kit. Store listing, age ratings, account identity, and certification are separate tasks; this script does not upload or publish.

On the 2026-09-26 Windows development machine, the package's staged `AppxManifest.xml` registered successfully in Developer Mode and Windows launched `RelaySunder.exe` through its AppsFolder application ID; the temporary registration was then removed. This verifies manifest activation, but it does not verify installation of the signed `.msix`. Windows rejects direct installation of an unsigned package containing an EXE activation. A local signed-package install needs a trusted test certificate; this machine's non-administrator session cannot add it to the Local Machine Trusted People store. The Windows App Certification Kit also did not complete in this session, so Store certification remains open.

Microsoft's [manual desktop MSIX guide](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion) defines the `packagedClassicApp` and `runFullTrust` manifest fields. [MakeAppx documentation](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool) covers packaging, and [Store package requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements) cover submission.
