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
- page capacity is exactly 500 rows. Every non-final page contains exactly 500 rows; the final page may contain `0..500`. Callers cannot reduce the capacity. Maximum page count is exactly 20 for the 10,000-row ceiling. The cursor is at most 512 bytes. A request or continuation cannot cross source profile, cutover, machine, event, authorization, or snapshot identity.
- the mechanical worst-case call budget is `20 pages * 30 seconds = 600 seconds`; the 900-second lease leaves 300 seconds for provider/client handoff. Delay can still expire a chain, which discards the accumulator and restarts from page 1.

### Page versus terminal completion

`AnnotationHistoryPageCompletedV1` is the internal intermediate-page envelope. It binds contract version, request fingerprint, snapshot identity, page start ordinal, page row count, page work, page normalized-content UTF-8 bytes, page ordered-row root, and `NextCursor`. When `NextCursor` is non-null, this state is not a complete annotation-history result. It is available only to the protected REP-F2A accumulator and may not be rendered, displayed, exported, printed, included in document metadata, exposed to another caller, or content-logged.

REP-F2A must consume the cursor chain into one protected in-memory accumulator. REP-F0B may issue the terminal receipt `AnnotationHistorySnapshotCompletedV1` only when the final accepted page has `NextCursor = null` and the cumulative state re-attests every `AnnotationHistoryPageCompletedV1` in exact order. The receipt binds contract version, request fingerprint, exact machine/event, snapshot identity, source profile/cutover identity, `CoverageKind = CompleteEventHistory`, coverage-from cutover identity/UTC, coverage-through immutable snapshot identity, total rows, total work, total normalized-content UTF-8 bytes, final ordinal, and final ordered-row root. The final ordinal must equal the exact cumulative row count and every page start/count must be consecutive with no overlap or gap.

REP-F0A owns and must publish the exact canonical page-row-root and final-ordered-row-root recipes and accepted/rejected vectors before provider implementation. Roots are calculated from the canonical internal row fields in contract order and bind page ordinal plus every returned value; they are not caller-supplied and are never disclosed in the delivered report.

Any late authorization loss, cursor/snapshot expiry, N+1 bound, cancellation, timeout, integrity/retention failure, provider failure, page/root/ordinal/coverage mismatch, or missing terminal receipt discards and zeroizes the entire accumulator and terminal state. It produces no preview row, CSV/PDF byte, print job, partial/empty document, content log, cache entry, or resumable artifact. Query restart begins from page 1 under a new snapshot; previously accepted intermediate pages are never reused.

## Ordering and returned fields

### Accepted committed history

A record is eligible only when all of the following are true within the same immutable snapshot:

1. it is a canonical, supported-version committed `event-annotation-added` record with a matching durable operation receipt;
2. record identity and annotation identity are canonical and unique in the exact machine/event scope;
3. the target machine and positive event identity match one accepted terminal Event source row and the request;
4. opaque author user/session identity, controlled occurred UTC, normalized content, source profile/version, record fingerprint, and receipt binding are present and internally consistent;
5. the annotation graph for that event is complete: exactly one genesis has no predecessor; every later predecessor names one earlier accepted record for the same target; predecessor time/order is earlier; and there is no orphan, duplicate, cycle, fork, cross-machine target, cross-event target, or unsupported record mixed into the snapshot;
6. requested coverage begins at or after the bound forward-only cutover and all records needed to validate the event's history are retained and readable.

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
- maximum cumulative provider work units: `20,000`, counting every inspected candidate and decoded bounded value;
- maximum normalized annotation content: `512` Unicode scalar values per accepted record; oversized/corrupt committed evidence blocks the query rather than truncating it;
- maximum cumulative normalized annotation-content UTF-8 bytes: `20,480,000`;
- fixed page capacity: `500`; maximum page count: `20`; maximum snapshot lifetime: 15 minutes; maximum per-call deadline: 30 seconds; maximum cursor: 512 bytes.

Exactly N is accepted; N+1 returns the accepted bound-exceeded closed result with no page and no partial document. Resource accounting is cumulative across the cursor chain and cannot reset on continuation.

## Results

Only accepted D1 `Completed` calls may carry `AnnotationHistoryPageCompletedV1`, but a page is never externally complete. Only a verified `AnnotationHistorySnapshotCompletedV1` terminal receipt may be projected. A completed final snapshot with zero rows is the only legal empty history result. Denied, unavailable, unsupported profile/version, requested event not found, source gap, corrupt identity/evidence, inconsistent machine/event, invalid/tampered cursor, expired snapshot, bound exceeded, canceled, timeout, or internal/provider failure carries no usable terminal receipt and produces no report document.

The contract reuses the accepted D1 result taxonomy. In particular: pre-cutover or incomplete retained coverage is `Unavailable / HistoryUnavailable / DoNotRetry`; transient storage loss is `Unavailable / StorageUnavailable / RetryWhenReady`; deadline is `Unavailable / QueryTimeout / RetryWhenReady`; missing exact event is `NotFound / RequestedEventNotFound / CorrectInput`; malformed/incomplete history is `IntegrityBlocked / DiscontinuousSource / DoNotRetry`; unsupported profile/version is `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry`; and invalid/tampered/binding-mismatched cursor uses the corresponding accepted D1 rejected result. REP-F0A canonical vectors must freeze the exact accepted D1 tuple used for each remaining invalid input, authorization denial, cancellation, and resource-bound case rather than inventing product-local codes.

Safe diagnostics expose only the accepted stable result/reason/action tuple and opaque support correlation. They do not disclose machine/event/actor/session/annotation/record identities, predicates, match counts, bounds consumed, partitions, paths, endpoints, cursor contents, or raw exception text.

## Provider acceptance

REP-F0B must prove:

1. LiteDB and MongoDB parity for identical fixtures where both are release providers;
2. snapshot consistency across insert attempts, restart, cancellation, and continuation;
3. exact total order and tie-break behavior, including equal UTC and case-distinct IDs;
4. authorization loss and source-profile/cutover changes close every continuation;
5. N/N+1 page-count, row, work, content, cursor, lifetime, and deadline behavior, including 20/21 pages and refusal to start a page without a complete remaining call budget;
6. zero writes, zero D4 calls, zero mutation on all outcomes, and no direct provider/schema surface exposed to product code;
7. identical completed projection and coverage metadata in preview, CSV, PDF, and print;
8. negative vectors for selector substitution, cross-machine/event cursor use, partial provider failure, malformed committed data, and empty-result claims after non-completed execution.
9. negative vectors for orphan, duplicate, cycle, fork, cross-machine/event target, missing receipt/content, unsupported record, retained-history gap, legally removed history, and pre-cutover coverage.
10. multi-page vectors for valid consecutive page/root/ordinal/coverage aggregation and terminal completion, plus missing/duplicate/reordered/gapped/overlapping page, wrong root/final ordinal/coverage, missing terminal receipt, late-page authorization loss, row/work/content-byte N+1, expiry, corruption, cancellation, timeout, and provider failure, proving every intermediate row is discarded and zero preview/CSV/PDF/print/log output exists.

Provider publication and independent review are mandatory before REP-F0 or REP-F2A implementation begins.
