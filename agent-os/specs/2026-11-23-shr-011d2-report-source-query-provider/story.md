# SHR-011D2 - DataService Report-Source Query Provider

## State and authority

**Contract review. Implementation blocked until this exact amendment is independently accepted and published.**

- Common.Reports implementation base: exact published `a9112ffc8b7a526eea649ff3be6e2968c924f82b`.
- The base contains D1 authority `2176bb072fe9b4c263296c1d3b27c481c822b895`, accepted D3b `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`, and reviewed corrective D3c `9f85dab86d43f0a7f382375ebd5237cea5bf7c38`.
- Common.DataService dependency: exact published `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- D1 and D3 public contracts and Common.DataService remain unchanged by D2.

## Goal and value

Implement v1 `IFdrsReportSourceQuery` over the DataService storage abstraction so products can retrieve complete, stable, bounded report inputs without direct provider/schema access.

## Size and ownership

- Priority: P0; repository: Common.Reports.
- Branch after contract publication: `feature/shr-011d2-report-source-query-provider`.
- Worktree after contract publication: `C:\Git\Common.Reports-shr011d2-query-provider`.
- Owned: additive `Reports.Persistence.DataService/**` query-provider implementation/tests, provider conformance/failure/security tests, docs, and a narrow additive registration path under `Reports.ReportSourceControl.Integration/**`.
- Protected: Common.DataService source/schema/providers, D1/D3 public semantics, existing `IFdrsRepository` behavior, FDRS payload contracts and evidence, calculations/documents, products, runtime configuration, UI, printers, and hardware.
- `AddReportSourceControlV1` behavior remains unchanged. D2 registration is a separate additive method.

## Baseline requirements

1. Implement `IFdrsReportSourceQuery` separately from `IFdrsRepository`; no cast, inheritance, private schema access, or service-locator coupling.
2. Use only the published DataService abstraction and FDRS/D3 contracts. Missing authoritative data fails closed; never query legacy files, scan through an evaluator fallback, or synthesize values.
3. Enforce D1 ordering, row/work/string/page/cursor/date bounds, closed outcome tuples, five-minute absolute snapshot leases, and one monotonic 30-second deadline per call.
4. Freeze complete projection values on first-page admission. A continuation never dereferences mutable FDRS rows.
5. Exact Event queries use only positive FDRS `SampleEventId`; User joins only by stable `SessionId`; Equipment includes only complete event and restart evidence permitted by D1.
6. Unknown payload/code, missing mandatory evidence, gaps, corrupt identity, inconsistent machine/session, duplicate terminal evidence, or unsupported versions return a zero-value controlled failure.

## Decision 1 - provider-wide admission over per-machine D3 leases

D1's four-snapshot capacity remains provider-wide. D2 owns a provider-scope admission ledger; D3's existing per-machine lease contract is not weakened or extended.

### Provider scope

- The host must inject one stable `ProviderScopeId` shared by every process using the same provider deployment. It is 1..128 Unicode scalars, is treated as sensitive, has no default, and may not be logged.
- The fixed provider partition key is `report-source-provider-v1:` plus lowercase SHA-256 of `T(ProviderScopeId)`, where `T(x) = U32BE(strict-UTF8-byte-count(x)) || strict-UTF8(x)`.
- Collections are `fdrs_report_source_provider_state_v1` with key `state` and `fdrs_report_source_provider_slots_v1` with keys `slot/0` through `slot/3`.
- State stores schema/contract version, provider-scope fingerprint, CAS generation, and a canonical fingerprint. Each slot is either Empty, Reserved, or Ready and binds its ordinal, generation, snapshot ID, MachineId, request fingerprint, D3 lease ID, activation-history fingerprint, creation/expiry instants, state, and its canonical fingerprint. The self-fingerprint field is the only field excluded from each fingerprint preimage.
- The transaction reads state with an ascending-ID `Limit=2` query and slots with ascending-ID `Limit=5`; accepted initialized cardinalities are exactly one key `state` and exactly four keys `slot/0`..`slot/3`. Exactly when both queries return zero rows, the first admission transaction creates state generation zero plus four Empty slots and then performs ordinary admission. Any partial namespace, N+1 row, unexpected/missing key, duplicate binding, generation disagreement, or current-version fingerprint mismatch is controlled integrity evidence and causes zero admission writes. Valid future schema/contract versions are controlled unsupported evidence and also cause zero writes.

### Admission and cleanup

1. In one serialized provider-partition transaction, initialize only the genuinely absent namespace described above, validate the complete bounded state/slot query results including fingerprints, treat expired entries as Empty, reserve the lowest Empty ordinal, and increment the generation.
2. A reservation immediately counts toward the provider-wide maximum. Four live Reserved/Ready slots across any MachineIds cause a fifth request to return `Busy / SnapshotCapacityExceeded / RetryWhenReady` without queuing or calling D3.
3. Acquire the existing per-machine D3 lease using the same snapshot ID and activation-history fingerprint.
4. Materialize the immutable snapshot in its MachineId partition.
5. In one provider-partition CAS transaction, promote the matching Reserved slot to Ready. Only then may a first page be exposed.
6. Failure compensates snapshot, D3 lease, and slot in reverse order. Compensation is idempotent and cannot release another generation's reservation.
7. Continuations require the Ready slot, active D3 lease, snapshot root, request, activation fingerprint, expiry, and cursor bindings to agree.
8. Final page, cancellation, timeout, or terminal failure releases all resources idempotently. Crash leftovers are inaccessible and expire lazily after the absolute five-minute lease; no provider-wide D3 enumeration is required.

No partial slot transition is visible. A crash may leave only a complete Reserved/Ready expirable binding or a complete unexposed snapshot, never a caller-visible partial page.

## Decision 2 - closed D3 mapping, cursor authority, and replay control

### D3 to D1 mapping

| Exact D3 result | D1 result |
|---|---|
| Success with the method's valid non-null payload | continue |
| `Canceled / OperationCanceled / None`, or thrown `OperationCanceledException` | `Canceled / OperationCanceled / None` |
| `Unavailable / StorageUnavailable / RetryWhenReady` | `Unavailable / StorageUnavailable / RetryWhenReady` |
| `Unavailable / AcceptanceUnconfirmed / RetryWhenReady` | `Unavailable / StorageUnavailable / RetryWhenReady` |
| `IntegrityBlocked / LeaseConflict / DoNotRetry` | `Busy / SnapshotCapacityExceeded / RetryWhenReady` |
| `Rejected / MachineMismatch / DoNotRetry` | `IntegrityBlocked / InconsistentMachine / DoNotRetry` |
| `Rejected / IdentityConflict / DoNotRetry` | `IntegrityBlocked / DuplicateIdentity / DoNotRetry` |
| `Rejected / InitialStateNotEmpty / DoNotRetry` | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` |
| `IntegrityBlocked / IntegrityFailure / DoNotRetry` | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` |
| `IntegrityBlocked / TransitionNotQuiescent / DoNotRetry` | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` |
| `Unsupported / UnsupportedVersion / DoNotRetry` | `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` |
| Control LimitExceeded, PermanentRejection, malformed success, illegal tuple, or unmapped result | `InternalFailure / ProviderFailure / ContactSupport` |

Every non-success has no page. D2 consumes the direct D3 store result; compatibility health is not used as a control decision.

### Key authority

- D2 adds one narrow host-facing integration contract, `IReportSourceCursorKeyRingV1`. No default/development implementation is permitted.
- The key ring exposes opaque HMAC-SHA-256 sign/verify handles for exactly one current signing key and at most one previous verification key. Raw key material is never returned to D2, persisted in D2 documents/cursors, or logged.
- Key IDs match `[A-Za-z0-9._-]{1,64}` and are non-secret. Key authority is host-protected and stable across processes/restarts sharing the `ProviderScopeId`.
- The previous key remains verifiable until every cursor it signed is beyond the absolute five-minute lease expiry. Rotation may not shorten an existing cursor's verification window.
- Missing/unavailable authority returns `Unavailable / StorageUnavailable / RetryWhenReady`. Unknown key ID, invalid MAC, noncanonical base64url, invalid fixed-width field, or unsupported cursor version returns `IntegrityBlocked / CursorTampered / DoNotRetry`.

### Cursor and sequence

- D2 generates each D3 snapshot ID as exactly 32 lowercase hexadecimal characters from 128 cryptographically random bits; this is valid under the published D3 `SnapshotIdV1` grammar. It is decoded to its 16 raw bytes in the cursor.
- The cursor body is exactly `U8(1) || U8(keyIdByteCount) || ASCII(keyId) || snapshotIdBytes16 || U8(slotOrdinal) || I64BE(slotGeneration) || I64BE(nextOrdinal) || I64BE(expiresUnixMilliseconds) || bindingFingerprintBytes32`. Slot ordinal is 0..3; generation and next ordinal are nonnegative; expiry must reproduce the root's canonical UTC millisecond instant exactly.
- The binding fingerprint is `SHA256(ASCII("report-source-cursor-binding-v1") || 00 || T(providerScopeFingerprint) || T(queryKind) || T(machineId) || T(requestFingerprint) || T(snapshotId) || U8(slotOrdinal) || I64BE(slotGeneration) || T(d3LeaseId) || T(activationHistoryFingerprint) || U32BE(pageSize) || I64BE(expiresUnixMilliseconds))`. The same 32-byte value is persisted in the matching slot and root and is recomputed from the current request and attested stored bindings before any page is returned.
- The MAC preimage is `ASCII("report-source-cursor-v1") || 00 || U32BE(cursorBodyByteCount) || cursorBody`. The cursor is canonical unpadded RFC 4648 base64url of `cursorBody || HMAC-SHA256(key,macPreimage)`. Its maximum is 228 ASCII bytes at a 64-byte key ID, below D1's 512 UTF-8-byte limit; alternate encodings, padding, trailing bytes, or noncanonical field values are rejected.
- MAC verification is constant-time. Cursor/key/MAC plaintext never enters diagnostics.
- The snapshot root stores `NextExpectedOrdinal`. A continuation point-reads the root by the request MachineId plus decoded snapshot ID, validates root/slot/D3 lease fingerprints and the binding fingerprint, then compares and advances the ordinal by CAS only when the requested ordinal and cursor agree.
- Replay, duplicate, skip, stale generation, and concurrent use return `IntegrityBlocked / CursorSequenceInvalid / DoNotRetry` with no page and no ordinal advance.

## Decision 3 - canonical identities and User temporal semantics

### Source identities

Identity preimage is:

`ASCII("report-source-identity-v1") || 00 || T(kind) || T(machineId) || T(sourceKey)`

`T` is the strict length frame defined above. Inputs are their already validated canonical stored values; there is no normalization or case folding. Output is the named prefix plus lowercase SHA-256 hexadecimal:

- Event: `event:<hash>`, source key is invariant-decimal positive `SampleEventId`.
- Restart: `restart:<hash>`, source key is restart correlation ID.
- Granted/open/incomplete session: `session:<hash>`, source key is `SessionId`.
- Denied attempt: `denied:<hash>`, source key is attempt correlation ID.

Duplicate source keys, hash/identity collisions, conflicting records, missing restart pairs, or missing session membership evidence fail closed; D2 never deduplicates them.

### User range

- Resolve the requested inclusive dates under the requested reporting zone exactly as the existing ReportService does: local midnight at the start date and at the day after the end date form one half-open UTC range `[startUtc,endUtc)`.
- Unknown zones return `Rejected / InvalidReportingZone / CorrectInput`. Invalid or ambiguous boundary midnight, reversed range, or date overflow returns `Rejected / InvalidRange / CorrectInput`.
- A denied attempt is included exactly when its occurrence instant is `>= startUtc && < endUtc`.
- A completed nonzero session is the half-open interval `[sessionStartUtc,sessionEndUtc)` and is included exactly when `sessionStartUtc < endUtc && sessionEndUtc > startUtc`.
- A zero-duration session is treated as an occurrence instant and uses the denied-attempt inclusion rule.
- Open/incomplete sessions are `[sessionStartUtc,+infinity)` and are included when `sessionStartUtc < endUtc`.
- A User event is included only when its completion `EndUtc` is in `[startUtc,endUtc)` and its stable `SessionId` matches an included non-denied session. Events from matching sessions but outside the report range remain excluded.
- Denied attempts never own events. Missing, duplicate, cross-machine, or conflicting membership evidence fails closed with the matching D1 identity/session/integrity result.

## Decision 4 - immutable snapshot byte, chunk, and deadline envelope

### Storage namespace and atomicity

- Machine-partition collections are `fdrs_report_source_query_roots_v1` keyed by snapshot ID and `fdrs_report_source_query_chunks_v1` keyed by `<snapshot-id>/<four-digit-ordinal>`.
- A root binds schema/contract version, provider-scope fingerprint, slot ordinal/generation, query kind, MachineId, request fingerprint, snapshot and D3 lease IDs, activation-history fingerprint, creation/expiry instants, requested page size, cursor binding fingerprint, total rows/work/canonical bytes/chunks, next expected ordinal, and a canonical root fingerprint.
- A chunk binds the root, ordinal, row range/count, canonical payload byte count, complete frozen D1 projections, and a canonical chunk fingerprint. The chunk payload is exactly `SUM(U32BE(rowJsonLength) || rowJson)` for its contiguous rows. Rows are never split across chunks and chunks never contain mutable FDRS references.
- State, slot, root, and chunk fingerprint preimages are respectively `ASCII("report-source-provider-state-v1")`, `ASCII("report-source-provider-slot-v1")`, `ASCII("report-source-query-root-v1")`, or `ASCII("report-source-query-chunk-v1")`, followed by `00 || U32BE(canonicalJsonByteCount) || canonicalJson`. `canonicalJson` is strict UTF-8 from `ReportSourceJsonV1` over a v1 DTO whose explicit property order is exactly the stored-field order listed above, excluding only its self-fingerprint field. Every root/chunk/slot/state row is recomputed before it influences admission, paging, cleanup, or release. Malformed known-v1 evidence or any mismatch is controlled integrity failure with zero page and zero state advance; valid future versions are controlled unsupported evidence.
- Source reads, validation, canonicalization, every chunk insert, and root insert occur inside one serialized MachineId transaction. It commits completely or writes no snapshot document.
- Root validation queries chunks by indexed snapshot ID, ordered by ordinal then ascending ID, with `Limit=65`; it requires exactly the root-declared 0..64 deterministic chunk keys, contiguous ordinals, row ranges/counts, fingerprints, and aggregate totals. The N+1 row, omission, duplicate, reorder, cross-root row, or aggregate mismatch fails closed before any projection influences a page.
- Slot/D3/snapshot operations are separate bounded transactions coordinated by the admission sequence. Lost acknowledgment or crash may leave a complete inaccessible expirable resource, never a partial root/chunk set or exposed cursor.

### Exact canonical byte count

The v1 byte count is the exact length of:

`ASCII("report-source-frozen-snapshot-v1") || 00 || U32BE(headerJsonLength) || headerJson || U32BE(rowCount) || SUM(U32BE(rowJsonLength) || rowJson)`

- `headerJson` is strict UTF-8 from `ReportSourceJsonV1` over a v1 DTO with explicit property order: `schemaVersion, contractVersion, providerScopeFingerprint, slotOrdinal, slotGeneration, queryKind, machineId, requestFingerprint, snapshotId, d3LeaseId, activationHistoryFingerprint, createdUtc, expiresUtc, pageSize, totalRows, totalWork`.
- Each `rowJson` is strict UTF-8 from `ReportSourceJsonV1` for the complete frozen D1 projection in final total order.
- The count includes the domain and all framing above. Provider BSON/LiteDB encoding, indexes, root fields outside the header, and chunk document envelopes are excluded.
- Independent golden vectors must freeze the header, each row kind, mixed rows, zero rows, and all N/N+1 boundaries.

### Exact limits

- Maximum canonical snapshot bytes: 67,108,864 (64 MiB).
- Maximum chunk projection payload: 1,048,576 canonical bytes (1 MiB).
- Maximum rows per chunk: 500.
- Maximum chunks: 64. Zero chunks is valid only for an empty Equipment/User snapshot.
- Existing D1 maxima remain 10,000 rows and 20,000 work.
- A single row over 1 MiB, total byte N+1, or required chunk 65 returns `LimitExceeded / StringLimitExceeded / DoNotRetry` with zero page and no caller-visible partial snapshot.
- Existing row/work N+1 retains `RowLimitExceeded`/`WorkLimitExceeded` respectively.

### Deadline

- The monotonic 30-second first-page deadline covers provider-slot admission, D3 history/lease work, source read, validation, canonicalization, key signing, snapshot commit, slot promotion, and cursor/page creation.
- Continuations have their own monotonic 30-second deadline and cannot slide the five-minute absolute lease.
- Cancellation and deadline use first-accepted-event semantics. When either wins, no cursor advances and no page is exposed; a transaction already accepted as committed first completes under the corresponding success/recovery path.
- Timeout before publication aborts or compensates and returns `Unavailable / QueryTimeout / RetryWhenReady`.
- Final acceptance must prove the maximum accepted first-page snapshot completes within 25 seconds on LiteDB and live MongoDB, leaving five seconds of contract headroom. Failure blocks implementation publication and requires Product/Architecture re-authorization of the byte ceiling; no fallback or silent weakening is allowed.

## Implementation slices after contract publication

1. Provider shell, request validation, closed D3 mapper, key-ring contract, cursor codec, and root sequence CAS.
2. Provider-scope state/slots, mixed-machine admission, expiry, and idempotent compensation.
3. Snapshot root/chunk schemas, exact canonical codec, limits, and golden vectors.
4. Bounded FDRS materializer with complete-history evidence, canonical identities, pairing, membership, and fail-closed validation.
5. Equipment, exact Event, and User projection assemblers with frozen ordering/time semantics.
6. Separate additive DI registration under `Reports.ReportSourceControl.Integration/**`; existing D3 registration behavior remains byte-for-byte unchanged.
7. Conformance, provider, security, failure, stress, docs, and narrow solution/project integration.

Use one Feature Engineering stream. Reviewer Integration reviews only frozen exact SHAs in detached clean worktrees. Shared solution/project/integration files are edited in one final integration window.

## Required validation

1. Full shared D1 conformance and exact closed-result mapper coverage, including malformed success and every legal D3 failure tuple.
2. Virgin namespace creation; `Limit=2/5` and zero/one/two/four/five state-slot cardinalities; every partial/missing/extra/unexpected-key shape; state/slot fingerprint tamper; mixed-machine provider-wide admission 4/5, same-machine 4/5, reserved-slot counting, nonqueueing, release/re-admission, expiry, crash points, CAS loss, and compensation idempotence.
3. Current/previous key rotation across process restart; unavailable authority; unknown key/version; exact 32-hex snapshot IDs; independent cursor/binding golden vectors; maximum-key-ID 228-byte cursor; MAC/format/cross-binding; replay/skip/duplicate/concurrent cursor use; constant-time comparison and disclosure scans.
4. Independent identity vectors for every kind, strict framing, Unicode/non-normalized values, collision injection, duplicate/conflict/missing pair/membership, and shuffled provider enumeration.
5. User exact-boundary vectors: start/end instants, zero duration, completed intersection, open/incomplete, denied, DST invalid/ambiguous midnight, events inside/outside range, and cross-machine/session faults.
6. Rows 10,000/10,001; work 20,000/20,001; bytes 64 MiB N/N+1; chunk payload 1 MiB N/N+1; chunks 64/65; rows per chunk 500/501; zero-row snapshot; single oversized row.
7. Root/chunk fingerprint tamper, missing/extra/reordered/cross-root chunks, aggregate mismatch, exact `Limit=65` N+1, and future-version vectors; cancellation/timeout before and after every phase; lost acknowledgment; restart recovery; byte-identical seeded evidence preservation; zero partial root/chunk writes; and no exposed page/cursor on failure.
8. Maximum accepted first-page snapshot at or below 25 seconds independently on LiteDB and live MongoDB; the 30-second N/N+1 deadline and five-minute expiry boundaries.
9. Existing repository/import/audit/report/document and D3 integration regressions unchanged; Common.DataService remains clean at its exact pin.
10. Full Common.Reports Release build; four format checks; diff/scope/dependency/vulnerability/disclosure/secrecy/attribution/package/clean-clone gates; mandatory detached exact-SHA Reviewer Integration GO.

No hardware or simulator validation applies to this data-only story.

## Outcome and rollback

- Publication requires exact-SHA review and remote verification before DHS-011/TQ-011 consume D2.
- Rollback reverts the additive D2 implementation before product use. D2 slots/snapshots are versioned, non-authoritative, bounded, and expire within five minutes.
- Rollback never rewrites/deletes FDRS or D3 evidence. Prior versions ignore expired D2-private collections.
- No D2 source branch or implementation begins until this story amendment is accepted and published.
