# D4A/D4B multi-partition authority successor

## Decision

Architecture selected a reviewed authority successor. D4B cannot implement the published atomicity and fencing rules through Common.DataService's current one-partition transaction boundary. The successor authorizes a separately reviewed additive bounded multi-partition predecessor: SHR-011D4T freezes the contract and SHR-011D4U implements/publishes it. D4A then renews its storage/topology proof and dependency pin before D4B resumes.

## Evidence

- Published Common.DataService baseline `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` has one `StoragePartitionKey` on `StorageTransactionRequest<T>` and no per-operation partition parameter on `IStorageTransaction`.
- LiteDB and MongoDB both scope physical IDs, queries, mutations, and one guard version to that request partition.
- Existing FDRS target, annotation record, and append-receipt state is stored under the target `MachineId` partition.
- D4A's boundary, provider state, four slots, and target-fence control plane is provider-scoped. Every D4 mutation must re-attest that control plane and atomically commit the machine FDRS bundle.
- D4 activation must serialize against ordinary generic annotation append. A provider-only activation transaction cannot prove virgin state in every machine partition; a machine-only append cannot CAS the provider fence.
- D4B codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` is provider-neutral and remains valid. The uncommitted provider prototype demonstrated the contradiction and is not a review candidate.

## Selected topology

1. **Provider partition:** boundary marker, provider state, four slots, target fence, head/control evidence, and later provider-local checkpoint mirror/manifest evidence where the renewed D4A contract assigns it.
2. **Machine partition:** existing target evidence, canonical FDRS annotation record, append receipt, and other existing machine-scoped FDRS state.
3. **One declared two-partition transaction:** re-attests both guards and all required rows, performs bounded reads, and commits the control-plane plus FDRS bundle together.
4. **Generic append serialization:** after the predecessor publishes, generic `event-annotation-added` append declares provider+machine partitions, advances the provider guard even when no D4 marker exists, and commits the existing machine bundle atomically.
5. **Activation serialization:** activation uses the same provider guard plus a bounded indexed cross-partition virgin probe. Append-first forces activation retry and virgin failure; activation-first forces append retry and boundary-required rejection. Both cannot commit.
6. **D3:** remains the separate exact terminalization transaction already defined by D4A/D4B; the multi-partition predecessor does not merge D3 into the D4 mutation.

## Rejected alternatives

- Repartitioning or migrating existing FDRS data: rejected because it changes published FDRS behavior and requires migration/dual-read/cutover authority that D4 forbids.
- Provider-partition shadow/projection: rejected because it cannot re-attest authoritative machine evidence at the same commit point.
- Two transactions with a reservation or repair step: rejected because crash/race windows cannot prove slot/fence and FDRS bundle share one atomic outcome.
- Direct Common.DataService edits under current D4A/D4B: rejected because the published stories require byte-identical Common.DataService source/API and explicitly make such changes a non-goal.

## Preserved authority

- Permanent chain maximum `511`; candidate `512` remains rejected.
- Published CBE/DTO/key/root bytes and D4B codec checkpoint remain valid unless renewed exact review finds a byte-level dependency on the storage topology.
- Existing FDRS physical IDs and documents remain in machine partitions and require no migration.
- D4P remains inactive. D4V's named external authority and signed posture-B activation authority remain separate blockers.

## Renewal gates

1. D4T exact contract and feasibility Structural GO/publication.
2. D4U implementation, parity, failure-injection proof, Reviewer Integration GO, publication, and fetch verification.
3. D4A successor repins the exact D4U SHA, recalculates transaction/query/row/byte/memory/deadline bounds, and reruns fresh LiteDB/live-Mongo proof. Prior storage-topology proof is not reusable.
4. D4B repins the renewed authority and resumes provider work from `9c61836`; the current provider prototype is discarded or rewritten, never grandfathered.
5. D4C/D4V/downstream product pins are reviewed after the applicable predecessor publications. Product activation remains NO-GO.
