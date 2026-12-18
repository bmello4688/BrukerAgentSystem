# Read-only annotation-history query contract

## Boundary

REP-F0A defines a product-neutral, read-only report-source query over already committed machine-partition `event-annotation-added` records. REP-F0B implements it. It is not an annotation writer, D4 capability, persistence primitive, provider-schema surface, current-state resolver, global existence probe, or activation input.

Runtime callers select only the exact report request: authorized caller context, controlled `MachineId`, positive `SampleEventId`, and accepted source-profile/version. Page capacity is provider-fixed. Callers cannot supply collection, index, predicate, sort, partition, provider, field projection, target list, page size, cursor contents, or query plan.

## Request and snapshot

- `ContractVersion = 1` and `QueryKind = EventAnnotationHistory` are method-bound.
- `MachineId` is the exact controlled report-source machine identity; `SampleEventId` is positive and must identify the Event report target.
- authorization requires the published report-view capability for this machine/event and is rechecked on every page.
- the provider creates an opaque snapshot lease and integrity-protected cursor. The cursor binds contract/query kind, request fingerprint, machine, event, source profile/version, cutover identity, snapshot identity, fixed page capacity, next ordinal, cumulative rows/work/content bytes, page count, and absolute expiry.
- snapshot lifetime is exactly 15 minutes and never slides. Per-call deadline is 30 seconds. Before each page, the provider requires at least one full 30-second call budget before absolute expiry; otherwise it returns the closed expired-snapshot result without reading or returning a page.
- page capacity is exactly 500 rows. Every non-final page contains exactly 500 rows; a nonempty final page contains `1..500`. A zero-row snapshot returns no page and only the authenticated terminal receipt with the zero-row root. Callers cannot reduce the capacity. Maximum page count is exactly 20 for the 10,000-row ceiling. The cursor is at most 512 bytes. A request or continuation cannot cross source profile, cutover, machine, event, authorization, or snapshot identity.
- terminal detection uses snapshot-bound limit-plus-one. Before completing page 20, the provider probes ordinal 10,001 inside the same immutable snapshot and charges the probe as work. With no row 10,001, page 20 and the terminal receipt complete in that same call; with row 10,001, the provider returns `LimitExceeded / RowLimitExceeded / DoNotRetry` with no page or receipt. No page-21 request or accepted page 21 exists. Canonical vectors cover 9,999, 10,000, and 10,001 rows, including exact multiples of 500.
- the mechanical worst-case call budget is `20 calls * 30 seconds = 600 seconds`; the page-20 call includes limit-plus-one lookahead, final root calculation, terminal-receipt encoding, and HMAC signing. The 900-second lease leaves 300 seconds for provider/client handoff. Delay can still expire a chain, which discards the accumulator and restarts from page 1.

### Page versus terminal completion

`AnnotationHistoryPageCompletedV1` is the internal page envelope. It binds contract version, request fingerprint, snapshot identity, page start ordinal, page row count, page work, canonical page bytes, page normalized-content UTF-8 bytes, page ordered-row root, and `NextCursor`. An intermediate `PageCompleted` result requires a non-null `NextCursor`; a final page has null cursor and is legal only nested in the same `SnapshotCompleted` result as its authenticated terminal receipt. A page envelope alone is never a complete annotation-history result. It is available only to the protected report-composition accumulator and may not be rendered, displayed, exported, printed, included in document metadata, exposed to another caller, or content-logged.

The report-source consumer must consume the cursor chain into one protected in-memory accumulator. REP-F0B may issue the terminal receipt `AnnotationHistorySnapshotCompletedV1` only for either a verified zero-row snapshot with no page or a final accepted page with `NextCursor = null`; any required limit-plus-one probe must find no excess row, and the cumulative state must re-attest every page envelope in exact order. The receipt binds contract version, request fingerprint, exact machine/event, snapshot identity, source profile/cutover identity, provider instance and receipt-key generation, `CoverageKind = CompleteEventHistory`, coverage-from cutover identity/UTC, coverage-through immutable snapshot identity, total rows, total work, total canonical page bytes, total normalized-content UTF-8 bytes, final ordinal, and final ordered-row root. Zero rows require total rows/page bytes/content bytes/final ordinal all zero and the exact aggregate genesis. For nonempty results, the final ordinal must equal the exact cumulative row count and every page start/count must be consecutive with no overlap or gap.

