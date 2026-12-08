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

## Consolidated structural review

- Exact planning SHA `a1aaa055351724df658818ca4aab275832758534` received UX/Security structural GO and Domain/Architecture Conditional GO.
- The actor-denial split, configuration-off versus progressing pre-activation guidance, exact attested rollback artifact, and Product annotation target/identity/supersession/receipt semantics are accepted structurally.
- Domain and Architecture agree that a stale concurrent writer is a compare-and-append precondition conflict, not persisted D1 `DuplicateIdentity` or a support-required integrity outcome.
- Published Common.Reports `a000f3e7e044826ab42b64b170fe7b4c4059eea7` cannot atomically compare the expected current annotation head or expose the exact acceptance evidence required for D3 attestation. Therefore [SHR-011D4](../2026-12-08-shr-011d4-annotation-compare-append/story.md) is mandatory, not conditional.
- Renewed triad review must accept the SHR-011D4 contract/design and this dependency correction. Product implementation remains blocked on its publication plus the named external authorities and exact ownership artifacts.

## D4 design and product-workflow remediation

- Renewed review of exact `041447dbbea6952d1f1e680543163487daae55bd` accepted the mandatory shared boundary and stale-conflict taxonomy but found D4 too broad and the operator recovery interaction unowned.
- D4 is split into D4A contract/canonical/migration design and D4B provider implementation. D4A now freezes exact numeric bounds, canonical keys/fingerprints, a non-cyclic FDRS-to-D3 state machine, durable stale terminalization, virgin-only pre-D4 posture, retention behavior, and closed failure mapping.
- DHS-011B0D is the explicit product owner of protected draft lifetime, reauthorization, reload/review/reapply interaction, accessibility behavior, and editor validation. Final DHS-011B no longer claims that all UI semantics are unchanged.
- These remain planning corrections pending renewed exact-SHA triad review; no implementation is authorized.

## Exact `84dba12` renewed review

- Domain Analyst returned **Conditional GO; not Development-ready** and accepted the explicit D4A/D4B predecessor, typed zero-FDRS-mutation stale-head conflict, fresh-identity deliberate reapply, and restriction of D1 `DuplicateIdentity` to persisted multi-leaf corruption.
- The successor correction freezes provider-wide four-slot/five-minute D4 admission before any D3 call, no lifetime target-count cutoff or provider-wide enumeration, bounded multi-target/storage-pressure behavior, and reconciliation-only `AcceptanceUnconfirmed` semantics. Only exact proven-not-accepted evidence authorizes bounded same-identity retry.
- DHS-011B0D now depends on published 0C2 and consumes its stable readiness interface; 0D no longer races 0C2 or infers readiness behavior.
- UX/Security and Coordinator Architecture exact-successor decisions remain required. No story is Development-ready and no implementation is authorized.

## Exact `090417e` Domain refinement

- Domain accepted the provider-wide admission bound, 0D-after-0C2 dependency, and reconciliation-only `AcceptanceUnconfirmed` rule, leaving two D4 details.
- The successor freezes the D4 provider-scope state/four-slot schema, canonical fingerprints, CAS/fencing generation, expiry/reclaim transfer, old-holder rejection, and generation overflow behavior.
- It also freezes finite-store zero-mutation/backpressure, controlled complete restore/re-attestation, retained-target versus post-eviction D1 projection, immutable evidence continuity, and D3 control/transition health.
- Renewed exact Domain, UX/Security, and Architecture decisions remain required. No implementation is authorized.

## Inherited UX/Security correction

- UX/Security accepted the D4 split and 0D ownership but identified authorization-unavailability precedence and raw annotation-content lifetime as unresolved protected-data decisions inherited by later successors.
- 0D now evaluates authorization before readiness: only continuously proven authorization permits bounded in-editor preservation during a storage/readiness-only outage; denied/revoked/unproven/policy-unavailable authorization, identity/target change, logout, reauthentication, or forced navigation clears protected state. A signed absolute expiry is mandatory and no duration is inferred.
- D4A now requires a named Product/Data Governance/Security authority to sign either indefinite raw-content retention with exact controls or a revised/re-reviewed canonical retirement/tombstone design. Immutable control evidence remains required in either posture.
- No story is Development-ready and no retention policy is inferred.

## Exact `090417e` UX/Security admission correction

