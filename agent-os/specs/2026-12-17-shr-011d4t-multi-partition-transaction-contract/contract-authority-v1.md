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
    byte[]? InvocationFingerprint,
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
    byte[]? InvocationFingerprint,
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
    ValueTask<StorageResult<StorageMultiPartitionCommitV1<T>>>
        ExecuteMultiPartitionV1Async<T>(
            StorageMultiPartitionTransactionRequestV1<T> request,
            CancellationToken cancellationToken = default);
}

public sealed class StorageSchemaCompositionAuthorityV1
{
    internal StorageSchemaCompositionAuthorityV1();
}

public sealed record SealedAdmissionRegistrySealV1(
    int LifecycleVersion,
    byte[] StorageDeploymentFingerprint,
    string ProviderKind,
    byte[] SchemaCompositionFingerprint,
    byte[] DescriptorRegistryFingerprint,
    long SealGeneration,
    byte[] SealFingerprint);

public interface ITransactionalDocumentStoreSchemaV1
{
    ValueTask<StorageResult<SealedAdmissionRegistrySealV1>>
        ComposeAndSealAdmissionRegistryV1Async(
            StorageSchemaCompositionAuthorityV1 authority,
            byte[] storageDeploymentFingerprint,
            string providerKind,
            byte[] schemaCompositionFingerprint,
            IReadOnlyList<SealedAdmissionCapabilityDescriptorV1> descriptors,
            CancellationToken cancellationToken = default);
}
```

The runtime and schema-composition interfaces are distinct and MUST NOT be combined. `ITransactionalDocumentStoreV1` contains no registration, mutation, unseal, or deletion method. `StorageSchemaCompositionAuthorityV1` is host-issued, has no public constructor or deserialization path, is unavailable from runtime dependency injection, and is accepted only while composing provider schema before the runtime store is published. Existing callers neither reference nor observe either additive interface.

### Sealed-capability DTOs

```csharp
public enum SealedAdmissionScalarKindV1 { Utf8String = 1 }
public enum SealedAdmissionComparisonV1 { Equal = 1 }
public enum SealedAdmissionProjectionV1 { PhysicalIdOnly = 1 }
public enum SealedAdmissionReductionV1 { AnyMatch = 1 }
public enum SealedAdmissionSortV1 { PhysicalIdAscending = 1 }

public sealed record SealedAdmissionScalarV1(
    SealedAdmissionScalarKindV1 Kind, string CanonicalValue);

public sealed record SealedAdmissionPredicateV1(
    string Field, SealedAdmissionComparisonV1 Comparison,
    SealedAdmissionScalarV1 Value);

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
    bool ExistingEvidence,
    byte[] InvocationFingerprint,
    byte[] ObservationFingerprint);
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

## Immutable schema registration, persisted seal, and fingerprints

Common.Reports owns the exact descriptor in the JSON authority. Common.DataService contains no FDRS name or predicate. Registration occurs only through `ITransactionalDocumentStoreSchemaV1` during privileged schema composition, before the runtime store is published:

- `StorageSchemaCompositionAuthorityV1` is authenticated and host-issued; absent, forged, serialized, replayed from another deployment, or runtime-obtained authority is rejected before registry I/O;
- descriptor creation, every collection/index validation, registry fingerprint creation, and the persisted registry transition from `Uninitialized` to `Sealed` occur in one provider-native schema-composition transaction;
- a registration batch has unique capability IDs and every collection/index named by a descriptor already exists in that same reviewed composition;
- runtime transactions are unavailable until the persisted seal commits; `ITransactionalDocumentStoreV1` exposes execution only and has no registration surface;
- exact byte-identical re-attestation after restart is read-only and idempotent;
- the same capability ID with different descriptor bytes/fingerprint, a missing/unsealed registry after prior seal, lower seal generation, rollback, descriptor-only partial state, seal-only partial state, or registry/seal mismatch is corruption;
- concurrent composition races are serialized by the persisted `Uninitialized -> Sealed` transition: one exact composition may win, an exact loser re-attests, and a differing loser fails closed with zero mutation;
- there is no unseal, descriptor add/remove/replace, registry delete, or repair path in v1.

`SealedAdmissionRegistrySealV1` is persisted outside domain collections and binds lifecycle version `1`, the exact raw `StorageDeploymentFingerprint`, provider kind (`litedb` or `mongodb`), exact schema-composition fingerprint, descriptor-registry fingerprint, strictly positive seal generation, and its self-fingerprint. The seal and descriptor registry are read in one snapshot on every runtime store open. A missing or changed seal never falls back to an empty registry.

