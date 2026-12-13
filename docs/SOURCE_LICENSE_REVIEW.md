# Game code license and contribution review

## Current decision, 2026-12-13

Everett identified AtomSprout as the organization they founded and confirmed authority to license all project-owned game code on behalf of both, including the initial import and AI-assisted contributions. They confirmed that no additional rights holder needs to consent for those contributions. On that basis AtomSprout grants **GPL-3.0-only** for the current project-owned code. The [root license](../LICENSE) defines the scope. Earlier grants still apply to earlier versions. Third-party notices, separate game content and platform distribution are covered in [THIRD_PARTY.md](../THIRD_PARTY.md) and the [release guide](RELEASE.md).

At the review base `616c04c7301aa3a96f2f19639c700db6c3ec0429`, all 158 commits reachable from main had the Git author Everett, including the initial import at `a388630b0f2509d72c7cad9799b783debfafe4d8`. The only co-author trailers named AI assistants (16 Claude Fable 5.1, 15 Fable 5.2 and 43 Claude Opus 5.5). GitHub also appears as a merge committer. These records identify contributors named in Git. The authority for the grant comes from the owner's confirmation. The 33 independently replaced files now carry the current SPDX identifier. Their historical notices, including the original spelling on the replay diagnostics panel, remain in the [notice history](playtests/license-header-history.json) and the [original blob inventory](playtests/source-origins-2026-12-08.json).

The notice search covered tracked gameplay and tool source, including the C# tree, scripts, shaders and launchers. The dependency and influence register records Godot and .NET notices, the OFL font, four CC0 recordings, and design or format references to OpenRA, EA's map editors and VERA20K. The review found no additional named code contributor or identified third-party code import requiring a new grant. Short adaptations and undocumented sources cannot be excluded by text comparison.

### Six independent replacements

Three fresh implementation sessions received behaviour specifications, caller contracts, localization keys and a source snapshot with all six old files removed. The snapshot excluded Git history. Integration and comparison with the former implementations were handled separately. Existing paths and Godot UIDs were retained.

| Current file | Matches to the 33 original blobs before replacement | After replacement |
|---|---:|---:|
| Scripts/Infrastructure/Replay/ReplayDiffIO.cs | 10 | 0 |
| Scripts/Replay/ReplayComparisonCli.cs | 5 | 0 |
| Scripts/Presentation/Shared/LocalizationUI.cs | 37 | 0 |
| Scripts/Presentation/Battle/Powers/StormUI.cs | 7 | 0 |
| Scripts/Presentation/Battle/Powers/SuperweaponPowersUI.cs | 36 | 0 |
| Scripts/Presentation/Battle/Powers/WarheadUI.cs | 11 | 0 |

Using the eight-consecutive-retained-line rules documented below, we compared each replacement to its predecessor at `616c04c`. None shared a window. We also compared all 593 tracked C# files to the 33 original blobs and to all 1,516 tracked C# files at the pinned OpenRA revision `f3ec7f8e1593b482f85fd101652deb740c33dee6`. There were no OpenRA matches. One window outside the six still matches an early RA7 blob in `ReplayDiagnosticsPanel.cs`. It consists of the partial class declaration, six UI state field declarations and the setup method signature. The method body is outside the match.

### Verification of the replacement

The full Godot self-test passed 7,088 assertions. Debug and diagnostics-free ExportRelease builds, pure rules and both semantic architecture configurations passed.

Six command-line cases ran against both executables using the same waterfront replay. Identical samples and unequal lengths returned 0, the first changed hash returned 2, and a missing recording returned 1. Comparing the newest pair returned 0 and an empty comparison directory returned 1. Output lines and exit codes matched after normalizing generated file paths. All four saved JSON reports matched apart from their generation times.

The final macOS Metal run exercised all four charging hotkeys, command rejection and cancellation, charged launches, travelling effects and persistent fields. It captured the warning and impact frames at 3840×2160. The UI layout audit passed at five physical window sizes and the locale audit round-tripped 231 controls with 1,706 translations. The release asset check verified 392 inventory entries after the renderer regenerated 168 map screenshots. All 168 images matched their previous bytes. Packaging fixtures exercised the macOS and Windows ZIP builders and compared the included GPL and third-party notices byte for byte. No Windows native runtime or store submission was exercised.