Canonical encodings are length-delimited and unambiguous: ASCII domain, one NUL byte, then each field as `U32BE(byte-count) || bytes`; integers use fixed-width signed big-endian, UTC uses exact Unix milliseconds, GUIDs use RFC 4122 network-order bytes, optional fields use one presence byte followed by the encoded value, controlled strings use canonical UTF-8, and hashes are 32 raw bytes. A row fingerprint is SHA-256 of domain `report-annotation-history-row-v1` followed by exactly: contract version, committed record ID, machine ID, positive event ID, annotation ID, optional predecessor annotation ID, opaque author user ID, opaque author session ID, record `OccurredUtc`, normalized content, source-profile version, request fingerprint, and snapshot identity. A page root is SHA-256 of domain `report-annotation-history-page-v1`, request fingerprint, snapshot identity, page start ordinal, page row count, and the ordered row fingerprints. The aggregate genesis is SHA-256 of ASCII `report-annotation-history-zero-v1`. For each row ordinal starting at zero, `root_(i+1)` is SHA-256 of domain `report-annotation-history-step-v1`, `root_i`, ordinal, and row fingerprint. The terminal ordered-row root is `root_N`; zero rows use the aggregate genesis exactly. REP-F0A publishes byte fixtures and accepted/rejected vectors for every preimage, zero rows, equal-time tie breakers, page boundary, page substitution, and aggregate recurrence before provider implementation.

Page cursors and terminal receipts use the accepted D1 provider key-ring abstraction: opaque HMAC-SHA-256 sign/verify handles, one current signing key and at most one previous verification key, raw key material never exposed. The receipt MAC preimage is domain `report-annotation-history-terminal-v1` plus the complete canonical receipt body. Key ID/generation, provider instance, source activation-history fingerprint, request, snapshot, and absolute expiry are bound. Verification uses constant-time comparison; unknown/future/revoked keys, wrong provider/epoch, cross-request or cross-snapshot replay, body/MAC substitution, and receipt use after expiry are integrity-blocked. The previous key remains verifiable only until every lease it signed expires.

Any late authorization loss, cursor/snapshot expiry, N+1 bound, cancellation, timeout, integrity/retention failure, provider failure, page/root/ordinal/coverage mismatch, or missing terminal receipt disposes owned buffers and drops all accumulator and terminal references. Immutable managed strings are not claimed to be physically zeroized. No intermediate content may be persisted, cached, logged, reused, exposed to another caller, or emitted as preview, CSV/PDF, print, metadata, partial/empty document, or resumable artifact. Query restart begins from page 1 under a new snapshot; previously accepted intermediate pages are never reused.

## Ordering and returned fields

### Accepted committed history

A record is eligible only when all of the following are true within the same immutable snapshot:

1. it is a canonical, supported-version committed `event-annotation-added` record with a matching durable operation receipt;
2. record identity and annotation identity are canonical and unique in the exact machine/event scope;
3. the target machine and positive event identity match one accepted terminal Event source row and the request;
4. opaque author user/session identity, controlled occurred UTC, normalized content, source profile/version, record fingerprint, and receipt binding are present and internally consistent;
5. the annotation graph for that event is one complete linear correction chain: exactly one genesis has no predecessor; every later record names the immediately prior accepted annotation for the same target; every accepted annotation except the terminal one has exactly one successor; predecessor order is earlier; and there is no independent second genesis, orphan, duplicate, cycle, fork, cross-machine target, cross-event target, or unsupported record mixed into the snapshot;
6. requested coverage begins at or after the bound forward-only cutover and all records needed to validate the event's history are retained and readable.

The committed FDRS record `OccurredUtc` is authoritative for ordering and disclosure. Payload `CreatedUtc` must equal that value exactly; disagreement is `IntegrityBlocked / DiscontinuousSource / DoNotRetry`. The v1 single-linear-chain rule intentionally matches the existing accepted single-current-annotation behavior. REP-F0G must prove every eligible post-cutover fixture conforms; any independent annotation, fork, or nonconforming deployed source blocks Event readiness rather than being silently omitted or linearized.