Descriptor canonical bytes use this product-neutral encoding. The JSON `sealedAdmission` object is an exact representation of every `SealedAdmissionCapabilityDescriptorV1` field: `descriptorFingerprint` represents `SelfFingerprint` and is excluded from its own preimage. Every assignment below is one ASCII line; strings use `<UTF-8-byte-length decimal>:<UTF-8 bytes>`; null is literal `null`; booleans are `0` or `1`; enums are their invariant unsigned decimal values; scalar values encode both kind and canonical value; integers are invariant unsigned decimal; and the final line has one LF. The exact line order is:

1. domain `storage-sealed-admission-descriptor-v1`;
2. `contractVersion`, `capabilityId`, `purposeId`, `declarationRule`;
3. for each seek in ascending ordinal: `seek.<n>.ordinal`, `.collection`, `.index`, `.predicate.field`, `.predicate.comparison`, `.predicate.value.kind`, `.predicate.value.canonicalValue`, `.sort`, `.limit`, `.projection`; all four predicate fields are literal `null` when the predicate is null;
4. `noEarlyExit`, `reduction`;
5. `bounds.maximumQueries`, `.maximumProjectedRows`, `.maximumProjectedPayloadBytes`, `.maximumWorkingMemoryBytes`, `.maximumOperationMilliseconds`.

Each non-domain line is `<field-name>=<encoded-value>`. There is no whitespace around `=` and no BOM or CR.

`DescriptorFingerprint = SHA256(canonical descriptor bytes excluding descriptorFingerprint/SelfFingerprint)`. For the exact descriptor it is `a4ec96069d9f849a5d84d03f0f1a4473ff6c60598a45add05eb5791dde5891dd`.

`RegisteredCapabilityFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF:

```text
storage-registered-sealed-admission-capability-v1
<lowercase DescriptorFingerprint hex>
<lowercase CommonDataService commit hex>
<provider kind: litedb or mongodb>
```

The fingerprint is provider-kind-specific and binds the exact D4U commit at publication; D4T vectors use the all-zero 40-hex implementation placeholder and are proof-only. Production activation rejects placeholder/proof fingerprints.

`DescriptorRegistryFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF. Descriptors are ordered by `CapabilityId` under `StringComparer.Ordinal`:

```text
storage-sealed-admission-registry-v1
<lifecycle version invariant decimal>
<lowercase storage-deployment fingerprint hex>
<provider kind: litedb or mongodb>
<lowercase schema-composition fingerprint hex>
<descriptor count invariant decimal>
<lowercase descriptor fingerprint hex, one line per descriptor>
```

`SealFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF:

```text
storage-sealed-admission-registry-seal-v1
<lifecycle version invariant decimal>
<lowercase storage-deployment fingerprint hex>
<provider kind: litedb or mongodb>
<lowercase schema-composition fingerprint hex>
<lowercase descriptor-registry fingerprint hex>
<seal generation invariant decimal>
```

`InvocationFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF and no CR:

```text
storage-sealed-admission-invocation-v1
<contract version invariant decimal>
<capability ID UTF-8 byte length decimal>:<capability ID>
<purpose ID UTF-8 byte length decimal>:<purpose ID>
<lowercase registered-capability fingerprint hex>
<lowercase request fingerprint hex>
<lowercase provider-scope fingerprint hex>
<lowercase storage-deployment fingerprint hex>
<expected provider guard version invariant decimal>
<provider start guard version invariant decimal>
<lowercase admission-context fingerprint hex>
<logical operation ID UTF-8 byte length decimal>:<logical operation ID>
<attempt ordinal invariant decimal>
```

The provider computes it only after acquiring and reading the provider guard. Every invocation field plus the actual start guard is therefore bound. `InvocationFingerprint` is returned in `SealedAdmissionObservationV1`, `StorageMultiPartitionCommitV1<T>`, and `StorageMultiPartitionAmbiguousContextV1`. A cross-deployment, cross-attempt, cross-guard, cross-scope, or cross-operation replay cannot reproduce it.

`ObservationFingerprint` is SHA-256 over this exact UTF-8 line preimage with final LF and no CR:

```text
storage-sealed-admission-observation-v1
<lowercase invocation fingerprint hex>
<result byte: 00 or 01>
```

It reveals no seek identity or count. Commit and ambiguity evidence bind both fingerprints; an observation without its matching invocation fingerprint is corruption.

## Exact Common.Reports-owned descriptor

