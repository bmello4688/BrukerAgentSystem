# SHR-011D4T immutable contract authority v1

## Authority and scope

This document freezes the additive contract that SHR-011D4U must implement against Common.DataService baseline `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`. It changes no application or provider bytes. Existing `ITransactionalDocumentStore`, `StorageTransactionRequest<T>`, `IStorageTransaction`, `StorageCommit<T>`, physical IDs, stored documents, and single-partition behavior remain byte- and behavior-compatible.

The machine-readable numeric and descriptor authority is [contract-authority-v1.json](contract-authority-v1.json). The semantic matrix is [conformance-matrix-v1.txt](conformance-matrix-v1.txt). Any conflict is fail closed; the JSON owns numbers and descriptor values, while this document owns API and behavior.

## Additive public surface

The names below are normative. `V1` types are additive and cannot replace or reinterpret existing types.

```csharp
public sealed record StoragePartitionDeclarationV1(
    StoragePartitionKey Partition,
    long? ExpectedVersion);

public sealed record StoragePartitionSnapshotV1(
    StoragePartitionKey Partition,
    long StartVersion);

public sealed record StoragePartitionCommitVersionV1(
    StoragePartitionKey Partition,
    long CommittedVersion);

public sealed record StorageMultiPartitionAmbiguousContextV1(
    string LogicalOperationId,
    int AttemptOrdinal,
    string TransactionPurposeId,
    byte[] RequestFingerprint,
    IReadOnlyList<StoragePartitionSnapshotV1> StartVersions,
    byte[]? RegisteredCapabilityFingerprint,
    byte[]? ProviderScopeFingerprint,
    byte[]? StorageDeploymentFingerprint,
    byte[]? AdmissionContextFingerprint,
    byte[]? ObservationFingerprint);

public sealed record StorageMultiPartitionTransactionRequestV1<T>(
    IReadOnlyList<StoragePartitionDeclarationV1> Partitions,
    string CorrelationId,
    string LogicalOperationId,
    string TransactionPurposeId,
    Func<IMultiPartitionStorageTransactionV1, CancellationToken, ValueTask<T>> ExecuteAsync,
    Func<StorageMultiPartitionAmbiguousContextV1, CancellationToken,
        ValueTask<AmbiguousCommitResolution<T>>>? ResolveAmbiguousCommitAsync = null,
    int MaximumAttempts = 3);

public sealed record StorageMultiPartitionCommitV1<T>(
    T Value,
    IReadOnlyList<StoragePartitionCommitVersionV1> PartitionVersions,
    byte[] RequestFingerprint,
    byte[]? RegisteredCapabilityFingerprint,
    byte[]? ObservationFingerprint);

public interface IMultiPartitionStorageTransactionV1
{
    IReadOnlyList<StoragePartitionSnapshotV1> Partitions { get; }
    ValueTask<StorageDocument?> GetAsync(StoragePartitionKey partition, string collection,
        string id, CancellationToken cancellationToken = default);
    ValueTask<IReadOnlyList<StorageDocument>> QueryAsync(StoragePartitionKey partition,
        string collection, StorageQuery query, CancellationToken cancellationToken = default);
    ValueTask InsertAsync(StoragePartitionKey partition, string collection,
        StorageDocument document, CancellationToken cancellationToken = default);
    ValueTask<bool> ReplaceAsync(StoragePartitionKey partition, string collection,
        StorageDocument document, long expectedVersion,
        CancellationToken cancellationToken = default);
    ValueTask<bool> DeleteAsync(StoragePartitionKey partition, string collection,
        string id, long? expectedVersion = null,
        CancellationToken cancellationToken = default);
    ValueTask<SealedAdmissionObservationV1> ExecuteSealedAdmissionCapabilityV1Async(
        SealedAdmissionInvocationV1 invocation,
        CancellationToken cancellationToken = default);
}

public interface ITransactionalDocumentStoreV1 : ITransactionalDocumentStore
{
    ValueTask<StorageResult<IReadOnlyList<RegisteredSealedAdmissionCapabilityV1>>>
        EnsureSealedAdmissionCapabilitiesV1Async(
            IReadOnlyList<SealedAdmissionCapabilityDescriptorV1> descriptors,
            CancellationToken cancellationToken = default);
    ValueTask<StorageResult<StorageMultiPartitionCommitV1<T>>>
        ExecuteMultiPartitionV1Async<T>(
            StorageMultiPartitionTransactionRequestV1<T> request,
            CancellationToken cancellationToken = default);
}
```

The additive interface may instead be exposed by a capability interface implemented by the same store; the type names and behavior remain exact. Existing callers neither reference nor observe it.

### Sealed-capability DTOs

