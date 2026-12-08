# SHR-011D4R — Annotation Content Retirement Contract

## State

**Blocked contract-first planning candidate; not development-ready.** The project owner selected posture B as the current product direction on 2026-12-08. A named Product/Data Governance/Security authority must still ratify the exact guarantee and controlled inputs in one signed artifact. The [maximum-transaction feasibility spike](maximum-transaction-feasibility-2026-12-08.md) fails to prove the current direct-row maximum-`1,024` design within the published `96 MiB` operation-memory ceiling: MongoDB passes, while exact pinned LiteDB commits the synthetic maximum-size transaction atomically but exceeds the bound. Product, Domain, UX/Security, and Architecture must select and review bounded content indirection or a lower generation bound before renewed D4R publication. D4R may then publish semantic/selected-lane authority using the current-design failure evidence; exact selected-lane canonical full-shape proof is downstream in D4P for indirection or revised D4A for a lower maximum. In the lower-maximum lane, revised D4A may begin to produce that proof after D4R publication and selection, but its vectors/publication and all D4B/D4C work remain blocked until the proof passes. In the indirection lane, D4P proof and publication remain predecessors to revised D4A. Downstream repins remain blocked in both lanes. No raw-content deletion, vector generation, provider change, merge, or push is authorized by the provisional selection.

Base Common.Reports remains `a000f3e7e044826ab42b64b170fe7b4c4059eea7`; exact Common.DataService dependency remains `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` until Architecture reviews a later published pin.

## Outcome

Retire normalized raw `event-annotation-added` text from the authoritative live store when its retained sample leaves operational retention, while preserving canonical proof of the accepted chain, authorized retirement, and D3 terminal state. This contract does **not** claim physical non-recoverability or non-reconstructability until the named authorities sign the retention-surface and fingerprint-risk decisions below.

## Contract and implementation boundary

1. **D4R owns semantics and logical DTOs:** authority inputs, retirement eligibility, audit/disclosure behavior, logical retirement evidence/receipt fields, concurrency and replay rules, restore eligibility, and closed semantic outcomes.
2. **D4A owns integrated canonical publication:** additive enum numbers, exact reason/retry codes, deterministic keys, field order/nullability/codecs, every fingerprint preimage, operation/query/byte/memory/deadline bounds, binary vectors, and rejection offsets for D4R plus compare-and-append.
3. **D4B owns the published compare-and-append provider.** It does not absorb retirement implementation or grow beyond its accepted eight-point boundary.
4. **D4V owns the checkpoint-verifier boundary:** authenticated monotonic evidence, update/read ordering, availability/DR behavior, and the adapter to the authority selected by operations. It is independently publishable and cannot depend on DHS 0C2.
5. **D4C owns provider retirement:** LiteDB/live-Mongo deletion, receipts, ambiguity recovery, provider-controlled surfaces, external-attestation verification, and parity validation.
6. The lower-maximum lane is `D4R -> revised D4A -> D4B` plus `D4R -> D4V`, then `D4B + D4V -> D4C`. The bounded-indirection lane inserts the separately reviewed [D4P append-storage/canonical predecessor](../2026-12-08-shr-011d4p-annotation-content-indirection/story.md): `D4R -> D4P -> revised D4A -> D4B`, with D4V after D4R and D4C after D4B + D4V. Product stories repin only after D4C publication. Common.DataService APIs and domain interpretation remain unchanged.

## Candidate semantic model

