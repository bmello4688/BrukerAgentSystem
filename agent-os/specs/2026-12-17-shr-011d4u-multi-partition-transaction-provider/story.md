# SHR-011D4U — Bounded Multi-Partition Transaction Provider

## State

**Blocked on published SHR-011D4T; Development NO-GO.** This implementation story starts only after D4T freezes the additive API, exact bounds, diagnostics, failure semantics, and conformance vectors.

## Outcome

Implement and publish the reviewed bounded one/two-partition transaction contract in Common.DataService for LiteDB and MongoDB while preserving every existing single-partition caller and stored document.

## Acceptance criteria

1. Implement only the published D4T API and vectors in Common.DataService abstractions, LiteDB, MongoDB, and reusable conformance tests. The fixed `FdrsAnnotationActivationAdmissionV1` purpose/operation and its provider-internal index are the sole D4-named storage capability; no D4 record codec, caller-shaped query, key, writer-exclusion/readiness decision, or product policy enters Common.DataService.
2. Use one provider-native transaction for all declared-partition reads, queries, inserts, replacements, deletes, every declared partition guard, and the exact one-shot activation-admission observation. The operation has no selector arguments, executes the frozen predicate through `fdrs-annotation-activation-admission-v1`, and returns one bit. Successful commit exposes all document changes and next guard versions together and binds the observation fingerprint; every non-success exposes no partial visibility.
3. Enforce canonical declared-partition order, exact declaration, per-operation partition routing, existing `1..3` attempt clamp, deterministic conflicts, cancellation, ambiguous-commit resolution, guard overflow, and every published resource/deadline limit. Reject activation-admission use outside an exact provider-only purpose, second invocation, selector/route substitution, scope/deployment/guard/authority/attempt mismatch, or any disclosure-bearing result before domain mutation.
4. Preserve current partition-prefixed physical IDs and all existing documents. No migration, repartition, copy, shadow projection, dual read, or repair is introduced.
5. Publish exact Common.DataService commit SHA and package/version pins. D4A/D4B consume that immutable predecessor; they do not carry an ambient or floating Common.DataService dependency.

## Validation

- All existing Common.DataService single-partition tests and provider conformance remain green.
- One/two-partition LiteDB/live-Mongo parity for success, fixed activation admission, conflict, cancellation, retry, process interruption, ambiguous commit, guard overflow, undeclared access, reversed input, and N/N+1 resource limits.
- The exact D4T admission vectors prove one provider-only invocation, all four fixed evidence families, one-bit/no-identity results, no variable selector surface, provider-scope/deployment/guard/authority binding, zero-mutation rejections, and observation-bound ambiguous resolution. Provider tests inspect raw storage only after calls; they never infer success from a fixture name or diagnostic.
- Failure injection before/after every document write, each guard CAS, provider commit, acknowledgement, and resolver step proves zero partial visibility.
- Concurrent provider+machine guard conflicts, reversed caller input, process-level races, and deadlock detection prove one deterministic winner.
- Existing FDRS machine-partition state remains byte-identical/readable with no migration.
- Release builds, format, disclosure, secrecy, attribution, scope, diff, clean-worktree, detached Reviewer Integration GO, guarded publication, and independent fetch verification.

## Non-goals

- D4A/D4B domain implementation, writer exclusion/readiness, activation policy, generic append changes, D4C/D4V, product repins, data migration, more than two partitions, any caller-shaped global query, or a general distributed transaction service.

**Priority:** P0 after D4T. **Size:** 8 points. **Contract-first dependency:** SHR-011D4T. **Hardware:** none.
