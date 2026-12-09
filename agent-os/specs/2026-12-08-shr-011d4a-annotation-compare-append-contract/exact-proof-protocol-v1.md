# SHR-011D4A lower-maximum exact-proof protocol v1

## State

**Review candidate; not yet normative.** Published lane-selection authority `cefbf2ed3476935d6c8d54152061707eb4689b41` sends candidate `512` to revised D4A proof. This protocol freezes the proposed measurement method and complete transaction workload for Product, Domain, UX/Security, and Architecture review. Exploratory runs may validate the harness, but no result publishes `512`, authorizes vectors, or permits D4B/D4C work until this protocol and the revised D4A contract receive exact-SHA Structural GO.

## Feasibility question

Can exact pinned LiteDB and live MongoDB execute the complete lower-lane D4 retirement transaction at legal boundaries `511` and `512`, and reject `513` before mutation, while preserving provider parity, atomicity, the `96 MiB` operation-memory ceiling, a `30 s` hard deadline, and a `20%` safety reserve?

## Immutable source and runtime pins

- Agent-system lane authority: `cefbf2ed3476935d6c8d54152061707eb4689b41`.
- Common.Reports baseline: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService baseline: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Target framework: `net9.0`; SDK: exact `10.0.301`.
- LiteDB: the exact provider project at the DataService pin.
- MongoDB: the exact provider project at the DataService pin against a disposable localhost-only single-node replica set. The container image ID and repository digest are recorded in the evidence report before a normative run.
- Synthetic controlled data only. No product, customer, instrument, runtime, credential, or company dataset may enter the harness.

The disposable source tree, generated fixture manifest, executable, and result files are SHA-256 hashed in the evidence report. Spike source stays outside production repositories and is not mergeable implementation.

## Complete full-shape fixture

Every measured target uses one provider scope, one retained sample target, maximum legal controlled-ID lengths, maximum legal UTC/integer values that do not trigger a separate boundary, nonzero UUIDs, and maximum legal annotation content of `512` Unicode scalar values. Data is encoded through the published production codecs where a published DTO exists and through the exact candidate D4A CBE-v1 field order/codecs where D4 DTO publication is the subject of the proof. Provider BSON/LiteDB bytes never enter logical fingerprints.

The fixture contains and validates all of these families; omission makes the run non-normative:

1. one immutable D4 activation boundary, one provider-state row, four provider slots, and one target-level `Retiring` fence bound to the exact operation;
2. the complete retained sample and target-eligibility evidence, including the authoritative sample-eviction row/receipt shape;
3. one legal retained annotation head;
4. exactly `N` canonical annotation manifest entries;
5. exactly `N` complete raw `event-annotation-added` FDRS records using maximum legal content and bindings;
6. exactly `N` complete append receipts bound to their records and D4 acceptance evidence;
7. the complete bounded D3 operation/attempt/header/ledger/quiescence evidence required by the accepted D4A transaction, up to the published family maximum;
8. one authenticated D4V `Required` intent acknowledgement and one provider-local checkpoint-mirror predecessor binding;
9. the candidate retirement evidence, Evicted head, sample-eviction mutation, retirement receipt, updated target fence/state, and updated provider-local D4V mirror written by one serializable transaction.

The harness computes canonical keys, every fingerprint/root, chain linkage, and exact replay identity before measurement. It re-attests them inside the measured transaction. Test-only padding is prohibited. Byte counts come from the complete encoded DTOs, not the former `16 KiB` surrogate row.

## Exact measured operation

For `N = 511` and `N = 512`, one serializable transaction must:

1. point-read and validate boundary/state/four slots/target fence, target eligibility, retained head, Required intent, and local checkpoint mirror;
2. reconstruct and validate all `N` manifest entries, raw records, append receipts, and bounded D3 evidence in deterministic key order;
3. compute the ordered raw-record-set root by streaming without a second aggregate copy;
4. insert retirement evidence;
5. delete all `N` raw annotation records;
6. replace the retained head with the exact Evicted head;
7. perform authoritative sample eviction and write its receipt/evidence;
8. insert the downstream retirement receipt;
9. replace the target fence/state and provider-local D4V mirror with the exact committed bindings.

