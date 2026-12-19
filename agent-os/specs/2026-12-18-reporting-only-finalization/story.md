# Reporting and current-annotation finalization

## Stakeholder goal and product outcome

Finish operator-facing Equipment, Event, and User reporting, including the already accepted read-only **current annotation value** on an Event, without taking a dependency on annotation history, annotation mutation, cross-partition persistence, D4 activation, installed-base bootstrap, or the D4W/D4X program.

The product source predecessor is explicitly authorized to implement non-D4 report-source producer writes and D3 cutover/readiness because no accepted populated deployment currently exists. Query, composition, preview, export, print, and UI paths remain read-only.

## Product decision

1. Event reports consume only versioned `ReportSourceAnnotationV1` from Common.Reports semantic authority `a000f3e7e044826ab42b64b170fe7b4c4059eea7`, after REP-F0P publishes the compatible target-binding successor over baseline `6da36377d828535e4c7b623ac9fe56ea1457f0db` with Common.DataService `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`. Exact baseline, successor, artifact, graph, and exclusion rules are in [current-annotation-authority.md](current-annotation-authority.md).
2. The field label is **Current annotation at report snapshot**. Present-value note: **Shows the accepted current annotation for this Event at the report snapshot. Earlier annotations and change history are not included.**
3. Accepted `Available/null` renders **No current annotation was available at the report snapshot. This does not mean an annotation never existed.** Unavailable, ambiguous, unauthorized, incomplete, malformed, unsupported, or record/target-machine-mismatched source outcomes block the Event report with **Current annotation is unavailable because the accepted source could not establish one unambiguous value. The Event report was not generated.**
4. REP-F0P must first require exact query/record/annotation target-machine equality. It then fails closed unless the selected Event group is empty or contains exactly one candidate whose annotation identity is not referenced by another record in that group. It may not silently choose among zero-current or multiple-current candidate sets. The release does not claim global duplicate-identity or orphan-predecessor validation.
5. Preview, CSV, PDF, and print use the identical authorized current-annotation projection and coverage wording.
6. Annotation creation, edit, append, correction, retirement, conflict handling, history, migration, bootstrap, D4 activation, and provider-wide annotation-state inference are excluded.
7. Published REP-F0A contract commit `cd984b757d64c5640d25d45bb05a9f43d1d28f2f` remains preserved but is not consumed by this release. Rejected REP-F0B candidate `6c1f360fddbd9312d25b8e50a140ffa4b3d526f5` is abandoned, unmerged, and unpushed. No history-provider successor is required for this release.
8. REP-F0F alone may write accepted non-D4 report-source terminal events, restart pairs, lifecycle rows, encoded alarm evidence, and receipts. REP-F0E alone owns D3 control/cutover state. Neither may write annotations or call D4.

## Prioritized stories

### REP-F0P - Current-annotation target-binding hardening (2 points, contract-preserving predecessor)

