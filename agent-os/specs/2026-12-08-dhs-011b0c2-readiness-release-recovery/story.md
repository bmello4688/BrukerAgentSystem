# DHS-011B0C2 — Readiness, Cutover, Release, and Recovery

## State

**Blocked on published 0C1, named accountable release person/role, approval artifact, backup/restore authority, and signed storage-capacity recovery runbook.** Contract-first, UX/Security-sensitive, and architecture-sensitive.

## Outcome

Publish DHS reporting readiness and operational recovery behavior that distinguishes intentional disablement, transient unavailability, and permanent support-required failure while preventing post-cutover source gaps.

## Normative readiness/outcome table

| Condition | State | Exact disposition | Guidance |
|---|---|---|---|
| Controlled configuration-off | `Disabled` | No producer/query action | Neutral `Reporting is not enabled`; no retry affordance |
| Pre-activation initialization that progresses without owner action | `Disabled` | No producer/query action | `RetryWhenReady`, only after configuration/release-owner approval |
| Transient dependency/deadline/readiness loss | `Unavailable` | `Unavailable / StorageUnavailable / RetryWhenReady` or `Unavailable / QueryTimeout / RetryWhenReady` | `RetryWhenReady` |
| Controlled D4 capacity warning/full state with active signed recovery runbook | `Unavailable` for annotation writes and any dependent report-affecting boundary | `Unavailable / StorageUnavailable / RetryWhenReady` with zero new annotation evidence | Neutral service/recovery guidance plus opaque support correlation; no capacity topology |
| Capacity monitor missing/inactive/stale/unknown, or signed runbook absent/inactive/non-actionable | `Unavailable`; D4 is not called | No D4 call, D3 operation, or FDRS write | `ContactSupport` with approved neutral guidance and opaque correlation; never `RetryWhenReady` |
| D4 reconciliation reaches `annotation-reconciliation-deadline-v1` | `Unavailable`; annotation and dependent report-affecting boundaries remain gated | Preserve the existing occupied D4 slot and Pending D3 operation; no retry, replacement identity, or further mutation until owner-controlled recovery and complete re-attestation | Neutral `Annotation status could not be confirmed; contact support` plus opaque correlation; never `RetryWhenReady` |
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
9. The release/backup/storage authority publishes one signed capacity runbook before 0C2 Development-ready status and before DHS activates or calls published D4. It names the accountable role, controlled capacity monitor and safe closed states, provider-specific early-warning and hard-stop thresholds, backup headroom, RPO/RTO, write-gating order, storage expansion or complete replacement/restore procedure, validation/rollback steps, and approval artifact. Thresholds and objectives are owner-controlled and are not inferred by planning. D4A/D4B remain independently publishable and do not consume this artifact.
10. Capacity warning, critical/full, unknown monitor state, expansion, replacement, and restore keep annotation writes gated until the provider scope, complete backup, D4/D3 evidence, and configuration are re-attested. No automatic deletion, compaction, evidence disclosure, path/byte/count display, or fallback store is allowed. `RetryWhenReady` is legal only while the signed runbook supplies an actionable controlled recovery path; otherwise readiness remains blocked and guidance is `ContactSupport` under the approved release procedure.
11. `annotation-reconciliation-deadline-v1` is support-required, not transient readiness. The release/backup authority owns the controlled evidence-preserving repair/restore and complete D4/D3 re-attestation procedure. The provider slot remains occupied, the Pending D3 operation continues to block transition, and the product never retries, frees the slot, creates a replacement identity, or exposes proof counts/deadlines/evidence. Readiness may return only after the original operation reaches one exact legal terminal state and complete re-attestation succeeds.

## Ownership and validation

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Readiness/**`.
- Architecture must name exact host composition and workflow-gate files, controlled configuration provider, backup/restore and capacity-monitor/recovery owner, live-service/provider fixtures, and the sole shared registration-file owner.
- Validate pre/post-T0 writer loss, concurrent restart, cancellation, mixed versions, reconciliation deadline/support recovery, consistent/torn restore, near-full warning, hard stop, unknown monitor state, expansion, replacement/restore, backup headroom, safe diagnostics, gating accessibility, and release/rollback/capacity runbooks.
- Run focused projects, host/simulator lifecycle tests, live provider tests, and CompoundAnalyzer Release build. Real hardware is not required unless implementation changes instrument behavior.

**Size:** 5 only if all work remains inside approved narrow projects; otherwise split/re-estimate before development-ready. **SME:** named release/configuration/backup-restore/storage-capacity authorities. **Hardware:** none.
