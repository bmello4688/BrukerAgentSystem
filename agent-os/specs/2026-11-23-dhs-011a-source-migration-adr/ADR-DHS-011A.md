# ADR DHS-011A: Forward-only DHS report history at controlled cutover

- Status: Proposed for independent review
- Decision date: 2026-11-23
- Agent-system base: `8f99be2529ec7be4a17efb498719471a77fb82d8`
- DHS evidence baseline: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`
- Common.Reports evidence baseline: `664a09a9427cf2ade7fc155a1844c6505890c2bc`

## Context

DHS report composition needs canonical event, restart, and session snapshots. The current legacy report repositories do not contain the controlled identities, trusted UTC boundaries, encoded alarm reasons, or complete session lifecycles required by the shared report domain. Evidence identifiers below resolve through [the evidence register](evidence-register.md).

## Decision

### History

Select **`ForwardOnlyAtCutover`**.

No legacy DHS report record is imported into FDRS. No legacy repository, JSON file, text file, or in-memory list is queried after cutover. Requests whose required range begins before the controlled cutover instant return `HistoryUnavailable` with no canonical source value.

### Authoritative post-cutover store and API

- Store: FDRS v1 records committed through `Reports.Fdrs.Application.IFdrsRepository` and the provider-neutral storage abstraction.
- Query contract: the SHR-011D1 package-free `Reports.ReportSources.Contracts` project.
- Query port: `Reports.ReportSources.Contracts.IFdrsReportSourceQuery`.
- Methods:
  - `QueryEquipmentAsync(EquipmentReportSourceRequestV1, ReportSourcePageRequestV1, CancellationToken)`
  - `QueryEventAsync(EventReportSourceRequestV1, ReportSourcePageRequestV1, CancellationToken)`
  - `QueryUserAsync(UserReportSourceRequestV1, ReportSourcePageRequestV1, CancellationToken)`
- Legacy `IFdrsRepository.QueryNonSampleRecordsAsync` and `QueryCompletedSamplesAsync` are persistence primitives, not the product report-source API.

The SHR-011D1 publication commit is a mandatory DHS-011B base gate. DHS-011B cannot be marked Development-ready until that exact reviewed SHA is recorded in its story.

### Identity

- Post-cutover `SampleEventId` is allocated by the FDRS start-sample transaction and is never derived from legacy `SampleNumber`.
- Post-cutover `SessionId`, `UserId`, record IDs, and correlation IDs come only from their authoritative controlled producers.
- There is **no accepted legacy identity mapping**. Legacy `SampleNumber`, generated GUIDs, usernames, timestamp pairs, and repository order are not canonical identities.
- Any duplicate, collision, missing identity, unknown code, machine mismatch, or inconsistent session/event association fails closed.

### Production producers and commit boundaries

DHS-011B owns the `ReportingSystem/Dhs.FdrsIntegration/**` boundary and composes these producer seams:

| Canonical fact | Producer boundary | Durable commit point |
|---|---|---|
| Sample start | DHS controlled sample-submission boundary, before acquisition is accepted | Successful `StartSampleAsync` acceptance with allocated `SampleEventId` |
| Sample completion | DHS existing successful sample persistence/classification terminal boundary | Successful `CompleteSampleAsync` acceptance with the same event correlation |
| Alarm reasons | Approved encoded-code/strength mapper at sample completion | Same atomic sample-completion record; mapper absence/unknown input fails closed |
| Annotation | Authenticated annotation-save boundary targeting a committed event | Successful append-only `event-annotation-added` record |
| Restart | Application-owned controlled start and clean terminal-shutdown boundaries | Paired restart-started/restart-completed records; crash leaves an incomplete lifecycle |
| Session start/end/denial | Authoritative shared User Management session bridge, not legacy display-user state | Accepted session lifecycle record using stable `UserId`/`SessionId` |

No hook may change instrument communication, acquisition, classification, or hardware behavior. The FDRS producer observes already-authoritative product boundaries and fails report readiness closed if it cannot record them.

### Machine, zone, time, and source version

- Machine source: required controlled key `ReportsV1:MachineId`; 1–128 Unicode scalars; normalized once at composition; must equal the FDRS partition and every query request. `Environment.MachineName` is prohibited.
- Reporting zone source: required controlled key `ReportsV1:ReportingZoneId`; resolved once by `TimeZoneInfo.FindSystemTimeZoneById` on the supported Windows/.NET runtime. Empty/unknown IDs return `ZoneInvalid`. Ambient local time zone is prohibited.
- Zone changes require a reviewed configuration activation and service restart. Stored instants remain UTC and are never reinterpreted.
- Trusted time: injected `TimeProvider.GetUtcNow()` at the defined commit boundaries; legacy/local `DateTime.Now` is prohibited.
- Producer source ID/version: fixed `dhs.fdrs.producer` plus the deployed assembly informational version; missing/invalid values disable report-source readiness.

### Cutover

Cutover is one atomic operational boundary `T0` recorded by controlled configuration activation:

1. Quiesce report-source reads and reject new report requests as `SourceUnavailable`.
2. Require no active sample transaction and no unresolved producer receipt.
3. Validate machine, zone, source version, FDRS initialization, SHR-011D1 query conformance, authoritative session bridge, and approved alarm-code mapper.
4. Record the activation containing the configuration revision and trusted `T0`.
5. Enable FDRS producers before enabling the report-source facade.
6. Enable queries only for data whose required coverage begins at or after `T0`.

Mixed-version nodes fail readiness. Legacy and FDRS sources are never merged or dual-read.

### Reconciliation

Forward-only cutover imports zero legacy records. Reconciliation therefore requires:

- imported legacy record count = `0`;
- one accepted FDRS record/aggregate for each post-cutover producer commit;
- exact machine/configuration/source-version match;
- no duplicate identity, contradictory terminal, unexplained gap, or unknown mapping;
- query reconstruction count and canonical field hashes equal the committed post-cutover source facts for the bounded verification window.

Tolerance is zero. Any difference yields `SourceGap`, `IdentityCollision`, `MachineMismatch`, or `UnknownMapping` and leaves report queries disabled.

### Restart

FDRS receipts/correlations own idempotent retry. On process restart, DHS-011B initializes FDRS, resolves any ambiguous receipt, recovers an interrupted sample as the same failed event where the shared contract requires it, and resumes only after reconciliation. It never allocates a replacement identity for an accepted operation.

### Rollback

- Before step 4 of cutover: rollback is safe; revert the product composition change and leave legacy behavior unchanged.
- After `T0`: rolling back to a writer that does not emit FDRS is prohibited because it creates a silent report gap.
- A post-`T0` application rollback must retain the FDRS producer/query components or disable reports as `SourceUnavailable`; already committed FDRS data remains immutable.
- Rollback never re-enables legacy report reads and never deletes FDRS records.

The DHS product release owner is the rollback owner; the implementation handoff requires the named release owner before deployment.

### History disclosure

Stable category: `HistoryUnavailable`.

Approved operator/release meaning: **“Reports include controlled history recorded on or after the report-source cutover. Earlier DHS report history is unavailable.”**

Localized product wording belongs to the later product UI story. Runtime results expose only the stable category and retry disposition, not cutover paths, record values, identities, or provider details.

### DHS-011C

**`NotRequired`.** No legacy history is migrated. If a future owner decision requests legacy import, that is a new reviewed ADR and a new migration story; it cannot reopen this v1 cutover silently.

## Rejected alternatives

### Migrate legacy history

Rejected because the evidence does not prove canonical identity, trusted UTC provenance, stable session linkage, encoded alarm mapping, complete restart lifecycles, or complete retained data. Import would require fabrication or silent coercion.

### Indefinite dual-read

Rejected. It creates inconsistent semantics, duplicate/collision risk, two retention authorities, and non-deterministic history coverage.

### Query legacy repositories after cutover

Rejected. The repositories are bounded characterization sources with ambient machine/time behavior and incomplete data; they are not production contracts.

## Consequences

- Reports intentionally omit pre-cutover history.
- DHS-011B must introduce controlled post-cutover producers and the SHR-011D1 provider.
- DHS authorization/session migration must provide stable `UserId`/`SessionId` before User report readiness can be enabled.
- The approved alarm-code/strength mapping remains an implementation gate; raw compound names and quantities never enter canonical report facts.
