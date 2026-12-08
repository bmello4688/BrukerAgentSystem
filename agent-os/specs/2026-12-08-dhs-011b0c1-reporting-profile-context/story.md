# DHS-011B0C1 — Controlled Reporting Context and Product Profile

## State

**Blocked on published 0A/0B plus named DHS configuration authority and exact ownership.** Contract-first and architecture-sensitive.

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

## Ownership

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Profile/**`.
- Architecture must publish the exact DataAnalyzer persistence/completion hooks, annotation acknowledgement hook, software-host lifecycle hooks, and controlled provider project/file before development-ready.
- This story owns no readiness gating, installer/shared settings, backup/restore orchestration, or release procedure.

## Validation

- Canonical vectors for every operation, ID preimage, receipt, retry/exhaustion, version, context fingerprint, and outcome.
- Sample save/FDRS acknowledgement fault matrix; annotation update/append-receipt fault matrix; restart abnormal-termination matrix.
- Invalid/missing machine/zone/time/config/version/profile tests with zero state advance and redacted support correlation.
- Focused projects plus CompoundAnalyzer Release build.

**Size:** 5 points after exact owners/providers/hooks publish. **SME:** DHS configuration/zone owner plus Architecture. **Hardware:** none.