```csharp
public enum SealedAdmissionProjectionV1 { PhysicalIdOnly = 1 }
public enum SealedAdmissionReductionV1 { AnyMatch = 1 }
public enum SealedAdmissionSortV1 { PhysicalIdAscending = 1 }

public sealed record SealedAdmissionPredicateV1(
    string Field, StorageComparison Comparison, StorageScalar Value);

public sealed record SealedAdmissionSeekV1(
    int Ordinal, string Collection, string Index,
    SealedAdmissionPredicateV1? Predicate, SealedAdmissionSortV1 Sort,
    int Limit, SealedAdmissionProjectionV1 Projection);

public sealed record SealedAdmissionResourceBoundsV1(
    int MaximumQueries, int MaximumProjectedRows,
    long MaximumProjectedPayloadBytes, long MaximumWorkingMemoryBytes,
    int MaximumOperationMilliseconds);

public sealed record SealedAdmissionCapabilityDescriptorV1(
    int ContractVersion, string CapabilityId, string PurposeId,
    string DeclarationRule, IReadOnlyList<SealedAdmissionSeekV1> Seeks,
    bool NoEarlyExit, SealedAdmissionReductionV1 Reduction,
    SealedAdmissionResourceBoundsV1 Bounds, byte[] SelfFingerprint);

public sealed record RegisteredSealedAdmissionCapabilityV1(
    string CapabilityId, string PurposeId, byte[] DescriptorFingerprint,
    byte[] RegisteredCapabilityFingerprint);

public sealed record SealedAdmissionInvocationV1(
    int ContractVersion, string CapabilityId, string PurposeId,
    byte[] RegisteredCapabilityFingerprint,
    byte[] ProviderScopeFingerprint,
    byte[] StorageDeploymentFingerprint,
    long ExpectedProviderGuardVersion,
    byte[] AdmissionContextFingerprint,
    string LogicalOperationId,
    int AttemptOrdinal);

public sealed record SealedAdmissionObservationV1(
    bool ExistingEvidence, byte[] ObservationFingerprint);
```

All fingerprint fields are exactly 32 raw SHA-256 bytes. They are never rendered text in provider documents or API DTOs.

## Partition and guard rules

1. A request declares exactly one or two distinct nonempty partition keys. Input must already be strictly ascending under `.NET StringComparer.Ordinal`; providers do not reorder it. Duplicate, reversed, empty, wildcard, or third partition input is rejected before provider document I/O.
2. Every operation names a declared partition. No declaration may be added after execution starts. The sealed capability is the only exception to partition-local reads and is legal only for a one-partition request whose declaration is the provider partition.
3. The provider reads guards in canonical declaration order, then validates every non-null expected version. On successful commit it CAS-advances every declared guard exactly once, in the same canonical order, even when one partition is a serialization fence. The returned committed versions are in that order.
4. Missing guard means version `0` only when the existing provider's valid genesis rule permits creation. Negative, future-schema, corrupt, or `Int64.MaxValue` guards fail closed. A guard version is never repaired by this API.
5. LiteDB and MongoDB execute all declared reads, writes, guard CAS operations, and the sealed observation in one provider-native transaction. No partial document or guard visibility is permitted.

## Request, retry, cancellation, and ambiguity identity

`LogicalOperationId` and `TransactionPurposeId` are nonempty printable ASCII, 1..128 bytes, without leading/trailing whitespace. Attempts are clamped to `1..3`. The provider computes `RequestFingerprint` as SHA-256 over this exact UTF-8 line preimage, with a final LF and no CR:

```text
storage-multi-partition-request-v1
<LogicalOperationId>
<TransactionPurposeId>
<partition-count decimal>
<partition-0 UTF-8 byte length decimal>:<partition-0>
<expected-0 decimal or null>
[partition-1 and expected-1 in the same form]
```

Attempt ordinal is deliberately outside the logical request fingerprint and is bound separately by the ambiguous context. A retry reopens a fresh transaction, rereads every guard, and reruns the delegate. Conflict retries are bounded by `MaximumAttempts`; schema/corruption/capability errors never retry.

Cancellation before provider commit begins returns `Canceled` / `multi-partition-canceled-v1` with zero mutation. Once commit has begun, cancellation or lost acknowledgement is `AmbiguousCommit` / `multi-partition-commit-ambiguous-v1`; it is never reported as canceled. The resolver receives the complete context shown above and resolves the transaction set as one unit. It cannot resolve one partition independently or re-execute mutation. `Resolved`, `NotCommitted`, and `Unavailable` retain their published meanings.

## Immutable registration and fingerprints

Common.Reports owns the exact descriptor in the JSON authority. Common.DataService contains no FDRS name or predicate. Registration occurs only through schema composition, before runtime transactions:

- a registration batch has unique capability IDs;
- exact byte-identical re-attestation after restart is idempotent;
- the same capability ID with different descriptor bytes/fingerprint is corruption;
- runtime callers cannot register, mutate, unregister, or substitute a descriptor;
- every collection/index named by a descriptor must already exist in the same reviewed schema composition.

