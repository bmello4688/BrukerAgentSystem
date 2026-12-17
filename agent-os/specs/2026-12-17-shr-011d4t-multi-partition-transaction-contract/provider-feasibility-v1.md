# SHR-011D4T provider-native feasibility evidence v1

## Reviewed immutable inputs

- Common.DataService baseline: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Common.Reports D4B codec checkpoint: `9c61836c7b7e2df72a0b577403b999e6722d1239` (read-only; provider prototype excluded).
- D4 planning publication: Agent OS `f836940bb14907facc97a47d7dca8a16880ed959`.

This is source-backed feasibility evidence, not implementation evidence. D4U must prove every claim with executable conformance and failure injection.

## Baseline contradiction

`StorageTransactionRequest<T>` carries one `StoragePartitionKey`; `IStorageTransaction` has no per-operation partition parameter. Both providers bind the transaction object, physical IDs, queries, and one guard to that partition. Existing FDRS records and receipts are machine-partitioned, while the D4 control plane is provider-partitioned. The baseline therefore cannot implement the published D4 atomic mutation.

## LiteDB feasibility

The exact provider already serializes through one transaction gate and uses one `LiteDatabase.BeginTrans`/`Commit` boundary across collections. LiteDB transactions are database-scoped, not collection-scoped. An additive D4U transaction object can therefore:

1. validate and preserve the caller's canonical one/two-partition declaration;
2. read the one or two existing partition guard documents in declaration order;
3. route each operation by the declared partition while preserving the existing `partition + U+001F + id` physical-ID recipe;
4. execute four descriptor-owned collection queries in the same snapshot without exposing their selectors to runtime callers;
5. CAS every declared guard and all document mutations before the one native commit.

No migration, physical-ID change, shadow collection, or second transaction is needed. The existing process transaction gate prevents local deadlock. D4U must inject failures before/after each guard/document operation and before/after commit acknowledgement, and must prove rollback leaves every collection and guard unchanged.

## MongoDB feasibility

The exact provider already opens one client session and native snapshot/majority transaction. MongoDB transactions span collections in the same database. An additive D4U transaction object can therefore use one session/transaction to:

1. read guard documents in canonical partition order;
2. retain the existing partition field and partition-prefixed physical IDs on every domain operation;
3. perform all four descriptor-owned indexed `Limit=1` seeks in the same snapshot;
4. write both partition domains and CAS every guard;
5. commit once and bind whole-set ambiguous resolution to the logical request and observation fingerprints.

The reviewed deployment is a single replica set/local database, not a sharded distributed transaction. D4U must fail closed if provider topology cannot supply native transactions. Command evidence must show one start/commit transaction, no hidden retry beyond the contract, four admission finds in order, and no content projection.

## Collection-scoped seek feasibility

Both providers expose collection-scoped schema indexes and deterministic terminal physical-ID ordering. The descriptor deliberately uses four seeks rather than an impossible cross-collection index. Common.Reports owns the four collection/index definitions. D4U validates them at immutable schema registration and executes them generically. Heads and manifests have dedicated ID-ordered indexes; records and receipts use payload-kind plus ID order. All four execute even after a match.

The result is one OR bit. Physical IDs are transient provider-internal projections used only to prove a match; they are neither returned nor logged. The four queries are bounded independently and by a shared 1 MiB/5-second envelope.

## Backward compatibility

- Existing single-partition interface and provider path are unchanged and remain the default.
- Existing physical IDs, guards, schemas, documents, and collection names are unchanged.
- A one-partition V1 request uses the additive path and is not silently substituted for an existing request.
- Registration is feasible only through a distinct host-issued schema-composition authority. Descriptor/index validation, registry creation, and persisted `Uninitialized -> Sealed` transition must share one provider-native schema transaction; the runtime store interface exposes execution only. Exact descriptor/seal re-attestation after restart is read-only and idempotent; partial state, mutation, rollback, or missing seal is corruption.
- Invocation identity must be computed after provider-guard acquisition and bind request, scope, deployment, expected/start guard, admission context, logical operation, and attempt. Observation, commit, and ambiguous-resolution evidence carry that invocation fingerprint, preventing cross-deployment and cross-attempt replay.
- No migration, dual read, projection, repair, repartition, or historical scan is authorized.

## D4U mandatory proof matrix

1. Full existing Common.DataService conformance on LiteDB and live MongoDB.
2. One/two-partition success, guard conflict, reversed declarations, undeclared access, overflow, retry, cancellation, process interruption, and whole-set ambiguous resolution.
3. Failure injection at every read, query, document write, guard CAS, commit, acknowledgement, and resolver boundary with zero partial visibility.
4. Authenticated schema registration, atomic persisted seal, concurrent registration race, restart/rollback immutability, four fixed no-early-exit seeks, one-bit disclosure, all N/N+1 resource boundaries, runtime selector absence, and cross-deployment/cross-attempt replay rejection.
5. Execute the package-free model vectors independently of provider code. The model must derive the four ordered registered seeks from exact pre-state documents, including ordinal provider/collection/field/predicate selection, ordinal physical-ID ordering, `Limit=1`, no early exit, selected IDs, match ordinals, query/row/payload counts, result bit, and execution-trace fingerprint; no supplied result, match, query, row, or payload count may be trusted. It must also prove ordinal request/commit/state-root ordering, exact request/descriptor/invocation/observation fingerprints, categories, diagnostics, committed versions, state roots, and zero mutation for every rejection. Any expected trace published by a rejected vector is mandatory comparison evidence before provider integration tests begin.
6. Concurrent requests presenting the same pair in opposite caller order: reversed input is rejected before I/O; canonical requests produce one winner without deadlock.
7. Raw provider inspection after calls proves existing machine-partition FDRS bytes remain unchanged unless the single native transaction committed.
8. Release build, format, vulnerability, source/API compatibility, performance, and clean-package checks.

## Verdict

The additive contract is feasible for exact baseline `e67bd8e0...` in both providers without data movement. This does not authorize D4U. Development remains blocked until this immutable authority receives unanimous exact-SHA acceptance and publication.
