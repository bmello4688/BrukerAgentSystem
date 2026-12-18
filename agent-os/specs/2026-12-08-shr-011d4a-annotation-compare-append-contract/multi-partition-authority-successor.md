# D4A/D4B multi-partition authority successor

## Decision

**Prior topology INVALIDATED; Product successor selected; four-role exact-SHA review required.** The published provider-only four-seek capability cannot observe authoritative machine-partition evidence. See [`renewed-storage-topology-proof-invalidation-2026-12-18.md`](renewed-storage-topology-proof-invalidation-2026-12-18.md). Product selects the bounded monotonic fact lane in [`successor-topology-product-selection-2026-12-18.md`](successor-topology-product-selection-2026-12-18.md): one provider-local non-disclosing evidence-presence fact, new/empty deployments only for the first release, and installed deployments fail-closed. This selection authorizes no Development until Product, Domain, UX/Security, and Architecture accept and publish the exact successor authority.

Published SHR-011D4T/D4U provide the bounded multi-partition transaction mechanism, but the invalidated admission topology cannot authorize D4A proof or final D4B work. The selected successor order is exact and acyclic: publish D4W and D4X, produce one exact non-deployment-authorizing D4B implementation candidate that maintains the monotonic fact, then run renewed D4A proof bound to that candidate's exact commit, artifacts, and capability identity. Only after proof acceptance may D4B proceed to final acceptance/publication/deployment and later deployment authority.

## Evidence

