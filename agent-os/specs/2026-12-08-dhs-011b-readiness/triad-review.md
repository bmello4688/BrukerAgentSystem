# DHS-011B prerequisite triad review

## Reviewed candidate

- Exact SHA: `1f0191caf7d544948cb62c22a0fde71072bde0f4`
- Parent: `3d8b3bc350804c6c702be9bf78ecce4e8043e465`
- Scope: seven planning-only paths; no product/shared source, gitlink, runtime configuration, merge, or push.

## Decisions

| Role | Decision | Required closure |
|---|---|---|
| Domain Analyst | Conditional GO | Separate opaque SessionId allocation from operation identity; define unknown-actor denial; freeze alarm input/provenance; exact persistence/annotation/restart seams; pre/post-T0 behavior; configuration/recovery/release ownership; re-estimate/split as needed. |
| User Experience/Security | Conditional GO | Remove 0A/0C time/retry cycle; exact failure/operator taxonomy; exact ownership; non-enumerating unresolved-actor behavior; named release owner and approval artifact. |
| Coordinator Architecture | NO-GO | Close User Management contract and signed alarm table first; freeze codecs/operations/receipts/retry/config/readiness/recovery; split 0C; eliminate ownership overlap; assign annotation, live fixtures, and release/backup/restore authorities. |

## Successor structural review

- Successor SHA `1d1d29f11723a4d685d2074f31d2a60d9b0a68e4` incorporates the structural corrections.
- Coordinator Architecture returned **Conditional GO structural**: the 0A0/0A, 0B0/0B, 0C1, 0C2, and final-composition project split is accepted in principle.
- User Experience/Security returned **Conditional Structural GO**: the prior findings are closed except that permanent configuration-off must have no retry affordance and progressing pre-activation may use `RetryWhenReady` only after configuration/release-owner approval.
- Domain returned **Conditional Structural GO** with two refinements: unknown/nonexistent attempts are protected audit-only normal denials with no D1 tuple, while D1 `CorruptIdentity` is reserved for persisted corrupt/ambiguous evidence; the release authority must name the exact rollback package/artifact and its profile/schema/history compatibility attestation.
- Architecture does not authorize implementation. Remaining external artifacts are User Management lifecycle authority, signed alarm mapping, controlled configuration/time/zone authority, Product/Domain annotation semantics, named release approval/runbook, and transactional backup/restore authority. Exact hook/composition files, live fixtures, shared-file owner, and final sizing remain later Architecture gates.

## Product Owner disposition

The dependency direction and forward-only product goal are retained, but the original three-story implementation batch is withdrawn. Remediation creates:

1. 0A0 User Management lifecycle authority, followed by adapter-only 0A.
2. 0B0 signed alarm mapping authority, followed by mapper-only 0B.
3. 0C1 controlled profile/context.
4. 0C2 readiness/release/recovery.
5. DHS-011B final composition only after every predecessor publishes.

No story is development-ready. Planning must not invent owner-controlled names or values. Product/Domain may close the annotation semantic proposal in 0C1, but implementation feasibility remains an Architecture gate.