Any malformed, duplicate, orphaned, cyclic, forked, cross-target, missing-receipt, missing-content, unsupported, or partially readable history returns `IntegrityBlocked / DiscontinuousSource / DoNotRetry` with no page. Coverage beginning before cutover, or legally removed/unavailable history that prevents complete immutable-history projection, returns `Unavailable / HistoryUnavailable / DoNotRetry` with no page. The read-only release does not reconstruct, truncate, repair, backfill, or label such a result empty.

Only the Event report consumes annotation history. Equipment and User reports do not select annotations by date or joined Event membership. The Event request selects one exact authorized machine/event target; annotation timestamps do not broaden or narrow target membership.

Committed records are ordered by:

1. controlled `OccurredUtc` ascending;
2. canonical `AnnotationId` ascending by lowercase ASCII representation;
3. committed `RecordId` ascending with ordinal comparison.

The versioned internal `ReportSourceAnnotationHistoryItemV1` allowlist is: contract version, committed record identity, exact machine, positive event ID, annotation ID, optional predecessor annotation ID, opaque author user ID, opaque author session ID, controlled occurred UTC, normalized committed annotation content, source profile/version, and request/snapshot metadata. No receipt, head, manifest, provider key, collection/index name, partition roster, fingerprint, query plan, exception, or storage topology is returned.

The versioned delivered `EventAnnotationHistoryRowV1` allowlist is exactly: occurred UTC and normalized committed annotation content. Actor/session, annotation, predecessor, record, receipt, machine, and event identities remain internal and are never displayed, exported, printed, or logged. A future display-author mapping requires a new reviewed schema version; v1 has none. Preview, CSV, PDF, and print apply the identical row schema, existing per-output authorization, SSI/security footer, redaction, and coverage statement.

The query returns immutable history only. It does not collapse predecessors, select a current winner, infer supersession, retirement, deletion, absence outside the snapshot, or provider virginity.

## Resource limits

- maximum cumulative returned annotation rows: `10,000`;
- provider work is charged exactly as follows: one unit per page-call authorization recheck; one per candidate index entry or terminal-absence position inspected; one per accepted FDRS record decoded; one per matching durable receipt read-and-decoded; one per accepted row inserted into/validated against the linear graph; one per accepted row canonicalized-and-hashed; one for snapshot creation; one for exact terminal Event binding; and one for terminal receipt encode-and-sign. No other operation may silently consume unreported work;
- every page call uses the stateless reinspection design and requests at most `501` ordered candidate positions from its authenticated page boundary. The first `500` accepted positions form the page; position `501` is the charged lookahead that proves either another page or terminal absence. When another page exists, that lookahead candidate is not retained in provider snapshot state: the next call re-inspects it as that page's first accepted candidate and charges it again. No pending-candidate value, allocation, or cursor field exists. This same rule applies at every full-page boundary, including exact multiples of `500`; on page 20, position `501` is the absent terminal probe or row `10,001` and is never decoded, returned, or allocated as an accepted row;
- maximum cumulative provider work units: `50,043`. For 10,000 accepted rows and 20 calls the exact total is `20 + (20 * 501) + 10,000 + 10,000 + 10,000 + 10,000 + 1 + 1 + 1 = 50,043`. Candidate-inspection work is `10,020`: the 19 cross-page lookahead candidates are each inspected once as the prior page's lookahead and again as the next page's first accepted candidate, and page 20 charges its terminal-absence or row-10,001 position;
- maximum normalized annotation content: `512` Unicode scalar values per accepted record; oversized/corrupt committed evidence blocks the query rather than truncating it;
- maximum cumulative normalized annotation-content UTF-8 bytes: `20,480,000`;
- maximum canonical serialized `AnnotationHistoryPageCompletedV1` response bytes: `1,572,864`;
- maximum protected accumulator canonical bytes, including internal identities, canonical rows, page envelopes, roots, and terminal receipt: `33,554,432`;
- maximum additional provider-plus-consumer working-set delta attributable to one request: `134,217,728` bytes, measured by the accepted deterministic allocation/working-set harness with no competing query;
- maximum active annotation-history snapshots per provider instance: `4`; the aggregate additional working-set ceiling is `536,870,912` bytes and a fifth request is `Busy / SnapshotCapacityExceeded / RetryWhenReady` before snapshot creation;
- fixed page capacity: `500`; maximum page count: `20`; maximum snapshot lifetime: 15 minutes; maximum per-call deadline: 30 seconds; maximum cursor: 512 bytes.

