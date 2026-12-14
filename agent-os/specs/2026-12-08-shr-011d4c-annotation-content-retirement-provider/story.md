# SHR-011D4C — Annotation Content Retirement Provider

## State

**D4A vector prerequisite satisfied; implementation remains blocked on published D4B and a named compatible D4V external-authority boundary.** Product, Domain, UX/Security, and Architecture accepted the direct-row lower-maximum lane with permanent operator maximum `511`; candidate `512` is rejected and D4P is inactive. Exact candidate-511 full-shape LiteDB/live-Mongo proof passed and is accepted. D4C pins Agent OS D4A publication `7f2b8984f91f201d75f99a6ab5d95f78a0bf9352`, package tree `992f0ee9cb1a60808d97b7cd7da1865b7a695799`, and completed-manifest SHA-256 `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596`. D4C may implement only after the D4B provider and named compatible D4V authority publish; activation/release additionally requires the signed posture-B authority and exact downstream product repins. The signed posture-B authority remains an activation/release gate, not an implementation blocker. D4C pins all applicable predecessor SHAs and the unchanged Common.DataService dependency.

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

- LiteDB/live-Mongo parity at `0/1/2/510/511/512`, with exact operation, row, stored/decoded byte, transaction, `80,530,636`-byte acceptance / `100,663,296`-byte hard memory, deadline, measurement method, and safety-reserve limits.
- Append-versus-retire, exact/contradictory replay, active Pending/Bound, cancellation, crash at each boundary, ambiguous commit, and process restart.
- Class-A provider controls, class-B verifier evidence, class-C activation evidence, and residual-copy tests required by the signed matrix.
- Restore from current, stale, torn, offsite, snapshot, replica, and complete-replacement sources against the external monotonic checkpoint.
- One-bit tamper, wrong target/policy/time/root/head/receipt, future version, disclosure, secrecy, attribution, scope, diff, and clean-worktree gates.
- Detached Reviewer Integration GO, publication/fetch verification, then exact downstream repins.

## Non-goals

- Compare-and-append implementation owned by D4B, operator UI, general erasure API, historical migration, legal-hold policy, or Common.DataService changes.

**Priority:** P0. **Size:** 8 points after D4B and D4V for B-L; split/re-estimate for B-P, keyed commitments/cryptographic erasure, or provider work that cannot remain one immutable review target. **Hardware:** none.