Descriptor canonical bytes use this product-neutral encoding. Every assignment below is one ASCII line; strings use `<UTF-8-byte-length decimal>:<UTF-8 bytes>`; null is literal `null`; integers are invariant unsigned decimal; and the final line has one LF. The exact line order is:

1. domain `storage-sealed-admission-descriptor-v1`;
2. `contractVersion`, `capabilityId`, `purposeId`, `declarationRule`, `executionRule`, `resultProjection`;
3. for each seek in ascending ordinal: `seek.<n>.ordinal`, `.collection`, `.index`, `.filterField`, `.filterComparison`, `.filterValue`, `.sort`, `.limit`, `.projection`;
4. `bounds.maximumQueries`, `.maximumProjectedRows`, `.maximumProjectedPayloadBytes`, `.maximumWorkingMemoryBytes`, `.maximumOperationMilliseconds`.

Each non-domain line is `<field-name>=<encoded-value>`. There is no whitespace around `=` and no BOM or CR.

`DescriptorFingerprint = SHA256(canonical descriptor bytes excluding descriptorFingerprint/SelfFingerprint)`. For the exact descriptor it is `8590a9bf0017330d5b0a5731d00a91676498af41b208a67c554a094ac8af1c8c`.

`RegisteredCapabilityFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF:

```text
storage-registered-sealed-admission-capability-v1
<lowercase DescriptorFingerprint hex>
<lowercase CommonDataService commit hex>
<provider kind: litedb or mongodb>
```

The fingerprint is provider-kind-specific and binds the exact D4U commit at publication; D4T vectors use the all-zero 40-hex implementation placeholder and are proof-only. Production activation rejects placeholder/proof fingerprints.

`ObservationFingerprint` is SHA-256 over domain `storage-sealed-admission-observation-v1`, registered-capability raw hash, request raw hash, admission-context raw hash, provider start-version invariant decimal, and one byte `00` or `01`, encoded as domain LF then lowercase hash text/decimal lines and final LF. It reveals no seek identity or count.

## Exact Common.Reports-owned descriptor

`FdrsAnnotationActivationAdmissionCapabilityV1` is the JSON `sealedAdmission` object. It always performs all four ordered transaction-snapshot `Limit=1` seeks, including after a prior match. Each seek projects only the provider physical ID; payload materialization is forbidden. Internally it ORs the four match bits and destroys per-seek state before returning `ExistingEvidence` plus the observation fingerprint. No per-seek bit, identity, count, partition, target, collection, or timing discriminator is exposed.

The invocation is legal exactly once and must be the first domain read after provider guard acquisition. Its request DTO has no collection, index, filter, sort, limit, projection, partition, target, or routing field. `ExistingEvidence=true` causes non-mutating admission rejection. A successful activation may commit only from false.

## Resource ceilings

The JSON owns all numeric values. At most two partitions and three attempts are final D4T limits. The D4 bounds are deliberately marked provisional: 1,585 materialized rows, 16 provider queries, 64 MiB decoded document bytes, 16 MiB logical provider transaction material, 80,530,636-byte/24-second acceptance, and 100,663,296-byte/30-second hard boundaries. D4U must support and count those envelopes, but they do **not** reuse or approve the old single-partition D4 proof. Renewed D4A must measure the two-partition topology and publish exact replacements that preserve the safety reserve; D4B cannot resume from these provisional values. Any enforced N+1 is `CapabilityNotSupported` with zero mutation.

The sealed operation is stricter: exactly four queries; zero through four physical-ID projections; zero payload bytes; at most 1 MiB working memory; one shared five-second monotonic deadline. Query 5, row 5, payload byte 1, memory byte 1,048,577, or elapsed tick after five seconds fails before domain commit with `sealed-capability-resource-limit-v1`.

## Result mapping and disclosure

Invalid input/capability returns `CapabilityNotSupported`; guard mismatch returns `Conflict`; cancellation and ambiguity use existing categories; provider availability and corruption preserve existing categories. Diagnostics are exactly the controlled tokens in the JSON and contain no partition, collection, index, scope, target, operation ID, credential, fingerprint, count, or content. `sealed-capability-existing-evidence-v1` is permitted only as the non-disclosing admission reason after a true observation.

## Compatibility and ownership

- Existing single-partition API/provider tests must pass byte-for-byte without migration.
- Existing partition-prefixed physical IDs and machine-partition FDRS documents do not move.
- No shadow projection, dual read, repair, re-keying, or automatic import is authorized.
- D4T owns this generic contract. D4U owns implementation. Common.Reports owns the exact descriptor and later D4B integration. D4A owns renewed proof-only evidence. Final writer exclusion remains controlled deployment authority.
- D4B remains stopped beyond codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` until D4U publication and renewed D4A proof.
