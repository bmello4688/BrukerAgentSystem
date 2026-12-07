# DHS post-cutover field, source, and disposition matrix

Authority: accepted SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895` and published SHR-011D3a/D3b `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`. **Authoritative** means committed after the active D3 `ForwardOnlyCutover` generation. **Fail closed** means no page and no canonical value.

## Request, source, and version identity

| D1 field | Exact source/disposition | Invalid or legacy disposition |
|---|---|---|
| `ContractVersion` | Constant `ReportSourceContractV1.Version == 1` | Any other version -> `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` |
| `QueryKind` | Method-bound D1 kind (`Equipment`, `Event`, or `User`) | Cross-method kind/cursor -> `IntegrityBlocked / CursorBindingMismatch / DoNotRetry` |
| `MachineId` | Active D3 binding `MachineId`; request, FDRS partition, records, page, and lease must match ordinally | Ambient machine name prohibited; malformed request -> `Rejected / InvalidMachineId`; valid unequal evidence -> `IntegrityBlocked / InconsistentMachine` |
| Date range | Authorized normalized inclusive `DateOnly` request | Legacy culture/local strings prohibited; invalid range -> `Rejected / InvalidRange / CorrectInput` |
| `ReportingZoneId` | Active D3 binding `ReportingZoneId` plus `ReportingZoneFingerprint` and `ZoneFingerprintVersion` | Ambient zone prohibited; invalid request -> `Rejected / InvalidReportingZone`; stored/binding mismatch -> fail closed before query readiness |
| Equipment division | D1 request enum/value | Unknown value -> `Rejected / InvalidDivision / CorrectInput` |
| Event ID | Positive FDRS `SampleEventId` allocated by accepted start transaction | Legacy `SampleNumber` is never mapped; invalid -> `Rejected / InvalidEventId`; absent exact event -> `NotFound / RequestedEventNotFound` |
| Request fingerprint | D1 constructor-computed lowercase SHA-256 of the normalized request; recomputed and compared, never supplied by FDRS or UI | Mismatch/tamper -> `InvalidCursor`, `CursorTampered`, or `CursorBindingMismatch` according to the D1 boundary |
| Producer profile | Product-edge `dhs-report-source-v1`, profile version `1`, registered with no default | Missing/unknown profile or version -> `UnsupportedSourceVersion`; Common.Reports must contain no DHS profile literals |
| Source component/version | Active D3 binding `SourceComponentName=dhs.fdrs.integration` and controlled SemVer `SourceComponentVersion`; also bind writer/query/provider/control versions and configuration revision | Assembly file version, branch, path, or ambient process metadata is not authority; mismatch/unknown -> `UnsupportedSourceVersion` |

## Projection identity algorithm

The D1 `SourceIdentity` is a stable row identity, not the producer-profile ID or source-component version. It is formed once from accepted FDRS persistence identity, in lowercase ASCII, and never regenerated from time, order, username, or legacy values.

| Projection | Exact D1 `SourceIdentity` | Collision/incomplete rule |
|---|---|---|
| Event | `dhs-event-v1:<completion-record-id-D>` using the accepted terminal FDRS `CompletionRecordId` | Missing/noncanonical completion ID -> `CorruptIdentity`; duplicate/conflicting identity -> `DuplicateIdentity` |
| Restart | `dhs-restart-v1:<completion-record-id-D>` using the accepted `software-restart-completed` record after correlation to exactly one start | Missing pair, contradictory boundary, or duplicate -> `DiscontinuousSource`/`DuplicateIdentity` |
| Accepted/open/incomplete session | `dhs-session-v1:<session-start-record-id-D>`; the same identity survives completion or recovery classification | No stable start record, user, or session ID -> `CorruptIdentity`/`InconsistentSession` |
| Denied session | `dhs-denial-v1:<access-decision-record-id-D>`; `SessionId` remains null as D1 requires | Fabricated session ID or missing decision record -> `InconsistentSession` |

Generated GUIDs at read time, legacy sample numbers, timestamps, usernames, repository ordinals, and hashes of protected values are prohibited identities.

## Event and restart fields

| D1 field | Authoritative post-cutover source | Availability / failure disposition |
|---|---|---|
| Event `MachineId` | Active D3 machine plus FDRS partition/record machine | Mandatory; mismatch -> `InconsistentMachine` |
| Event `EventId` | FDRS sample aggregate `SampleEventId` | Mandatory positive value; no legacy mapping |
| Event `EndUtc` / `Result` | Accepted `sample-analysis-completed` record | Mandatory terminal pair; missing/contradictory -> `DiscontinuousSource` |
| Event `UserId` / `SessionId` | Stable actor/session envelope committed at sample start and invariant through completion | Mandatory; missing/join mismatch -> `CorruptIdentity` or `InconsistentSession` |
| Annotation availability/value | Latest legal append-only annotation chain targeting the event | Present or known absent is `Available`; DHS v1 does not emit `Unknown`. Incomplete/tampered chain -> `DiscontinuousSource`, never fabricated text |
| Alarm availability/reasons | Approved encoded-code/strength list committed atomically with completion | Non-alarm has `Available` + empty; alarm has `Available` + nonempty ordered list. DHS v1 does not emit `Unknown`; absent mapper/code -> `UnknownSourceCode` |
| Restart `MachineId` | Active D3 machine and both restart record machines | Mandatory/matching |
| Restart `StartUtc` / `EndUtc` | Correlated `software-restart-started` and accepted completed record using injected UTC | Only completed pairs project. Incomplete restart remains readiness/quiescence evidence and yields no D1 restart row |

## Session fields and all legal availability states

| Lifecycle | `SessionId` | `EndUtc` | `EndUtcAvailability` | Source/disposition |
|---|---|---|---|---|
| `Completed` | Required | Required | `Available` | Accepted start plus end records with stable user/session join |
| `Open` | Required | Null | `Deferred` | Accepted start/access records and no terminal at immutable snapshot boundary |
| `Incomplete` | Required | Null | `Incomplete` | Recovery proves the lifecycle cannot obtain a trustworthy endpoint; this is a deliberate D1 row state, not a provider gap |
| `Denied` | Null | Null | `Available` | Accepted denied access decision with stable `UserId`; no session identity is invented |

All session rows also require `ContractVersion=1`, stable `SourceIdentity`, matching `MachineId`, stable `UserId`, and trusted `StartUtc`. A missing record, ambiguous correlation, or inconsistent join is a zero-page `InconsistentSession`/`DiscontinuousSource` failure; it is never converted to `Incomplete`. User-query events join only by a projected non-null stable `SessionId`.

## Page, fingerprint, snapshot, and cursor metadata

| D1 page/result field | Exact source/disposition |
|---|---|
| `RequestFingerprint` | The exact D1 request fingerprint; identical on result, page, and every continuation |
| Page `MachineId` / `QueryKind` | Exact normalized request binding; every projection must match |
| `Lease.SnapshotId` | D1 opaque source-view ID bound one-to-one to a D3 `SnapshotIdV1` query lease; never logged or derived from records |
| `Lease.CreatedUtc` / `ExpiresUtc` | Injected `TimeProvider`; absolute five-minute D1/D3 lease, never sliding |
| Activation-history fingerprint | D3 complete canonical activation-history fingerprint bound into the D3 lease and opaque D1 cursor; change invalidates continuation and requires restart |
| `StartOrdinal` / `ExpectedOrdinal` | Zero on first page; exact cumulative prior row count on continuation |
| `PageSize` | Caller value 1-500, immutable for the snapshot |
| `CumulativeRows` | Exact published event + restart + session top-level rows; maximum 10,000 |
| `CumulativeWork` | Every inspected provider candidate/nested value/join per D1; maximum 20,000 and never less than rows |
| `NextCursor` | Opaque, integrity-protected binding to kind, request fingerprint, D3 history fingerprint, snapshot, page size, next ordinal, and expiry; null only on final/empty completion |
| Projection lists | Equipment: events/restarts only; Event: exactly one event; User: sessions plus stable-session-joined events |
| Result page | Present only for `Completed`; every other legal D1 result has null page |

## Coverage and legacy disposition

`T0` is the D3 generation-1 `Initial / ForwardOnlyCutover` `ActivatedUtc`. Coverage beginning before `T0` returns exactly `Unavailable / HistoryUnavailable / DoNotRetry`. No page is created and no post-cutover subset is mixed with legacy data. Legacy repositories/files remain read-only evidence and are never a report-source fallback.