### Earlier reviews

The dated records below describe the evidence and decisions available at the time. The December 13 grant above applies to the current code.

## Replacement of the 33 named files, 2026-12-08

All 33 paths listed in the [evidence table](playtests/source-origins-2026-12-08.json)
received new implementations. They cover five simulation files, twelve regression
suites, four Godot audits and twelve files for replays, settings and localization.
Paths, Godot UIDs and historical first-line notices were retained. The root
`LICENSE` continues to record the current distribution policy.

Separate implementers worked from behaviour descriptions, callers, public data
contracts and observations of the executable built from `15e2c4b`. An implementer
who inadvertently saw part of the old localization test did not write its
replacement. Some unchanged partner files were consulted, including files that
retain text from old RA7 sources. This method documents how the replacements
were made. It cannot establish who authored the historical implementations.

The candidate passed 7,073 self-test assertions. In a separate checkout the
original twelve test suites ran against the new runtime and passed all 974
assertions. The original replay UI driver also passed with one explicit
confirmation added to its deletion step. The public API comparison found no
missing entries. Two complete scripted matches on Sunken Megalopolis produced
identical samples and results across the old and new builds. Six RA2 import
fixtures passed. A high-bridge replay freshly recorded by the old build
matched all 453 synchronization hashes through tick 13,554 on both builds.
The stored 0.14.0 high-bridge recording already stopped short of its recorded
final tick on the old build. The waterfront and escort recordings verified.
The hierarchical routing benchmark passed. Alternate valid routes with that
optional mode remain possible.

On macOS the native Metal UI audit exercised five physical window sizes,
including right-click orders at each size, and completed the replay and
shipyard interactions. The resize fixture waits for native display transitions
before measuring the window and restores the focus-pause setting afterward.
Native localization, strike-aircraft and superweapon audits passed. The
localization table and bundled font passed the glyph coverage check.
Debug and production builds completed, alongside the architecture and
pure-rule checks. Windows was not exercised in this review.

Two replay behaviours intentionally changed. Quota cleanup now evicts the
oldest recordings until both limits are satisfied and counts reports in their
own category only once. Deleting a recording in the browser now requires the
confirmation promised by the interface. Both confirmation and cancellation
were exercised.

For a repository-wide GPL decision, the six continuations listed below still
need a documented rights basis or independent replacements. The project also
needs authority to license the rest of its own contributions and must retain
the separate terms of bundled third-party material.

## Original Git objects recovered on 2026-12-08

The project remote still served all 22 introduction commits when fetched by full
object ID into a temporary repository, although those commits are outside the
current main branch's ancestry. All 22 carry the same Git author identity and
author date (2026-09-12). For each of the 33 files we checked the actual first
parent tree, original blob and pre-reimplementation blob at `15e2c4b`. The
historical path is absent from the first parent in all 33 cases. Every original
blob carries the recorded notice. None of those commit trees contains a root
`LICENSE` or `COPYING`. The original pathfinder's source comment also explicitly
describes an independent implementation of HPA*. That is contemporary attribution
evidence for its design, rather than independent verification of how it was written.
The [per-file results](playtests/source-origins-2026-12-08.json) include both blob
IDs, parent IDs, current and original paths, notices and comparison results.

The contemporary [OpenRA reference assessment](OPENRA_REFERENCE.md) identifies
the project and revision that were studied. We compared both sets of 33 blobs to
**all 1,516 tracked C# files** in OpenRA at
`f3ec7f8e1593b482f85fd101652deb740c33dee6` using the documented eight-line
window rules below. Neither set produced a matching window. The search preserves
identifiers and syntax. Translations, short fragments, adaptations and sources
outside this OpenRA tree remain outside its reach. The available local
project-associated authoring session records inspected start after September 12.