- UX/Security accepted provider-wide admission, reconciliation ownership, and 0D-after-0C2 sequencing, and identified one product rule for pre-D3 admission busy.
- 0D now preserves the authorized draft and already reviewed latest value only while every authorization/session/target/head/readiness binding remains exact, presents a neutral non-disclosing explicit retry action, and prohibits automatic polling/retry or support escalation.
- Because admission busy creates no D3/FDRS mutation, explicit retry reuses the same prepared unpublished annotation/operation identities only when every binding is unchanged; any change invalidates them and requires a new reviewed submission with fresh identities.
- Exact mixed-machine `0/1/4/5`, expiry/reclaim, repeated busy, guard loss, focus/announcement, and preservation/clearing fixtures are required. No implementation is authorized.

## Exact `339f283` UX/Security capacity-operations correction

- UX/Security accepted the D4 fencing/finite-store exact delta and identified that `RetryWhenReady` requires an owned actionable capacity-recovery contract.
- 0C2 now blocks on a signed storage-capacity runbook naming the monitor, owner-set warning/hard stop, write gating, backup headroom, RPO/RTO, expansion or complete replacement/restore, safe guidance/correlation, and re-attestation. No threshold or objective is inferred.
- D4 never evicts evidence and does not add a Common.DataService capacity API. A controlled deployment/storage monitor supplies closed readiness states; absent an actionable signed recovery path, readiness is blocked and full storage is support-required rather than ordinary transient retry.
- Near-full/full/unknown, expansion, replacement/restore, safe diagnostics, and provider/D1/D3 continuity fixtures are required. No implementation is authorized.

## Exact `696a5cd` renewed triad decision

- UX/Security returned **Structural GO**: the signed capacity runbook, truthful retry/support guidance, disclosure-safe monitor surface, and fail-closed recovery contract close the prior operator-supportability finding.
- Domain returned **Conditional Structural GO**: the capacity-operations finding is closed, but the generic 0D availability row overlapped admission busy and the D4 provider-wide lease clock lacked exact cross-process/jump semantics.
- Coordinator Architecture returned **NO-GO**: D4A/D4B were incorrectly blocked on the later DHS 0C2 runbook, creating a cycle in the accepted `D4B -> 0C1 -> 0C2` order. Architecture also required an explicit no-runbook/unknown-monitor 0C2 outcome and the 0D precedence correction.
- The successor remediation keeps D4A/D4B product-neutral and independently publishable, moves the signed capacity artifact to the 0C2 Development-ready/activation gate, adds the explicit no-call/support-required 0C2 outcome, gives admission busy precedence over generic availability, and freezes one persisted cross-process `TimeProvider` lease-clock floor with backward/forward-jump fencing rules. Renewed exact-SHA triad review is required; no implementation is authorized.

## Exact `49ba06f` UX/Security correction

- UX/Security accepted the product-neutral D4 split, 0C2 activation gate, lease-clock contract, admission-busy direction, and parent sequencing, but returned **NO-GO** on 0D outcome precedence.
- 0D now distinguishes exact retryable 0C2 unavailability from support-required/non-actionable 0C2 readiness. With continuously proven authorization, support-required readiness hides latest content, disables review/reapply, retains the in-memory draft only until the signed expiry, exposes only neutral support guidance/correlation, and never polls or retries. Authorization loss and integrity/unsupported evidence still clear protected state first.
- Every success/support/busy/retry condition is inside one contiguous top-to-bottom precedence table, with explicit focused validation. A new exact clean successor and renewed triad review are required; no implementation is authorized.

## Exact `49ba06f` Domain and Architecture closure/remediation

- Domain returned **Structural GO / Development NO-GO** and found no further Domain structural correction. Architecture also returned **Structural GO / Development NO-GO**, accepting D4 product neutrality, 0C2 activation gating, no-call support-required readiness, lease-clock/fencing semantics, and corrected dependency order.
- Architecture kept D4A non-ready on exact technical closure. The successor now freezes global state-generation/slot-stamp invariants; non-freeing reconciliation transfer and the four-slot rule; complete CBE-v1 field/type/nullability codecs and reviewed vector manifest; exact `3,124`-row, `16`-query, `64 MiB` decoded and `96 MiB` work bounds; stale terminal D3 attempt/header/ledger evidence; pre-D3 legal generation-`1,024` limit versus corrupt stored row `1,025`; and atomic virgin activation/generic-append exclusion plus retained-to-evicted cleanup attestation.
- The signed retention posture, protected-draft expiry, capacity/release/backup artifacts, identity/alarm/configuration authorities, exact hooks/files/live fixtures, renewed exact triad acceptance, D4A/B publication, product repins, and final sizing remain external gates. No implementation is authorized.