- Publish a compatible Common.Reports successor over the current `master` that retains each annotation record envelope through materialization and requires ordinal equality among query machine, record machine, and annotation target machine before grouping or projection.
- Close every mismatch as exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry`; no other integrity reason or retry disposition is legal. For each Equipment/Event/User x LiteDB/live-Mongo case, assert no annotation value, report-source page, report document, or partial output. Also prove unchanged present, accepted-null, zero-current, and multiple-current behavior for all three projections on both providers.
- Change only `Reports.Persistence.DataService/ReportSourceQueryMaterializerV1.cs` and focused tests, plus project metadata only if mechanically required. Add no public contract, storage API, schema, index, migration, writer, raw-provider surface, history dependency, or D4 call.
- Publish refreshed exact source/reference-artifact hashes and independent review. REP-F0C/F0D/F0E remain blocked until this commit is live and fetch-verified.

### REP-F0C - User lifecycle authority and adapter (3 points, contract-first)

- Freeze authoritative opaque User/session lifecycle, trusted UTC, completed/open/incomplete/denied states, stable join identity, and the adapter over the accepted User Management client.
- Claim only TripleQuadUI `CommonLibraries/Reports/Reports.Fdrs.Application/ReportingUserLifecycle*.cs` and matching tests.
- Do not edit User Management persistence or authentication behavior.

### REP-F0D - Alarm authority and mapper (3 points, contract-first)

- Publish the signed non-display alarm source-code/strength authority, deterministic encoded-reason mapper, unknown-code closure, and exact vectors.
- Claim only TripleQuadUI `CommonLibraries/Reports/Reports.Fdrs.Application/ReportingAlarm*.cs` and matching tests.

### REP-F0E - Product context, authorization, and D3 readiness (5 points, contract-first)

- Bind controlled machine, reporting zone, configuration, source component/profile, injected time, view/export/print authorization, forward-only D3 cutover, reconciliation, readiness, and release/rollback identity.
- Claim only TripleQuadUI `CommonLibraries/Reports/Reports.ReportService.Contracts/ReportSourceControl*.cs`, `Reports.ReportService/ReportSourceControl*.cs`, matching tests, and those projects' package/DI files.
- This story is the sole owner of shared report-source control files.

### REP-F0F - Non-D4 report-source producers (5 points after F0C, F0D, and F0E)

- Implement idempotent producer hooks for terminal samples, restart pairs, User lifecycle, and encoded alarm evidence through published D1/D2/D3 contracts and receipts; wire the already accepted D1 current-annotation projection without implementing a new mapper, scan, or writer.
- Claim only TripleQuadUI host `Reporting/ReportSourceProducer*.cs`, its registration file, and matching host tests.
- Make no annotation write, history query, migration, bootstrap, D4 activation, retirement, or D4 call.

### REP-F0G - Reduced-source composition and populated conformance (3 points after F0F)

- Publish [reduced-source-profile.md](reduced-source-profile.md), exact F0C/F0D/F0E/F0F pins, populated post-cutover Equipment/Event/User fixtures, source-gap cases, and readiness evidence.
- Prove the REP-F0P current-annotation semantics: record/query/annotation target machines match; an empty Event group yields accepted null; exactly one unreferenced candidate yields present; a non-empty group with zero or multiple current candidates blocks; and provider-declared malformed, unsupported, or unavailable outcomes block. Do not claim global duplicate or orphan validation.
- Reproduce [current-annotation-authority.md](current-annotation-authority.md): exact source hashes, reference artifacts or a separately reviewed replacement artifact manifest, project graph, Common.DataService pin, effective 512/513-scalar and 2,048-byte annotation boundaries, and the negative history-provider dependency manifest.
- Claim only reduced reporting conformance tests and immutable fixtures; change no production source.

### REP-F1 - Reporting boundary and dependency repin (2 points after F0G, contract-first)

- Pin the exact reduced source, authorization, calculation, document, export, and print predecessors.
- Freeze Equipment, Event, and User schemas, including the Event current-annotation field and identical coverage wording.
- Define closed outcomes for source unavailable, unauthorized, unsupported mapping, cancellation, and internal failure.
- Record REP-F0A as preserved/non-consumed and REP-F0B as abandoned.

### REP-F2 - Read-only report composition and documents (8 points after F1)

- Compose Equipment, Event, and User reports from accepted committed post-cutover sources.
- Preserve approved calculations, SSI handling, disclosure rules, deterministic CSV, and qualified searchable tagged-PDF behavior.
- Own the Event/domain/composition/document vertical so shared files are serialized under one owner.
- Project only `ReportSourceAnnotationV1.Value` into the Event report as **Current annotation at report snapshot** using the exact present, absent, blocked, and coverage wording above.
- Apply the identical projection to preview, CSV, PDF, and print. Actor/session/annotation/record/storage identities remain undisclosed.
- Apply [current-annotation-authority.md](current-annotation-authority.md) context encoding: text-only UI, literal PDF/print, unconditional apostrophe CSV neutralization before exact UTF-8 quoting, prohibited-control closure, and no annotation-derived links, filenames, metadata, formulas, diagnostics, or logs.
- Produce zero writes and invoke no history, D4, activation, compare-and-append, retirement, bootstrap, or migration capability.

### REP-F3 - TripleQuadUI report experience (5 points after accepted REP-F2)

- Complete report selection, date/filter input, preview, paging, export, and print flows.
- Enforce view/export/print permissions independently.
- Display the read-only current annotation and remove every annotation action.
- Provide accessible loading, valid-null, unavailable, authorization-denied, canceled, and failure states.
- Consume only the exact accepted REP-F2 package/commit and own UI/view-model/resource files only.

### REP-F4 - Reporting release acceptance (3 points)

- Run focused report calculation/document/UI tests and the primary solution build.
- Verify view, CSV, PDF, and print for all three report families, including present and valid-null current annotation cases.
- Verify zero writes and zero D4/history-provider calls during every reporting workflow.
- Record exact release pins and independent review outcome.

## Acceptance criteria

1. REP-F0P is published and fetch-verified before REP-F0C/F0D/F0E; REP-F0C..F0G then publish populated-source evidence for all three required report families before REP-F1/F2/F3 implementation.
2. Equipment, Event, and User reports conform to the fixed schemas in `reduced-source-profile.md`.
3. Event reports show either REP-F0P's one accepted current annotation value or the exact valid-null state. Empty string is not absence. Record/query/annotation target-machine mismatch returns exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry` with no annotation value, report-source page, report document, or partial output. A non-empty Event group with zero or multiple current candidates, or a provider-declared malformed, unavailable, incomplete, unauthorized, or unsupported outcome also blocks the Event report. Global duplicate and orphan validation are not claimed.
4. Preview, CSV, PDF, and print contain the same authorized projection, current-annotation label, coverage statement, SSI rules, and disclosure behavior.
5. A null current annotation never appears or logs as historical absence, provider virginity, retirement state, or activation eligibility.
6. View/export/print permissions are enforced independently; denial does not disclose report or annotation content.
7. Query, composition, preview, export, print, and UI paths perform zero storage writes and call neither REP-F0A/F0B history surfaces nor any D4 API.
8. Missing mandatory source fields, mappings, cutover/profile bindings, or readiness proofs block the affected family and REP-F4; nothing silently falls back to legacy files, UI state, display text, or raw persistence.
9. Cancellation, source failure, unsupported mapping, and authorization loss produce closed behavior and no partial document.
10. Current annotation accepts at most 512 Unicode scalars and therefore at most 2,048 valid UTF-8 bytes; exact scalar N/N+1 and maximum-byte vectors pass.
11. The machine-readable dependency scan proves no history DTO/provider/cursor/snapshot/receipt/key registration and no raw-provider/Common.DataService/D4 addition.
12. Output vectors cover formula triggers, leading whitespace/control bypasses, delimiters, quotes, multiline content, original apostrophe, markup-like text, NUL/C0/C1, U+061C/U+200E/U+200F, U+202A-U+202E, U+2066-U+2069, maximum content, and schema-aware CSV semantic round trip. No format executes or content-logs annotation text.
13. Focused tests, the primary `MrmEtdMassSpecAnalyzer.slnx` build, and independent release review pass.

