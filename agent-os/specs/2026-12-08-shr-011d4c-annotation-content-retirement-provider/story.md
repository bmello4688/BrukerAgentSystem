# SHR-011D4C — Annotation Content Retirement Provider

## State

**Blocked on retirement-storage redesign, signed posture-B authority, and accepted/published D4R, D4A, D4B, and D4V.** The 2026-12-08 synthetic maximum-transaction spike fails to prove direct deletion of `1,024` maximum-size rows through exact pinned LiteDB under the published `96 MiB` operation-memory limit. D4C cannot implement that unproven shape. Bounded indirection additionally requires accepted/published D4P before revised D4A and re-estimation/repinning of D4A/B/C; a lower maximum requires explicit Product, Domain, UX/Security, and Architecture selection. Revised exact canonical full-shape provider evidence and D4A vectors must cover the selected successor before implementation. D4C pins all applicable predecessor SHAs and the unchanged Common.DataService dependency.

## Outcome

Implement the published retirement transaction, rollback-resistant restore guard, and selected retention-surface controls for LiteDB and live Mongo without widening D4B or changing Common.DataService APIs.

## Acceptance criteria

1. Implement only the exact D4A codecs, keys, bounds, outcomes, evidence, head transition, and retirement receipt accepted from D4R semantics.
2. Obtain the durable authenticated D4V Required intent before mutation. Bind it while acquiring the target-level Retiring fence in the same provider-state/head CAS domain as append reservation; enforce quiescence; atomically write evidence, delete all live target annotation records, update head/sample state, and write the downstream receipt. Append winner makes retirement busy; retirement winner rejects append before D3; the fence consumes no append slot.
3. Resolve lost acknowledgement through bounded receipt/evidence/head/sample point reads. Exact replay returns the original result; contradictory replay, unproven commit, cancellation, or provider failure never triggers scan, repair, or blind re-retirement.
4. Enforce class-A provider-controlled surfaces in the signed matrix. Verify class-B controls through D4V evidence and fail closed when it is missing/invalid. Require class-C operational evidence before activation/release without claiming Common.Reports implements host, support, backup, or media policy. Do not claim a stronger guarantee than the signed matrix.
5. Finalize the external intent as Covered after local commit and persist the verified provider-local checkpoint mirror. While Required/Covered state and local mirror differ, block readiness/content/export/backup and reconcile without caller retry. Verify restored providers against the cumulative external intent chain; controlled same-intent retirement may remove resurrected content before readiness, but no automatic replacement operation or visible content is legal.
6. Preserve D1 omission, proof-only authorized `ContentRetired`, D3 Accepted/stale terminal continuity, and all retained evidence required by D4A.
7. Keep Common.DataService source/API byte-identical and keep product UI/operator behavior outside this provider slice.

## Validation

- LiteDB/live-Mongo parity at `0/1/2` and the selected successor's exact N-1/N/N+1 boundary, with exact operation, row, stored/decoded byte, transaction, memory, deadline, measurement method, and safety-reserve limits.
- Append-versus-retire, exact/contradictory replay, active Pending/Bound, cancellation, crash at each boundary, ambiguous commit, and process restart.
- Class-A provider controls, class-B verifier evidence, class-C activation evidence, and residual-copy tests required by the signed matrix.
- Restore from current, stale, torn, offsite, snapshot, replica, and complete-replacement sources against the external monotonic checkpoint.
- One-bit tamper, wrong target/policy/time/root/head/receipt, future version, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Detached Reviewer Integration GO, publication/fetch verification, then exact downstream repins.

## Non-goals

- Compare-and-append implementation owned by D4B, operator UI, general erasure API, historical migration, legal-hold policy, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4B and D4V for B-L; split/re-estimate for B-P, keyed commitments/cryptographic erasure, or provider work that cannot remain one immutable review target. **Hardware:** none.
