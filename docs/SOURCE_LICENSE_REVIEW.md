# Source notice reconciliation — unresolved

This report records repository evidence. It does not clear the source for distribution or change any license notice.

## Intended policy and conflicting files

`docs/OPENRA_REFERENCE.md` records the project decision to remain closed source and use OpenRA only as a design reference. `THIRD_PARTY.md` also describes OpenRA as reviewed only. The README describes a rights-retained repository, with no root `LICENSE` file.

The current `Scripts/` tree nevertheless contains 33 license headers: 32 say `GPL-3.0-or-later (see LICENSE)` and one says `GNU-3.0-or-later (see LICENSE)`. These headers are retained pending reconciliation. The README policy must not be used to silently override them.

## What Git establishes

Every one of the 33 files first appears with its notice already present. They were introduced across 22 commits; none of the reviewed notices is a later header-only addition to an existing file. The exact paths, headers, first commits, parent-file existence checks and complete introduction messages are recorded in `playtests/license-header-history.json`.

For example, commit `40deb1a8bbfc2f717bb32f962bc1b7eedb4e9540` describes `HierarchicalPath.cs` as an independent HPA* implementation from the published algorithm, while its newly added file starts with a GPL header. That is a conflict between two records in the project, not evidence that either record may be discarded.

The reference document names a historical OpenRA checkout and revision. That checkout was not present at its documented `.build-cache/openra` path during this review, so this report contains no comparison against that checkout. Git author fields and feature descriptions do not establish whether text was copied from another source.

## Required resolution

For each affected file, establish the actual creation source (original implementation, imported/ported code, or mixed) using the original development record or identified upstream source. Where code was imported, retain the applicable upstream attribution and resolve the intended distribution policy before shipping. Where the header was inserted in error into original code, record the evidence for that conclusion before correcting it. A spelling correction alone does not resolve ownership or intended licensing.

The current report does not choose a new project license, remove a notice, or claim the candidate is cleared for public distribution. Current candidate testing remains useful for gameplay and packaging; it does not answer this source-provenance question.
