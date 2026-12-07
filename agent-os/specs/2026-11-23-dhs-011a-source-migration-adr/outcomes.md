# DHS report-source readiness and query outcomes

The DHS readiness outcome and the accepted D1 query tuple are separate closed contracts. Readiness never invents a D1 reason. Every non-ready readiness value and every non-`Completed` D1 tuple carries no canonical page/value and exposes no protected detail.

## DHS readiness outcomes

| DHS outcome | Retry | Required condition | Exact D1 fail-closed disposition if a query is attempted |
|---|---|---|---|
| `Ready` | `None` | One active compatible D3 generation, registered DHS profile, reconciled producers, valid D1/D3 provider, and requested coverage are ready | Evaluate the query and return exactly one legal D1 tuple below; `Ready` does not promise `Completed` |
| `SourceUnavailable` | `RetryWhenReady` | Required store/control/query dependency unavailable or provider deadline reached | `Unavailable / StorageUnavailable / RetryWhenReady` or `Unavailable / QueryTimeout / RetryWhenReady` according to the detected cause |
| `HistoryUnavailable` | `DoNotRetry` | Requested coverage begins before D3 generation-1 T0 | `Unavailable / HistoryUnavailable / DoNotRetry` |
| `MigrationRequired` | `DoNotRetry` | Active policy/profile requests migration although this ADR selects forward-only | `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` |
| `MigrationIncomplete` | `DoNotRetry` | Import state/receipts/records exist under the forward-only profile | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` |
| `IdentityInvalid` | `DoNotRetry` | Required identity absent, malformed, noncanonical, or not authoritative | `IntegrityBlocked / CorruptIdentity / DoNotRetry` |
| `IdentityCollision` | `DoNotRetry` | Duplicate identity, contradictory terminal, or receipt/fingerprint conflict | `IntegrityBlocked / DuplicateIdentity / DoNotRetry` |
| `MachineMismatch` | `DoNotRetry` | Valid request/binding/partition/record machine differs | `IntegrityBlocked / InconsistentMachine / DoNotRetry` |
| `ZoneInvalid` | `CorrectInput` | Request zone invalid, or active zone binding cannot be resolved | Request: `Rejected / InvalidReportingZone / CorrectInput`; stored binding conflict disables readiness and returns no query value |
| `SourceGap` | `DoNotRetry` | Missing lifecycle, cursor sequence, stable join, or complete source coverage | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` (or the more specific legal D1 integrity reason) |
| `UnknownMapping` | `DoNotRetry` | Unknown code, version, profile, or prohibited alarm/source mapping | `IntegrityBlocked / UnknownSourceCode / DoNotRetry` or `UnsupportedSourceVersion` as detected |
| `LimitExceeded` | `DoNotRetry` | D1 row/work/string bound or D3 retained-evidence bound exceeded | Exact D1 `LimitExceeded` tuple; invalid request page size remains the legal `Rejected / InvalidPageSize / CorrectInput` tuple |
| `Canceled` | `None` | Cancellation wins before terminal publication | `Canceled / OperationCanceled / None` |
| `InternalFailure` | `ContactSupport` | Controlled unexpected provider failure after redaction | `InternalFailure / ProviderFailure / ContactSupport` |

## Exhaustive accepted D1 query matrix (29 tuples)

Authority: `ReportSourceQueryResultV1.IsLegal` at accepted D1 `2176bb072fe9b4c263296c1d3b27c481c822b895`. “Page” means a constructor-valid page; all other rows require null page.

