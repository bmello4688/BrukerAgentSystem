# D4A/D4B multi-partition authority successor

## Decision

**INVALIDATED by fresh LiteDB and live-Mongo proof on 2026-12-18.** The published provider-only sealed admission capability cannot observe authoritative evidence retained in machine partitions after either legacy or upgraded writes. It observes the evidence only when a provider-partition shadow is added, but this authority explicitly rejects that shadow. See [`renewed-storage-topology-proof-invalidation-2026-12-18.md`](renewed-storage-topology-proof-invalidation-2026-12-18.md). The selected topology is no longer eligible for renewed D4A proof or final D4B implementation; Product, Domain, UX/Security, and Architecture must select an exact reviewed successor.

Architecture selected a reviewed authority successor. D4B cannot implement the published atomicity and fencing rules through Common.DataService's current one-partition transaction boundary. The successor authorizes a separately reviewed additive bounded multi-partition predecessor: SHR-011D4T freezes the contract and SHR-011D4U implements/publishes it. D4A then renews its storage/topology proof and dependency pin before D4B resumes.

## Evidence

- Published Common.DataService baseline `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` has one `StoragePartitionKey` on `StorageTransactionRequest<T>` and no per-operation partition parameter on `IStorageTransaction`.
- LiteDB and MongoDB both scope physical IDs, queries, mutations, and one guard version to that request partition.
- Existing FDRS target, annotation record, and append-receipt state is stored under the target `MachineId` partition.
- D4A's boundary, provider state, four slots, and target-fence control plane is provider-scoped. Every D4 mutation must re-attest that control plane and atomically commit the machine FDRS bundle.
- D4 activation must serialize against ordinary generic annotation append. A provider-only activation transaction cannot prove virgin state in every machine partition; a machine-only append cannot CAS the provider fence. Exact `f705e9fa55c676f6394ad7adf23ae74e9c7c57bd` was rejected because its generic global probe was reusable as an existence oracle and because a legacy machine-only writer could bypass the provider guard.
- D4B codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` is provider-neutral and remains valid. The uncommitted provider prototype demonstrated the contradiction and is not a review candidate.

## Selected topology

1. **Provider partition:** boundary marker, provider state, four slots, target fence, head/control evidence, and later provider-local checkpoint mirror/manifest evidence where the renewed D4A contract assigns it.
2. **Machine partition:** existing target evidence, canonical FDRS annotation record, append receipt, and other existing machine-scoped FDRS state.
3. **One declared two-partition transaction:** re-attests both guards and all required rows, performs bounded reads, and commits the control-plane plus FDRS bundle together.
4. **Generic append serialization:** after the predecessor publishes, D4-capable generic `event-annotation-added` append declares provider+machine partitions, advances the provider guard even when no D4 marker exists, and commits the existing machine bundle atomically.
5. **Activation admission:** activation declares only the provider partition and invokes the product-neutral sealed registered-admission operation with Common.Reports-owned descriptor `FdrsAnnotationActivationAdmissionCapabilityV1`. Runtime callers cannot supply query/routing selectors. The immutable descriptor performs exactly four ordered transaction-snapshot `Limit=1` seeks without early exit over records, receipts, heads, and manifests and returns only their one-bit OR. Its descriptor/capability, scope/deployment/guard, opaque admission context, operation/attempt, and observation bindings participate in commit and ambiguous resolution.
6. **D3:** remains the separate exact terminalization transaction already defined by D4A/D4B; the multi-partition predecessor does not merge D3 into the D4 mutation.

## Proof capability and mixed-version writer exclusion authority

The provider guard serializes only upgraded writers. The proof sequence therefore separates a published capability fingerprint from the later activation-valid deployment authority. D4T freezes the sealed registration contract; Common.Reports owns the immutable D4 descriptor; renewed D4A publishes `AnnotationWriterCapabilityProofEvidenceV1` over the exact descriptor/capability fingerprint and D4U predecessor. That proof evidence is structurally incapable of authorizing activation. Only the later externally issued `AnnotationWriterExclusionAuthorityV1`, verified by accepted/published D4B, can authorize product activation or annotation writes. D4T/D4U do not infer or issue either artifact.

1. D4A capability proof binds contract version, descriptor self-fingerprint, registered capability fingerprint, exact D4U commit/package fingerprints, provider-scope/deployment fixture fingerprints, proof-run identity, issued UTC, and self-fingerprint. Its discriminator, parser, signature purpose, and credential are distinct from deployment authority. Production activation and writer paths must reject it before any admission read or mutation. Synthetic, placeholder, test, expired, or proof-only evidence can never be promoted or interpreted as deployment authority.
2. Renewed D4A executes fresh LiteDB/live-Mongo storage/topology and mixed-writer-capability proof against that exact fingerprint. The proof establishes that an implementation conforming to the capability participates in the provider guard and that a nonconforming machine-only writer does not; it does not claim an actual final D4B deployment, revoke a production credential, or permit activation.
3. After exact D4B review, acceptance, publication, fetch verification, and controlled deployment, a deployment owner may issue `AnnotationWriterExclusionAuthorityV1` only after quiescing every annotation writer for the exact provider scope/storage deployment, rotating and revoking the prior storage-write credential generation, deploying only the exact accepted D4U/D4B-capable writer set, and proving legacy machine-only binaries cannot reconnect or retain a valid write credential.
4. The signed deployment authority binds contract version, authority ID, `ProviderScopeFingerprint`, `StorageDeploymentFingerprint`, the previously published registered capability fingerprint, exact accepted D4U and final D4B commit fingerprints, approved deployed writer-set root, monotonic deployment/continuity epochs, storage credential generation, exclusive-from UTC, issued/expiry UTC, previous-authority fingerprint (or a reviewed genesis sentinel), recovery epoch, authentication binding, and self-fingerprint. A provider-partition mirror stores the independently verified authority fingerprint and monotonic fields; it is a separately versioned record and does not alter published D4 DTO bytes.
5. Production activation supplies the verified deployment-authority fingerprint as the sealed operation's opaque admission-context fingerprint. Missing, proof-only, synthetic, expired, future, stale-owner, wrong-scope/deployment/capability/commit/writer-set/credential, broken-chain, rollback, lost, or unverifiable authority returns closed readiness with zero admission invocation and zero mutation. If any legacy credential or machine-only writer can still operate, authority issuance/verification and activation fail closed.
6. Every upgraded process revalidates the deployment authority and credential generation on startup/restart before annotation writes. Authority loss or expiry blocks new annotation writes; it never re-enables a legacy path. Replacement authority must advance the chain/epochs and preserve or strengthen the reviewed capability and writer set.
7. Backup/restore or disaster recovery must re-attest the external deployment authority, provider mirror, continuity/recovery epochs, credential generation, capability/D4U/D4B pins, and writer set before readiness. A restored stale authority/mirror or a credential rollback blocks activation/writes without repair mutation.
8. Exact post-D4B process-level LiteDB/live-Mongo activation cases cover legacy-writer-before-cutover, legacy writer retaining a credential, old writer racing activation, upgraded append/activation in both winner orders, process restart, stale owner, authority loss/expiry, authority rollback, credential rollback/rotation, and disaster-recovery restore. Activation succeeds only after old credentials are demonstrably rejected and every deployed eligible writer participates in the provider guard.

## Rejected alternatives

- Repartitioning or migrating existing FDRS data: rejected because it changes published FDRS behavior and requires migration/dual-read/cutover authority that D4 forbids.
- Provider-partition shadow/projection: rejected because it cannot re-attest authoritative machine evidence at the same commit point.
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

1. D4T exact contract and feasibility Structural GO/publication.
2. Common.Reports publishes the immutable D4 admission descriptor/capability fingerprint; D4U implements the product-neutral sealed mechanism, parity, failure-injection proof, Reviewer Integration GO, publication, and fetch verification.
3. D4A successor repins the exact D4U SHA and capability fingerprint, freezes proof-evidence bytes and activation-admission binding, recalculates transaction/query/row/byte/memory/deadline bounds, and reruns fresh LiteDB/live-Mongo storage/topology and mixed-writer-capability proof. Prior storage-topology proof is not reusable; no deployment authority is issued or accepted.
4. D4B repins the renewed D4A proof/capability, implements final deployment-authority verification plus upgraded generic append serialization, and resumes provider work from `9c61836`; the current provider prototype is discarded or rewritten, never grandfathered. D4B then requires normal exact-SHA review, acceptance, publication, and fetch verification.
5. Only after the accepted D4B writer set is actually deployed may the controlled owner issue and mirror `AnnotationWriterExclusionAuthorityV1` bound to the exact final D4B/D4U commits and capability fingerprint. Separate post-D4B LiteDB/live-Mongo activation proof must verify the final authority and credential cutover. A proof, placeholder, or synthetic authority never authorizes activation.
6. D4C/D4V/downstream product pins are reviewed after the applicable predecessor publications. Product activation remains NO-GO until the final deployment authority and all independent activation gates pass.
