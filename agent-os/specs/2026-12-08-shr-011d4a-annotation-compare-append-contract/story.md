# SHR-011D4A — Annotation Compare-and-Append Contract

## State

**Contract-first planning candidate; not development-ready until renewed triad accepts the exact design, a named Product/Data Governance/Security authority signs the annotation-content retention basis, and the 0C2 release/operations/storage authority signs an actionable capacity-recovery runbook.** Base Common.Reports is `a000f3e7e044826ab42b64b170fe7b4c4059eea7`; exact Common.DataService dependency is `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.

## Outcome

Publish additive Common.Reports contracts, canonical encodings, conformance vectors, and compatibility rules for atomic annotation compare-and-append on the existing generic transaction/query API.

## Frozen numeric bounds

- Admission is provider-wide: at most `4` live D4 append/reconciliation reservations across all machines and targets. A fifth request is nonqueued and returns `StorageUnavailable / RetryWhenReady / annotation-admission-busy-v1` before any D3 call or FDRS mutation. Reservations have an absolute five-minute lease, are inaccessible after caller loss, and are reclaimed lazily and idempotently.
- One head row per `(MachineId, SampleEventId)`; query `N=1`, `N+1=2` detects duplicates.
- Annotation generation is positive and consecutive, maximum `1,024` per target. Generation `1,025` returns `LimitExceeded / DoNotRetry / annotation-chain-limit-v1` with zero mutation.
- Manifest reconstruction uses provider-native keyset pages of at most `500` rows and stops after `1,025` rows. Exact `1,024` is legal; the extra row is overflow evidence, never truncated acceptance.
- Annotation text remains bounded by existing FDRS v1 at `512` Unicode scalars. Existing controlled-ID, opaque-reference, UTC, fingerprint, and D3 attempt limits are unchanged.
- D4 has no provider-wide lifetime target/row ceiling. Every operation point-reads one deterministic target and materializes at most the bounded target chain; it never counts or enumerates all targets. Durable-store exhaustion or inability to reserve/commit is transient `StorageUnavailable / RetryWhenReady` with zero speculative acceptance, not a permanent evidence-limit outcome.

## Provider-wide reservation namespace and fencing

1. D4 reuses the published D2 `ProviderScopeId` and typed canonical scope encoding; it introduces no second scope identity or ambient default. Its provider partition is `annotation-provider-v1:` plus lowercase SHA-256 of the published `T(ProviderScopeId)` encoding. The scope value and fingerprint are sensitive and never logged.
2. Collections are `fdrs_annotation_provider_state_v1` at key `state` and `fdrs_annotation_provider_slots_v1` at exact keys `slot/0` through `slot/3`. State contains schema/contract version, provider-scope fingerprint, positive-or-zero Int64 CAS generation, and canonical self-fingerprint. A slot contains schema/contract version, ordinal, state (`Empty`, `Reserved`, or `Bound`), fencing generation, and self-fingerprint; non-empty states additionally contain opaque ReservationId, MachineId, positive SampleEventId, complete request/draft fingerprint, acquired UTC, absolute expiry UTC, and optional D3 OperationId (`null` only while `Reserved`). Field order, nullability, enum values, and fingerprint bytes are canonical vectors; the self-fingerprint alone is excluded from its preimage.
3. Queries are ascending `$id` with `Limit=2` for state and `Limit=5` for slots. A genuinely absent namespace is exactly zero rows from both queries; the first admission atomically creates state generation zero plus four Empty slots and performs ordinary reservation. Partial namespace, extra/missing/unexpected key, duplicate binding, illegal shape/state, current-version fingerprint mismatch, or generation/fence disagreement is integrity failure with zero mutation. A valid future version is unsupported with zero mutation.
4. Every reserve, bind, release, and reclaim transaction validates all five rows, increments the checked state CAS generation, and writes that generation into each changed slot as its fencing token. `Int64.MaxValue` is `LimitExceeded / DoNotRetry` with zero writes. The lowest Empty/expired ordinal wins deterministically; exact replay returns the existing matching reservation rather than allocating another.
5. Every D4 FDRS mutation transaction re-reads and re-attests the state and matching slot, requires exact ReservationId/request/D3-operation/fencing-token binding and unexpired lease, and includes the fence in the canonical acceptance evidence. After reclaim advances the fence, the previous holder cannot write, clear, or replace D4 evidence. D3 terminalization remains exact/idempotent over its immutable draft; a process that loses the D4 fence exits to provider-owned reconciliation and cannot invent a different terminal result.
6. Expiry never silently clears evidence. Lazy reclaim advances the fence and may reuse the slot only after bounded receipt/head/D3 inspection classifies the prior attempt as terminal or transfers the same immutable operation into reconciliation. Crash leftovers are caller-inaccessible; a reclaimed or transferred holder cannot expose a second result.

## Canonical evidence model

1. Add provider-neutral logical DTOs for `AnnotationHeadV1`, `AnnotationManifestEntryV1`, `AnnotationAppendReceiptV1`, and `AnnotationAcceptanceEvidenceV1`. Provider document/BSON/LiteDB bytes never enter fingerprints. Common.Reports owns additive collections `fdrs_annotation_heads_v1` and `fdrs_annotation_manifest_v1`; the existing `fdrs_append_receipts_v1` remains the receipt authority.
2. The head key is lowercase SHA-256 of UTF-8 `annotation-head-v1\n{machineId}\n{sampleEventId-invariant-decimal}`. The manifest key is lowercase SHA-256 of UTF-8 `annotation-manifest-v1\n{headKey}\n{generation-invariant-decimal}`. Noncanonical case, whitespace, decimal form, collection/key identity, or target mismatch is integrity failure.
3. A manifest entry contains contract version, head key, generation, annotation ID, optional predecessor annotation ID, committed record ID, append-receipt ID, draft fingerprint, record fingerprint, controlled occurred UTC, previous chain fingerprint, and resulting chain fingerprint in exactly that order.
4. Generation 1 has no predecessor and uses the published zero-chain sentinel. Each later entry names the prior annotation and prior chain fingerprint. The head contains contract version, target, generation/count, current annotation ID, current record ID, current receipt ID, and final chain fingerprint.
5. Chain fingerprint is SHA-256 over the published typed canonical encoding of the previous fingerprint plus the complete current manifest entry excluding its resulting fingerprint. Head fingerprint is SHA-256 over the complete typed head DTO. Canonical vectors freeze every byte, key, field order, sentinel, and boundary.

## Non-cyclic FDRS-to-D3 state machine

1. The producer first acquires one fully fingerprinted provider-wide D4 reservation. Only an admitted request creates or reads one D3 Pending operation whose draft fingerprint binds the exact expected head, new annotation, target, actor/session/time, content fingerprint, and profile/configuration identity. A reservation is then CAS-bound to that exact D3 operation; binding loss returns controlled availability with no second operation.
2. The D4 transaction validates the complete bounded head/manifest/record/receipt evidence, then atomically writes the FDRS annotation record, append receipt, manifest entry, and new head. These FDRS rows bind the D3 operation ID and draft fingerprint but never a D3 resolution, ledger version, or acceptance fingerprint.
3. After FDRS commit, D3 independently reads and attests the FDRS bundle and resolves Accepted with record ID, target SampleEventId, repository receipt ID, and an acceptance-proof fingerprint computed solely from canonical D4 acceptance evidence. D3 is downstream and cannot participate in the FDRS chain hash.
4. A stale expected head performs zero FDRS mutation. D3 resolves the Pending operation as `ProvenNotAccepted` using additive `PermanentRejectionCodeV1.StaleAnnotationHead = 2` and `NotAcceptedDispositionV1.StartNewIdentityAfterRefresh = 3`. This is the durable terminal representation for `Conflict / DoNotRetry / stale-annotation-head-v1`; it is not Accepted evidence and never aborts activation.
5. Cancellation or storage loss before possible FDRS commit leaves D3 Pending until reconciliation. No receipt plus the exact unchanged expected head proves not accepted with existing `RetrySameIdentity`; a receipt proves Accepted; a different valid append-only head proves stale; contradictory/unknown evidence remains Pending and blocks transition while returning integrity/unsupported. No path fabricates acceptance or leaves an unclassifiable orphan Pending operation.
6. Exact replay returns the original terminal operation and receipt. Contradictory operation/fingerprint reuse is integrity failure. Same-operation automatic retry after stale is prohibited; an intentional correction after refresh uses fresh annotation and D3 operation identities.

## Closed result taxonomy

| Evidence | FDRS result | D3 result | Mutation |
|---|---|---|---|
| Four live provider reservations before operation creation | `StorageUnavailable / RetryWhenReady / annotation-admission-busy-v1` | No D3 operation exists | Zero mutation; prepared unpublished identities may be reused only if every binding is unchanged |
| Exact first append/correction or exact committed replay | Success | Accepted after independent attestation | One atomic FDRS bundle; one D3 terminal resolution |
| Expected head differs from valid current head | `Conflict / DoNotRetry / stale-annotation-head-v1` | `ProvenNotAccepted / StaleAnnotationHead / StartNewIdentityAfterRefresh` | No FDRS write; D3 terminal rejection only |
| No receipt and expected head unchanged after canceled/unavailable attempt | Canceled or `StorageUnavailable / RetryWhenReady` | Proven-not-accepted with `RetrySameIdentity` before bounded retry | No FDRS write |
| Possible commit cannot yet be resolved | `AcceptanceUnconfirmed / RetryWhenReady / annotation-acceptance-reconciliation-v1` | Pending; blocks transition | No additional write; reconciliation only |
| Known-v1 malformed/contradictory evidence | `DataIntegrityBlocked / DoNotRetry` | Pending; integrity blocks transition | Zero mutation, byte-identical evidence |
| Syntactically valid future D4 version | additive `Unsupported / DoNotRetry` | Pending; unsupported blocks transition | Zero mutation |
| Chain row `1,025`, generation overflow, or bound violation | additive `LimitExceeded / DoNotRetry` | Pending; limit blocks transition | Zero mutation |
| Existing annotation evidence without valid D4 head/manifest | `Unsupported / DoNotRetry / pre-d4-annotation-evidence-v1` | No D4 operation may start | Zero mutation |

Add `FdrsFailureCategory.Unsupported = 10` and `FdrsFailureCategory.LimitExceeded = 11` after existing `CursorExpired = 9`; no existing value is renumbered. Add only `PermanentRejectionCodeV1.StaleAnnotationHead = 2` and `NotAcceptedDispositionV1.StartNewIdentityAfterRefresh = 3` to D3; all other D3 state/retry semantics remain unchanged.

`AcceptanceUnconfirmed / RetryWhenReady` is an internal reconciliation disposition, not permission for the producer or UI to submit the same or a new identity. The provider owns bounded receipt/head/D3 reconciliation until it returns the original Accepted terminal result or proves not accepted. Only an exact D3 `ProvenNotAccepted / RetrySameIdentity` result authorizes the existing bounded same-identity retry; stale-head terminalization requires refresh plus fresh identities. New admissions never bypass an unresolved operation for the same draft or target.

## Virgin, upgrade, and retention posture

1. D4 v1 supports only a virgin annotation boundary per machine partition: other FDRS evidence may exist, but there must be zero `event-annotation-added` records, D4 heads, manifests, or D4 receipts before D4 readiness. Provider-native `Limit=1` probes every relevant evidence family. Existing annotation evidence returns `pre-d4-annotation-evidence-v1`; no automatic reconstruction, import, dual read, or destructive migration is allowed.
2. Once D4 is ready, direct generic `AppendRecordAsync` of `event-annotation-added` returns `Unsupported / DoNotRetry / annotation-boundary-required-v1`. Every annotation write must use D4.
3. Existing sample FIFO/cleanup never deletes D4 heads, manifests, receipts, fingerprints, or acceptance/control evidence. They remain immutable non-sample audit/control evidence after the target leaves operational retention; new corrections require the target still be committed/completed/retained.
4. Raw annotation content (up to 512 Unicode scalars) has no inferred retention rule. Before D4A acceptance, a named Product/Data Governance/Security authority must publish a signed artifact choosing exactly one posture: **A**, approve indefinite raw-content retention with access/audit, backup/restore, disclosure-response, and authorization requirements; or **B**, prohibit raw content from outliving the sample and require D4A to be revised/re-reviewed with a canonical content-retirement/tombstone mechanism that preserves D3/head/manifest/receipt proof and makes an authorized retirement distinguishable from corruption. No implementation may assume A from the current integrity design.
5. Under posture A, v1 exposes no delete/repair API. Under posture B, the revised story must freeze the retirement trigger/authority, atomicity, canonical tombstone/fingerprint bytes, D1 projection, D3 continuity, backup/restore, disclosure, and tamper rules before review. Any other migration, compaction, or erasure remains a separately reviewed story.

## Finite-store and post-retention recovery

1. D4 never self-evicts immutable evidence to create space. A full/unwritable store before a possible commit returns `StorageUnavailable` with zero D3/FDRS acceptance mutation. `RetryWhenReady` is permitted only when the signed 0C2 capacity runbook provides a monitored, actionable expansion or complete replacement/restore path; without it, deployment/readiness is blocked and the approved outcome is support-required rather than an ordinary transient retry. A possible commit follows receipt/head reconciliation; capacity pressure never permits overwrite, truncation, orphan cleanup, or a new identity while acceptance is unresolved.
2. Recovery from finite-store replacement or loss is only a controlled transactional restore of a complete provider backup under the named 0C2 backup/restore authority. Readiness remains unavailable until state/slots, every referenced D4 head/manifest/record/receipt chain, D3 binding, and provider scope are re-attested. A consistent restore resumes; a missing/torn/wrong-scope/future/known-v1-invalid restore is unsupported or integrity-blocked with zero repair mutation.
3. Operational sample FIFO/retention may remove an eligible target only under the published FDRS policy; it never removes immutable D4 control evidence. After target eviction, D1 excludes the annotation from report rows because the target is no longer retained, while D4/D3 control health still attests the chain and remains transition-compatible. Under posture A, missing raw content is corruption; under posture B, only the future reviewed canonical retirement evidence makes content absence legal.
4. Contract vectors freeze retained-target versus post-eviction projection, D1 zero-gap behavior over the remaining retained source, D3 transition/quiescence health, consistent/torn restore, store-full before/after possible commit, years of multi-target growth without a provider-wide lifetime enumeration, and the selected signed retention posture. Posture B requires revised canonical vectors and renewed review before D4A acceptance.
5. D4A/D4B do not add a storage-capacity API to Common.DataService. A controlled deployment/storage monitor owned by the signed 0C2 runbook supplies only closed readiness states; product diagnostics never expose paths, free bytes, thresholds, document counts, or topology. 0C2 gates writes at the owner-set warning/hard-stop boundary before unsafe pressure, and reopens only after expansion/replacement/restore plus complete re-attestation.

## Validation and delivery

- Canonical byte/key/fingerprint vectors; provider namespace `0/1/2` state and `0/1/4/5` slots, provider-wide admission `0/1/4/5`, prepared-identity reuse only under unchanged bindings, lease expiry/reclaim/fence loss/overflow, mixed-machine/target contention, `0/1/2`, `499/500/501`, and `1,023/1,024/1,025` boundaries; exact enum numeric compatibility.
- Large multi-target populations prove deterministic point lookup and bounded materialization without provider-wide enumeration or a lifetime target-count cutoff; storage/admission pressure proves zero D3/FDRS mutation before admission.
- Finite-store and retention vectors prove owner-set near-full warning/hard stop, unknown monitor state, full-store zero mutation, possible-commit reconciliation, expansion, complete replacement/restore, backup headroom, retained-target versus post-eviction D1 projection, continued D3 control health, and the exact signed raw-content posture without treating authorized retirement or corruption as each other.
- Exhaustive state-machine model covering create, append, receipt ambiguity, cancel, storage loss, stale writer, replay, D3 resolution, restart, and transition quiescence with no orphan Pending operation.
- Tamper and future-version vectors for every head/manifest/record/receipt field; zero mutation and byte-identical evidence.
- Contract/conformance tests remain provider-neutral and package-free. Mandatory detached review precedes publication and D4B handoff.

## Non-goals

- Provider implementation, product UI/workflow, historical annotation migration, cleanup/erasure, automatic text merge, or Common.DataService changes.

**Priority:** P0. **Size:** 5 points. **Hardware:** none.
