# SHR-011A2 - bounded provider-side transactional storage queries

## State, value, size, and ownership

**State: Ready for Domain, UX/Security, and Coordinator Architecture triad review. Size: 3 points. Contract-first predecessor to SHR-011D3b.**

As a Reports persistence provider, I need the existing `StorageQuery` grammar executed by LiteDB and MongoDB before materialization so bounded report-source validation does not load lifetime partition collections into memory.

- Repository: Common.DataService.
- Exact base: published `ca36e9aabb149da9ff6d02e6707bd3df77224b38`.
- Proposed branch/worktree: `feature/shr-011a2-bounded-storage-query`; `C:\Git\Common.DataService-shr011a2-bounded-storage-query`.
- Owned paths: `DataService.Storage.Abstractions/StorageContracts.cs`, `DataService.Storage.LiteDb/**`, `DataService.Storage.MongoDb/**`, and shared storage conformance/provider tests.
- No public type signature, schema descriptor, stored document, partition/version, transaction, retry, correlation, package, Reports, product, hardware, UI, or runtime-composition change. The accepted bounded-query subset and incomplete-order semantics below are a deliberate behavior-contract amendment.

## Frozen behavior

The existing `StorageQuery` public shape is unchanged. Both providers execute the accepted bounded v1 subset before result materialization:

- all filters are ANDed;
- comparisons are `Equal`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, and `LessThanOrEqual`;
- scalar ordering/equality remains exactly the published `StorageScalar` kind/value semantics;
- sorts are applied in listed order with exact ascending/descending behavior and deterministic `$id` support; ordering inside equal explicit sort-key groups is unspecified unless the caller supplies a total order, and stable paging, any query with nonzero limit, and cross-provider ordered equality require `$id` as the final sort; `Limit=0` with no sort is valid and returns zero rows;
- `Limit` applies after filtering and sorting and before materialization;
- null limit means all matching documents, not all partition documents before filtering;
- a requested field may be `$id` or any field present in the document's published `IndexedFields`; this story does not add schema-declaration enforcement that the published evaluator lacks;
- unsupported or untranslatable query shape returns `CapabilityNotSupported` with a controlled diagnostic code; it never silently falls back to client-side full-partition evaluation.

V1 complexity is exact: 0..8 AND filters, 0..4 sorts, and `Limit` null or 0..100,000. A greater count, negative limit, unknown comparison, request-filter scalar kind incompatible with the one uniform stored field kind, untranslatable present indexed field, or nonzero limit without final `$id` returns `CapabilityNotSupported` before enumeration. D3b queries use at most eight filters, always end multi-row ordering with `$id`, and use pages no larger than 500.

For every referenced non-`$id` field, the provider first performs native existence and scalar-kind validation across the evaluated source set before filter, sort, or limit. Any source document missing the field or a source set containing mixed stored scalar kinds returns the existing controlled corruption result; an ordinary native filter may not silently exclude it. After a uniform stored kind is proven, an incompatible request-filter kind is `CapabilityNotSupported`, not corruption. The validation is provider-side and materializes no documents. Accepted shapes preserve published evaluator membership and explicit-key ordering; rejected out-of-bound shapes deliberately change from implicit evaluator behavior to `CapabilityNotSupported`.

Provider-native query construction must be parameterized and must not expose field names, scalar values, document bytes, or database detail in logs or public errors. Cancellation applies through provider enumeration. Transaction snapshot/atomicity and optimistic version checks remain exact. Accepted complete orders remain byte-for-byte compatible; accepted incomplete orders preserve membership and explicit-key ordering while intentionally leaving equal-key order unspecified.

## Acceptance criteria

1. LiteDB and MongoDB translate every accepted bounded filter/sort/limit combination into provider-native execution before enumerating results; out-of-bound shapes fail before enumeration.
2. Shared conformance covers every scalar kind, comparison, 0/1/8/9 filters, 0/1/4/5 sorts, ascending/descending, `$id`, limit null/0/1/500/100,000/100,001, `Limit=0` without sort returning zero rows, empty results, duplicate sort values, unspecified tie order without `$id`, provider-independent ties with final `$id`, nonzero-limited-query rejection without final `$id`, and stable repeated execution for total orders.
3. Provider-specific instrumentation over at least 100,000 partition documents proves native presence/kind validation materializes zero documents and a query with limit 500 materializes no more than 500 documents; neither path first enumerates the complete collection into application memory.
4. Query membership and explicit sort-key order remain identical to `StorageQueryEvaluator.Apply`; order within an equal-key group is not contracted. Exact ordered equality across executions/providers is required only for a complete order ending in `$id`; no implicit tie-break is added.
5. Mixed present/missing and mixed stored-scalar-kind source sets produce corruption before filter/sort/limit in both providers; a uniform stored kind incompatible with the request-filter kind produces `CapabilityNotSupported`. Excessive complexity, unsupported translation, malformed limit, cancellation, provider unavailability, and corruption retain controlled categories and disclose no query values.
6. Existing schema, transaction, CRUD, ambiguous-commit, concurrency, LiteDB, and live MongoDB replica-set conformance remains green.
7. Release builds have zero new warnings/errors; format, vulnerability, diff, clean-worktree, and exact-SHA checks pass.

## Non-goals

- No new query language, public interface, streaming API, cursor, pagination contract, database index, migration, caching, aggregation, join, projection, or Reports-specific behavior.
- No product, UI, service, hardware, installer, or gitlink change.
- No claim that an unbounded query has bounded result size; the guarantee is provider-side filtering/sorting/limit and no hidden full-partition pre-materialization.

## Dependency and handoff

SHR-011D3b remains blocked until this story is unanimously triad-approved, implemented, independently reviewed, published, and pinned by exact Common.DataService SHA. Reviewer handoff records provider-native query evidence, materialization counts, parity corpus results, live MongoDB result, and any unchanged provider limitations.
