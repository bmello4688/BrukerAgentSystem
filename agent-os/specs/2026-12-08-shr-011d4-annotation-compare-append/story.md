# SHR-011D4 — Atomic Annotation Compare-and-Append

## State

**Mandatory shared predecessor; contract-first and not development-ready.** Published Common.Reports `a000f3e7e044826ab42b64b170fe7b4c4059eea7` cannot atomically compare the expected current annotation leaf or expose the exact acceptance evidence required for D3 reconciliation. DHS-011B0C1 and DHS-011B remain blocked until this story is independently reviewed, implemented, published, and repinned.

## Outcome

Publish a product-neutral Common.Reports boundary that atomically appends a first annotation or correction only when the caller's expected current annotation matches the attested current head. Preserve one current leaf, durable idempotent acknowledgement, bounded integrity validation, and provider parity without a Common.DataService interface change.

## Contract authority

- Base Common.Reports: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Exact dependency Common.DataService: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Existing FDRS v1 `EventAnnotation`, record codec, append-receipt rules, retention identity, and D3 operation/receipt contracts remain authoritative except for the additive boundary and evidence explicitly accepted here.
- Product semantics are frozen by DHS-011B planning: active `MachineId` plus positive committed/completed/retained `SampleEventId`; fresh opaque `AnnotationId`; optional exact expected predecessor; immutable superseded content; controlled author/session/time; normalized content; no raw content in indexes or diagnostics.

## Acceptance criteria

1. Publish one provider-neutral request/result contract and repository application method for annotation compare-and-append. The request binds machine/event target, new annotation ID, expected current annotation ID or explicit none, actor/session, controlled UTC, normalized-content fingerprint, product profile/configuration versions, deterministic operation identity, and safe support correlation.
2. First append succeeds only when the attested current head is absent. A correction succeeds only when the attested current head exactly equals the expected predecessor, targets the same machine/event, and has a later controlled UTC than its predecessor. The committed record and durable receipt become visible atomically with the new head.
3. Reuse a bounded, versioned Common.Reports-owned head/manifest representation. Before every decision or mutation, validate collection/key identity, schema/version, target identity, head generation/cardinality, deterministic keys, record/receipt relationships, canonical fingerprints, and complete bounded manifest evidence. Known-v1 mismatch returns integrity failure with byte-identical evidence and zero mutation; a syntactically valid future version returns unsupported with zero mutation.
4. Two concurrent writers using the same expected predecessor have exactly one winner. The loser returns `FdrsFailureCategory.Conflict / RetryDisposition.DoNotRetry / stale-annotation-head-v1`, with no additional record, receipt, head, manifest, ledger, or D3 acceptance mutation. This is a compare-and-append precondition conflict, not persisted D1 `DuplicateIdentity` and not a support-required corruption outcome.
5. The product-safe action for `stale-annotation-head-v1` is reload the current annotation, preserve the operator's unsaved text, review the new current value, and intentionally reapply using a fresh annotation ID and fresh D3 operation identity. Automatic retry of the losing operation is prohibited.
6. Exact retry of the same operation/fingerprint returns the original committed record, head generation/fingerprint, and append receipt. Contradictory reuse fails closed. Cancellation or lost acknowledgement after possible commit resolves the durable receipt before any retry; acceptance-unconfirmed remains inaccessible and is never blindly replayed.
7. Acceptance evidence is sufficient for D3 to attest the exact operation without inspecting provider rows: operation identity, committed record ID, target `SampleEventId`, annotation ID, expected predecessor, resulting head generation/fingerprint, append-receipt ID/fingerprint, and product profile/configuration binding. FDRS and D3 reconciliation proves accepted, proven-not-accepted, stale-head conflict, ambiguous commit, and integrity/unsupported outcomes without fabricating a terminal result.
8. Existing D1 projection still returns exactly one valid unsuperseded leaf. Missing, duplicate, branching, orphaned, tampered, over-capacity, or contradictory head/manifest/record/receipt evidence fails closed; cleanup/retention cannot silently delete or repair evidence used by the current head.
9. LiteDB and MongoDB implementations use the same `ITransactionalDocumentStore` contract, bounded provider-native queries, N+1 overflow detection, and the same transaction semantics. No scan, evaluator fallback, in-memory lock, product-local store, provider special case, or Common.DataService interface/source change is allowed.
10. No existing FDRS payload or record encoding is rewritten. Any schema/readiness/migration requirement discovered by design must return this story to Architecture review before implementation; it may not be hidden in a provider adapter.

## Ownership and scope

- Common.Reports owns the additive contract/application boundary, Common.Reports-owned persistence rows and validation, D3 acceptance-evidence integration, conformance fixtures, and documentation.
- Common.DataService remains generic infrastructure and must not interpret annotations, FDRS, D3 operations, or product profiles.
- DHS and TripleQuadUI consume only the reviewed published boundary; neither product may implement its own compare-and-append check.

## Validation

- Canonical vectors for first append, correction, exact replay, stale predecessor, concurrent writers, receipt recovery, head/manifest fingerprints, and D3 acceptance evidence.
- Independent tamper/zero-mutation cases for head, manifest, record, append receipt, target, generation, fingerprint, version, overflow/N+1, and ambiguous commit.
- LiteDB and live Mongo provider parity, concurrency, restart, cancellation, cleanup/retention interaction, maximum bounded history, and exact acceptance/proven-not-accepted reconciliation.
- Existing FDRS, D1, D2, D3, full Common.Reports Release, format, package, secrecy, attribution, diff, scope, and clean-worktree gates.
- Mandatory detached Reviewer Integration GO before publication. After publication, 0C1 and DHS-011B must repin to the exact remote Common.Reports SHA and return to dependency review.

## Non-goals

- Product UI, workflow, authorization, alarm, identity, machine, zone, hardware, classifier, report calculation, export, or printing changes.
- Historical import, dual read, best-effort branch repair, or automatic merge of concurrent annotation text.
- Common.DataService API or domain changes.

**Priority:** P0 shared prerequisite. **Initial size:** 8 points, re-estimate after Architecture freezes the bounded head/manifest design and migration posture. **Hardware:** none.
