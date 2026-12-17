# D4A/D4B multi-partition authority successor

## Decision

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
5. **Activation admission:** activation declares only the provider partition and uses the sole purpose-bound `FdrsAnnotationActivationAdmissionV1` operation. The operation has no query or routing inputs, is callable once as the first domain read, evaluates the fixed virgin-blocking predicate through the fixed provider-internal index, and returns only one existence bit. Its scope/deployment/guard/writer-authority/operation/attempt/observation binding participates in commit and ambiguous resolution.
6. **D3:** remains the separate exact terminalization transaction already defined by D4A/D4B; the multi-partition predecessor does not merge D3 into the D4 mutation.

## Mixed-version writer exclusion authority

The provider guard serializes only upgraded writers. Renewed D4A therefore owns a separate product-neutral `AnnotationWriterExclusionAuthorityV1` contract, and D4B enforces it before activation and every annotation write. D4T/D4U do not infer or issue this authority.

1. A controlled deployment owner may issue the authority only after quiescing every annotation writer for the exact provider scope/storage deployment, rotating and revoking the prior storage-write credential generation, deploying only the exact reviewed D4U/D4B-capable writer set, and proving legacy machine-only binaries cannot reconnect or retain a valid write credential.
2. The signed authority binds contract version, authority ID, `ProviderScopeFingerprint`, `StorageDeploymentFingerprint`, exact D4U and D4B commit fingerprints, approved writer-set root, monotonic deployment/continuity epochs, storage credential generation, exclusive-from UTC, issued/expiry UTC, previous-authority fingerprint (or a reviewed genesis sentinel), recovery epoch, authentication binding, and self-fingerprint. A provider-partition mirror stores the independently verified authority fingerprint and monotonic fields; it is a new separately versioned record and does not alter published D4 DTO bytes.
3. Activation binds the verified authority fingerprint into `FdrsAnnotationActivationAdmissionV1`. Missing, expired, future, stale-owner, wrong-scope/deployment/commit/writer-set/credential, broken-chain, rollback, lost-authority, or unverifiable authority returns closed readiness with zero admission probe and zero mutation. If any legacy credential or machine-only writer can still operate, authority issuance/verification and activation fail closed.
4. Every upgraded process revalidates the authority and credential generation on startup/restart before annotation writes. Authority loss or expiry blocks new annotation writes; it never re-enables a legacy path. Replacement authority must advance the chain/epochs and preserve or strengthen the reviewed writer set.
5. Backup/restore or disaster recovery must re-attest the external authority, provider mirror, continuity/recovery epochs, credential generation, D4U/D4B pins, and writer set before readiness. A restored stale authority/mirror or a credential rollback blocks activation/writes without repair mutation.
6. Exact process-level LiteDB/live-Mongo cases cover legacy-writer-before-cutover, legacy writer retaining a credential, old writer racing activation, upgraded append/activation in both winner orders, process restart, stale owner, authority loss/expiry, authority rollback, credential rollback/rotation, and disaster-recovery restore. Activation succeeds only after old credentials are demonstrably rejected and all eligible writers participate in the provider guard.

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
2. D4U implementation, parity, failure-injection proof, Reviewer Integration GO, publication, and fetch verification.
3. D4A successor repins the exact D4U SHA, freezes the writer-exclusion authority/mirror bytes and activation-admission binding, recalculates transaction/query/row/byte/memory/deadline bounds, and reruns fresh LiteDB/live-Mongo proof including mixed-version process cases. Prior storage-topology proof is not reusable.
4. D4B repins the renewed authority, implements authority verification plus upgraded generic append serialization, and resumes provider work from `9c61836`; the current provider prototype is discarded or rewritten, never grandfathered.
5. D4C/D4V/downstream product pins are reviewed after the applicable predecessor publications. Product activation remains NO-GO.