- Published Common.DataService baseline `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` has one `StoragePartitionKey` on `StorageTransactionRequest<T>` and no per-operation partition parameter on `IStorageTransaction`.
- LiteDB and MongoDB both scope physical IDs, queries, mutations, and one guard version to that request partition.
- Existing FDRS target, annotation record, and append-receipt state is stored under the target `MachineId` partition.
- D4A's boundary, provider state, four slots, and target-fence control plane is provider-scoped. Every D4 mutation must re-attest that control plane and atomically commit the machine FDRS bundle.
- D4 activation must serialize against ordinary generic annotation append. A provider-only activation transaction cannot prove virgin state in every machine partition; a machine-only append cannot CAS the provider fence. Exact `f705e9fa55c676f6394ad7adf23ae74e9c7c57bd` was rejected because its generic global probe was reusable as an existence oracle and because a legacy machine-only writer could bypass the provider guard.
- D4B codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` is provider-neutral and remains valid. The uncommitted provider prototype demonstrated the contradiction and is not a review candidate.

## Invalidated topology

1. **Provider partition:** boundary marker, provider state, four slots, target fence, head/control evidence, and later provider-local checkpoint mirror/manifest evidence where the renewed D4A contract assigns it.
2. **Machine partition:** existing target evidence, canonical FDRS annotation record, append receipt, and other existing machine-scoped FDRS state.
3. **One declared two-partition transaction:** re-attests both guards and all required rows, performs bounded reads, and commits the control-plane plus FDRS bundle together.
4. **Generic append serialization:** after the predecessor publishes, D4-capable generic `event-annotation-added` append declares provider+machine partitions, advances the provider guard even when no D4 marker exists, and commits the existing machine bundle atomically.
5. **Activation admission:** activation declares only the provider partition and invokes the product-neutral sealed registered-admission operation with Common.Reports-owned descriptor `FdrsAnnotationActivationAdmissionCapabilityV1`. Runtime callers cannot supply query/routing selectors. The immutable descriptor performs exactly four ordered transaction-snapshot `Limit=1` seeks without early exit over records, receipts, heads, and manifests and returns only their one-bit OR. Its descriptor/capability, scope/deployment/guard, opaque admission context, operation/attempt, and observation bindings participate in commit and ambiguous resolution.
6. **D3:** remains the separate exact terminalization transaction already defined by D4A/D4B; the multi-partition predecessor does not merge D3 into the D4 mutation.

## Proposed successor topology

1. Machine partitions remain the sole content/history authority. No record, receipt, head, manifest, physical ID, or canonical byte moves or gains a provider copy.
2. One fixed provider-local monotonic fact summarizes only whether committed annotation evidence has ever existed in the exact provider scope. It has semantic states `Uninitialized`, `ProvenNeverExisted`, and `EverExisted`; runtime may only perform `ProvenNeverExisted -> EverExisted` or idempotent `EverExisted -> EverExisted`.
3. Every upgraded evidence-producing append commits the provider fact, provider guard, machine guard, and machine evidence in one published D4U provider+machine transaction. A legacy machine-only writer remains excluded by credential/writer-set authority; the fact does not make legacy writers safe.
4. Activation uses a new immutable selector-free provider point-read capability and receives only readiness/one existence bit. The invalidated four-seek capability is rejected for production activation. No runtime selector, cross-partition scan, partition roster, count, identity, or timing discriminator is exposed.
5. First-release `ProvenNeverExisted` is create-once at authenticated new/empty deployment genesis before any annotation-write credential. Existing/imported/restored deployments are ineligible and remain closed. Installed-base bootstrap is a separate D4Y authority story, not inferred work.
6. In the first release, any restore, import, disaster recovery, storage replacement, or recovery-epoch advance permanently forfeits `ProvenNeverExisted` and activation eligibility for that storage-deployment instance. External continuity/recovery authority may attest only the closed `Uninitialized` or `EverExisted` disposition and may never recreate, reissue, or re-attest genesis eligibility. A future restored-virgin path is exclusively a separately reviewed D4Y concern.

## Proof capability and mixed-version writer exclusion authority

The provider guard serializes only upgraded writers. The proof sequence therefore separates an exact non-deployment-authorizing D4B candidate and proof capability from the later activation-valid deployment authority. D4W/D4X freeze the new monotonic-fact and genesis/continuity contracts; Common.Reports owns the immutable point-read descriptor; the exact D4B candidate owns the atomic fact-maintaining writer integration. Renewed D4A publishes `AnnotationWriterCapabilityProofEvidenceV1` over the exact D4W/D4X descriptor/capability fingerprints, D4U predecessor, and D4B candidate commit/artifact/capability identity. That proof evidence is structurally incapable of authorizing activation. Only the later externally issued `AnnotationWriterExclusionAuthorityV1`, verified by accepted/published D4B, can authorize product activation or annotation writes. D4T/D4U do not infer or issue either artifact.

1. D4A capability proof binds contract version, descriptor self-fingerprint, registered capability fingerprint, exact D4W/D4X/D4U commits and package fingerprints, exact D4B candidate commit plus artifact/package/capability fingerprints, provider-scope/deployment fixture fingerprints, proof-run identity, issued UTC, and self-fingerprint. Its discriminator, parser, signature purpose, and credential are distinct from deployment authority. Production activation and writer paths must reject it before any admission read or mutation. Synthetic, placeholder, test, expired, or proof-only evidence can never be promoted or interpreted as deployment authority.
2. Renewed D4A executes fresh LiteDB/live-Mongo genesis, storage/topology, first-write, restore, and mixed-writer-capability proof against that exact candidate-bound identity. The proof establishes that the exact candidate maintains the provider fact and participates in the provider guard while a nonconforming machine-only writer does not; it does not claim an actual final D4B deployment, revoke a production credential, or permit activation.
3. After exact D4B review, acceptance, publication, fetch verification, and controlled deployment, a deployment owner may issue `AnnotationWriterExclusionAuthorityV1` only after quiescing every annotation writer for the exact provider scope/storage deployment, rotating and revoking the prior storage-write credential generation, deploying only the exact accepted D4U/D4B-capable writer set, and proving legacy machine-only binaries cannot reconnect or retain a valid write credential.
4. The signed deployment authority binds contract version, authority ID, `ProviderScopeFingerprint`, `StorageDeploymentFingerprint`, the previously published registered capability fingerprint, exact accepted D4U and final D4B commit fingerprints, approved deployed writer-set root, monotonic deployment/continuity epochs, storage credential generation, exclusive-from UTC, issued/expiry UTC, previous-authority fingerprint (or a reviewed genesis sentinel), recovery epoch, authentication binding, and self-fingerprint. A provider-partition mirror stores the independently verified authority fingerprint and monotonic fields; it is a separately versioned record and does not alter published D4 DTO bytes.
5. Production activation supplies the verified deployment-authority fingerprint as the sealed operation's opaque admission-context fingerprint. Missing, proof-only, synthetic, expired, future, stale-owner, wrong-scope/deployment/capability/commit/writer-set/credential, broken-chain, rollback, lost, or unverifiable authority returns closed readiness with zero admission invocation and zero mutation. If any legacy credential or machine-only writer can still operate, authority issuance/verification and activation fail closed.
6. Every upgraded process revalidates the deployment authority and credential generation on startup/restart before annotation writes. Authority loss or expiry blocks new annotation writes; it never re-enables a legacy path. Replacement authority must advance the chain/epochs and preserve or strengthen the reviewed capability and writer set.
7. Backup/restore or disaster recovery must re-attest the external deployment authority, provider mirror, continuity/recovery epochs, credential generation, capability/D4U/D4B pins, and writer set only to establish a closed `Uninitialized` or `EverExisted` disposition. It cannot restore first-release virgin eligibility. A restored stale authority/mirror, old genesis-authority replay, restored deployment-ID substitution, recovery-epoch advance, or credential rollback blocks activation/writes without repair mutation.
8. Exact post-D4B process-level LiteDB/live-Mongo activation cases cover legacy-writer-before-cutover, legacy writer retaining a credential, old writer racing activation, upgraded append/activation in both winner orders, process restart, stale owner, authority loss/expiry, authority rollback, credential rollback/rotation, and disaster-recovery restore. Activation succeeds only after old credentials are demonstrably rejected and every deployed eligible writer participates in the provider guard.

## Rejected alternatives

- Repartitioning or migrating existing FDRS data: rejected because it changes published FDRS behavior and requires migration/dual-read/cutover authority that D4 forbids.
- Provider-partition shadow/projection: rejected because it cannot re-attest authoritative machine evidence at the same commit point.
- Installed-base zero-result bootstrap in the first release: rejected because current absence cannot prove evidence never existed when retention, purge, import, loss, inventory omission, or rollback is possible.
- Two transactions with a reservation or repair step: rejected because crash/race windows cannot prove slot/fence and FDRS bundle share one atomic outcome.
- A generic cross-partition existence API: rejected because variable selectors create a repeatable disclosure oracle and make declared-partition routing ambiguous.
- Compatibility-by-convention for legacy writers: rejected because an old machine-only writer does not observe the provider guard. Exclusion requires externally enforced quiescence plus credential generation revocation and exact writer-set authority.
- Direct Common.DataService edits under current D4A/D4B: rejected because the published stories require byte-identical Common.DataService source/API and explicitly make such changes a non-goal.

## Preserved authority

- Permanent chain maximum `511`; candidate `512` remains rejected.
- Published CBE/DTO/key/root bytes and D4B codec checkpoint remain valid unless renewed exact review finds a byte-level dependency on the storage topology.
- Existing FDRS physical IDs and documents remain in machine partitions and require no migration.
- D4P remains inactive. D4V's named external authority, signed posture-B activation authority, and the new writer-exclusion authority are separate blockers with distinct fingerprints and responsibilities; none may be inferred from another.

## Renewal gates

1. Four-role exact-SHA acceptance/publication of the product topology and irreversible ever-existed semantic.
2. D4W publishes the additive monotonic-fact contract, key/state machine, sealed point-read capability, canonical vectors, and result/resource rules without changing published bytes.
3. D4X publishes the new/empty-deployment genesis and continuity authority. Installed-base backfill remains outside this lane.
4. D4B repins D4W/D4X and produces an exact implementation candidate that atomically maintains the fact with every eligible append and rejects the invalidated capability for activation.
5. D4A repins the exact D4W/D4X/D4B candidates, recalculates bounds, and runs fresh LiteDB/live-Mongo genesis/topology/race/rollback/restart/restore/mixed-writer proof. No deployment authority is issued or accepted from proof evidence.
6. After D4B review, publication, controlled deployment, credential rotation, and new-deployment genesis, the controlled owner may issue the final activation-valid deployment/writer-exclusion authority. Separate post-deployment proof is mandatory.
7. D4V/D4C/downstream product pins follow applicable predecessor publications. D4Y installed-base authority remains separately blocked and cannot weaken the new-deployment lane.
