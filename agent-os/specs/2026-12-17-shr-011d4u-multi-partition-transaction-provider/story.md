# SHR-011D4U — Bounded Multi-Partition Transaction Provider

## State

**Blocked on published SHR-011D4T; Development NO-GO.** This implementation story starts only after D4T freezes the additive API, exact bounds, diagnostics, failure semantics, and conformance vectors.

## Outcome

Implement and publish the reviewed bounded one/two-partition transaction contract in Common.DataService for LiteDB and MongoDB while preserving every existing single-partition caller and stored document.

## Acceptance criteria

1. Implement only the published D4T product-neutral API and vectors in Common.DataService abstractions, LiteDB, MongoDB, and reusable conformance tests. Common.DataService knows only `ExecuteSealedAdmissionCapabilityV1`, immutable descriptor registration, registered capability fingerprints, and generic seek specifications. Common.Reports owns and registers `FdrsAnnotationActivationAdmissionCapabilityV1` plus every FDRS collection/index/predicate/purpose value. No FDRS/D4 name, record codec, caller-shaped query, key, proof/deployment authority, writer-exclusion/readiness decision, or product policy is hardcoded in Common.DataService.
2. Use one provider-native transaction for all declared-partition reads, queries, inserts, replacements, deletes, every declared partition guard, and a sealed capability observation. For the exact Common.Reports descriptor, both providers execute all four registered ordered transaction-snapshot `Limit=1` seeks without early exit, materialize at most physical-ID-only projections, OR the observations internally, and return one bit with no per-seek detail. Successful commit exposes all document changes and next guard versions together and binds descriptor/capability, opaque admission context, and observation fingerprints; every non-success exposes no partial visibility.
3. Enforce canonical declared-partition order, exact declaration, per-operation partition routing, immutable registration, existing `1..3` attempt clamp, deterministic conflicts, cancellation, ambiguous-commit resolution, guard overflow, the exact four-query/`0..4` projection/zero-payload/`1 MiB`/`5 second` admission ceilings, and every other published resource/deadline limit. Reject unknown/duplicate/mutable/substituted descriptors; capability/purpose mismatch; use outside an exact provider-only purpose; second or non-first invocation; query omission/reorder/early-exit/substitution; selector/route substitution; scope/deployment/guard/context/attempt mismatch; or any disclosure-bearing result before domain mutation.
4. Preserve current partition-prefixed physical IDs and all existing documents. No migration, repartition, copy, shadow projection, dual read, or repair is introduced.
5. Publish exact Common.DataService commit SHA and package/version pins. D4A/D4B consume that immutable predecessor; they do not carry an ambient or floating Common.DataService dependency.

## Validation

- All existing Common.DataService single-partition tests and provider conformance remain green.
- One/two-partition LiteDB/live-Mongo parity for success, sealed registered-capability admission, conflict, cancellation, retry, process interruption, ambiguous commit, guard overflow, undeclared access, reversed input, and N/N+1 resource limits.
- The exact D4T admission vectors prove immutable registration, one provider-only invocation, four fixed ordered no-early-exit seeks, all four evidence families, one-bit/no-identity results, no runtime selector surface, capability/provider-scope/deployment/guard/context binding, zero-mutation rejections, and observation-bound ambiguous resolution. Provider tests inspect raw storage only after calls; they never infer success from a descriptor/fixture name or diagnostic.
- Failure injection before/after every document write, each guard CAS, provider commit, acknowledgement, and resolver step proves zero partial visibility.
- Concurrent provider+machine guard conflicts, reversed caller input, process-level races, and deadlock detection prove one deterministic winner.
- Existing FDRS machine-partition state remains byte-identical/readable with no migration.
- Release builds, format, disclosure, secrecy, attribution, scope, diff, clean-worktree, detached Reviewer Integration GO, guarded publication, and independent fetch verification.

## Non-goals

- D4A/D4B domain implementation, Common.Reports descriptor ownership, proof/deployment authority, writer exclusion/readiness, activation policy, generic append changes, D4C/D4V, product repins, data migration, more than two partitions, runtime descriptor mutation, any caller-shaped global query, or a general distributed transaction service.

**Priority:** P0 after D4T. **Size:** 8 points. **Contract-first dependency:** SHR-011D4T. **Hardware:** none.
