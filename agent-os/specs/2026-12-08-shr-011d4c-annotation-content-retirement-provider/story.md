# SHR-011D4C — Annotation Content Retirement Provider

## State

**Blocked on signed posture-B authority and accepted/published D4R, D4A, D4B, and D4V.** Exact provider feasibility evidence and D4A vectors must include maximum retirement before implementation. D4C pins all predecessor SHAs and the unchanged Common.DataService dependency.

## Outcome

Implement the published retirement transaction, rollback-resistant restore guard, and selected retention-surface controls for LiteDB and live Mongo without widening D4B or changing Common.DataService APIs.

## Acceptance criteria

1. Implement only the exact D4A codecs, keys, bounds, outcomes, evidence, head transition, and retirement receipt accepted from D4R semantics.
2. Acquire the target-level Retiring fence in the same provider-state/head CAS domain as append reservation; enforce quiescence before mutation; atomically write evidence, delete all live target annotation records, update head/sample state, and write the downstream receipt. Append winner makes retirement busy; retirement winner rejects append before D3; the fence consumes no append slot and exact cancellation/replay follows D4A.
3. Resolve lost acknowledgement through bounded receipt/evidence/head/sample point reads. Exact replay returns the original result; contradictory replay, unproven commit, cancellation, or provider failure never triggers scan, repair, or blind re-retirement.
4. Enforce class-A provider-controlled surfaces in the signed matrix. Verify class-B controls through D4V evidence and fail closed when it is missing/invalid. Require class-C operational evidence before activation/release without claiming Common.Reports implements host, support, backup, or media policy. Do not claim a stronger guarantee than the signed matrix.
5. Verify restore eligibility through the exact published D4V boundary against the monotonic checkpoint outside the provider rollback unit before readiness. Stale/unproven restore exposes no content and performs no repair.
6. Preserve D1 omission, proof-only authorized `ContentRetired`, D3 Accepted/stale terminal continuity, and all retained evidence required by D4A.
7. Keep Common.DataService source/API byte-identical and keep product UI/operator behavior outside this provider slice.

## Validation

- LiteDB/live-Mongo parity at `0/1/2`, `1,023/1,024`, and N+1 with exact operation, row, stored/decoded byte, transaction, memory, and deadline limits.
- Append-versus-retire, exact/contradictory replay, active Pending/Bound, cancellation, crash at each boundary, ambiguous commit, and process restart.
- Class-A provider controls, class-B verifier evidence, class-C activation evidence, and residual-copy tests required by the signed matrix.
- Restore from current, stale, torn, offsite, snapshot, replica, and complete-replacement sources against the external monotonic checkpoint.
- One-bit tamper, wrong target/policy/time/root/head/receipt, future version, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Detached Reviewer Integration GO, publication/fetch verification, then exact downstream repins.

## Non-goals

- Compare-and-append implementation owned by D4B, operator UI, general erasure API, historical migration, legal-hold policy, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4B and D4V for B-L; split/re-estimate for B-P, keyed commitments/cryptographic erasure, or provider work that cannot remain one immutable review target. **Hardware:** none.