Exactly N is accepted; N+1 is detected before excess allocation or emission and returns the matching closed limit result with no page, terminal receipt, or partial document. Resource accounting includes canonical envelope/identity/root overhead, is cumulative across the cursor chain, and cannot reset on continuation. REP-F0B uses bounded buffers rather than an unbounded object graph and proves the exact work recipe plus row, work, page-response, accumulator, and working-set N/N+1 independently. A 10,001-row fixture closes as `RowLimitExceeded`. A separate conformance-only work-meter fixture, unavailable from every production request/DTO/API, executes the same 10,000-row chain and reports one explicitly named `ConformanceInjectedWork` charge immediately before terminal receipt signing: zero injected units proves acceptance at `50,043`; one injected unit proves `WorkLimitExceeded` at `50,044` with no receipt or output. `ConformanceInjectedWork` is test instrumentation, not an allowed production charge category, and the production meter rejects any unclassified charge.

## Contract and provider placement

- Additive request, internal item, page, terminal receipt, result, reason, retry, canonical encoder, and verifier DTOs live only in Common.Reports `Reports.ReportSources.Contracts/AnnotationHistory*.cs`; canonical vectors and conformance live in `Reports.ReportSources.Contracts.Tests/Fixtures/annotation-history-v1/` and `Reports.ReportSources.Contracts.Conformance/AnnotationHistoryConformanceV1.cs`.
- LiteDB/Mongo query implementation, cursor/receipt authentication, snapshot storage, and bounded provider buffers live only in Common.Reports `Reports.Persistence.DataService/AnnotationHistory*.cs` with tests in `Reports.ReportSources.Contracts.Tests/AnnotationHistory*Tests.cs` and provider conformance fixtures.
- REP-F0B may consume only the existing generic Common.DataService document/query/transaction surfaces. It adds no FDRS, annotation, history, schema, index, or capability contract to Common.DataService.
- TripleQuadUI owns only REP-F0C..F0G product producer/D3 integration and the later report consumer. Product code cannot access provider schema or persistence primitives.

The additive annotation-history result is a separate closed union; it does not weaken existing D1 DTOs. Legal tuples are exactly:

| Status | Allowed reason | Retry | Value |
|---|---|---|---|
| `PageCompleted` | `None` | `None` | one internal page with non-null continuation only |
| `SnapshotCompleted` | `None` | `None` | nonempty final page with null continuation plus authenticated terminal receipt, or zero-row receipt with no page |
| `NotFound` | `RequestedEventNotFound` | `CorrectInput` | none |
| `Rejected` | `InvalidMachineId`, `InvalidEventId`, `InvalidSourceProfile`, or `InvalidRequest` | `CorrectInput` | none |
| `Denied` | `AuthorizationDenied` | `DoNotRetry` | none |
| `Busy` | `SnapshotCapacityExceeded` | `RetryWhenReady` | none |
| `Unavailable` | `StorageUnavailable` or `QueryTimeout` | `RetryWhenReady` | none |
| `Unavailable` | `HistoryUnavailable` | `DoNotRetry` | none |
| `SnapshotExpired` | `LeaseExpired` | `RestartQuery` | none |
| `Canceled` | `OperationCanceled` | `None` | none |
| `IntegrityBlocked` | `CursorTampered`, `CursorBindingMismatch`, `CursorSequenceInvalid`, `CorruptIdentity`, `DuplicateIdentity`, `InconsistentMachine`, `DiscontinuousSource`, `UnsupportedSourceVersion`, `ReceiptInvalid`, or `AggregateMismatch` | `DoNotRetry` | none |
| `LimitExceeded` | `PageLimitExceeded`, `RowLimitExceeded`, `WorkLimitExceeded`, `ContentLimitExceeded`, `PageByteLimitExceeded`, `AccumulatorLimitExceeded`, or `MemoryLimitExceeded` | `DoNotRetry` | none |
| `InternalFailure` | `ProviderFailure` | `ContactSupport` | none |