`FdrsAnnotationActivationAdmissionCapabilityV1` is the JSON `sealedAdmission` object. It always performs all four ordered transaction-snapshot `Limit=1` seeks, including after a prior match. Each seek projects only the provider physical ID; payload materialization is forbidden. Internally it ORs the four match bits and destroys per-seek state before returning `ExistingEvidence` plus the observation fingerprint. No per-seek bit, identity, count, partition, target, collection, or timing discriminator is exposed.

The invocation is legal exactly once and must be the first domain read after provider guard acquisition. Its request DTO has no collection, index, filter, sort, limit, projection, partition, target, or routing field. `ExistingEvidence=true` causes non-mutating admission rejection. A successful activation may commit only from false.

Executable conformance vectors publish provider-neutral pre-state documents for the four exact collections. Each document carries a physical ID, payload hash, and the minimum indexed fields needed by the registered seek. Every semantic string comparison and ordering operation in the independent model uses `.NET StringComparer.Ordinal`: provider-partition selection, collection selection, exact indexed-field-name lookup, predicate value equality, request declaration order, committed-version order, and state-root partition/document/field order. The model executes every descriptor seek in ordinal order against those documents, orders matching physical IDs ordinally, takes `Limit=1`, and continues through all four seeks even after a match. It derives the selected physical IDs, matched ordinals, query count, projected-row count, projected-payload-byte count, and final OR bit; none of those values may be supplied as trusted vector input. Case-distinct predicate/collection/field/partition values plus culture-distinct physical IDs, request keys, and state-root inputs are mandatory executable vectors so host locale or PowerShell comparison defaults cannot weaken the canonical rule.

For conformance only, `ExecutionTraceFingerprint` is SHA-256 over domain `storage-sealed-admission-execution-trace-v1`, the lowercase descriptor fingerprint, normalized pre-state root, derived query count, ordered matched ordinals, ordered selected physical IDs, derived projected-row and payload-byte counts, and the no-early-exit flag, encoded by the package verifier's published canonical line recipe. This trace and its detail fields are model evidence only: they are not runtime DTO fields, are never returned to a product caller, and do not weaken the one-bit disclosure rule. Mutation cases alter documents, predicates, physical-ID order, or execution boundaries and must change the derived trace or fail closed without changing state. When a rejection publishes an expected trace, the independent model must preserve and compare that exact derived trace; rejection category, diagnostic, and zero mutation alone are insufficient proof.

## Resource ceilings

The JSON owns all numeric values. At most two partitions and three attempts are final D4T limits. The D4 bounds are deliberately marked provisional: 1,585 materialized rows, 16 provider queries, 64 MiB decoded document bytes, 16 MiB logical provider transaction material, 80,530,636-byte/24-second acceptance, and 100,663,296-byte/30-second hard boundaries. D4U must support and count those envelopes, but they do **not** reuse or approve the old single-partition D4 proof. Renewed D4A must measure the two-partition topology and publish exact replacements that preserve the safety reserve; D4B cannot resume from these provisional values. Any enforced N+1 is `CapabilityNotSupported` with zero mutation.

The sealed operation is stricter: exactly four queries; zero through four physical-ID projections; zero payload bytes; at most 1 MiB working memory; one shared five-second monotonic deadline. Query, row, and payload-byte counts are derived from the executed descriptor trace rather than accepted from caller/vector input. Working memory and elapsed time remain explicit environmental measurements. Query 5, row 5, payload byte 1, memory byte 1,048,577, or elapsed tick after five seconds fails before domain commit with `sealed-capability-resource-limit-v1`.

## Result mapping and disclosure

Invalid input/capability returns `CapabilityNotSupported`; guard mismatch returns `Conflict`; cancellation and ambiguity use existing categories; provider availability and corruption preserve existing categories. Diagnostics are exactly the controlled tokens in the JSON and contain no partition, collection, index, scope, target, operation ID, credential, fingerprint, count, or content. `sealed-capability-existing-evidence-v1` is permitted only as the non-disclosing admission reason after a true observation.

## Compatibility and ownership

- Existing single-partition API/provider tests must pass byte-for-byte without migration.
- Existing partition-prefixed physical IDs and machine-partition FDRS documents do not move.
- No shadow projection, dual read, repair, re-keying, or automatic import is authorized.
- D4T owns this generic contract. D4U owns implementation. Common.Reports owns the exact descriptor and later D4B integration. D4A owns renewed proof-only evidence. Final writer exclusion remains controlled deployment authority.
- D4B remains stopped beyond codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239` until D4U publication and renewed D4A proof.
