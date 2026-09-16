# Source notice reconciliation — unresolved

This report records repository evidence. It does not clear the source for distribution or change any license notice.

## Current priority — owner decision

The owner requested that provenance investigation be paused and development continue as closed source, with open sourcing reconsidered later if needed. Keep existing notices and this unresolved record; do not treat the priority decision as a finding about code origin. Resume review when preparing public distribution or reconsidering the project license. This investigation is not a gate for ongoing local development and playtesting.

## Intended policy and conflicting files

`docs/OPENRA_REFERENCE.md` records the project decision to remain closed source and use OpenRA only as a design reference. `THIRD_PARTY.md` also describes OpenRA as reviewed only. The README describes a rights-retained repository, with no root `LICENSE` file.

The `Scripts/` tree contained 33 license headers: 32 said `GPL-3.0-or-later (see LICENSE)` and one said `GNU-3.0-or-later (see LICENSE)`.

**Owner decision, 2026-09-16: the 33 notices were removed.** The owner directed that they be deleted so the tree matches the recorded closed-source policy, and a root `LICENSE` was added. This is a policy decision by the owner, who holds that authority - it is **not** a finding about where the code came from, and the required resolution below remains unfinished. Every file listed here, the commit that introduced its notice and the upstream screen stay recorded in `playtests/license-header-history.json`, `tools/verify_source_notices.py` fails the release sweep if a foreign notice reappears or if this record and that history are deleted, and no per-file ownership claim is made over these files in the root `LICENSE` while their origin is open.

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

## Upstream screening

The original checkout was absent, so a fresh temporary checkout was obtained from the public OpenRA repository. Its full revision is `f3ec7f8e1593b482f85fd101652deb740c33dee6`, matching the reference document. Screening the 33 affected files against 1,309 C# files in `OpenRA.Game` and `OpenRA.Mods.Common` found no exact matching windows of eight retained lines after whitespace normalization. The reproducible command is `python3 tools/screen_openra_source.py /path/to/OpenRA`; results and exclusions are in `playtests/openra-source-screen.json`.

This is limited evidence against long, unchanged copies from those two directories. It does not detect renamed, rewritten, reordered or shorter fragments, cover other projects, or prove authorship. It does not justify deleting the notices.

The unmerged GPL proposal `e3af8ec` uses a different two-line notice (`GPL-3.0-or-later` plus a contributors copyright line). The current disputed headers include `(see LICENSE)`. The proposal's existence alone therefore does not establish how these later notices arose.

## Required resolution

The owner confirmed that other AI models participated in development, but does not know the specific code origins. This explains the development workflow; it neither confirms third-party copying nor establishes that the notices were inserted in error. Do not treat this reply as clearance to remove the headers.

For each affected file, establish the actual creation source (original implementation, imported/ported code, or mixed) using the original development record or identified upstream source. Where code was imported, retain the applicable upstream attribution and resolve the intended distribution policy before shipping. Where the header was inserted in error into original code, record the evidence for that conclusion before correcting it. A spelling correction alone does not resolve ownership or intended licensing.

The current report does not choose a new project license, remove a notice, or claim the candidate is cleared for public distribution. Current candidate testing remains useful for gameplay and packaging; it does not answer this source-provenance question.
