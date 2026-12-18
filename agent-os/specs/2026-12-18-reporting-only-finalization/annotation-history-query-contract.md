# Read-only annotation-history query contract

## Boundary

REP-F0A defines a product-neutral, read-only report-source query over already committed machine-partition `event-annotation-added` records. REP-F0B implements it. It is not an annotation writer, D4 capability, persistence primitive, provider-schema surface, current-state resolver, global existence probe, or activation input.

Runtime callers select only the exact report request: authorized caller context, controlled `MachineId`, positive `SampleEventId`, accepted source-profile/version, and page size. They cannot supply collection, index, predicate, sort, partition, provider, field projection, target list, cursor contents, or query plan.

## Request and snapshot

- `ContractVersion = 1` and `QueryKind = EventAnnotationHistory` are method-bound.
- `MachineId` is the exact controlled report-source machine identity; `SampleEventId` is positive and must identify the Event report target.
- authorization requires the published report-view capability for this machine/event and is rechecked on every page.
- the provider creates an opaque snapshot lease and integrity-protected cursor. The cursor binds contract/query kind, request fingerprint, machine, event, source profile/version, cutover identity, snapshot identity, page size, next ordinal, cumulative rows/work, and absolute expiry.
- snapshot lifetime is exactly five minutes and never slides. Per-call deadline is 30 seconds. Expired or mismatched continuation returns a closed restart result with no page.
- page size is `1..500`. The cursor is at most 512 bytes. A request range or continuation cannot cross source profile, cutover, machine, event, authorization, or snapshot identity.

## Ordering and returned fields

Committed records are ordered by:

1. controlled `OccurredUtc` ascending;
2. canonical `AnnotationId` ascending by lowercase ASCII representation;
3. committed `RecordId` ascending with ordinal comparison.

The internal report-source projection allowlist is: contract version, committed record identity, exact machine, positive event ID, annotation ID, optional predecessor annotation ID when present in the committed record, opaque author user ID, opaque author session ID, controlled occurred UTC, normalized committed annotation content, source profile/version, and request/snapshot metadata. No receipt, head, manifest, provider key, collection/index name, partition roster, fingerprint, query plan, exception, or storage topology is returned.

The delivered report allowlist is narrower: occurred UTC and normalized committed annotation content. Actor/session and record identities remain internal unless a separately published disclosure mapping explicitly authorizes a display value. All formats apply the same redaction.

The query returns immutable history only. It does not collapse predecessors, select a current winner, infer supersession, retirement, deletion, absence outside the snapshot, or provider virginity.

## Resource limits

- maximum cumulative returned annotation rows: `10,000`;
- maximum cumulative provider work units: `20,000`, counting every inspected candidate and decoded bounded value;
- maximum normalized annotation content: `512` Unicode scalar values per accepted record; oversized/corrupt committed evidence blocks the query rather than truncating it;
- maximum page size: `500`; maximum snapshot lifetime: five minutes; maximum per-call deadline: 30 seconds; maximum cursor: 512 bytes.

Exactly N is accepted; N+1 returns the accepted bound-exceeded closed result with no page and no partial document. Resource accounting is cumulative across the cursor chain and cannot reset on continuation.

## Results

Only `Completed` carries a page. A completed final snapshot with zero rows is the only legal empty history result. Denied, unavailable, unsupported profile/version, requested event not found, source gap, corrupt identity/evidence, inconsistent machine/event, invalid/tampered cursor, expired snapshot, bound exceeded, canceled, timeout, or internal/provider failure carries no page and produces no report document.

Safe diagnostics expose only the accepted stable result/reason/action tuple and opaque support correlation. They do not disclose machine/event/actor/session/annotation/record identities, predicates, match counts, bounds consumed, partitions, paths, endpoints, cursor contents, or raw exception text.

## Provider acceptance

REP-F0B must prove:

1. LiteDB and MongoDB parity for identical fixtures where both are release providers;
2. snapshot consistency across insert attempts, restart, cancellation, and continuation;
3. exact total order and tie-break behavior, including equal UTC and case-distinct IDs;
4. authorization loss and source-profile/cutover changes close every continuation;
5. N/N+1 page, row, work, content, cursor, lifetime, and deadline behavior;
6. zero writes, zero D4 calls, zero mutation on all outcomes, and no direct provider/schema surface exposed to product code;
7. identical completed projection and coverage metadata in preview, CSV, PDF, and print;
8. negative vectors for selector substitution, cross-machine/event cursor use, partial provider failure, malformed committed data, and empty-result claims after non-completed execution.

Provider publication and independent review are mandatory before REP-F0 or REP-F2A implementation begins.
