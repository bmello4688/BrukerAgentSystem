# D4A successor topology product selection

## Decision state

**Product selection proposed; four-role exact-SHA review required; Development and activation remain NO-GO.**

The selected product direction is one provider-local, monotonic, non-disclosing annotation-evidence-presence fact. It is not an annotation record, index, provider shadow, content projection, machine roster, or runtime cross-partition query. Machine-partition records, receipts, heads, manifests, physical IDs, canonical bytes, and ordering remain the only authorities for annotation content and history.

The first release is intentionally limited to cryptographically bound new/empty storage deployments. Existing deployments remain fail-closed and are not activation-eligible. Installed-base bootstrap/backfill is a separate blocked story and may not be inferred from this selection.

## Product semantics

1. **Virgin means no committed annotation evidence has ever existed in the exact provider scope.** Retirement, deletion, retention purge, restore, repair, or loss never makes a non-virgin provider virgin again.
2. The provider fact has three semantic states: `Uninitialized`, `ProvenNeverExisted`, and `EverExisted`.
3. `Uninitialized` blocks successor activation and successor-controlled annotation writes. It does not authorize rollout of the D4-capable writer set to an existing deployment and does not silently change legacy product behavior. `ProvenNeverExisted` is the only state from which activation may observe no existing evidence. `EverExisted` is irreversible and permanently blocks virgin activation.
4. The only runtime transition is `ProvenNeverExisted -> EverExisted`, committed atomically with the first and every later upgraded machine-partition annotation append through the published provider+machine D4U transaction. `EverExisted -> EverExisted` is idempotent.
5. Missing, malformed, duplicate, stale, future, wrong-scope, wrong-deployment, wrong-epoch, rolled-back, restored, unauthenticated, or unverifiable state blocks. No runtime repair, downgrade, clear, delete, or reconstruction exists.
6. Runtime admission receives one readiness/existence result only. It exposes no machine ID, partition, target, count, record identity, timestamp, predicate result, scan detail, selector, or timing discriminator.

## First-release eligibility

`ProvenNeverExisted` may be created only as part of a reviewed new/empty storage-deployment genesis before any annotation-write credential is issued. The genesis authority must bind the exact provider scope, storage deployment, continuity and recovery epochs, initial writer-set/capability commits, credential generation, creation identity, issued UTC, predecessor/genesis sentinel, and self-fingerprint.

Any pre-existing database, imported database, restored database, unknown history, or deployment that has ever admitted an annotation writer remains outside the first-release D4 rollout and cannot receive activation authority. If it enters successor evaluation, its fact remains `Uninitialized` or is conservatively initialized `EverExisted`; it is not eligible for `ProvenNeverExisted`, even when a current scan finds zero evidence.

For the first release, any backup restore, import, disaster-recovery operation, storage replacement, or recovery-epoch advance permanently makes that storage-deployment instance ineligible for `ProvenNeverExisted` and activation. This remains true even for a pre-first-write backup and even when a prior genesis or continuity authority is still cryptographically valid. D4X continuity authority may attest only the closed `Uninitialized` or `EverExisted` disposition; it may never recreate, reissue, or re-attest genesis eligibility. Credential rollback or incomplete authority continuity also blocks without repair mutation. Any future restored-virgin path belongs exclusively to separately reviewed D4Y.

## Prioritized stories

### 1. SHR-011D4W - monotonic evidence-presence contract (P0, 5 points)

Contract-first. Publish the additive logical record, fixed key, state machine, canonical encoding/fingerprint, immutable sealed point-read descriptor, one-bit result, exact categories/diagnostics, proof/bootstrap/deployment authority discriminators, resource ceilings, and canonical positive/negative vectors. Preserve every published D4A DTO/CBE/key/root byte and permanent maximum `511`.

Acceptance includes state/transition substitution, wrong scope/deployment/epoch/credential/writer set, replay, rollback, restore, duplicate/missing record, selector absence, non-disclosure, N/N+1, and zero-mutation rejection vectors. Exact restore negatives include pre-first-write backup replay, post-first-write rollback, old genesis-authority replay, recovery-epoch advance, credential rollback, and restored deployment-ID substitution; every case remains closed and cannot recreate `ProvenNeverExisted`. Product, Domain, UX/Security, and Architecture must unanimously approve the exact SHA before implementation.