Every other tuple, extra value, malformed success, or unmapped provider result is constructor-invalid and maps at the product boundary to `InternalFailure / ProviderFailure / ContactSupport` with no value.

## Results

Only the additive `PageCompleted` result may carry an intermediate `AnnotationHistoryPageCompletedV1`, and it requires a non-null continuation. Only `SnapshotCompleted` may carry an authenticated `AnnotationHistorySnapshotCompletedV1`; a nonempty completion carries its null-continuation final page in the same result, while a snapshot-bound empty probe carries the zero-count/genesis-root receipt and no page. No status named `Completed` exists in this additive union. Accepted vectors cover both nonempty and zero-row completion; substitutions involving a page without receipt, receipt without required final page, page on zero-row completion, non-genesis zero-row root, nonzero zero-row count/ordinal/bytes, or success value on any other status are rejected. Denied, unavailable, unsupported profile/version, requested event not found, source gap, corrupt identity/evidence, inconsistent machine/event, invalid/tampered cursor, expired snapshot, bound exceeded, canceled, timeout, or internal/provider failure carries no usable terminal receipt and produces no report document.

The additive union above preserves the accepted D1 status/retry meanings while closing annotation-history-specific reasons exactly. In particular: pre-cutover or incomplete retained coverage is `Unavailable / HistoryUnavailable / DoNotRetry`; transient storage loss is `Unavailable / StorageUnavailable / RetryWhenReady`; deadline is `Unavailable / QueryTimeout / RetryWhenReady`; missing exact event is `NotFound / RequestedEventNotFound / CorrectInput`; malformed/incomplete history is `IntegrityBlocked / DiscontinuousSource / DoNotRetry`; unsupported profile/version is `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry`; and invalid/tampered/binding-mismatched cursor uses the matching closed integrity reason. REP-F0A canonical vectors cover every legal tuple and reject every illegal combination.

Safe diagnostics expose only the accepted stable result/reason/action tuple and opaque support correlation. They do not disclose machine/event/actor/session/annotation/record identities, predicates, match counts, bounds consumed, partitions, paths, endpoints, cursor contents, or raw exception text.

## Provider acceptance

REP-F0B must prove:

1. LiteDB and MongoDB parity for identical fixtures where both are release providers;
2. snapshot consistency across insert attempts, restart, cancellation, and continuation;
3. exact total order and tie-break behavior, including equal UTC and case-distinct IDs;
4. authorization loss and source-profile/cutover changes close every continuation;
5. N/N+1 page-count, row, exact work recipe at 50,043/50,044, content, canonical page bytes, accumulator bytes, working-set delta, cursor, lifetime, and deadline behavior, including 9,999/10,000/10,001 rows, stateless reinspection at every full-page boundary, snapshot-bound row-10,001 lookahead, rejection of pending-candidate cursor/state substitutions, the conformance-only injected-charge fixture, and refusal to start a page without a complete remaining call budget;
6. a deterministic four-concurrent-snapshot harness proving aggregate additional working-set delta remains at or below `536,870,912`, simultaneous fifth requests lose atomically before cursor/snapshot/buffer allocation, and cancellation, failure, and expiry release the slot and owned buffers before a replacement is admitted;
7. zero writes, zero D4 calls, zero mutation on all outcomes, and no direct provider/schema surface exposed to product code;
8. identical completed projection and coverage metadata in preview, CSV, PDF, and print;
9. negative vectors for selector substitution, cross-machine/event cursor use, partial provider failure, malformed committed data, and empty-result claims after non-completed execution;
10. negative vectors for orphan, duplicate, cycle, fork, cross-machine/event target, missing receipt/content, unsupported record, retained-history gap, legally removed history, and pre-cutover coverage;
11. multi-page vectors for valid consecutive page/root/ordinal/coverage aggregation and terminal completion, plus missing/duplicate/reordered/gapped/overlapping page, wrong root/final ordinal/coverage, missing terminal receipt, late-page authorization loss, row/work/content-byte N+1, expiry, corruption, cancellation, timeout, and provider failure, proving every intermediate row is discarded and zero preview/CSV/PDF/print/log output exists.

Provider publication and independent review are mandatory before REP-F0C..F0G or REP-F2 implementation begins.
