# DHS-011B0C2 — Readiness, Cutover, Release, and Recovery

## State

**Blocked on published 0C1, named accountable release person/role, approval artifact, and backup/restore authority.** Contract-first, UX/Security-sensitive, and architecture-sensitive.

## Outcome

Publish DHS reporting readiness and operational recovery behavior that distinguishes intentional disablement, transient unavailability, and permanent support-required failure while preventing post-cutover source gaps.

## Normative readiness/outcome table

| Condition | State | Exact disposition | Guidance |
|---|---|---|---|
| Controlled configuration-off | `Disabled` | No producer/query action | Neutral `Reporting is not enabled`; no retry affordance |
| Pre-activation initialization that progresses without owner action | `Disabled` | No producer/query action | `RetryWhenReady`, only after configuration/release-owner approval |
| Transient dependency/deadline/readiness loss | `Unavailable` | `Unavailable / StorageUnavailable / RetryWhenReady` or `Unavailable / QueryTimeout / RetryWhenReady` | `RetryWhenReady` |
| Malformed/contradictory known-v1 evidence | `Unavailable` | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` or more specific legal D1 integrity tuple | `ContactSupport` |
| Unknown alarm source code | `Unavailable` | `IntegrityBlocked / UnknownSourceCode / DoNotRetry` | `ContactSupport` |
| Valid future source/profile version | `Unavailable` | `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` | `ContactSupport` |
| Compatible, reconciled stack | `Ready` | Evaluate the exact legal D1/D3 operation | None |

`Disabled` never masks transient outage, corruption, or version mismatch. Configuration-off has no retry affordance. Pre-activation uses `RetryWhenReady` only when the accepted startup procedure progresses without owner action; the configuration/release owner must approve its final message and recovery action. Diagnostics expose only a closed safe reason code and opaque support correlation. They exclude identities, machine/alarm/source codes, mappings, paths, endpoints, versions, fingerprints, evidence, cursors, tokens, and exception text. A future UI surface must use text/status semantics, not color alone.

## Acceptance criteria

1. Startup/reconciliation order is control/provider/profile conformance, generation-1 `Initial / ForwardOnlyCutover`, producer reconciliation, durable writer enablement, then query enablement.
2. Before T0, intentional Disabled reporting may leave unrelated workflows available and creates no D3/FDRS evidence.
3. After T0, a compatible durable writer must remain active or report-affecting sample/session/annotation boundaries are quiesced/gated under the approved procedure. Queries remain unavailable until recovery/reconciliation. Silent source gaps are prohibited.
4. Release record names the accountable person and role, approval/runbook artifact, exact compatible rollback package/artifact, and a signed compatibility attestation covering producer profile, storage schema, D3 activation/history, configuration identity, and supported forward-only evidence. These fields must be filled before development-ready.
5. Pre-T0 rollback requires zero D3/FDRS evidence. Post-T0 rollback may run only the exact attested compatible rollback artifact; no generic “previous version,” legacy fallback, dual read, partial coverage, or unattested package is permitted.
6. Backup/restore authority and transactional fixtures cover consistent restore, torn/missing FDRS or D3 evidence, stale/active leases, wrong machine/zone/profile/config/version, pre-T0 zero-write restore, and post-T0 immutable-history restore. Readiness remains unavailable until full re-attestation and zero-tolerance reconciliation.
7. Safe gating behavior is validated in the DHS host/simulator. Any instrument/classifier semantic change requires a separate owner-reviewed story.
8. The accepted procedure defines operator message, recovery action, unsaved-work handling, focus/announcement behavior, and text/non-color status semantics for post-T0 workflow gating before release.

## Ownership and validation

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Readiness/**`.
- Architecture must name exact host composition and workflow-gate files, controlled configuration provider, backup/restore owner, live-service/provider fixtures, and the sole shared registration-file owner.
- Validate pre/post-T0 writer loss, concurrent restart, cancellation, mixed versions, consistent/torn restore, safe diagnostics, gating accessibility, and release/rollback runbook.
- Run focused projects, host/simulator lifecycle tests, live provider tests, and CompoundAnalyzer Release build. Real hardware is not required unless implementation changes instrument behavior.

**Size:** 5 only if all work remains inside approved narrow projects; otherwise split/re-estimate before development-ready. **SME:** named release/configuration/backup-restore authorities. **Hardware:** none.
