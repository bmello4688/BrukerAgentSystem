# Reporting-only finalization

## Stakeholder goal and product outcome

Finish the operator-facing reporting capability without taking a dependency on annotation compare-and-append, cross-partition persistence, report-source activation, installed-base bootstrap, or the D4W/D4X safety program.

The first reporting release is read-only. It renders, views, exports, and prints Equipment, Event, and User reports from already committed, already authorized report-source data. Annotation creation, editing, retirement, activation, migration, and annotation-derived report content are excluded.

## Product decision

1. Reporting finalization no longer waits for SHR-011D4W, D4X, D4A, D4B, D4V, D4C, or D4Y.
2. No report code may call the invalidated provider-only activation capability or infer virgin/activated state.
3. No report code may create, update, retire, project, backfill, or migrate annotation evidence.
4. Reports use only accepted pre-D4 committed sources. Missing or unavailable source data returns the existing closed report-source outcome; it never falls back to legacy files, UI state, display text, or uncontrolled provider reads.
5. Annotation sections and annotation controls are absent from the first release. The release must not present an empty annotation section as proof that no annotations exist.
6. D4W/D4X and all annotation activation/persistence work are deferred, preserved on their existing branches/worktrees, and are not release dependencies.

## Prioritized stories

### REP-F1 - Reporting-only boundary and dependency repin (2 points, contract-first)

- Remove D4 annotation/activation dependencies from the reporting release graph.
- Freeze the exact accepted report-source, authorization, calculation, document, export, and print predecessors.
- Freeze the report schemas with no annotation-derived fields or controls.
- Define closed outcomes for source unavailable, unauthorized, unsupported mapping, bound exceeded, cancellation, and internal failure.

### REP-F2 - Read-only report composition and documents (5 points)

- Compose Equipment, Event, and User reports from already committed accepted sources.
- Preserve approved calculations, SSI handling, disclosure rules, deterministic CSV, and qualified searchable tagged-PDF profile.
- Produce no persistence mutation during view, generation, export, or print.

### REP-F3 - TripleQuadUI report experience (5 points)

- Complete report selection, date/filter input, preview, paging, export, and print flows.
- Enforce the published view/export/print capabilities independently.
- Remove or hide annotation actions and annotation-derived sections.
- Provide accessible loading, empty, unavailable, authorization-denied, canceled, and failure states.

### REP-F4 - Reporting release acceptance (3 points)

- Run focused report calculation/document/UI tests and the primary solution build.
- Verify view, CSV export, PDF export, and print for all three report families.
- Verify zero writes and zero D4 capability calls during every reporting workflow.
- Record the exact release dependency pins and independent review outcome.

## Acceptance criteria

1. Equipment, Event, and User reports can be viewed from already committed accepted report-source data.
2. Each report has deterministic ordering, paging, totals, filters, and empty-state behavior under its existing accepted calculation contract.
3. CSV, PDF, and print outputs contain the same authorized report projection and preserve the approved SSI/disclosure rules.
4. View, export, and print permissions are enforced separately; denial does not broaden or leak report content.
5. Report workflows perform zero storage writes and never call D4W/D4X/D4A/D4B/D4V/D4C/D4Y APIs or the invalidated four-seek capability.
6. No annotation field, section, badge, filter, action, conflict workflow, or annotation-derived calculation is present.
7. Missing report-source readiness returns a closed existing outcome with no legacy or UI-state fallback.
8. Cancellation, source failure, unsupported mapping, bound exceeded, and authorization loss produce the accepted closed behavior and no partial document.
9. Focused project tests pass, the primary `MrmEtdMassSpecAnalyzer.slnx` build passes, and an independent review finds no release blocker.

## Non-goals

- Annotation creation, editing, append, retirement, conflict review, or annotation-derived report content.
- Cross-partition transactions, provider activation, virgin-state admission, monotonic evidence facts, genesis, continuity, deployment authority, or installed-base bootstrap.
- Legacy history import, migration, provider shadow/projection, data repair, or alternate storage topology.
- Hardware, instrument, simulator, acquisition, classifier, or analysis-algorithm changes.
- New public transport, cloud delivery, email, or external data transfer.

## Blockers and dependency order

The reporting-only dependency order is `REP-F1 -> REP-F2 and REP-F3 -> REP-F4`. REP-F2 and REP-F3 may run in parallel after REP-F1 publishes exact pins and schemas.

The only readiness gate is confirmation that each required non-annotation report field has an accepted committed source and calculation mapping. Any field that depends on annotation or unresolved product-owned evidence is removed from this release rather than inferred.

## Contract, hardware, and SME classification

- **Contract-first:** REP-F1.
- **Hardware-sensitive:** none.
- **SME-dependent:** only if an existing Equipment/Event/User field lacks an accepted source or calculation meaning. Such a field is excluded unless the accountable SME supplies authority; it does not block unrelated report families.

## Suggested batch and capacity

- Batch 1: Product Owner + Domain + UX + Architecture review REP-F1 (2 points).
- Batch 2: one Feature Engineer on composition/documents and one on TripleQuadUI experience in parallel (10 points total).
- Batch 3: Reviewer Integration plus one Feature Engineer for fixes and release evidence (3 points).
- Capacity risk: report-source field gaps and UI integration conflicts, not persistence or activation safety.

