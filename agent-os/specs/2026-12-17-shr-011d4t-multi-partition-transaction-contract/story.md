# SHR-011D4T — Bounded Multi-Partition Transaction Contract

## State

**Ready for Product/Domain/UX-Security/Architecture triad review; contract-first; Development NO-GO.** D4B provider implementation proved that the published single-partition `ITransactionalDocumentStore` cannot atomically re-attest the D4 provider namespace and mutate existing machine-partition FDRS evidence. This story freezes an additive, bounded transaction boundary before any Common.DataService implementation begins. D4B remains stopped at validated Common.Reports codec checkpoint `9c61836c7b7e2df72a0b577403b999e6722d1239`; its provider prototype is non-normative and must not be committed.

## Stakeholder goal and product outcome

Provide one reusable storage primitive that can atomically transact over the D4 provider partition and one target machine partition without moving existing data, weakening single-partition callers, or introducing a crash window. This enables D4 activation, generic annotation append serialization, and later D4 mutation topology while preserving existing FDRS physical identities.

## Acceptance criteria

1. Publish an additive versioned multi-partition transaction contract. The existing `ITransactionalDocumentStore`, `StorageTransactionRequest<T>`, physical IDs, query semantics, and result enums remain source- and behavior-compatible; the new contract does not silently reinterpret a single-partition call.
2. One v1 request declares one or two distinct `StoragePartitionKey` values before execution. D4 normal mutations and generic append declare exactly provider+machine; D4 activation declares only provider. The set is unique and in canonical ordinal key order. Duplicate, missing, reversed, dynamically added, wildcard, empty, or third-partition access fails closed before provider document I/O.
3. Every transaction operation names one declared partition. The transaction exposes each partition's start version; optional expected versions are bound by partition; the commit result returns every declared partition's committed version. A caller cannot issue a read, query, insert, replace, delete, or guard operation against an undeclared partition.
4. LiteDB and MongoDB semantics are one provider-native atomic transaction. Every declared partition guard is validated and advanced exactly once on success, including when a declared partition is used only as a serialization fence. A conflict, cancellation, injected failure, process loss before commit, or provider error exposes zero partial document or guard visibility in any declared partition.
5. Guard acquisition/CAS order is deterministic by the canonical partition order. Concurrent requests with the same pair in any caller order cannot deadlock or produce split winners. `Int64.MaxValue`, missing/corrupt/future-version guards, and contradictory expected versions fail closed with zero mutation.
6. Retry, cancellation, and ambiguous-commit behavior remain bounded and explicit. Attempts use the existing `1..3` clamp. An ambiguous commit resolver must bind the exact declared-partition-set request identity and may report only Resolved, NotCommitted, or Unavailable; it cannot rerun domain mutation blindly or resolve one partition independently.
7. Ordinary queries remain partition-local, provider-native, indexed/keyset, and subject to existing query validation. The contract also freezes one transaction-snapshot global existence probe suitable for D4 activation: an exact collection/index/filter/sort request returns only whether at most one `Limit=1` matching document exists across physical partitions. It cannot return content, enumerate partitions/targets/documents, page, mutate the discovered partition, or bypass schema/index/query validation.
8. Publish exact request/commit DTOs, partition ordering, operation routing, guard/version behavior, result-category/diagnostic mapping, cancellation points, failure-injection points, row/query/document/decoded-byte/work-memory/deadline ceilings, and N/N+1 conformance vectors before implementation. Sensitive partition keys and scope values never enter logs; correlations remain opaque.
9. Prove that existing single-partition callers and stored documents are byte-identical and require no migration, dual read, shadow projection, repair, or re-keying. D4T owns only the storage transaction contract, not D4 domain records or readiness policy.

## Validation

- Package-free provider-neutral contract/conformance tests for declaration ordering, per-operation partition routing, expected/committed versions, one/two-guard advancement, undeclared access, duplicate/reversed/third partitions, the bounded global existence probe, cancellation, retry, ambiguous commit, and every frozen N/N+1 limit.
- Architecture feasibility evidence for both LiteDB and MongoDB provider-native atomic transactions before Development-ready status.
- Single-partition Common.DataService regression with exact public API/behavior compatibility.
- Security review for cross-partition substitution, scope disclosure, correlation leakage, deadlock ordering, cancellation/ambiguous-commit replay, and fail-closed diagnostics.
- Exact-SHA Product, Domain, UX/Security, and Architecture Structural GO before SHR-011D4U implementation.

## Dependencies and ordering

1. D4T contract/feasibility publication.
2. [SHR-011D4U](../2026-12-17-shr-011d4u-multi-partition-transaction-provider/story.md) implementation/publication.
3. Renewed D4A storage/topology proof and exact predecessor repin.
4. D4B provider implementation resumes from codec checkpoint `9c61836`.

## Suggested batch and capacity

- **Batch 1:** Product, Domain, UX/Security, and Architecture review only; no Feature Engineer. Freeze D4T API, bounds, provider feasibility, and conformance vectors as one immutable contract target.
- **Batch 2:** one Common.DataService Feature Engineer plus Reviewer Integration implements D4U in an isolated worktree. Avoid a second implementation agent because abstractions, both providers, and shared conformance are one conflict-heavy contract surface.
- **Batch 3:** renew D4A proof/repin with Product plus independent Domain/UX-Security/Architecture review; keep D4B provider work paused except read-only analysis.
- **Batch 4:** one Common.Reports Feature Engineer resumes D4B from `9c61836`; D4V may proceed independently only when its named external authority exists.
- Capacity risks are live-Mongo availability, cross-provider failure injection, ambiguous-commit proof, resource-envelope recalculation, and review throughput. None may be waived to increase parallelism.

## Non-goals

- D4 provider implementation, D4C/D4V behavior, product activation, data migration/repartition, a general distributed transaction coordinator, more than two declared partitions, content-returning/unbounded cross-partition queries, hardware/instrument behavior, or product UI.

**Priority:** P0 blocking predecessor. **Size:** 5 points. **Contract-first:** yes. **SME-dependent:** Common.DataService owner plus Domain/Architecture review. **Hardware:** none.
