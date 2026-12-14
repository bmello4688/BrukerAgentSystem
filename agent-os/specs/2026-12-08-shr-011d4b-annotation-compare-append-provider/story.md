# SHR-011D4B — Annotation Compare-and-Append Provider

## State

**D4A vector prerequisite satisfied; Development remains blocked pending exact repin review.** Product, Domain, UX/Security, and Architecture accepted the direct-row lower-maximum lane with permanent operator maximum `511`; candidate `512` is rejected and D4P is inactive. The candidate-511 full-shape LiteDB/live-Mongo proof, contract, named-field CBE authority, and immutable binary vector package are published in Agent OS commit `7f2b8984f91f201d75f99a6ab5d95f78a0bf9352`. D4B pins package tree `992f0ee9cb1a60808d97b7cd7da1865b7a695799`, completed-manifest SHA-256 `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596`, and the unchanged Common.DataService dependency. D4B stays product-neutral and does not wait for a named D4V deployment or signed posture-B authority. Retirement provider implementation remains split to D4C; activation requires compatible published D4C/D4V capability and signed posture-B authority. D4B may enter implementation only after independent exact-SHA acceptance and publication of this repin.

## Outcome

Implement the D4A compare-and-append contract in Common.Reports for LiteDB and MongoDB, compose it with FDRS and D3, and publish the exact retirement composition seam consumed by D4C. Product repins occur only after D4C publication.

## Acceptance criteria

1. Implement one Common.Reports-owned application/repository boundary and provider-neutral DTO codecs exactly matching D4A. Product code sees typed contracts/results, never provider collections.
2. Use `ITransactionalDocumentStore` transactions and provider-native indexed/keyset queries only. Implement the exact D4A immutable activation boundary, provider-scope state/four-slot namespace, global-generation/slot-stamp invariants, shared lease-clock floor, six-proof/five-transfer/30-minute reconciliation limit, and non-freeing reconciliation transfer before any D3 call; enforce one head, complete `511`-entry maximum manifest reconstruction, `500`-row pages, and every exact row/query/byte/work-memory N+1 bound without scan/evaluator fallback, provider-wide target enumeration, or unbounded materialization.
3. Atomically commit annotation record, append receipt, manifest entry, and head; validate and re-attest all read evidence inside the mutation transaction. CAS conflicts rerun bounded validation and yield exactly one winner.
4. Compose D3 Pending/Accepted/ProvenNotAccepted reconciliation exactly as D4A specifies. Stale terminalization appends one attempt, advances header/ledger/partition versions consistently, decrements the current-interval unresolved count exactly once, and becomes quiescence-resolved; replay performs no second decrement. Recovery after every cancellation/crash boundary reaches Accepted, retryable proven-not-accepted, stale terminal rejection, the closed reconciliation-deadline block, or controlled integrity/unsupported block without an orphan operation. `AcceptanceUnconfirmed` remains provider-owned reconciliation and never authorizes caller resubmission.
5. Enforce virgin-only readiness by atomically creating the D4A boundary marker/state/slots against generic annotation append. Reject direct generic annotation append after activation. Publish the target-fence and cleanup/retirement composition seam consumed by D4C, but do not implement raw-content retirement in D4B.
6. Fail posture-B activation closed unless the exact compatible D4C capability and D4V verifier publications are composed. D4B alone is publishable for review but is not an activatable product boundary. Full stores return the exact D4A storage-unavailable result; D4B consumes no DHS runbook or capacity monitor.
7. Existing FDRS/D1/D2/D3 behavior and binary/JSON enum values remain compatible except the reviewed additive contracts/enums. Common.DataService source/API remains byte-identical.

## Validation

- Reusable provider conformance drives the public D4 boundary and inspects only fixture-owned raw state after calls.
- LiteDB and live Mongo parity for pre-retirement D4A compare-and-append vectors, exact boundary/state/slot cardinality and canonical fingerprints, immutable activation-state binding after reserve/bind/release, Reserved-null versus Bound-complete reconciliation fields, proof `1` at bind, transfers/proofs `1..5/2..6`, exact deadline, provider-wide admission `0/1/4/5`, shared `TimeProvider` cross-process clock cases, fencing/reclaim/old-holder rejection/generation overflow, full-store zero mutation, large multi-target populations with bounded point materialization, two-writer races, crash/cancellation at transaction/D3 boundaries, append-receipt ambiguity and reconciliation-only `AcceptanceUnconfirmed`, distinct request/resource/chain limits, maximum chain/N+1, virgin/pre-D4 probes, and zero-mutation tamper/future-version cases.
- Target-fence seam compatibility proves retirement can win admission before D3 or lose to an existing reservation without changing four-slot occupancy. Retirement execution, post-eviction projection, restore/anti-resurrection, and retention-surface parity are D4C validation.
- Existing FDRS, D1, D2, D3, full Common.Reports Release, format, package, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Mandatory detached Reviewer Integration GO, normal D4B publication/fetch verification, then D4C implementation. Exact 0C1/DHS-011B repin review occurs only after D4C publication.

## Non-goals

- Product annotation editor/workflow, D4C retirement provider implementation, historical migration, general/operator-initiated erasure, automatic text merge, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4A publication; split further if Architecture cannot keep one immutable review target. **Hardware:** none.