1. Raw annotation records remain immutable while the target sample is retained. Corrections remain append-only; no in-place redaction, blank replacement, or content mutation is legal.
2. Retirement is eligible only when the authoritative cleanup trigger identifies the exact retained target, the complete bounded chain is valid, no D4 reservation/Bound slot or D3 Pending/acceptance-unconfirmed operation exists for that target, and every prior annotation operation is Accepted or stale-terminal and quiescence-resolved. Active or unresolved work returns a typed retirement-busy outcome with zero mutation; cleanup may retry only after authoritative progress proves eligibility.
3. The retirement operation acquires a target-level `Retiring` admission fence in the same provider-state/head CAS domain used by append reservation. Fence acquisition and the final quiescence/head snapshot are one serializable mutation. An append reservation that wins first makes retirement busy; retirement that wins first makes append admission fail before any D3 call. The fence advances provider state generation but consumes no append slot; all four slot occupancies remain unchanged. Exact replay observes the same fence/operation. Cancellation before any possible commit may release only the exact unchanged fence; after a possible commit, only bounded receipt/evidence reconciliation may complete or release it.
4. `AnnotationContentRetirementV1` logically contains: contract version, head key, MachineId, positive SampleEventId, generation/count, prior retained-head fingerprint, final chain fingerprint, ordered raw-record-set root, controlled retirement reason, controlled policy revision, trusted retired UTC, and self-fingerprint. It contains no text, ciphertext, prefix, display value, actor/session identity, path, or provider detail.
5. The ordered raw-record-set root commits to the head key and, in ascending generation order, each generation, record ID, and committed record fingerprint already bound by the accepted manifest. It proves the exact live-record set selected for retirement; retained unkeyed commitments may still enable offline guessing and require explicit Security acceptance or redesign.
6. The legal Evicted head binds the retirement-evidence key/fingerprint and the prior retained-head fingerprint. Retirement evidence binds only the prior retained head, never the later Evicted head.
7. `AnnotationContentRetirementReceiptV1` is downstream of evidence and head. Its logical fields are contract version, deterministic retirement operation key, expected retained-head fingerprint, policy revision, retirement-evidence key/fingerprint, Evicted-head fingerprint, authoritative sample-eviction receipt/fingerprint, committed UTC, and self-fingerprint. Evidence/head preimages never bind the receipt, preventing a hash cycle.
8. D4A must freeze the target-fence/state fields, deterministic operation/receipt keys, and exact validation order: fence admission and validate retained head/quiescence; re-attest ordered records/manifest; compute record-set root and evidence; compute Evicted head; perform authoritative sample eviction; then write the downstream receipt. Exact replay returns the original receipt with zero mutation. Same key with different bindings is contradictory replay and blocks integrity.
9. One serializable transaction must insert evidence, delete all target raw annotation records, replace Retained head with Evicted head, perform authoritative sample eviction, and insert the receipt. Conflict, cancellation, over-bound input, or provider failure commits none. A possible commit is resolved only by bounded point reads of receipt/evidence/head/sample state as typed `RetirementCommitUnconfirmed`; append `AcceptanceUnconfirmed` is not reused. No blind re-retirement, scan, or repair is legal.
10. D3 Accepted and stale-terminal operations stay terminal. Validators use the retained manifest/record fingerprints plus retirement evidence and the linked prior retained-head fingerprint to attest the historical append after raw record deletion. Retirement never creates, reopens, replaces, or decrements a D3 operation.
11. Manifests, append receipts, head/control evidence, D3 operations/attempts, retirement evidence, and retirement receipts remain immutable. Whether content/draft/record commitments may remain unkeyed is a signed Security decision; planning does not call them non-reconstructable.

## Controlled authority inputs

The signed posture-B artifact must name the accountable Product, Data Governance, Security, backup/restore, and cleanup authorities and supply:

- retirement trigger and eligibility source;
- controlled reason and policy revision;
- trusted UTC source;
- proof-only post-retirement audit requirement;
- selected guarantee from the [retention-surface matrix](retention-surface-matrix.md);
- accepted attacker model and residual unkeyed-fingerprint risk, or a replacement keyed-commitment/key-custody design;
- rollback-resistant Required-intent/checkpoint identity, cumulative chain/root binding, monotonic authority, replication, disaster-recovery behavior, and restore eligibility rule;
- backup/snapshot/replica/media quarantine or destruction rule;
- behavior when any authority, checkpoint, policy, or time source is missing, stale, unavailable, or contradictory.

No engineering default is permitted. A recoverable-content audit requirement contradicts posture B and returns to Product.

## Provider feasibility gate

Before D4R design GO, Architecture must publish current-design evidence sufficient to reject or retain the direct-row `1,024` shape, and the four reviewing roles must select one successor lane. Exact selected-lane canonical full-shape proof is not a predecessor to D4R publication: after D4R publishes semantic/selected-lane authority, D4P owns that proof for indirection and revised D4A owns it for a lower maximum. The applicable successor must prove one serializable LiteDB transaction and one live-Mongo transaction, covering `0/1/2`, selected N-1/N, and N+1 records. Revised D4A then freezes exact values for target point/query reads, document writes/deletes, stored and decoded bytes, transaction bytes, working memory, and deadline before vectors or implementation may proceed.

The 2026-12-08 [feasibility spike](maximum-transaction-feasibility-2026-12-08.md) proves synthetic atomic commit and N+1 zero-mutation behavior for both providers but fails the `96 MiB` bound for exact pinned LiteDB at `1,024` maximum-size surrogate rows. This blocks Development and fails the current feasibility gate; it does not by itself select a new product maximum or replace exact canonical full-shape proof. The next reviewed successor must choose one of these paths without inference:

1. preserve `1,024` through bounded content indirection. This choice activates D4P, which owns and must publish the append-storage/canonical layout and exact provider feasibility before revised D4A; D4A, D4B, and D4C are then re-estimated and repinned to that publication; or
2. lower the generation maximum to a separately accepted product bound after explicit Product, Domain, UX/Security, and Architecture selection, then revise D4A directly and replace every contract/vector/provider/operator boundary consistently. Repeated isolated-process N-1/N/N+1 evidence with explicit memory/deadline margin is mandatory. The follow-up spike validates synthetic `512/513` parity with material margin, but `512` is evidence, not an approved replacement value.

Partial staged deletion remains prohibited. Existing D4A binary-vector publication stays on hold until the selected successor is structurally accepted. Exact successor evidence must use the complete canonical annotation row and transaction shape, including manifest, append receipt, head/sample, retirement evidence/receipt, fence, and provider-local D4V mirror work. D4A must freeze the authoritative operation-memory metric, warm-up/GC/sampling/repetition method, deadline, and safety reserve before the measurements are normative.

