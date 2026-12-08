# DHS-011B0C1 — Controlled Reporting Context and Product Profile

## State

**Blocked on published 0A/0B, published SHR-011D4B, named DHS configuration authority, and exact ownership.** Contract-first and architecture-sensitive.

## Outcome

Publish the controlled DHS context and `dhs-report-source-v1` profile version 1: exact operation codes, logical identities, receipts, retry/exhaustion behavior, version bindings, and safe outcomes.

## Acceptance criteria

1. The named controlled provider supplies active D3 `MachineId`, zone ID/fingerprint/version, injected `TimeProvider`, configuration revision, source component/SemVer, writer/query/provider/control versions, activation-history fingerprint, and published 0A/0B versions. Ambient machine/zone/clock, appsettings/user settings, assembly path/version, branch, or environment fallback is prohibited.
2. The profile freezes each operation code for sample start/completion, annotation append/supersession, software-restart start/completion, and session start/decision/end.
3. Each operation freezes its logical-ID grammar, lowercase/ordinal codec, preimage fields and order, field bounds, deterministic D3 operation identity, accepted/proven-not-accepted receipt framing, and ambiguity-recovery rule.
4. Retry uses published D3 `MaximumOperationAttempts == 32`; attempt 32 terminalizes as retry exhausted and attempt 33/replacement identity is prohibited.
5. Profile vectors consume exact published 0A/0B contracts and bind their versions into activation/configuration evidence.
6. Sample start allocation, successful sample persistence acknowledgement, terminal completion, and ambiguous “sample saved/FDRS acknowledgement lost” recovery are named. The existing pre-save reporting call is not authoritative.
7. Annotation owns an accepted persistence acknowledgement and append-only supersession/target operation; a mutable UI/model update is not authoritative.
8. Software restart uses controlled process/host lifecycle boundaries. Hardware `SystemOn/SystemOff` is excluded.
9. Missing/invalid/mismatched context returns the exact table in the readiness package with zero state advance and safe opaque support correlation.

## Accepted annotation product semantics — shared predecessor required

1. Target identity is the exact active D3 `MachineId` plus positive FDRS `SampleEventId` of one committed, completed, retained sample aggregate. Legacy sample number, UI selection, list position, display text, or mutable model reference is never a target.
2. `AnnotationId` is a fresh opaque UUID allocated once before append. `AuthorUserId`/`AuthorSessionId` come from published 0A, `CreatedUtc` comes from the controlled 0C1 `TimeProvider`, and normalized content follows published FDRS v1 limits/redaction.
3. A first annotation requires `SupersededAnnotationId = null`. A correction must name the exact current unsuperseded `AnnotationId`, target the same machine/event, and have a later controlled UTC instant. Superseded content remains immutable audit evidence; operational projection selects exactly one unsuperseded leaf.
4. The operation request binds target identity, new annotation identity, expected predecessor identity (or explicit none), actor/session, controlled time, normalized-content fingerprint, profile/configuration versions, and exact append-receipt shape. Raw content is never logged or placed in indexes/diagnostics.
5. Concurrent corrections from the same expected predecessor have one winner. The stale or second writer consumes published SHR-011D4B's `Conflict / DoNotRetry / stale-annotation-head-v1` result with zero FDRS acceptance mutation and a terminal D3 stale-precondition rejection. This is not D1 `DuplicateIdentity` and not corruption. [DHS-011B0D](../2026-12-08-dhs-011b0d-annotation-conflict-workflow/story.md) exclusively owns protected draft preservation, reauthorization, reload/review, and fresh-identity reapply; automatic retry is prohibited.
6. Success is acknowledged only after the FDRS annotation record and durable append receipt commit atomically and D3 verifies the exact record ID, `SampleEventId`, receipt ID, and acceptance fingerprint. A UI/model mutation is not acknowledgement.
7. Lost acknowledgement or cancellation after possible commit resolves the durable receipt before retry. Same operation/fingerprint returns the original acceptance; contradictory reuse fails closed. Acceptance-unconfirmed remains inaccessible and is never blindly replayed.
8. Mandatory [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) and [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) own compare-and-append, bounded head/manifest attestation, durable acceptance evidence, ambiguous-commit recovery, and FDRS-to-D3 reconciliation across supported providers. Product code may not substitute an in-memory lock, scan/fallback, or best-effort check.

Product/Domain accept the target, identity, supersession, controlled-time, secrecy, durable receipt, and lost-ack semantics. Technical feasibility is delegated to mandatory SHR-011D4A/B; 0C1 remains blocked until D4B's independently reviewed publication is repinned here.

## Ownership

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Profile/**`.
- Architecture must publish the exact DataAnalyzer persistence/completion hooks, annotation acknowledgement hook, software-host lifecycle hooks, and controlled provider project/file before development-ready.
- This story owns no readiness gating, installer/shared settings, backup/restore orchestration, or release procedure.

## Validation

- Canonical vectors for every operation, ID preimage, receipt, retry/exhaustion, version, context fingerprint, and outcome.
- Sample save/FDRS acknowledgement fault matrix; annotation first-append/correction/stale-predecessor/concurrent-writer/append-receipt fault matrix; restart abnormal-termination matrix.
- Invalid/missing machine/zone/time/config/version/profile tests with zero state advance and redacted support correlation.
- Focused projects plus CompoundAnalyzer Release build.

**Size:** 5 points after exact owners/providers/hooks publish. **SME:** DHS configuration/zone owner plus Architecture. **Hardware:** none.
