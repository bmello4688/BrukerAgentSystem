# SHR-011D4B — Annotation Compare-and-Append Provider

## State

**Codec checkpoint validated; provider implementation blocked on D4T/D4U and renewed D4A proof.** Common.Reports checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` independently implements and validates the published D4A DTO/CBE/key/root surface. Schema/activation work then proved that current Common.DataService transactions cannot atomically combine the provider-scope D4 namespace with existing machine-partition FDRS evidence. Provider prototype changes are uncommitted and non-normative. D4B resumes only after SHR-011D4T contract publication, SHR-011D4U implementation publication, and a renewed D4A LiteDB/live-Mongo proof/repin. Candidate `511`, published bytes, D4P inactivity, product neutrality, D4C/D4V separation, and posture-B activation gates remain unchanged.

## Outcome

Implement the D4A compare-and-append contract in Common.Reports for LiteDB and MongoDB, compose it with FDRS and D3, and publish the exact retirement composition seam consumed by D4C. Product repins occur only after D4C publication.

## Acceptance criteria

1. Implement one Common.Reports-owned application/repository boundary and provider-neutral DTO codecs exactly matching D4A. Product code sees typed contracts/results, never provider collections.
2. Use the exact published SHR-011D4U two-partition transaction for D4 provider+machine mutations and provider-native indexed/keyset queries only. Implement the renewed D4A immutable activation boundary, provider-scope state/four-slot namespace, global-generation/slot-stamp invariants, shared lease-clock floor, six-proof/five-transfer/30-minute reconciliation limit, and non-freeing reconciliation transfer before any D3 call; enforce one head, complete `511`-entry maximum manifest reconstruction, `500`-row pages, and every renewed exact row/query/byte/work-memory N+1 bound without scan/evaluator fallback, provider-wide target enumeration, or unbounded materialization.
3. In one declared provider+machine transaction, re-attest both guards and all required control/evidence rows, then atomically commit slot/fence/control changes plus annotation record, append receipt, manifest entry, and head. CAS conflicts rerun bounded validation and yield exactly one winner.
4. Compose D3 Pending/Accepted/ProvenNotAccepted reconciliation exactly as D4A specifies. Stale terminalization appends one attempt, advances header/ledger/partition versions consistently, decrements the current-interval unresolved count exactly once, and becomes quiescence-resolved; replay performs no second decrement. Recovery after every cancellation/crash boundary reaches Accepted, retryable proven-not-accepted, stale terminal rejection, the closed reconciliation-deadline block, or controlled integrity/unsupported block without an orphan operation. `AcceptanceUnconfirmed` remains provider-owned reconciliation and never authorizes caller resubmission.
5. Enforce virgin-only readiness by serializing activation and generic annotation append through the same provider guard while preserving machine-partition FDRS writes. Activation uses the renewed bounded cross-partition virgin probe; generic append advances the provider guard even before a D4 marker exists. Append-first forces activation retry/virgin failure; activation-first forces append retry/boundary-required rejection. Publish the target-fence and cleanup/retirement composition seam consumed by D4C, but do not implement raw-content retirement in D4B.
6. Fail posture-B activation closed unless the exact compatible D4C capability and D4V verifier publications are composed. D4B alone is publishable for review but is not an activatable product boundary. Full stores return the exact D4A storage-unavailable result; D4B consumes no DHS runbook or capacity monitor.
7. Existing FDRS/D1/D2/D3 behavior, physical document identities, and binary/JSON enum values remain compatible except the reviewed additive contracts/enums. D4B pins the exact published SHR-011D4U Common.DataService predecessor and makes no additional Common.DataService change.

## Validation

- Reusable provider conformance drives the public D4 boundary and inspects only fixture-owned raw state after calls.
- D4U conformance plus D4B integration proves provider+machine guard conflicts, failure injection before/after every write and commit, zero partial visibility, and activation-versus-generic-append races in both winner orders on LiteDB and live Mongo.
- LiteDB and live Mongo parity for pre-retirement D4A compare-and-append vectors, exact boundary/state/slot cardinality and canonical fingerprints, immutable activation-state binding after reserve/bind/release, Reserved-null versus Bound-complete reconciliation fields, proof `1` at bind, transfers/proofs `1..5/2..6`, exact deadline, provider-wide admission `0/1/4/5`, shared `TimeProvider` cross-process clock cases, fencing/reclaim/old-holder rejection/generation overflow, full-store zero mutation, large multi-target populations with bounded point materialization, two-writer races, crash/cancellation at transaction/D3 boundaries, append-receipt ambiguity and reconciliation-only `AcceptanceUnconfirmed`, distinct request/resource/chain limits, maximum chain/N+1, virgin/pre-D4 probes, and zero-mutation tamper/future-version cases.
- Target-fence seam compatibility proves retirement can win admission before D3 or lose to an existing reservation without changing four-slot occupancy. Retirement execution, post-eviction projection, restore/anti-resurrection, and retention-surface parity are D4C validation.
- Existing FDRS, D1, D2, D3, full Common.Reports Release, format, package, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Mandatory detached Reviewer Integration GO, normal D4B publication/fetch verification, then D4C implementation. Exact 0C1/DHS-011B repin review occurs only after D4C publication.

## Non-goals

- Product annotation editor/workflow, D4C retirement provider implementation, historical migration/repartition, general/operator-initiated erasure, automatic text merge, or Common.DataService changes beyond the exact published SHR-011D4U predecessor.

**Priority:** P0. **Size:** 8 points after D4A publication; split further if Architecture cannot keep one immutable review target. **Hardware:** none.
