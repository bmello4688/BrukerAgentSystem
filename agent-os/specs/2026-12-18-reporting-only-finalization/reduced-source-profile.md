# Reduced read-only reporting source profile

## Purpose

This profile is the mandatory REP-F0G predecessor for the reporting-only release. It does not assume that a contract implies a populated source. REP-F0A/F0B must first publish the bounded annotation-history query and provider. REP-F0C..F0F then publish exact source/version pins, adapters, producer implementations, and forward-only cutover/readiness evidence. REP-F0G publishes the integrated populated conformance fixtures before downstream report implementation begins.

Coverage is post-cutover only. Every preview, CSV, PDF, and print output states: **Only accepted reporting data committed on or after the bound reporting cutover is represented. Unavailable fields or report families are unavailable, not empty. Annotation history is read-only committed history returned for the exact Event query; an empty result does not prove that annotations never existed.**

## Required shared envelope

Every family requires contract version, query kind, exact controlled `MachineId`, normalized date/range or positive event identity, bound reporting-zone ID/fingerprint/version, request fingerprint, source component/version, producer profile/version, snapshot/lease identity, cutover identity and UTC, deterministic source identity, and the published D1/D2/D3 paging/work/bound metadata. Ambient machine/user/time/zone/display state and legacy files are prohibited.

## Required family schemas and eligibility

| Family | Required populated source projection | Family-specific rule |
|---|---|---|
| Equipment | Terminal sample events: stable source identity, machine, positive event ID, terminal UTC, result, opaque user ID, stable session ID, encoded alarm reasons. Completed restart pairs: stable source identity, machine, start UTC, end UTC. | Zero rows is valid only after ready post-cutover source completion. Missing user/session, terminal, alarm mapping, restart correlation, profile, or cutover evidence makes Equipment unavailable. Annotation history is not part of this family. |
| Event | Exactly one accepted terminal event with the Equipment event fields plus `EventAnnotationHistoryRowV1` rows projected only from a verified terminal `AnnotationHistorySnapshotCompletedV1`. | Absent event is typed not-found. Alarm reasons and annotation-history availability are mandatory mappings. Empty annotation history is legal only after a completed full bounded snapshot for this exact ready query. Intermediate pages and incomplete, corrupt, unsupported, pre-cutover, missing-content, legally removed, or late-failed history close the Event report; no partial document, current-state, supersession winner, retirement, absence outside the query, or virginity inference is permitted. |
| User | Completed/open/incomplete/denied lifecycle rows with stable source identity, machine, opaque user ID, stable session ID where legal, trusted start UTC, end UTC plus availability state, and events joined only by stable non-null session ID. Joined events use the Equipment event projection. | User lifecycle authority and adapter are mandatory. Unknown, corrupt, ambiguous, or unjoined identity blocks the page/family; it is never omitted or synthesized. Annotation history is not part of this family. |

All three families are required for REP-F4. A family that cannot satisfy its complete versioned reduced schema remains unavailable and blocks release acceptance. Downstream code must not retain the family name while silently removing a required field or vary the schema by deployment.

## Split predecessor ownership

The predecessor ownership is exact and non-overlapping:

1. REP-F0C owns authoritative opaque User/session lifecycle, trusted UTC decision time, denial/incomplete semantics, and the adapter in `Reports.Fdrs.Application/ReportingUserLifecycle*.cs` only.
2. REP-F0D owns signed non-display alarm source-code/strength authority and deterministic mapper in `Reports.Fdrs.Application/ReportingAlarm*.cs` only.
3. REP-F0E owns controlled machine/reporting-zone/configuration/source/profile/time context, view/export/print authorization, D3 cutover, reconciliation, readiness, release/rollback binding, paging, and source-gap outcomes in `Reports.ReportService.Contracts/ReportSourceControl*.cs` and `Reports.ReportService/ReportSourceControl*.cs` only.
4. REP-F0F owns host producer hooks for terminal samples, restart pairs, User lifecycle, and encoded alarm evidence in `MrmEtdMassSpecAnalyzer.MicroServices.Host/Reporting/ReportSourceProducer*.cs` only.
5. REP-F0G owns immutable integrated fixtures and populated conformance evidence only. It changes no production source.
6. REP-F0B owns the read-only annotation-history provider in Common.Reports. F0C..F0G consume its published contracts and never access provider schema or persistence primitives.

REP-F0F is explicitly authorized to write accepted non-D4 report-source terminal events, restart pairs, User lifecycle rows, encoded alarm evidence, and durable receipts; REP-F0E is explicitly authorized to write D3 control/cutover state. These writes are idempotent, reconciled, forward-only, and independently validated. No other reporting story writes source/control state. F0C..F0G perform no annotation creation, append, edit, retirement, migration, bootstrap, D4 activation, provider-wide absence check, or D4 call. They do not import or dual-read legacy history.

## Acceptance evidence

- exact published source, adapter, mapper, profile, and authorization pins;
- populated synthetic conformance fixtures for all three families, including zero-row and source-gap cases;
- forward-only cutover and restart/reconciliation proof;
- identical coverage metadata for preview, CSV, PDF, and print;
- deterministic ordering, paging, totals, alarm mapping, User/session joining, and annotation-history ordering;
- negative proof for missing/unknown source profile, missing lifecycle/alarm authority, partial producer population, legacy fallback, UI/display inference, any D4 call, and any write outside the accepted REP-F0F producer or REP-F0E D3-control boundary;
- exact positive/negative proof that only REP-F0F producer and REP-F0E D3-control paths write, while query/composition/document/UI paths perform zero writes;
- exact proof that every eligible post-cutover Event annotation set is one complete linear correction chain and record `OccurredUtc` equals payload `CreatedUtc`; independent genesis, fork, or mismatch blocks Event readiness;
- independent review and fetch-verified publication before REP-F1/F2/F3 implementation.