The transaction either commits every mutation or none. Post-transaction verification is outside the measured interval and must prove zero live raw rows plus exact evidence/head/sample/receipt/fence/mirror state.

For `N = 513`, the transaction reads only the bounded index/key material required to establish over-capacity, returns `LimitExceeded / DoNotRetry / annotation-chain-limit-v1` before D3 or retirement mutation, and leaves all `513` raw rows and every other row byte-identical. It must not decode or hash row `513` as accepted evidence. Post-transaction verification proves no evidence, receipt, Evicted head, sample eviction, fence transition, D4V mirror transition, D3 operation, or replacement identity.

## Measurement method

Each provider/boundary/repetition runs in a fresh OS process and fresh database. A separate two-row warm-up database exercises provider initialization, schema creation, query, replace, delete, insert, commit, and rollback paths. The measured database is then seeded, and the process performs two forced blocking compacting generation-2 collections with finalizer waits before taking baselines.

The measured interval starts immediately before the transaction API call and stops immediately after it returns. A dedicated sampler records every `5 ms`:

- `GC.GetTotalMemory(false)`;
- `Process.PrivateMemorySize64`;
- `Process.WorkingSet64` as a diagnostic only.

The authoritative operation-memory value is the greater of:

- peak managed live-memory increase over the post-warm-up baseline; and
- peak process-private-memory increase over the post-warm-up baseline.

Negative deltas clamp to zero. Cumulative allocation and working-set delta are recorded but are not pass/fail metrics. Post-transaction state verification occurs after sampling stops and cannot reduce or replace an observed peak.

Run exactly three measured repetitions for each of `511`, `512`, and `513` on each provider: `18` fresh-process measurements total. Report every run; no mean, median, outlier removal, retry substitution, or cross-run baseline reuse is permitted. A crashed, timed-out, canceled, or unverifiable run is a failure.

## Acceptance gates

Every one of the `18` measurements must pass all applicable gates:

1. `511` and `512` commit atomically and exact readback passes.
2. `513` returns the exact permanent chain-limit result before mutation and byte-identical readback passes.
3. Authoritative operation memory is at most `80,530,636` bytes (`76.8 MiB`), preserving a `20%` reserve below the hard `96 MiB` ceiling of `100,663,296` bytes.
4. Elapsed transaction time is at most `24.000 s`, preserving a `20%` reserve below a `30.000 s` hard deadline.
5. Encoded row, aggregate stored/decoded bytes, query count, document reads, writes, deletes, and provider transaction bytes remain within the revised D4A bounds recorded by the harness.
6. LiteDB and MongoDB return the same typed result and equivalent canonical final state at every boundary.

The maximum observed repetition controls. A pass may freeze candidate `512` for revised-contract review; it does not itself publish the bound. Any failure returns to renewed Product, Domain, UX/Security, and Architecture selection. The harness must not try another maximum or activate D4P automatically.

## Required evidence report

The committed planning report records:

- exact source/runtime/container/host pins and hashes;
- generated logical DTO counts and encoded byte totals by family;
- all 18 raw result lines;
- per-run typed result, elapsed time, authoritative/diagnostic memory, cumulative allocation, reads/writes/deletes/query count, transaction bytes, and final-state proof;
- min/max summary without suppressing any run;
- disposable Mongo creation/removal evidence;
- `git diff --check`, clean-worktree, and no-product-source-change evidence;
- final spike verdict: `VALIDATED`, `PARTIAL`, or `INVALIDATED`.

## Non-goals

- Production D4 contracts or provider implementation.
- Immutable vector publication.
- D4V authority/service selection.
- Posture-B governance/security ratification.
- Hardware, DHS product, Common.DataService interface, or dependency-pin changes.
