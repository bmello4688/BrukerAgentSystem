# Reporting-only finalization

## Stakeholder goal and product outcome

Finish the operator-facing reporting capability, including read-only annotation reporting, without taking a dependency on annotation compare-and-append, cross-partition persistence, D4 annotation activation, installed-base bootstrap, or the D4W/D4X safety program. The product source predecessor is explicitly authorized to implement non-D4 report-source producer writes and D3 cutover/readiness because no accepted populated deployment currently exists.

The operator-facing reporting surface and annotation-history query are read-only. They render, view, export, and print Equipment, Event, and User reports only after the reduced source-integration predecessor publishes populated, accepted post-cutover sources for all three families. REP-F0 may write accepted non-D4 report-source terminal events, restart pairs, lifecycle rows, encoded alarm evidence, receipts, and D3 control/cutover state. Existing committed machine-partition annotation records may be projected into the Event report as immutable history. Annotation creation, editing, append, retirement, D4 activation, migration, and provider-wide annotation-state inference are excluded.

## Product decision

1. Reporting finalization no longer waits for SHR-011D4W, D4X, D4A, D4B, D4V, D4C, or D4Y.
2. No report code may call the invalidated provider-only activation capability or infer virgin/activated state.
3. Report code may read and project accepted committed annotation records for the exact authorized machine and report range. It may not create, update, append, retire, reconcile, backfill, migrate, or infer missing annotation evidence.
4. Reports use only accepted pre-D4 committed sources produced through REP-F0. Missing or unavailable required family data blocks that family and the release; it never falls back to legacy files, UI state, display text, or uncontrolled provider reads.
5. Annotation sections are read-only and contain immutable committed history in deterministic order. Annotation controls are absent. An empty annotation section is legal only after the full bounded snapshot completes with zero rows for the exact authorized Event query; it is never proof that no annotation has ever existed in the provider scope or outside that query.
6. D4W/D4X and all annotation activation/persistence work are deferred, preserved on their existing branches/worktrees, and are not release dependencies.
7. Every preview, CSV, PDF, and print output carries the same coverage statement: only accepted post-cutover data beginning at the bound reporting cutover is represented; unavailable fields or families are unavailable, not empty; annotation history is read-only committed history returned for the exact Event query and an empty result does not prove historical absence.
8. The zero-write rule applies to query, composition, preview, export, and print paths. REP-F0 producer and D3 control paths are the sole authorized write scope in this release and must use the published D1/D2/D3 contracts, receipts, idempotency, reconciliation, and forward-only cutover rules. They cannot write annotation records or call D4.

## Prioritized stories

### REP-F0A - Bounded annotation-history query contract (3 points, contract-first)

- Publish the fixed read-only contract in [annotation-history-query-contract.md](annotation-history-query-contract.md).
- Bind every request to the authorized report caller, exact machine, positive event identity, accepted post-cutover source profile, snapshot, and request fingerprint.
- Freeze deterministic ordering, snapshot/cursor semantics, field allowlists, disclosure rules, exact limits, closed results, and N/N+1 vectors.
- Freeze provider-owned 500-row pages, maximum 20 pages, 30-second per-call deadline, and 15-minute non-sliding lease so caller-selected page fragmentation cannot exceed the bounded chain budget.
- Freeze accepted-record/receipt binding and complete linear-history validation; orphan, duplicate, cycle, fork, cross-target, missing-content, unsupported, pre-cutover, or legally removed/incomplete history is closed and never rendered empty.
- Distinguish internal `AnnotationHistoryPageCompletedV1` from terminal receipt `AnnotationHistorySnapshotCompletedV1`; freeze ordered row roots, consecutive ordinals, complete Event-history coverage, count/work/byte bindings, and complete-chain buffering with zero partial output.
- Expose no collection, index, predicate, sort, partition, target-list, activation, current-state, retirement, or write selector.

### REP-F0B - Bounded annotation-history query provider (5 points after F0A)

- Implement the accepted contract over committed machine-partition `event-annotation-added` records without exposing persistence primitives or provider schemas.
- Provide snapshot-consistent paging, exact authorization/profile binding, deterministic order, bound accounting, restart/cancellation behavior, and zero partial page on every non-completed outcome.
- Treat every non-final page as internal-only; late failure discards the entire protected accumulator and no earlier row reaches preview, CSV, PDF, print, logs, caches, or resumable artifacts.
- Prove LiteDB and MongoDB parity where both providers are release targets, zero writes, zero D4 calls, and exact N/N+1 rejection behavior.
- Publish the provider and populated conformance fixtures before REP-F0 integrates the source.

