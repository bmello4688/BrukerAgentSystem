# SHR-011D4B — Annotation Compare-and-Append Provider

## State

**Blocked on accepted/published SHR-011D4R and SHR-011D4A, including controlled ratification of posture B.** D4B is product-neutral and independently publishable; implementation pins both exact contract publications and the unchanged Common.DataService dependency and cannot retain raw content indefinitely, invent retirement behavior, or weaken restore anti-resurrection rules.

## Outcome

Implement the D4A contract in Common.Reports for LiteDB and MongoDB, compose it with FDRS and D3, and publish the exact shared boundary consumed by DHS-011B0C1.

## Acceptance criteria

1. Implement one Common.Reports-owned application/repository boundary and provider-neutral DTO codecs exactly matching D4A. Product code sees typed contracts/results, never provider collections.
2. Use `ITransactionalDocumentStore` transactions and provider-native indexed/keyset queries only. Implement the exact D4A immutable activation boundary, provider-scope state/four-slot namespace, global-generation/slot-stamp invariants, shared lease-clock floor, six-proof/five-transfer/30-minute reconciliation limit, and non-freeing reconciliation transfer before any D3 call; enforce one head, complete `1,024`-entry maximum manifest reconstruction, `500`-row pages, and every exact row/query/byte/work-memory N+1 bound without scan/evaluator fallback, provider-wide target enumeration, or unbounded materialization.
3. Atomically commit annotation record, append receipt, manifest entry, and head; validate and re-attest all read evidence inside the mutation transaction. CAS conflicts rerun bounded validation and yield exactly one winner.
4. Compose D3 Pending/Accepted/ProvenNotAccepted reconciliation exactly as D4A specifies. Stale terminalization appends one attempt, advances header/ledger/partition versions consistently, decrements the current-interval unresolved count exactly once, and becomes quiescence-resolved; replay performs no second decrement. Recovery after every cancellation/crash boundary reaches Accepted, retryable proven-not-accepted, stale terminal rejection, the closed reconciliation-deadline block, or controlled integrity/unsupported block without an orphan operation. `AcceptanceUnconfirmed` remains provider-owned reconciliation and never authorizes caller resubmission.
5. Enforce virgin-only readiness by atomically creating the D4A boundary marker/state/slots against generic annotation append. Reject direct generic annotation append after activation. Integrate sample cleanup with complete D4 attestation and the exact D4R transaction that retires raw annotation records, writes immutable retirement evidence, and transitions the head/sample atomically; preserve every manifest/receipt/fingerprint/D3/control/retirement row required by D4R/A. Implement no automatic eviction/repair outside D4R: full stores return the exact D4A storage-unavailable result, and only D4R-compliant restore plus re-attestation can make a replaced provider healthy. D4B neither consumes nor depends on a DHS runbook or capacity monitor.
6. After target eviction, D1 excludes the annotation from report rows while D4/D3 attestation and transition health remain valid; missing/torn D4 evidence is integrity failure, never ordinary eviction.
7. Existing FDRS/D1/D2/D3 behavior and binary/JSON enum values remain compatible except the reviewed additive contracts/enums. Common.DataService source/API remains byte-identical.

## Validation

- Reusable provider conformance drives the public D4 boundary and inspects only fixture-owned raw state after calls.
- LiteDB and live Mongo parity for all D4A vectors, exact boundary/state/slot cardinality and canonical fingerprints, immutable activation-state binding after reserve/bind/release, Reserved-null versus Bound-complete reconciliation fields, proof `1` at bind, transfers/proofs `1..5/2..6`, exact deadline, provider-wide admission `0/1/4/5` across mixed machines/targets, shared `TimeProvider` cross-process lease equality/backward-jump/forward-jump/restart cases, fencing/reclaim/old-holder rejection/generation overflow, full-store zero mutation, consistent/torn replacement/restore plus re-attestation, large multi-target populations with bounded point materialization, retained-target/post-eviction D1 projection plus append-time/evicted-head linkage and D3 control health, two-writer races, restart/crash/cancellation at each transaction/D3 boundary, receipt ambiguity and reconciliation-only `AcceptanceUnconfirmed`, distinct request/resource/chain limit results, maximum chain, N+1 overflow, virgin/pre-D4 probes, and zero-mutation tamper/future-version cases. Product monitor thresholds, expansion policy, backup headroom, and operator recovery are validated later by 0C2, not D4B.
- Existing FDRS, D1, D2, D3, full Common.Reports Release, format, package, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Mandatory detached Reviewer Integration GO, normal publication, fetch/remote verification, then exact repin review for 0C1 and DHS-011B.

## Non-goals

- Product annotation editor/workflow, historical migration, general/operator-initiated erasure outside published D4R, automatic text merge, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4A publication; split further if Architecture cannot keep one immutable review target. **Hardware:** none.
