# SHR-011D4C — Annotation Content Retirement Provider

## State

**Blocked on signed posture-B authority and accepted/published D4R, D4A, and D4B.** Exact provider feasibility evidence and D4A vectors must include maximum retirement before implementation. D4C pins all predecessor SHAs and the unchanged Common.DataService dependency.

## Outcome

Implement the published retirement transaction, rollback-resistant restore guard, and selected retention-surface controls for LiteDB and live Mongo without widening D4B or changing Common.DataService APIs.

## Acceptance criteria

1. Implement only the exact D4A codecs, keys, bounds, outcomes, evidence, head transition, and retirement receipt accepted from D4R semantics.
2. Serialize append/retirement on expected retained-head binding; enforce quiescence eligibility before mutation; atomically write evidence, delete all live target annotation records, update head/sample state, and write the downstream receipt.
3. Resolve lost acknowledgement through bounded receipt/evidence/head/sample point reads. Exact replay returns the original result; contradictory replay, unproven commit, cancellation, or provider failure never triggers scan, repair, or blind re-retirement.
4. Enforce the signed B-L or B-P retention-surface controls for journals/oplogs/free pages, temp/cache/dumps, replicas, snapshots/backups, support artifacts, and retired media. Do not claim a stronger guarantee than the signed matrix.
5. Verify restore eligibility against the monotonic checkpoint outside the provider rollback unit before readiness. Stale/unproven restore exposes no content and performs no repair.
6. Preserve D1 omission, proof-only authorized `ContentRetired`, D3 Accepted/stale terminal continuity, and all retained evidence required by D4A.
7. Keep Common.DataService source/API byte-identical and keep product UI/operator behavior outside this provider slice.

## Validation

- LiteDB/live-Mongo parity at `0/1/2`, `1,023/1,024`, and N+1 with exact operation, row, stored/decoded byte, transaction, memory, and deadline limits.
- Append-versus-retire, exact/contradictory replay, active Pending/Bound, cancellation, crash at each boundary, ambiguous commit, and process restart.
- Per-surface controls and residual-copy tests required by the signed matrix.
- Restore from current, stale, torn, offsite, snapshot, replica, and complete-replacement sources against the external monotonic checkpoint.
- One-bit tamper, wrong target/policy/time/root/head/receipt, future version, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Detached Reviewer Integration GO, publication/fetch verification, then exact downstream repins.

## Non-goals

- Compare-and-append implementation owned by D4B, operator UI, general erasure API, historical migration, legal-hold policy, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4B; split if the signed guarantee requires a new checkpoint service, keyed commitments/cryptographic erasure, or provider work cannot remain one immutable review target. **Hardware:** none.