### REP-F0 - Reduced report-source integration and readiness (13 points after F0B, contract-first predecessor)

- Publish the reduced source profile in [reduced-source-profile.md](reduced-source-profile.md).
- Own the missing product source path: authoritative opaque User/session lifecycle and adapter; signed non-display alarm mapping and mapper; controlled machine/zone/configuration/time context; producer hooks; forward-only cutover, reconciliation, readiness, and release binding; and composition of the published F0B annotation-history query.
- Populate and prove the accepted post-cutover Equipment, Event, and User sources. A contract without populated conformance evidence does not satisfy this predecessor.
- Preserve the existing D1/D2/D3 bounds, result taxonomy, stable identities, authorization, source-gap detection, snapshot paging, and no-legacy-fallback rules.
- Implement only the accepted non-D4 report-source producer and D3 control writes required to populate the reduced schemas. Make no annotation write, mutation, D4 activation, migration, bootstrap, retirement, or D4 call.

### REP-F1 - Reporting-only boundary and dependency repin (2 points, contract-first)

- Remove D4 annotation/activation dependencies from the reporting release graph.
- Pin the exact published REP-F0 source profile, populated-source evidence, authorization, calculation, document, export, and print predecessors.
- Freeze report schemas for read-only immutable annotation history and exclude every mutation/control field.
- Define closed outcomes for source unavailable, unauthorized, unsupported mapping, bound exceeded, cancellation, and internal failure.
- Freeze the identical coverage statement for preview, CSV, PDF, and print.

### REP-F2 - Read-only report composition and documents (5 points)

- Compose Equipment, Event, and User reports from already committed accepted sources.
- Preserve approved calculations, SSI handling, disclosure rules, deterministic CSV, and qualified searchable tagged-PDF profile.
- Produce no persistence mutation during view, generation, export, or print.
- Implement the exact reduced schemas and family eligibility in `reduced-source-profile.md`; do not silently omit a required field or family.

### REP-F2A - Read-only annotation report projection (3 points)

- Map only a completed REP-F0B result into the Event report's immutable history projection.
- Accept only a verified terminal receipt `AnnotationHistorySnapshotCompletedV1`; `AnnotationHistoryPageCompletedV1` values are never projectable.
- Bind each projected item to its accepted record identity, machine/event scope, completed snapshot, canonical timestamp/order, and disclosure-safe fields.
- Preserve every returned committed item; do not collapse records into inferred current state and do not infer retirement or absence.
- Apply the same authorized projection to preview, CSV, PDF, and print.
- Render exactly `EventAnnotationHistoryRowV1` (occurred UTC and normalized committed content); no actor/session/annotation/predecessor/record/machine/event identity is displayed, exported, printed, or logged in v1.
- Perform zero writes and invoke no D4 activation, compare-and-append, retirement, latch, bootstrap, or migration capability.
- A denied, unavailable, unsupported, bound-exceeded, canceled, expired-snapshot, or integrity-blocked query produces no annotation section, no empty-history claim, and no partial document.

### REP-F3 - TripleQuadUI report experience (5 points)

- Complete report selection, date/filter input, preview, paging, export, and print flows.
- Enforce the published view/export/print capabilities independently.
- Show the read-only annotation-history section when that report family includes accepted annotation records; remove or hide every annotation action.
- Provide accessible loading, empty, unavailable, authorization-denied, canceled, and failure states.
- Display the same non-misleading coverage statement used by CSV, PDF, and print. A blocked family is shown as unavailable and cannot generate a partial document under that family name.

### REP-F4 - Reporting release acceptance (3 points)

- Run focused report calculation/document/UI tests and the primary solution build.
- Verify view, CSV export, PDF export, and print for all three report families.
- Verify zero writes and zero D4 capability calls during every reporting workflow.
- Record the exact release dependency pins and independent review outcome.

## Acceptance criteria