## Exact `f5883ca` renewed review and remediation

- Domain returned **Structural GO / Development NO-GO** and accepted the corrected 0D precedence, global slot/generation invariant, resource bounds, stale terminal representation, legal generation limit, and serialized activation/cleanup design.
- UX/Security returned **NO-GO** on two exact gaps: legal chain exhaustion and target eviction lacked permanent pre-D3 product dispositions, and the boundary marker's state fingerprint was ambiguous after namespace mutation.
- Architecture returned **Conditional Structural GO / Development NO-GO** and required the boundary discriminator/immutable anchor, concrete vector authority, bounded reconciliation lifetime, and exact once-only D3 unresolved-count/quiescence bookkeeping.
- The successor gives 0D explicit non-retry chain-limit and target-eviction rows with protected-draft, message, focus, announcement, and action rules; freezes `ActivationStateFingerprint` as immutable generation-zero/four-empty-slot evidence; freezes exact sentinels and a reviewed vector manifest authority; caps reconciliation at six proofs/five transfers/30 minutes; closes once-only D3 terminal accounting; and links the legal Evicted head to the historical append-time retained-head fingerprint.
- These are planning corrections only. The completed binary vector set, external signed authorities, exact ownership/hooks/live fixtures, D4A/B implementation/publication, product repins, and renewed exact-SHA triad acceptance remain mandatory. No implementation is authorized.

## Exact `eaddb104` renewed review and remediation

- UX/Security returned **NO-GO** while accepting closure of the chain-limit/eviction workflow and immutable activation anchor. It required a reconciliation-deadline product disposition, exact Reserved-versus-Bound nullability, and a complete manifest fixture inventory.
- Domain returned **Conditional Structural GO / Development NO-GO** and additionally required distinct chain/request/resource limit reason codes plus an exact activation-state aggregate recipe. Architecture returned **Conditional Structural GO / Development NO-GO** and aligned on the slot nullability/proof-one correction; the later generated binary vector publication remains a mandatory immutable D4A gate.
- The successor assigns reconciliation deadline to 0C2 gating and 0D protected support handling; freezes Reserved with null Bound-only fields and proof zero, proof one at atomic bind, proofs `2..6` on transfers `1..5`, and the exact 30-minute deadline; separates `annotation-chain-limit-v1`, `annotation-request-limit-v1`, and `annotation-resource-limit-v1`; freezes the activation aggregate preimage; and enumerates every accepted boundary plus per-DTO negative in the hashed manifest.
- External signed authorities, completed binary vectors with lengths/digests/rejection offsets, exact ownership/hooks/live fixtures, renewed exact-SHA triad acceptance, and D4A/B publication still block implementation. No merge or push is authorized.

## Exact `fceb7d7` structural closure

- Domain Analyst, User Experience/Security, and Coordinator Architecture each returned **Structural GO** on exact planning SHA `fceb7d70e6874598ab4a7c5813b33adb28a662a7`; no planning-contract or canonical-structure blocker remains.
- The accepted closure includes reconciliation-deadline product ownership, one contiguous 0D outcome precedence, exact Reserved-versus-Bound reconciliation fields and proof numbering, distinct chain/request/resource limits, the immutable activation-state aggregate, and the complete enumerated canonical-vector manifest.
- The reviewed manifest SHA-256 is `487c2195dbf482ef7271d5ef72b5a7de8a26a6e8284e0ffd0afec4788c67e5f1`.
- This is structural approval only. **No story is Development-ready.** Implementation remains blocked until the named identity, alarm, configuration, release/rollback, backup/restore, capacity, retention, protected-draft-expiry, exact ownership/hook, and live-fixture authorities publish their accepted artifacts.
- D4A must also generate, commit, and independently review the exact binary preimages/sidecars, accepted lengths/digests, and rejected offsets/categories before D4B may begin. D4A/D4B publication, exact product repins, final sizing, and the normal implementation/review gates remain mandatory.
