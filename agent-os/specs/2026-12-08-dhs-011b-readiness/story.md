# DHS-011B Readiness — Product Prerequisites

## State

**Triad remediation; not development-ready.** Domain and User Experience/Security returned Conditional GO and Coordinator Architecture returned NO-GO on planning SHA `1f0191caf7d544948cb62c22a0fde71072bde0f4`. No prerequisite may be sent to Feature Engineering until the external owner inputs and exact ownership table below are accepted in a renewed triad decision.

## Stakeholder goal and product outcome

Connect accepted DHS post-cutover producers to the published report-source stack without inventing actor identity, alarm meaning, machine/time/version context, release authority, or recovery behavior. Reporting fails closed when product-owned evidence is absent or inconsistent. Pre-cutover disabled reporting does not disturb unrelated DHS workflows; after cutover, report-affecting boundaries may proceed only while a compatible durable writer remains ready.

## Verified authority

- DHS-GUI `master`: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`.
- Common.Reports published `master`: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService published dependency: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Published DHS-011A planning authority: agent-system `cf6ba76389a84c01b7a7f5cdb5164cbb7445323c`.
- D3 retry authority: `ReportSourceControlContractV1.MaximumOperationAttempts == 32`; attempt 32 terminalizes and attempt 33 is prohibited by `docs/report-source-control/v1/contract.md` in the accepted Common.Reports publication.
- D1 failure authority: the 29-tuple matrix in `2026-11-23-dhs-011a-source-migration-adr/outcomes.md`.

Any advancement of these bases returns the pins and affected contracts to Architecture review.

## Revised dependency order

| Order | Story/gate | Priority | Size | Outcome |
|---|---|---:|---:|---|
| 0 | [DHS-011B0A0](../2026-12-08-dhs-011b0a0-user-lifecycle-authority/story.md) | P0 | Re-estimate after owner decision | User Management publishes the authoritative opaque actor/session lifecycle and trusted decision timestamp. |
| 0 | [DHS-011B0B0](../2026-12-08-dhs-011b0b0-alarm-mapping-authority/story.md) | P0 | Approval gate | Bruker alarm owner publishes the signed non-display source-key mapping artifact and vectors. |
| 1A | [DHS-011B0A](../2026-12-08-dhs-011b0a-session-identity-bridge/story.md) | P0 | 3 if adapter-only | Adapt the published User Management lifecycle to DHS reporting; no service/schema ownership. |
| 1B | [DHS-011B0B](../2026-12-08-dhs-011b0b-alarm-mapping/story.md) | P0 | 3 | Implement the approved mapper without classifier or display-text inference. |
| 1R | [SHR-011D4R](../2026-12-08-shr-011d4r-annotation-content-retirement/story.md) | P0 | 8 | After four-role lane selection, publish posture-B semantic/selected-lane authority, retention-surface decision, audit/restore semantics, and current-design failure evidence. |
| 1P | [SHR-011D4P](../2026-12-08-shr-011d4p-annotation-content-indirection/story.md) | Conditional P0 | Re-estimate if selected | If bounded indirection is selected, publish append-storage/canonical layout and provider feasibility before revised D4A. |
| 1S | [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) | P0 | 8 after D4R for lower maximum; re-estimate after D4P for indirection | Publish exact contracts, target fencing, transaction bounds, canonical evidence/vectors, state machine, and virgin/migration posture. |
| 2S | [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) | P0 | 8 or re-estimate after selected lane | Implement compare-and-append, durable acceptance evidence, D3 reconciliation, and provider parity. |
| 2V | [SHR-011D4V](../2026-12-08-shr-011d4v-retirement-checkpoint-verifier/story.md) | P0 | 5 or re-estimate | Publish the external monotonic checkpoint verifier without a later 0C2 dependency. |
| 2T | [SHR-011D4C](../2026-12-08-shr-011d4c-annotation-content-retirement-provider/story.md) | P0 | 8 or re-estimate after selected lane | Implement bounded retirement, provider controls, external-attestation verification, and restore parity. |
| 2 | [DHS-011B0C1](../2026-12-08-dhs-011b0c1-reporting-profile-context/story.md) | P0 | 5 | Freeze controlled context, operation codes, IDs, receipts, retry, and version binding against published SHR-011D4C. |
| 3 | [DHS-011B0C2](../2026-12-08-dhs-011b0c2-readiness-release-recovery/story.md) | P0 | 5, re-estimate after ownership | Implement and publish the stable readiness interface, cutover gating, backup/restore, release, and rollback policy. |
| 4 | [DHS-011B0D](../2026-12-08-dhs-011b0d-annotation-conflict-workflow/story.md) | P0 | 5, re-estimate after ownership | Consume published 0C2 readiness and own protected, authorized, accessible stale-annotation review/reapply workflow. |
| 5 | [DHS-011B](../2026-11-23-dhs-011b-report-source-integration/story.md) | P0 | 5 | Compose the published prerequisites and shared report-source stack in DHS. |

0A0 and 0B0 are external contract/approval gates. After they publish, adapter-only 0A and mapper-only 0B may run in parallel because their project/file claims do not overlap. Reviewed current-design failure evidence supports Product, Domain, UX/Security, and Architecture selection of the retirement-storage path before D4R publication. D4R then publishes semantic/selected-lane authority. The lower-maximum lane continues to revised D4A, which owns exact selected-lane proof, then D4B; bounded indirection inserts separately reviewed D4P after D4R and before revised D4A, with D4P owning exact selected-lane proof and D4A/B/C re-estimated/repinned. Both lanes keep D4R -> D4V and converge at D4B + D4V -> D4C. 0C1 follows the exact 0A/0B contracts and reviewed D4C publication. 0C2 follows 0C1 and publishes the stable readiness interface; 0D follows published 0C2 and owns only the editor conflict workflow. DHS-011B follows publication of all predecessors.

## External decisions required before renewed triad GO

Use the [authority decision packet](authority-decision-packet.md) to record the accountable role, controlled artifact, and signed decision for each gate. The packet is not itself an approval while its signature fields remain empty.

1. **User Management owner:** approve 0A0's service/client/store ownership, versioned event/method shapes, opaque ID allocation, trusted UTC decision timestamp, lifecycle transition table, unknown/nonexistent audit-only denial, and ambiguous/corrupt integrity policy.
2. **Bruker alarm/domain owner:** provide the signed 0B0 artifact naming the authoritative non-display input key/type, encoded output, strength provenance, ordering, duplicates, deprecated/unsupported keys, and version.
3. **DHS configuration owner:** name the controlled provider/location and provisioning authority for MachineId, zone identity/fingerprint/version, configuration revision, product SemVer, profile versions, and injected `TimeProvider`; no ambient/appsettings/user-setting fallback.
4. **DHS release owner:** name the accountable person and role, controlled approval/runbook artifact ID, exact compatible rollback package/artifact, and its profile/schema/history compatibility attestation. Until all are recorded, 0C2 is blocked.
5. **Architecture:** accept D4A's bounded canonical design/state machine/virgin posture; approve exact product hook/composition/editor files, one owner for shared integration/solution files, live-service/provider fixtures, and backup/restore authority.
6. **Annotation workflow owner and UX/Security:** approve 0D's protected-draft lifetime/disposition, authorization recheck, review/reapply interaction, exact editor ownership, accessibility behavior, and validation fixtures.
7. **Annotation content-retention authority:** the project owner selected posture B provisionally on 2026-12-08. Name the accountable Product/Data Governance/Security approvers and controlled artifact selecting B-L logical deletion or B-P physical non-recoverability, completing every retention surface, accepting or replacing unkeyed commitments, and defining the external monotonic restore guard. D4R and renewed review remain mandatory; the provisional direction is not a signed governance/security approval.
8. **Storage-capacity authority:** name the accountable release/operations/storage role and signed 0C2 runbook defining the controlled monitor, owner-set early warning/hard stop, backup headroom, RPO/RTO, write gating, expansion or complete replacement/restore, safe guidance/correlation, and re-attestation. This is a 0C2 Development-ready and DHS D4-activation gate, not a D4A/D4B publication dependency. Without an actionable runbook, DHS does not call D4, storage exhaustion is not exposed as `RetryWhenReady`, and 0C2 remains blocked.

These are authority gaps; planning must not fill them with guessed names, values, or paths.

## Exact non-overlap ownership proposal for Architecture approval

Read-only inspection of TripleQuadUI `3b1950de5fee87690ffc4de1e58a723aadef5302` found that the proposed `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.*` path does not exist in the rewrite, the collected-annotation page/model is a placeholder, and the UI-to-core service has no annotation update API. See the [source-hook and ownership inventory](source-hook-inventory.md). The table below remains a logical ownership proposal only. Before Development-ready status, Architecture must replace it with rewrite-native exact projects/files and must split/re-estimate 0D if an application contract/service/client/authorization adapter is not published by an earlier story.

| Slice | Exclusive production ownership | Shared-file rule |
|---|---|---|
| 0A0 | `UserManagement.Identity.Service` lifecycle contract/service/store plus matching `UserManagement.Client` lifecycle client files named by its accepted design | No FDRS/profile implementation |
| 0A | new `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Identity/**` | No User Management schema/service edits |
| 0B | new `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.AlarmMapping/**` | Read-only accepted completion-boundary adapter only |
| 0C1 | new `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Profile/**` | Sole owner of profile/context contracts |
| 0C2 | new `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Readiness/**` | Sole owner of readiness/recovery policy |
| 0D | Architecture-named annotation editor/ViewModel/application adapter files | Sole owner of stale-conflict operator workflow; no shared-contract edits |
| DHS-011B | new composition project plus Architecture-approved hooks; one assigned engineer owns solution/project registration and the exact DE-SCION composition file | No concurrent edits to shared registration files |

No ownership row becomes authoritative until Coordinator Architecture names exact files/projects in its accepted decision.

## Shared normative product outcomes

| Condition | Product readiness | Exact report-source disposition | Operator guidance | Disclosure |
|---|---|---|---|---|
| Controlled configuration-off | `Disabled` | No D1 query or producer write | Neutral `Reporting is not enabled`; no retry affordance | Stable safe code plus opaque support correlation only |
| Pre-activation initialization that the accepted startup procedure progresses without owner action | `Disabled` | No D1 query or producer write | `RetryWhenReady`, subject to configuration/release-owner approval | Same safe surface |
| Transient dependency/readiness loss | `Unavailable` | `Unavailable / StorageUnavailable / RetryWhenReady` or `Unavailable / QueryTimeout / RetryWhenReady` | `RetryWhenReady` | Same safe surface |
| Controlled D4 capacity warning/full state with active actionable runbook | `Unavailable` for D4 writes/dependent boundaries | `Unavailable / StorageUnavailable / RetryWhenReady`; zero D4 acceptance mutation | Neutral controlled-recovery guidance plus opaque correlation; no topology |
| Capacity monitor missing/inactive/stale/unknown or runbook absent/inactive/non-actionable | `Unavailable`; D4 not called | No D4 call, D3 operation, or FDRS write | `ContactSupport`; never `RetryWhenReady`; no monitor or topology detail |
| Malformed or contradictory known-v1 evidence | `Unavailable` | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` (or the more specific legal integrity tuple required by D1) | `ContactSupport` | No raw evidence or identities |
| Unknown encoded alarm source code | `Unavailable` | `IntegrityBlocked / UnknownSourceCode / DoNotRetry` | `ContactSupport` | No source key/code/mapping detail |
| Syntactically valid future source/profile version | `Unavailable` | `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` | `ContactSupport` | No version/evidence detail |

`Disabled` is never used for corruption, version mismatch, or transient outage. `RetryWhenReady` is prohibited for configuration-off and is allowed for pre-activation only when the accepted startup procedure makes progress without owner action. The DHS configuration/release owner must approve the final pre-activation wording and action. Safe diagnostics exclude user/session/machine IDs, alarm/source codes, mappings, paths, endpoints, fingerprints, cursors, tokens, exception text, and raw evidence. Any future UI surface must use text/status semantics and not color alone.

## Shared acceptance gates

1. Product code never derives reporting identity from display names, usernames, access tokens, ambient current-user state, machine name, OS time zone, process clock, assembly path, or branch metadata.
2. Only authoritative opaque actor IDs may produce lifecycle values. An unknown/nonexistent attempted actor remains protected audit-only, produces no lifecycle row or D1 tuple, and receives timing-equivalent normal denial without account enumeration. Ambiguous/corrupt resolution at the authoritative boundary is a producer/readiness integrity failure; D1 `IntegrityBlocked / CorruptIdentity / DoNotRetry` applies only if corrupt/ambiguous evidence was persisted and later discovered by a query.
3. All persistence/retry behavior is idempotent, restart-safe, bounded, versioned, and compatible with D3. `SessionId` allocation is distinct from deterministic D3 operation/idempotency identity.
4. Before T0, intentional disabled reporting leaves unrelated workflows available. After T0, a missing/incompatible writer gates or quiesces report-affecting sample/session/annotation boundaries; it cannot create silent source gaps. Queries remain unavailable until reconciliation.
5. Existing authentication decisions, classifier meaning, instrument communication, hardware, simulator, algorithms, and report calculations are unchanged. UI semantics change only for the explicitly reviewed 0C2 post-T0 workflow gate and 0D stale-annotation recovery.
6. Tests use synthetic identities/data and prove timing equivalence, redaction, support correlation, restart/retry, transactional backup/restore, and zero state advance on failure.

## Non-goals

- Historical import or dual read; DHS-011A selected `ForwardOnlyAtCutover` and DHS-011C is `NotRequired`.
- Report calculation/export/printing/destination/authorization-policy changes.
- Classifier, threshold, alarm-display, hardware, instrument, simulator, acquisition, or algorithm changes.
- Common.Reports/checkpoint-verifier changes outside reviewed SHR-011D4R/P/A/B/C/V, or any Common.DataService domain/API change.

## Capacity and release

- Current batch is contract closure only; Feature Engineering capacity is zero until the external decisions above close.
- After closure, at most two product engineers run 0A and 0B in parallel with one review lane. D4V may run after D4R with collision-free ownership. The lower-maximum lane may begin revised D4A only after four-role selection; the bounded-indirection lane must publish D4P before revised D4A. D4B follows the selected contract lane, and D4C waits for both D4B and D4V. 0C1 waits for D4C; 0C2 publishes the readiness interface before 0D begins; DHS-011B follows both.
- 0A stays 3 only when 0A0 owns every service/store/schema change. 0C2 stays 5 only when configuration provisioning and workflow gating remain inside the approved narrow projects; otherwise split/re-estimate before development-ready.
- 0D stays 5 only when an accepted annotation application adapter already provides authorized load/compare-and-append outcomes. If the existing UI-to-core gRPC boundary must be extended, split the shared contract/service/client/authorization adapter from the protected Uno workflow and re-estimate both before Development-ready status.