1. REP-F0A/F0B and REP-F0 are published with provider parity and populated-source evidence for all three required families before REP-F1/F2/F2A/F3 begin implementation.
2. Equipment, Event, and User reports can be viewed from already committed accepted post-cutover report-source data and conform to the exact reduced schemas in `reduced-source-profile.md`.
3. Each report has deterministic ordering, paging, totals, filters, and empty-state behavior under its existing accepted calculation contract.
4. Preview, CSV, PDF, and print contain the same authorized projection, the same coverage statement, and the approved SSI/disclosure rules.
5. View, export, and print permissions are enforced separately; denial does not broaden or leak report content.
6. Report query, composition, preview, CSV, PDF, and print workflows perform zero storage writes and never call D4W/D4X/D4A/D4B/D4V/D4C/D4Y APIs or the invalidated four-seek capability. Only separately tested REP-F0 producer/D3-control boundaries may write accepted non-D4 report-source/control records.
7. Read-only annotation history contains only accepted committed records for the exact authorized machine/range, with deterministic ordering and disclosure-safe fields. It has no edit, append, retire, resolve, reapply, conflict, or activation action.
8. An empty annotation result is legal only after REP-F0B produces a verified terminal `AnnotationHistorySnapshotCompletedV1` for the full bounded snapshot of the exact authorized Event query. It is never displayed or logged as provider virginity, evidence outside that query, historical absence, or activation eligibility. Every intermediate or non-completed chain yields no partial or empty document.
9. A missing required source field, mapping, producer, profile, cutover, or readiness proof blocks that report family and REP-F4; it is never represented as empty or omitted under the same family identity.
10. Cancellation, source failure, unsupported mapping, bound exceeded, and authorization loss produce the accepted closed behavior and no partial document.
11. Late-page authorization loss, row/work/content-byte N+1, expiry, corruption, cancellation, timeout, provider failure, and aggregate mismatch discard all earlier pages and prove zero partial preview, CSV, PDF, print, or content log.
12. Focused project tests pass, the primary `MrmEtdMassSpecAnalyzer.slnx` build passes, and an independent review finds no release blocker.

## Non-goals

- Annotation creation, editing, append, retirement, conflict review/reapply, current-state reconciliation, or annotation-derived calculations.
- Cross-partition transactions, D4 provider activation, virgin-state admission, monotonic evidence facts, genesis, continuity, deployment authority, or installed-base bootstrap.
- Legacy history import, migration, provider shadow/projection, data repair, or alternate storage topology.
- Any producer write outside REP-F0's accepted non-D4 Equipment/Event/User source and D3 control contracts.
- Hardware, instrument, simulator, acquisition, classifier, or analysis-algorithm changes.
- New public transport, cloud delivery, email, or external data transfer.

## Blockers and dependency order

The reporting-only dependency order is `REP-F0A -> REP-F0B -> REP-F0 -> REP-F1 -> REP-F2, REP-F2A, and REP-F3 -> REP-F4`. REP-F2, REP-F2A, and REP-F3 may run in parallel only after F0B publishes the bounded query provider, REP-F0 publishes populated-source evidence, and REP-F1 publishes exact pins and schemas; REP-F3 integrates the accepted F2A projection before F4.

All three report families are required for this release. Each family is eligible only when every required field in `reduced-source-profile.md` has an accepted committed source, mapping, cutover/profile binding, and populated conformance evidence. Annotation history requires the accepted committed machine-partition record mapping. An unresolved required field blocks its family and REP-F4; it is not removed, inferred, or displayed as empty.

## Contract, hardware, and SME classification

- **Contract-first:** REP-F0A, REP-F0, and REP-F1.
- **Hardware-sensitive:** none.
- **SME-dependent:** REP-F0 requires accountable User Management and alarm-domain authority. A missing required authority blocks its report family and the three-family release; it does not authorize a reduced output under the same family name.
- **Deferred predecessor:** the retained DHS-011B/0A/0B/0C/D4 chain remains historical planning and is not consumed by this release. REP-F0A/F0B/F0 must publish the exact reduced read-only replacement sources; no old blocked story is treated as implemented authority.

## Suggested batch and capacity

- Batch 1: Product, Domain, UX/Security, and Architecture publish REP-F0A (3 points), then one storage engineer implements REP-F0B (5 points) with independent review.
- Batch 2: Product, Domain, UX/Security, Architecture, User Management owner, and alarm-domain owner close REP-F0 authority and implementation (13 points, split only after exact ownership is accepted).
- Batch 3: Product Owner + Domain + UX + Architecture review REP-F1 (2 points).
- Batch 4: one Feature Engineer on composition/documents, one on the read-only annotation projection, and one on TripleQuadUI experience in parallel (13 points total), subject to integration capacity.
- Batch 5: Reviewer Integration plus one Feature Engineer for fixes and release evidence (3 points).
- Capacity risk: REP-F0 owner decisions/populated producers and UI integration conflicts, not persistence or activation safety.
