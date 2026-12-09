# SHR-011D4A lower-maximum exact-proof protocol v1

## State

**Review successor; normative execution remains blocked.** Exact predecessor `27f8cd8601f48c5f946efd76cfb6dae1dfd562f2` received Domain, UX/Security, and Architecture NO-GO. This successor separates legal chain exhaustion from corrupt persisted evidence, adds the last legal append path and D4V closure, replaces polling-only memory proof with OS high-water accounting, and pre-freezes the fixture/pin/resource/reporting boundaries. Candidate `512` remains unapproved. Exploratory harness runs may find harness defects but cannot publish a bound, vectors, or provider handoff.

## Feasibility question

Can exact pinned LiteDB and live MongoDB execute every lower-lane boundary operation with the complete canonical candidate shape while preserving provider parity, atomicity, the `96 MiB` hard operation-memory ceiling, a `30 s` hard local-call deadline, and a `20%` acceptance reserve?

## Frozen execution environment

- Agent-system lane authority: `cefbf2ed3476935d6c8d54152061707eb4689b41`.
- Common.Reports baseline: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService baseline: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- .NET SDK `10.0.301` commit `96856fd726`; runtime `Microsoft.NETCore.App 10.0.9` commit `901ca94124`; target `net9.0`; `win-x64` process architecture.
- OS: Windows 11 Enterprise `10.0.22631`, build `22631`, x64.
- CPU class: Intel Core i7-10850H, six cores/twelve logical processors; visible memory `33,178,736 KiB`.
- GC: workstation GC, concurrent GC enabled, no container or heap hard limit, no runtime GC environment overrides. The harness records and fails on any mismatch.
- LiteDB: exact provider project at the DataService pin.
- MongoDB image ID `sha256:bf46c3fd4f186a3569a6c8d180ee6f55e46cc81e98c0cadaee2f56718c84979f`, repository digest `mongo@sha256:8bb4442761a63a8dda452744082cdac9644b429807eb977b42324a63cef59ca4`, disposable localhost-only single-node replica set.
- Synthetic controlled data only; no product, customer, instrument, runtime, credential, authentication secret, or company dataset.

Any pin mismatch invalidates the run. A later environment requires renewed Architecture acceptance; results do not silently transfer.

## Immutable fixture authority

[`exact-proof-fixture-manifest-v1.txt`](exact-proof-fixture-manifest-v1.txt), exact SHA-256 `6806ebeffa4d32826390c95a1ec908b14260bb58d5891852ea4200aebc6bcea9`, freezes deterministic field patterns, exact family counts, candidate D4V envelope, and encoded-size maxima before a normative run. The generator uses published production FDRS codecs where a DTO exists and the exact candidate D4A CBE-v1 field order/codecs where publication is the subject of proof. Provider BSON/LiteDB bytes never enter logical fingerprints.

Maximum annotation content is exactly `512` occurrences of Unicode scalar `U+10FFFF`; the manifest records the resulting production-codec byte length. Maximum controlled IDs are exactly 128 legal ASCII characters with family-specific prefixes. UUIDs, UTC values, integer boundaries, hashes, and record ordering come only from the deterministic manifest seeds. Test-only row padding is prohibited.

The full target fixture includes:

1. one activation boundary, one provider-state row, four provider slots, one available target fence, one retained sample, and one retained head;
2. exactly `N` manifest entries, complete raw `event-annotation-added` records, and append receipts;
3. exactly `34` complete D3 operation/attempt/header/ledger/quiescence rows;
4. one authenticated D4V Required acknowledgement and one provider-local predecessor mirror;
5. candidate retirement evidence, Evicted head, sample-eviction receipt, retirement receipt, final target fence/state, one Covered attestation, and the final verified mirror shape.

D4V authority/service selection remains a Development gate. For feasibility only, the manifest freezes a product-neutral candidate envelope of at most `4 KiB` each for Required, Covered, and mirror rows and at most `12 KiB` aggregate. If the later reviewed D4V contract exceeds or changes that envelope, this proof is invalid and must be rerun; it cannot constrain D4V by inference.

## Operation matrix