### 2. SHR-011D4X - new-deployment genesis and continuity authority (P0, 5 points)

Contract/tooling-first. Define and implement only the host-authorized create-once new/empty deployment genesis, persisted seal, external continuity binding, audit packet, restart/re-attestation, credential issuance order, rollout eligibility check, rollback/restore handling, and production rejection of proof/test/synthetic artifacts. Any restore/import/DR/storage replacement/recovery-epoch advance permanently forfeits first-release genesis eligibility; D4X may attest only a closed `Uninitialized`/`EverExisted` disposition and cannot reissue genesis. It may not scan installed machine partitions or issue installed-base eligibility. The D4-capable writer set is deployed disabled; genesis completes before its first production annotation-write credential is issued.

### 3. SHR-011D4B - writer and activation integration (P0, 8 points, existing story)

Repin D4W/D4X. Every eligible upgraded append re-attests the provider fact and commits `ProvenNeverExisted -> EverExisted` atomically with provider guard, machine guard, and machine evidence. Activation accepts only the new fixed capability and exact deployment authority. The invalidated four-seek descriptor remains historical proof input and is rejected for production activation. Mixed-version/legacy credentials remain blocked.

### 4. SHR-011D4A - renewed proof/repin (P0, 8 points, existing story)

After exact D4W/D4X publications and an exact D4B implementation candidate, run fresh LiteDB and live-Mongo proof for genesis, first-write/activation races in both winner orders, concurrent first writers, rollback, cancellation, commit ambiguity, restart, mixed-writer exclusion, restore/DR, credential rotation, disclosure, resource ceilings, and provider parity. Proof evidence is never deployment authority.

### 5. SHR-011D4Y - installed-base bootstrap authority (P1, 8 points, blocked)

Separate discovery/authority story. It is not in the first delivery batch. It requires Bruker SME ownership of the complete provider-to-machine partition catalog, stable snapshot/quiescence, historical retention/provenance, signing keys, credential revocation, monotonic epochs, backup/restore, and operator disposition. A zero-result scan alone can never establish `ProvenNeverExisted`.

## Dependency order

`four-role topology selection -> D4W publication -> D4X publication -> exact D4B candidate -> renewed D4A proof/repin -> D4B acceptance/publication/deployment -> credential cutover/genesis -> deployment authority -> post-deployment activation proof -> D4V/D4C/downstream repins`.

D4Y is parallel discovery only after Product names the required Bruker SME owners; it cannot block or weaken the new-deployment-only lane and cannot authorize installed-base activation until separately published.

## Non-goals

- installed-deployment activation, backfill, inventory scan, migration, dual read, or data repair in the first release;
- a full provider shadow/projection or copied annotation evidence;
- caller-selected collection, index, filter, sort, limit, partition, target, or partition roster;
- moving or repartitioning existing FDRS evidence;
- treating writer exclusion, a current zero-result scan, operator assertion, proof evidence, or test fixtures as genesis/deployment authority;
- clearing `EverExisted`, reconstructing `ProvenNeverExisted`, or restoring virgin eligibility from database state alone.

## Blockers and SME decisions

The new-deployment-only lane needs named Security/Operations ownership for genesis/deployment signing credentials, writer-set inventory, credential rotation, continuity/recovery epochs, expiry, and DR re-attestation before D4X can become implementation-ready.

D4Y additionally needs named Storage/Data-Governance SMEs to answer: authoritative partition catalog; concurrent partition creation; whether evidence may be deleted, purged, imported, or historically lost; stable snapshot semantics; and the product disposition for an installed provider that cannot prove never-existed. Until those owners and authorities exist, installed deployments remain permanently fail-closed under this release.

## Batch and capacity guidance

Start one contract batch only: Product + Domain + UX/Security + Architecture on D4W/D4X authority, with no Feature Engineering. After unanimous publication, use one Feature Engineer for the shared Common.Reports integration and one Reviewer Integration; keep a second Feature Engineer idle unless Architecture proves collision-free ownership. D4A proof uses the same implementation candidate and provider fixtures, so it follows rather than runs concurrently with D4B mutation work.