## Non-goals

- Annotation history, creation, editing, correction, append, retirement, conflict review/reapply, or annotation-derived calculations.
- REP-F0A/F0B history-provider implementation or use.
- Deferred REP-F0A2/V2 history ordering, Common.DataService pushdown, provider implementation, schema/index/backfill work, and V1/V2 negotiation.
- Cross-partition transactions, D4 activation, virgin-state admission, evidence latches, genesis, continuity, deployment authority, or installed-base bootstrap.
- Legacy history import, provider shadow/projection, data repair, or alternate storage topology.
- Hardware, instrument, simulator, acquisition, classifier, or analysis-algorithm changes.
- New public transport, cloud delivery, email, or external data transfer.

## Dependency order and capacity

The reporting dependency order is `REP-F0P -> REP-F0C/REP-F0D/REP-F0E -> REP-F0F -> REP-F0G -> REP-F1 -> REP-F2 -> REP-F3 -> REP-F4`.

- F0P publishes first. F0C/F0D/F0E may then run in parallel because their file claims do not overlap.
- F0F serializes host producer integration; F0G is evidence-only.
- F2 is one vertical owner for report domain/composition/documents and current-annotation projection.
- F3 consumes only F2's accepted immutable commit/package.
- Hardware-sensitive stories: none.
- SME-dependent stories: F0C User Management authority and F0D alarm-domain authority.
- Main capacity risk: missing User/alarm authority or missing populated D3-ready source data; annotation history and D4 are no longer critical-path risks.