Every case runs three times on each provider in a fresh worker process and fresh measured database: `30` measured local calls total. No case may substitute for another.

### A. Last legal append: retained `511 -> 512`

Seed a legal retained generation-`511` chain. Measure the complete local FDRS compare-and-append transaction that validates the admitted reservation/head/chain and atomically inserts raw record `512`, append receipt `512`, manifest `512`, and retained head `512`. After the measured local call, perform and verify the separate D3 Accepted terminalization. Final state must be one legal `512` chain with no duplicate head/current leaf and exact D3 quiescence.

### B. Permanent product limit: legal `512 -> attempted 513`

Seed a legal retained generation-`512` chain and a prepared unpublished request identity. Measure the authoritative preflight. It must return `LimitExceeded / DoNotRetry / annotation-chain-limit-v1` before any D3 operation or FDRS mutation. No new or replacement identity is created after the result; the prepared unpublished identity remains non-operation state and cannot be submitted or replaced. Byte-identical readback proves the legal `512` chain is unchanged.

### C. Stored over-cap evidence: persisted generation `513`

Seed a deliberately invalid known-v1 generation/count/head/manifest/raw/receipt `513` fixture. Measure bounded validation. It must return `DataIntegrityBlocked / DoNotRetry`, expose only the accepted safe diagnostic boundary, and preserve every byte. It must never return the ordinary chain-limit outcome.

### D. Atomic retirement at retained `N=511`

Measure the complete local retirement call described below at legal retained generation `511`.

### E. Atomic retirement at retained `N=512`

Measure the same complete local retirement call at legal retained generation `512`.

## Complete local retirement call

The measured transaction starts with an available fence, not a pre-acquired Retiring fence. In one serializable call it:

1. validates boundary/state/four slots/available target fence, target eligibility, retained head, Required acknowledgement, and predecessor mirror;
2. atomically acquires the target-level Retiring admission fence and final quiescence/head snapshot in the same CAS domain;
3. reconstructs and validates all `N` manifest entries, raw records, append receipts, and exactly `34` D3 rows in deterministic key order;
4. streams the raw-record-set root without a second aggregate copy;
5. inserts retirement evidence, deletes all `N` raw records, replaces the head with the exact Evicted head, performs sample eviction, inserts the sample-eviction receipt and retirement receipt, and replaces provider state/fence with exact committed bindings;
6. commits all mutations or none.

The local transaction binds the Required intent and predecessor mirror but **does not** write the advanced mirror. After the measured local commit, an external verifier test double appends the exact Covered transition and cumulative gap-free checkpoint root/count. A separate bounded provider call verifies Covered and updates the local mirror. End-to-end acceptance requires Covered plus mirror verification; unavailable, contradictory, missing, or gapped verifier evidence fails the case. External finalization and mirror-update timings/resources are reported separately and cannot reduce the local-call peak.

## Pre-frozen resource ceilings

The harness fails before execution if its generated manifest exceeds any ceiling.

| Case | Page queries | Point reads | Writes | Deletes | Stored target payload | Decoded payload | Provider transaction material |
|---|---:|---:|---:|---:|---:|---:|---:|
| Append `511 -> 512` | `<=7` | `<=11` | `4` | `0` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| Limit `512 -> 513` | `0` | `<=11` | `0` | `0` | `<=8 MiB` | `<=1 MiB` | `<=1 MiB` |
| Corrupt stored `513` | `<=2` | `<=11` | `0` | `0` | `<=8 MiB` | `<=8 MiB` | `<=8 MiB` |
| Retirement `511/512` | `<=7` | `11` | `7` | exact `N` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| Covered/mirror phase | `0` | `<=2` | `1` | `0` | `<=12 KiB` D4V envelope | `<=12 KiB` | `<=16 KiB` |

Document count and payload-byte totals by family are immutable manifest inputs, not post-run observations used to widen bounds. Any exceeded count/byte/operation ceiling is a failed proof requiring protocol review.

## Database setup and cache state

Seeding occurs in a separate setup process that exits after schema/fixture verification and durable flush. The measured worker never seeds or mutates warm-up data.