## Rollback-resistant restore gate

Before local deletion, the external authority must durably record the exact Required retirement intent. Local evidence/receipt binds that intent, and the authority later terminalizes it as Covered or, only with conclusive same-instance no-possible-commit proof, ProvenNotCommitted. The append-only cumulative checkpoint chain/root must be monotonic and outside the provider backup rollback unit. A checkpoint restored from the same stale provider backup proves nothing. Readiness compares the provider-local mirror and bounded deltas against every external Required/Covered intent before exposing content or accepting writes. A restored provider may satisfy an outstanding intent only through controlled same-identity recovery before readiness; it never exposes resurrected content, invents a replacement identity, or treats ambiguity as ordinary retry. If D3 is selected as the anchor, a separate reviewed D3 contract change is required.

## Audit and disclosure boundary

- D1 omits an Evicted target.
- A separately authorized historical-audit boundary returns only typed `ContentRetired`; it returns no raw content or retirement evidence fields.
- Authorization is at least as strict as retained historical-content audit, is rechecked for every request, is access-audited, and fails closed after revocation.
- Ordinary operator/support behavior is non-enumerating and timing-equivalent for unknown/inaccessible targets. It exposes only neutral retired/blocked guidance and an opaque correlation; it never exposes identifiers, counts, times, fingerprints, roots, policy revisions, provider details, paths, versions, topology, or exception text.
- Successful retirement is not corruption. Integrity, unsupported, contradictory replay/checkpoint, and unproven restore states are non-retryable readiness blocks with no polling, automatic repair, content recovery, or destructive affordance. 0C2 owns final support guidance/accessibility; the audit application adapter owns authorized `ContentRetired` projection.

## Closed semantic outcomes

| Evidence | Semantic outcome | Mutation |
|---|---|---|
| Eligible retained target and complete legal chain | Retirement accepted | One atomic evidence/delete/head/sample/receipt transaction |
| Active reservation, Bound slot, Pending, or acceptance-unconfirmed operation | Retirement busy | Zero mutation; retry only after authoritative progress |
| Exact committed operation replay | Original receipt/evidence | Zero additional mutation |
| Same operation key with changed binding/policy | Contradictory replay; integrity blocked | Zero mutation |
| Append wins expected-head race | Retirement conflict | Zero mutation; cleanup re-evaluates a fresh operation |
| Possible commit with no conclusive bounded evidence | Retirement commit unconfirmed; provider-owned reconciliation | No caller replay or repair |
| Provider/transaction/N+1 bound failure before commit | Resource/storage unavailable | Zero mutation |
| Retained target with missing/changed raw record | Integrity blocked | Zero mutation |
| Evicted target with valid evidence/receipt and no live raw content | Healthy retired state | Zero mutation |
| Evicted target with live raw content | Retention violation; readiness blocked | Zero repair mutation |
| Missing/torn/contradictory evidence, receipt, or checkpoint | Integrity/support blocked | Zero mutation |
| Valid future retirement version | Unsupported | Zero mutation |
| Restore cannot prove latest monotonic checkpoint | Support-required unavailable | Zero mutation and no content projection |

Exact numeric enums, reason strings, retry dispositions, codecs, and bytes are D4A publication work; D4R freezes their semantic distinctions and no implementation may collapse them.

## Validation

- Exact replay, contradictory replay, append-versus-retire, active D3/D4 work, cancellation, process loss, ambiguous acknowledgement, and bounded reconciliation.
- Retained-to-Evicted atomicity and D3 Accepted/stale replay/quiescence after raw deletion.
- Full per-provider retention-surface validation selected by authority, including journals/WAL/oplog/free pages, temp/cache/dumps, replicas, snapshots/backups, and retired media.
- Non-enumerating audit/support projections, revocation, access audit, redaction, neutral text, focus/announcement, and no destructive affordance.
- Offsite/replica/snapshot/complete-replacement restore against the external monotonic checkpoint.
- Offline-guessing corpus and exposure analysis for every retained commitment.
- Reviewed current-design failure evidence sufficient for four-role lane selection, including atomicity, zero-mutation overflow behavior, provider parity failure, and the controlling resource-bound breach. Exact selected-lane canonical full-shape N-1/N/N+1 proof is downstream D4P work for indirection or revised D4A work for a lower maximum and is not D4R validation.

## Non-goals

- General FDRS erasure API, operator-initiated deletion, legal-hold policy, historical pre-D4 migration, UI implementation, Common.DataService changes, or automatic repair. Cryptographic erasure is outside the logical-deletion path only if the signed guarantee does not require physical non-recoverability.

**Priority:** P0. **Size:** 8 points for authority/semantic/logical DTO design and reviewed current-design failure evidence sufficient for lane selection; selected-lane maximum-chain proof is sized in D4P or revised D4A. D4V separately owns an existing-authority adapter or triggers a new-service split; D4C is a separate 8-point B-L provider slice and must be split/re-estimated for keyed commitments, B-P cryptographic erasure, or more than one immutable provider review target. **Hardware:** none.