| # | D1 status | D1 reason | D1 retry | Page | DHS classification |
|---:|---|---|---|---|---|
| 1 | `Completed` | `None` | `None` | Required | `Ready` query result |
| 2 | `NotFound` | `RequestedEventNotFound` | `CorrectInput` | Null | Readiness remains `Ready`; exact Event absence |
| 3 | `Rejected` | `InvalidMachineId` | `CorrectInput` | Null | `IdentityInvalid` |
| 4 | `Rejected` | `InvalidRange` | `CorrectInput` | Null | `IdentityInvalid` request |
| 5 | `Rejected` | `InvalidReportingZone` | `CorrectInput` | Null | `ZoneInvalid` |
| 6 | `Rejected` | `InvalidDivision` | `CorrectInput` | Null | `IdentityInvalid` request |
| 7 | `Rejected` | `InvalidEventId` | `CorrectInput` | Null | `IdentityInvalid` request |
| 8 | `Rejected` | `InvalidPageSize` | `CorrectInput` | Null | `LimitExceeded` request |
| 9 | `Rejected` | `InvalidCursor` | `CorrectInput` | Null | `IdentityInvalid` request |
| 10 | `Busy` | `SnapshotCapacityExceeded` | `RetryWhenReady` | Null | `SourceUnavailable` |
| 11 | `Unavailable` | `StorageUnavailable` | `RetryWhenReady` | Null | `SourceUnavailable` |
| 12 | `Unavailable` | `QueryTimeout` | `RetryWhenReady` | Null | `SourceUnavailable` |
| 13 | `Unavailable` | `HistoryUnavailable` | `DoNotRetry` | Null | `HistoryUnavailable` |
| 14 | `SnapshotExpired` | `LeaseExpired` | `RestartQuery` | Null | `SourceUnavailable`; restart from page one |
| 15 | `Canceled` | `OperationCanceled` | `None` | Null | `Canceled` |
| 16 | `IntegrityBlocked` | `CursorTampered` | `DoNotRetry` | Null | `IdentityInvalid` |
| 17 | `IntegrityBlocked` | `CursorBindingMismatch` | `DoNotRetry` | Null | `IdentityInvalid` |
| 18 | `IntegrityBlocked` | `CursorSequenceInvalid` | `DoNotRetry` | Null | `SourceGap` |
| 19 | `IntegrityBlocked` | `CorruptIdentity` | `DoNotRetry` | Null | `IdentityInvalid` |
| 20 | `IntegrityBlocked` | `DuplicateIdentity` | `DoNotRetry` | Null | `IdentityCollision` |
| 21 | `IntegrityBlocked` | `InconsistentMachine` | `DoNotRetry` | Null | `MachineMismatch` |
| 22 | `IntegrityBlocked` | `InconsistentSession` | `DoNotRetry` | Null | `SourceGap` |
| 23 | `IntegrityBlocked` | `DiscontinuousSource` | `DoNotRetry` | Null | `SourceGap` |
| 24 | `IntegrityBlocked` | `UnknownSourceCode` | `DoNotRetry` | Null | `UnknownMapping` |
| 25 | `IntegrityBlocked` | `UnsupportedSourceVersion` | `DoNotRetry` | Null | `UnknownMapping` |
| 26 | `LimitExceeded` | `RowLimitExceeded` | `DoNotRetry` | Null | `LimitExceeded` |
| 27 | `LimitExceeded` | `WorkLimitExceeded` | `DoNotRetry` | Null | `LimitExceeded` |
| 28 | `LimitExceeded` | `StringLimitExceeded` | `DoNotRetry` | Null | `LimitExceeded` |
| 29 | `InternalFailure` | `ProviderFailure` | `ContactSupport` | Null | `InternalFailure` |

No alternate retry, page-bearing failure, custom reason, diagnostic-text mapping, or partial page is legal.

## Precedence

1. Cancellation before admission.
2. Contract/request construction and version checks.
3. D3 active-generation/profile/machine/zone compatibility.
4. Forward-only coverage (`HistoryUnavailable`).
5. D3 lease admission and D1 limits.
6. Immutable snapshot, identity, ordering, availability, and exact coverage checks.
7. Cancellation at every D1 conformance boundary before publication.
8. One terminal legal D1 result.

An identity, collision, machine, gap, or unknown-mapping error is never downgraded to field-level `Unknown`, `Deferred`, or `Incomplete`. Default rendering/logging may include only stable codes, retry, safe support correlation, and aggregate counts; it excludes source paths, raw values, identities, fingerprints, cursors, activation IDs, provider details, exception text, SSI, and credentials.