- LiteDB: the measured worker opens the closed seeded file through a new provider instance. Provider/object caches are cold. OS file-cache state is not assumed or used to relax the deadline; the evidence report records it as uncontrolled host state.
- MongoDB: setup uses a unique database on a disposable volume, then the replica-set container is restarted and primary readiness re-established before the measured worker connects. This clears the provider/server process cache while preserving the seeded database.

Before its measured call, each worker executes the same code paths against a separate two-row warm-up database, disposes that store, performs two blocking compacting generation-2 collections with finalizer waits, opens the already-seeded measured database, validates pins, and records baselines. Pre-measurement warm-up peaks are conservatively retained by the high-water counter and can only make a run fail, never pass incorrectly.

## Peak memory and deadline measurement

Polling is diagnostic only. The normative worker is assigned to a dedicated Windows Job Object. `PeakProcessMemoryUsed` from `JobObjectExtendedLimitInformation` is the authoritative committed-memory high-water mark; `Process.PeakWorkingSet64` is a second high-water guard. The operation-memory value is the greater of:

- job peak process commit minus post-warm-up `PrivateMemorySize64` baseline; and
- process peak working set minus post-warm-up `WorkingSet64` baseline.

Negative deltas clamp to zero. Because the OS counters are lifetime high-water values, pre-baseline peaks may overstate the operation but cannot hide a transient peak. Sampled `GC.GetTotalMemory(false)`, current private memory, working set, and cumulative allocation are diagnostics only.

Before any provider run, a separate calibration worker allocates, page-touches, and immediately releases a `64 MiB` buffer between sampler ticks. The job high-water delta must report at least `60 MiB`; otherwise the entire run set is invalid. Failure to create/query the dedicated job object, including nested-job restriction, invalidates the run.

The local measured interval starts immediately before the complete provider API call and stops immediately after it returns. Every local call must use at most `80,530,636` bytes (`76.8 MiB`) authoritative memory and `24.000 s`, preserving `20%` reserve below the hard `96 MiB`/`30.000 s` limits. Covered finalization and mirror update each receive separately reported `4.000 s` and `8 MiB` acceptance ceilings.

## Repetition and pass rule

Run three measured repetitions for each of five cases on both providers. Report every run; no mean, median, outlier removal, retry substitution, or cross-run baseline reuse is permitted. A crash, timeout, cancellation, pin mismatch, cache/setup mismatch, unverifiable final state, or exceeded resource ceiling is a failure. The maximum observation controls.

A complete pass may send candidate `512` to revised-contract/four-role acceptance; it does not itself publish the bound. Any failure returns to renewed Product, Domain, UX/Security, and Architecture selection. The harness must not try another maximum or activate D4P automatically.

## Evidence disclosure allowlist

Committed evidence may contain only:

- opaque run ID, provider name/version/digest, case, repetition, exact source pins, and approved host/runtime class above;
- per-family document count and encoded byte totals;
- typed result/reason, elapsed times, high-water/diagnostic memory counters, cumulative allocation, operation counts/bytes, and final-state booleans;
- fixture/generator/executable/result SHA-256 values;
- aggregate min/max summaries and cleanup confirmation.

Do not commit host/user names, absolute paths, endpoints, connection strings, credentials, test authentication bytes, raw DTO/content payloads, stack traces, database files, container IDs, or topology beyond the approved localhost single-node class. Raw artifacts remain in the ignored spike directory and are removed after independent review or preserved only in a controlled evidence location named by the reviewer.

## Required publication evidence

- exact immutable fixture manifest and hashes;
- job-object calibration output;
- all `30` local-call result records plus Covered/mirror phase records;
- exact post-state/byte-identity verification for every case;
- source/runtime/container pins and mismatch checks;
- disposable Mongo creation/restart/removal evidence;
- `git diff --check`, clean-worktree, and no-product-source-change evidence;
- final spike verdict: `VALIDATED`, `PARTIAL`, or `INVALIDATED`.

## Non-goals

- Production contracts or provider implementation.
- Immutable vector publication.
- Selecting/building the D4V authority or service.
- Posture-B governance/security ratification.
- Hardware, DHS product, Common.DataService interface, or dependency-pin changes.
