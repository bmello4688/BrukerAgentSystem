# DHS report-source readiness outcomes

Every result is version 1, mutually exclusive, and contains only the stable code, retry disposition, and optional safe guidance category. Every result except `Ready` carries no canonical source value. Default string rendering is redacted.

| Outcome | Retry | Required condition | Safe guidance category |
|---|---|---|---|
| `Ready` | `None` | Controlled configuration, producers, FDRS, query contract, coverage, and reconciliation are valid | `Ready` |
| `SourceUnavailable` | `RetryWhenReady` | Required producer/store/query dependency is unavailable before a value is constructed | `TemporarilyUnavailable` |
| `HistoryUnavailable` | `CorrectInput` | Requested coverage begins before trusted cutover `T0` | `PreCutoverHistoryUnavailable` |
| `MigrationRequired` | `DoNotRetry` | Reserved for a future reviewed migration policy; impossible under this ADR's v1 configuration | `ConfigurationBlocked` |
| `MigrationIncomplete` | `DoNotRetry` | Reserved fail-closed response if imported data is detected despite forward-only configuration | `SupportRequired` |
| `IdentityInvalid` | `DoNotRetry` | Required identity absent, malformed, out of range, or not authoritative | `SupportRequired` |
| `IdentityCollision` | `DoNotRetry` | Duplicate identity, contradictory terminal, or receipt fingerprint conflict | `SupportRequired` |
| `MachineMismatch` | `DoNotRetry` | Request, configuration, partition, or record machine differs | `SupportRequired` |
| `ZoneInvalid` | `CorrectInput` | Reporting-zone key is empty, unknown, or fails controlled resolution | `ConfigurationRequired` |
| `SourceGap` | `DoNotRetry` | Discontinuous source or missing required lifecycle prevents a canonical value | `SupportRequired` |
| `UnknownMapping` | `DoNotRetry` | Unknown source version/code or absent approved alarm mapping | `SupportRequired` |
| `LimitExceeded` | `DoNotRetry` | Row, work, string, page, cursor, span, or lease limit exceeded | `NarrowRequestOrSupport` |
| `Canceled` | `None` | Cancellation accepted before terminal publication; no value published | `Canceled` |
| `InternalFailure` | `ContactSupport` | Controlled unexpected failure after safe redaction | `SupportRequired` |

## Precedence

1. Pre-cancellation
2. Contract/version validation
3. Machine and zone validation
4. Coverage (`HistoryUnavailable`)
5. Admission/limits
6. Snapshot integrity and canonical mapping
7. Cancellation before publication
8. `Ready`

An identity, collision, machine, gap, or unknown-mapping error is never downgraded to incomplete field availability. Provider details, exception text, source paths, raw records, machine/user/session identities, SSI, and credentials are never included.
