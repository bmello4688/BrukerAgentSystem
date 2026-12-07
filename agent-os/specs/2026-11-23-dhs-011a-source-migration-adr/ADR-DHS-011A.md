# ADR DHS-011A: Forward-only DHS report history at a D3-controlled cutover

- Status: Proposed for independent review
- Original decision date: 2026-11-23
- Remediation date: 2026-12-07
- Agent-system base: `8f99be2529ec7be4a17efb498719471a77fb82d8`
- DHS evidence baseline: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`
- Accepted SHR-011D1 authority: `2176bb072fe9b4c263296c1d3b27c481c822b895`
- Published SHR-011D3a/D3b authority: `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`

## Context

DHS report composition requires canonical event, restart, and session projections. The legacy repositories do not prove controlled identities, trusted UTC boundaries, encoded alarm reasons, complete session lifecycles, complete retained coverage, or a lossless mapping to FDRS identities. Evidence identifiers resolve through [the evidence register](evidence-register.md).

The accepted D1 contract supplies the complete request/page/projection/result boundary. Published D3a/D3b supplies activation generations, source/profile/version binding, producer-operation recovery, query leases, quiescence, and rollback constraints. SHR-011D3c and D2 are not yet published authority and remain explicit DHS-011B dependency gates.

## Decision

### Binary history decision

Select **`ForwardOnlyAtCutover`**. Reject **`MigrateLegacyHistory`**.

No legacy DHS report record is imported into FDRS. No legacy repository, JSON/text file, or in-memory list is queried after cutover. Any request whose required coverage begins before the generation-1 cutover instant returns exactly `Unavailable / HistoryUnavailable / DoNotRetry`, with no page. A request spanning T0 is not partially satisfied.

### Authoritative post-cutover store, control, and API

- Record store: FDRS v1 records committed through `Reports.Fdrs.Application.IFdrsRepository` and the provider-neutral transactional store.
- Control store: D3 `IReportSourceControlStoreV1` in the same machine partition and same injected transactional store as FDRS and later D2.
- Query contract: accepted D1 `Reports.ReportSources.Contracts` at `2176bb072fe9b4c263296c1d3b27c481c822b895`.
- Query port: `Reports.ReportSources.Contracts.IFdrsReportSourceQuery`.
- Methods: `QueryEquipmentAsync`, `QueryEventAsync`, and `QueryUserAsync` with their exact D1 request/page types and cancellation token.
- Legacy `IFdrsRepository` query methods are persistence primitives, not the product report-source API.

DHS-011B must consume the exact published D3c and D2 descendant selected by Coordinator Architecture. It may not implement a private activation store, lease collection, cursor scheme, schema literal, or alternate result matrix.

### Identity and availability

- `SampleEventId` is allocated by the accepted FDRS start transaction and is never derived from legacy `SampleNumber`.
- `UserId`, `SessionId`, record IDs, operation IDs, and correlations come only from controlled producers.
- D1 projection `SourceIdentity` uses the accepted FDRS persistence identity algorithms frozen in [the field/source matrix](field-source-mapping.md); it is not a source version and is never generated at read time.
- D1 field-level availability is closed. DHS v1 uses known-present/known-absent annotation and alarm data; it does not use `Unknown` to hide a source defect. Session endpoints use exactly `Available`, `Deferred`, or `Incomplete` according to the D1 lifecycle matrix.
- Duplicate/collision, missing/noncanonical identity, unknown code/version, machine mismatch, incomplete join, ordering defect, or source omission fails closed with no page.

### Product profile and production boundaries

DHS-011B owns the product-edge D3 profile `dhs-report-source-v1`, version `1`, under `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`. Common.Reports contains no DHS profile or operation literal. The profile has no fallback and must validate the exact product producer operations for these already-authoritative seams:

| Canonical fact | Product boundary | Durable acceptance |
|---|---|---|
| Sample start | Controlled sample submission before acquisition acceptance | D3 operation and successful `StartSampleAsync` receipt with allocated `SampleEventId` and start record ID |
| Sample completion | Existing successful persistence/classification terminal boundary | Same-identity D3 operation and successful `CompleteSampleAsync` receipt |
| Alarm reasons | Approved encoded-code/strength mapper at completion | Atomic sample-completion record; absent/unknown mapping blocks readiness |
| Annotation | Authenticated append-only save targeting a committed event | Accepted `event-annotation-added` record and operation receipt |
| Restart | Controlled application start and successful initialization completion | Correlated accepted restart-started/restart-completed records; an unfinished restart remains quiescence evidence, not a D1 row |
| Session start/decision/end | Authoritative shared User Management bridge | Accepted typed records with stable `UserId`; accepted sessions use stable `SessionId`, denied attempts use null `SessionId` |

The DHS profile must freeze operation-kind codes, logical-ID grammar, deterministic operation identity, receipt field shape, and retry policy before DHS-011B becomes Development-ready. These are product-edge contracts, not values to infer from legacy UI state. No hook may change instrument communication, acquisition, classification, algorithm, simulator, or hardware behavior.

### Machine, zone, time, version, and configuration authority

- Machine authority is the active D3 binding `MachineId` plus `MachineMappingVersion`; it must match authorization, FDRS partition, records, query request, D3 lease, and D1 page. `Environment.MachineName` is prohibited.
- Zone authority is the active D3 binding `ReportingZoneId`, `ReportingZoneFingerprint`, and `ZoneFingerprintVersion`. Ambient local zone is prohibited. Zone-rule change requires a D3 successor activation with reason `ZoneRulesChanged`; stored UTC instants are never reinterpreted.
- Time authority is injected `TimeProvider`. UTC facts use `GetUtcNow()` at the defined producer boundary; elapsed deadlines/leases use the monotonic TimeProvider path. `DateTime.Now`, filesystem time, and UI clocks are prohibited.
- Source authority is D3 profile `dhs-report-source-v1` v1, `SourceComponentName=dhs.fdrs.integration`, controlled SemVer `SourceComponentVersion`, writer/query/provider/control contract versions, and configuration revision in the active binding. Assembly informational version, branch, path, or process metadata is not authority.
- The generation-1 D3 transition has mode `Initial`, reason `ForwardOnlyCutover`, and `ActivatedUtc == RestartOccurredUtc`; this trusted `ActivatedUtc` is T0.

### Cutover

1. Disable query readiness and drain/release all D3/D1 query leases.
2. Quiesce sample submission and prove the complete D3 predicate: no active event, open/incomplete session, pending/ambiguous operation, lease, boundary conflict, unsupported version, machine difference, integrity defect, import evidence, or rollback write.
3. Validate exact machine/zone/profile/source/configuration bindings, FDRS and D3 schemas, published D1/D3c/D2 conformance, session bridge, and alarm mapper.
4. In the same controlled machine partition, accept generation 1 as `Initial / ForwardOnlyCutover`; its `ActivatedUtc` is T0 and its complete canonical activation-history fingerprint becomes query authority.
5. Enable product producers only after the activation receipt is proven accepted.
6. Execute sanitized non-customer producer/reconciliation checks.
7. Enable queries only after exact reconciliation; pre-T0 coverage remains `HistoryUnavailable`.

Mixed versions, missing profile, nonempty import state, or any unexplained FDRS/control evidence fail closed. Legacy and FDRS sources are never merged or dual-read.

### Reconciliation and sanitized evidence

Forward-only cutover requires imported legacy count `0` and no import state/receipt/quarantine evidence. For a bounded sanitized verification window, reconciliation proves:

- one accepted D3 operation/receipt and expected FDRS record/aggregate for every product producer commit;
- exact active machine, profile, source, contract, configuration, zone, and history-fingerprint binding;
- exact event/restart/session source identities, lifecycle joins, ordering, availability, counts, and canonical SHA-256 manifests;
- exact D1 candidate coverage with no omission, overlap, reorder, duplicate, gap, or unknown mapping.

Tolerance is zero. Evidence records only stable codes, pass/fail, aggregate counts, component/contract versions, and canonical hashes. It never records payloads, customer/sample values, identities, paths, provider details, SSI, credentials, or exception text.

### Restart and recovery

Startup keeps writers and queries disabled. DHS-011B initializes FDRS/D3, reads the complete active generation/history, resolves every pending or ambiguous D3 operation using the same deterministic identity with cancellation shielding, recovers an interrupted sample using the accepted `SampleEventId` when the shared contract permits, and reconciles from the last accepted boundary. It never replaces an accepted identity or interprets empty control state as Ready.

### Rollback

- Before generation-1 activation commits, rollback may revert the product composition package after proving no D3/FDRS row exists.
- After T0, incompatible binary/schema rollback, producer removal, collection deletion, T0/history rewrite, profile substitution, and legacy-read re-enablement are prohibited.
- A post-T0 application rollback must restore a compatible accepted writer/control/query stack or disable queries while retaining producers and all immutable records.
- D3 `Rollback` is legal only to a compatible earlier activation and only when its complete zero-write/quiescence predicate passes. It cannot undo generation 1 or erase forward-only coverage.

The named DHS product release owner is the operational rollback owner; deployment cannot proceed without that recorded identity and approval reference in the controlled release system.

### History disclosure

Stable category: `HistoryUnavailable`.

Approved meaning: **“Reports include controlled history recorded on or after the report-source cutover. Earlier DHS report history is unavailable.”**

Localized UI wording belongs to a later product story. Runtime returns only the stable D1 tuple and safe guidance category, not T0, paths, values, identities, fingerprints, or provider details.

### DHS-011C

**`NotRequired` for v1.** No branch, executable, checkpoint, import profile, or data mutation is authorized. A future decision to migrate history requires a new owner-approved ADR and a new independently reviewed DHS-011C with sanitized inventory, lossless identity proof, Security review, exact D3 migration profile, reconciliation, and rollback contract.

## Rejected alternatives

### Migrate legacy history

Rejected because the evidence does not prove canonical identity, trusted UTC/zone provenance, stable session linkage, encoded alarm mapping, complete restart lifecycles, retained coverage, or deployed volume. Import would require fabrication or silent coercion.

### Indefinite dual-read

Rejected because it creates two authorities, inconsistent semantics, duplicate/collision risk, and nondeterministic history coverage.

### Query legacy repositories after cutover

Rejected because those repositories are bounded characterization evidence with ambient machine/time behavior and incomplete data, not production contracts.

## Consequences

- Reports intentionally exclude pre-cutover history and disclose that policy through the closed D1 result.
- DHS-011B remains blocked on published D3c and D2, plus an authoritative session bridge, approved alarm mapper, reviewed DHS D3 profile, and named release owner.
- The implementation is product/report integration only; hardware, acquisition, analysis, simulator, UI, printer, and legacy repository behavior remain unchanged.