We also searched the other 560 tracked RA7 C# files at the same project revision
for retained windows from the 33 original blobs. Six have exact matches:
`LocalizationUI.cs`, `ReplayComparisonCli.cs`, `ReplayDiffIO.cs`,
`SuperweaponPowersUI.cs`, `StormUI.cs` and `WarheadUI.cs`. The JSON lists
the source and destination for each pair. These are internal continuations of
the earlier RA7 files, consistent with the [recorded refactor](OPEN_SOURCE_33_FILE_AUDIT.md).
They fall outside the 33 named replacement targets and still belong in a
distribution review. Shorter or reorganized sections can escape this check.

**GPLv3 assessment.** OpenRA's [engine license](https://github.com/OpenRA/OpenRA/blob/f3ec7f8e1593b482f85fd101652deb740c33dee6/README.md#license)
allows GPL version 3 or later. Identifiable OpenRA code can be distributed on
compatible terms with its applicable notices and corresponding source. The
[original game assets](https://www.openra.net/legal/) have separate rights.
The review identified a documented design reference and no attributable OpenRA
code match in this sample. The historical per-file labels alone do not identify
a third-party author or establish authority over the whole repository. The
owner intends free distribution. The repository-wide license has not been
changed by this audit. Godot and .NET notices, font OFL terms, CC0 recordings,
and original game artwork need their own treatment as recorded in
[THIRD_PARTY.md](../THIRD_PARTY.md). The release inventory check passed for
392 source assets, including verification of 168 map previews, at the audited
revision. This check validates the recorded files and hashes.

## Historical notice restoration, 2026-12-08

The 33 current files carry the original notice lines from the retained
[history table](playtests/license-header-history.json). Each historical filename
has one counterpart in the current source tree. The table supplied the exact
text used for the restoration. The original Git objects were subsequently recovered as described above.
The line in `ReplayDiagnosticsPanel.cs` retains the historical spelling
`GNU-3.0-or-later`. The other 32 read `GPL-3.0-or-later`. All 33 refer to
`LICENSE`, which was absent at introduction. File provenance and public
distribution clearance remain open.

## Earlier priority — owner decision

The owner requested that provenance investigation be paused and development continue as closed source, with open sourcing reconsidered later if needed. Keep existing notices and this unresolved record; do not treat the priority decision as a finding about code origin. Resume review when preparing public distribution or reconsidering the project license. This investigation is not a gate for ongoing local development and playtesting.

## Intended policy and conflicting files

`docs/OPENRA_REFERENCE.md` records the project decision to remain closed source and use OpenRA only as a design reference. `THIRD_PARTY.md` also describes OpenRA as reviewed only. The README describes a rights-retained repository, with no root `LICENSE` file.

The `Scripts/` tree contained 33 license headers: 32 said `GPL-3.0-or-later (see LICENSE)` and one said `GNU-3.0-or-later (see LICENSE)`.

**Owner decision, 2026-09-16: the 33 notices were removed.** The owner directed that they be deleted so the tree matches the recorded closed-source policy, and a root `LICENSE` was added. This is a policy decision by the owner, who holds that authority - it is **not** a finding about where the code came from, and the required resolution below remains unfinished. Every file listed here, the commit that introduced its notice and the upstream screen stay recorded in `playtests/license-header-history.json`, and no per-file ownership claim is made over these files in the root `LICENSE` while their origin is open.

## What Git establishes

Every one of the 33 files first appears with its notice already present. They were introduced across 22 commits; none of the reviewed notices is a later header-only addition to an existing file. The exact paths, headers, first commits, parent-file existence checks and complete introduction messages are recorded in `playtests/license-header-history.json`.

For example, commit `40deb1a8bbfc2f717bb32f962bc1b7eedb4e9540` describes `HierarchicalPath.cs` as an independent HPA* implementation from the published algorithm, while its newly added file starts with a GPL header. That is a conflict between two records in the project, not evidence that either record may be discarded.

Git author fields and feature descriptions do not establish whether text was copied from another source.

## Per-file introduction record

Read from the retained history table on 2026-09-16. Every one of the 33 has
`file_existed_before_header_commit: false`, so the notice arrived with the file's first appearance in
every case, and every introduction commit is a first-party feature commit for this project: the
superweapon phases (storm, warhead, chrono and field), the replay feature set (record and playback,
browser, storage policy, comparison, tick-level diff, diagnostics and their panels), the bilingual
interface, terrain height authored through map data, the Mesa Shelf battlefield, the Lifter transport,
the strike aircraft, and the layout and skirmish-comparison tooling. None of the 33 introduction
messages describes the file as ported, adapted, based on, or copied from another project.

One entry claims independent implementation in its own commit message: `HierarchicalPath.cs` reads
"Implements HPA* (Botea et al., 2004) independently in Scripts/HierarchicalPath.cs". HPA* is a
published algorithm, so implementing it is legitimate on its face, and this is the clearest provenance
statement anywhere in the set. It is a statement in a commit message, which the review already notes
does not by itself establish origin.

What this supports: the notices are unexplained by any record of importing code. What it does not
support: a conclusion that they were inserted in error, or that the code is original. The commit
messages are first-party *descriptions of the work*, and a description is not evidence of authorship.
The full per-file table is `playtests/license-header-history.json`.

## Per-file evidence, measured 2026-09-16

Four axes for each of the 33, all reproducible from the repository. `project types referenced` counts the
distinct types this project defines for itself that the file mentions, so a self-contained module copied
from elsewhere would score near zero; the counts in the table range from zero to 37. `OpenRA screen
matches` is the exact eight-line window screen against 1,309 upstream files. The last column is the
history table's `file_existed_before_header_commit`.

| file | lines | project types referenced | OpenRA screen matches | file existed in first parent |
|---|---|---|---|---|
| ReplayFileTests.cs | 141 | 12 | 0 | no |
| ReplayDiagnostics.cs | 144 | 10 | 0 | no |
| SkirmishCompare.cs | 178 | 9 | 0 | no |
| Warhead.cs | 236 | 9 | 0 | no |
| ReplayAudit.cs | 371 | 8 | 0 | no |
| ReplayComparison.cs | 179 | 8 | 0 | no |
| SuperweaponPowers.cs | 338 | 8 | 0 | no |
| WarheadTests.cs | 145 | 8 | 0 | no |
| ChronoFieldTests.cs | 203 | 7 | 0 | no |
| ReplayDiffTests.cs | 69 | 7 | 0 | no |
| ReplayStorage.cs | 180 | 7 | 0 | no |
| StrikeAircraftTests.cs | 232 | 7 | 0 | no |
| SuperweaponTests.cs | 171 | 7 | 0 | no |
| ReplayDiff.cs | 106 | 6 | 0 | no |
| SkirmishCompareTests.cs | 72 | 6 | 0 | no |
| Superweapons.cs | 258 | 6 | 0 | no |
| PlateauAuthoringTests.cs | 92 | 5 | 0 | no |
| PlateauTests.cs | 77 | 5 | 0 | no |
| ReplayDiagnosticsPanel.cs | 97 | 5 | 0 | no |
| LocalizationTests.cs | 82 | 4 | 0 | no |
| ReplayBrowser.cs | 193 | 4 | 0 | no |
| ReplayComparisonPanel.cs | 64 | 4 | 0 | no |
| StrikeAirAudit.cs | 163 | 4 | 0 | no |
| SuperweaponAudit.cs | 333 | 4 | 0 | no |
| HierarchicalPath.cs | 403 | 3 | 0 | no |
| PathBurstTests.cs | 57 | 3 | 0 | no |
| ReplayDiffPanel.cs | 112 | 3 | 0 | no |
| ReplayOrdersPanel.cs | 151 | 3 | 0 | no |
| Transport.cs | 166 | 3 | 0 | no |
| HierarchicalPathTests.cs | 75 | 2 | 0 | no |
| Localization.cs | 170 | 2 | 0 | no |
| ResizeLayoutAudit.cs | 144 | 1 | 0 | no |
| SessionSettings.cs | 66 | 0 | 0 | no |

One file has been rewritten since: `HierarchicalPath.cs`, from the HPA* design to the same policy, on
2026-09-16. That is a risk reduction and not a clearance, and `docs/NOTICE_REWRITE_COST.md` says why.

## Upstream screening

The original checkout was absent, so a fresh temporary checkout was obtained from the public OpenRA repository. Its full revision is `f3ec7f8e1593b482f85fd101652deb740c33dee6`, matching the reference document. Screening the 33 affected files against 1,309 C# files in `OpenRA.Game` and `OpenRA.Mods.Common` found no exact matching windows of eight retained lines after whitespace normalization. The reproducible command is `python3 tools/screen_openra_source.py /path/to/OpenRA`; results and exclusions are in `playtests/openra-source-screen.json`.

This is limited evidence against long, unchanged copies from those two directories. It does not detect renamed, rewritten, reordered or shorter fragments, cover other projects, or prove authorship. It does not justify deleting the notices.

The unmerged GPL proposal `e3af8ec` uses a different two-line notice (`GPL-3.0-or-later` plus a contributors copyright line). The current disputed headers include `(see LICENSE)`. The proposal's existence alone therefore does not establish how these later notices arose.

## Review status: closed on repository evidence, open on the authoring record

Searched 2026-09-16, and this is the limit of what the repository can answer. The review needs, per the
section below, the actual creation source of each file. Nothing in the repository records it:

* **No commit in the project names an authoring tool or model.** All 203 commits were searched for
  `Co-authored-by`, `Generated with`, `assisted`, and the names of the common tools and models. There is no
  trailer, sign-off or attribution line anywhere. The single hit for "generated with" describes a Godot
  import sidecar.
* **No code-generation prompts are retained.** `.prompt.txt` files exist for art assets only, never for
  source. The retained prompt record covers the icon and the painted buildings.
* **Every mention of "model" in the affected commit messages refers to the in-game inference model** -
  Ollama requests, replay recordings, the model dropdown in session settings - not to a tool that wrote the
  code.
* **No transcripts, session logs or authoring notes exist** in the tree or in the workspace's untracked
  files. The untracked material is performance captures and generated PNGs.

So the repository side of this review is finished, and its result is a negative: repository evidence does
not connect any of the 33 files to an external source, and repository evidence cannot establish that any
of them is original either. Both directions need the authoring record, and the authoring record is not
here.

## Per-file classification

Every one of the 33 currently carries the same classification, because the four measured axes came out the
same way for all of them, and stating it per file is more honest than a table that implies 33 separate
investigations were completed.

**Classification: `no-repository-evidence-of-external-origin; origin-unestablished`.**

Supporting measurement, per file, in the evidence table above: the notice was present at the file's first
commit in 33 of 33 cases, so nothing was added to an existing file; every introduction commit is a
first-party feature commit and none describes its file as ported, adapted, based on or copied; the exact
eight-line-window screen against 1,309 OpenRA files returned zero matches for 33 of 33; and internal type references vary by file, including zero in the measured session-settings file.

This classification is not a clearance and not a finding of originality. It records that the repository has
been examined to the limit of what it can support.

## What only the owner can supply

The remaining evidence is external: the sessions in which the 22 introduction commits were produced.
`docs/playtests/license-header-history.json` lists each file with its introduction commit SHA and subject,
so the questions are specific rather than general:

* If a session shows the file being written in that conversation, from a description of the behaviour - the
  superweapon phases, the replay feature set, the bilingual interface, authored terrain height, Mesa Shelf,
  the Lifter, the strike aircraft, the tooling - that is the authoring record, and it supports
  `original implementation`.
* If a session shows code being pasted in, or a file being adapted from a source outside this project, that
  is an import, the notice stands where the licence requires it, and the file needs attribution or a
  replacement.

The September removal and December restoration are both documented above. The root `LICENSE`
records the project-wide policy, and **public distribution clearance remains open**. The release sweep
carried a check for the root `LICENSE`, for a foreign notice reappearing and for the survival of this record,
and the owner had it removed on 2026-09-16. Keeping the policy in place is therefore a discipline rather
than a gate.

## Required resolution (unchanged)

The owner confirmed that other AI models participated in development, but does not know the specific code
origins. This explains the development workflow; it neither confirms third-party copying nor establishes
that the notices were inserted in error.

For each affected file, establish the actual creation source (original implementation, imported/ported
code, or mixed) using the original development record or identified upstream source. Where code was
imported, retain the applicable upstream attribution and resolve the intended distribution policy before
shipping.

This report does not choose a project license, and it does not claim the candidate is cleared for public
distribution. Current candidate testing remains useful for gameplay and packaging; it does not answer this
source-provenance question.
