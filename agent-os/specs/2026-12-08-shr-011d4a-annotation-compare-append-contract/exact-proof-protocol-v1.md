# SHR-011D4A lower-maximum exact-proof protocol v1

## State

**Second review successor; normative execution remains blocked.** Exact predecessor `ec266b56d40efcf5030a8bc06ab79c6690ca29e4` closed the prior operation/state-machine defects but received Domain, UX/Security, and Architecture NO-GO on runtime identity, independently generative fixtures, low-cardinality coverage, cache posture, provider evidence instrumentation, and precommitted-memory detection. This successor closes those protocol defects. Candidate `512` remains unapproved. Exploratory harness runs may find harness defects but cannot publish a bound, vectors, or provider handoff.

## Feasibility question

Can exact pinned LiteDB and live MongoDB execute every lower-lane boundary operation with the complete canonical candidate shape while preserving provider parity, atomicity, the `96 MiB` hard operation-memory ceiling, a `30 s` hard local-call deadline, and a `20%` acceptance reserve?

## Frozen execution environment

- Agent-system lane authority: `cefbf2ed3476935d6c8d54152061707eb4689b41`.
- Common.Reports baseline: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService baseline: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- .NET SDK `10.0.301` commit `96856fd726`; effective runtime `Microsoft.NETCore.App 9.0.17` commit `f2c8152eed158e72950025393fde498c90a57a6b`; target `net9.0`; `win-x64` process architecture. `Environment.Version`, loaded `System.Private.CoreLib` product version, target framework, and process architecture must match before setup or measurement; major roll-forward is prohibited.
- OS: Windows 11 Enterprise `10.0.22631`, build `22631`, x64.
- CPU class: Intel Core i7-10850H, six cores/twelve logical processors; visible memory `33,178,736 KiB`.
- GC: workstation GC, concurrent GC enabled, no container or heap hard limit, no runtime GC environment overrides. The harness records and fails on any mismatch.
- LiteDB: exact provider project at the DataService pin.
- MongoDB image ID `sha256:bf46c3fd4f186a3569a6c8d180ee6f55e46cc81e98c0cadaee2f56718c84979f`, repository digest `mongo@sha256:8bb4442761a63a8dda452744082cdac9644b429807eb977b42324a63cef59ca4`, disposable localhost-only single-node replica set.
- Synthetic controlled data only; no product, customer, instrument, runtime, credential, authentication secret, or company dataset.

Any pin mismatch invalidates the run. A later environment requires renewed Architecture acceptance; results do not silently transfer.

## Immutable fixture authority

[`exact-proof-fixture-manifest-v1.txt`](exact-proof-fixture-manifest-v1.txt), SHA-256 `59fefc8b2fe89284b8356f0af33291376fdb6140ec383d1c4bda6d5d536a074b`, freezes deterministic field recipes, per-case `0/1/2/511/512/513` counts, Empty/Bound slot shapes, heterogeneous D3 evidence, exact candidate D4V shapes, and encoded-size maxima before a normative run. The reviewed [`exact-proof-harness-v1.cs`](exact-proof-harness-v1.cs), SHA-256 `8fa41d3281256c972082213a15db4487695bef016691eb4c8c58b6f6e6abb159`, and [`exact-proof-harness-v1.csproj`](exact-proof-harness-v1.csproj), SHA-256 `67d491128869fce0d2a967579589aea4a6fc7761cb5433cb56c6c52ff739c417`, are immutable inputs. Their committed [`--describe` output](exact-proof-fixture-v1.json) has SHA-256 `173d41715daaaa2e1809cbff2f49726c75d32083a8a9710fac663c6f0404d732`. A hash or regenerated-output mismatch invalidates the run. The generator uses published production FDRS codecs where a DTO exists and the exact candidate D4A CBE-v1 field order/codecs where publication is the subject of proof. Provider BSON/LiteDB bytes never enter logical fingerprints.

Maximum annotation content is exactly `512` occurrences of Unicode scalar `U+10FFFF`; the manifest records the resulting production-codec byte length. Maximum controlled IDs are exactly 128 legal ASCII characters with family-specific prefixes. UUIDs, UTC values, integer boundaries, hashes, and record ordering come only from the deterministic manifest seeds. Test-only row padding is prohibited.

The full target fixture includes:

1. one activation boundary, one provider-state row, four provider slots, one available target fence, one retained sample, and one retained head;
2. exactly `N` manifest entries, complete raw `event-annotation-added` records, and append receipts;
3. exactly `34` complete D3 rows: one operation header, `32` attempts, and one operation-epoch/quiescence row, plus point-read pointer/current-ledger roots used to attest that set;
4. one authenticated D4V Required acknowledgement and one provider-local predecessor mirror;
5. candidate retirement evidence, Evicted head, sample-eviction receipt, retirement receipt, final target fence/state, one Covered attestation, and the final verified mirror shape.

D4V authority/service selection remains a Development gate. For feasibility only, the manifest freezes a product-neutral candidate envelope of at most `4 KiB` each for Required, Covered, and mirror rows and at most `12 KiB` aggregate. If the later reviewed D4V contract exceeds or changes that envelope, this proof is invalid and must be rerun; it cannot constrain D4V by inference.

## Operation matrix

Every case runs three times on each provider under each of the two cache postures below, in a fresh worker process and fresh measured database: `96` measured local calls total. No case or cache posture may substitute for another.

### A. Last legal append: retained `511 -> 512`

Seed a legal retained generation-`511` chain. Measure the complete local FDRS compare-and-append transaction that validates the admitted reservation/head/chain and atomically inserts raw record `512`, append receipt `512`, manifest `512`, and retained head `512`. After the measured local call, perform and verify the separate D3 Accepted terminalization. Final state must be one legal `512` chain with no duplicate head/current leaf and exact D3 quiescence.

### B. Permanent product limit: legal `512 -> attempted 513`

Seed a legal retained generation-`512` chain and a prepared unpublished request identity. Measure the authoritative preflight. It must return `LimitExceeded / DoNotRetry / annotation-chain-limit-v1` before any D3 operation or FDRS mutation. No new or replacement identity is created after the result; the prepared unpublished identity remains non-operation state and cannot be submitted or replaced. Byte-identical readback proves the legal `512` chain is unchanged.

### C. Stored over-cap evidence: persisted generation `513`

Seed a deliberately invalid known-v1 generation/count/head/manifest/raw/receipt `513` fixture. Measure bounded validation. It must return `DataIntegrityBlocked / DoNotRetry`, expose only the accepted safe diagnostic boundary, and preserve every byte. It must never return the ordinary chain-limit outcome.

### D. Atomic retirement at retained `N=0`

Measure the complete local retirement call for a retained target with zero annotation generations and exact zero-chain/virgin-head sentinels.

### E. Atomic retirement at retained `N=1`

Measure the complete local retirement call at legal retained generation `1`.

### F. Atomic retirement at retained `N=2`

Measure the complete local retirement call at legal retained generation `2`.

### G. Atomic retirement at retained `N=511`

Measure the complete local retirement call described below at legal retained generation `511`.

### H. Atomic retirement at retained `N=512`

Measure the same complete local retirement call at legal retained generation `512`.

## Complete local retirement call

The measured transaction starts with an available fence, not a pre-acquired Retiring fence. In one serializable call it:

1. validates boundary/state/four slots/available target fence, target eligibility, retained head, Required acknowledgement, and predecessor mirror;
2. atomically acquires the target-level Retiring admission fence and final quiescence/head snapshot in the same CAS domain;
3. reconstructs and validates all `N` manifest entries, raw records, append receipts, and exactly `34` D3 rows in deterministic key order;
4. streams the raw-record-set root without a second aggregate copy;
5. inserts retirement evidence, deletes all `N` raw records, replaces the head with the exact Evicted head, performs sample eviction, inserts the sample-eviction receipt and retirement receipt, and replaces provider state/fence with exact committed bindings;
6. commits all mutations or none.

The local transaction binds the Required intent and predecessor mirror but **does not** write the advanced mirror. After the measured local commit, an external verifier test double performs one separately measured one-write append of the exact Covered transition and cumulative gap-free checkpoint root/count. A second separately measured one-write provider call verifies Covered and updates the local mirror. Each phase independently must remain within `4.000 s` and `8 MiB`; they cannot share or average a budget. End-to-end acceptance requires both phases plus final verification; unavailable, contradictory, missing, or gapped verifier evidence fails the case. External finalization and mirror-update resources cannot reduce the local-call peak.

## Pre-frozen resource ceilings

The harness fails before execution if its generated manifest exceeds any ceiling.

| Case | Page queries | Point reads | Writes | Deletes | Stored target payload | Decoded payload | Provider transaction material |
|---|---:|---:|---:|---:|---:|---:|---:|
| Append `511 -> 512` | `<=7` | `<=11` | `4` | `0` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| Limit `512 -> 513` | `0` | `<=11` | `0` | `0` | `<=8 MiB` | `<=1 MiB` | `<=1 MiB` |
| Corrupt stored `513` | `<=2` | `<=11` | `0` | `0` | `<=8 MiB` | `<=8 MiB` | `<=8 MiB` |
| Retirement `0/1/2/511/512` | `<=7` | `<=14` | `7` | exact `N` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| Covered append | `0` | `<=1` | `1` | `0` | exact manifest shape, `<=4 KiB` | `<=4 KiB` | `<=8 KiB` |
| Verified mirror update | `0` | `<=5` | `1` | `0` | exact manifest shapes, aggregate `<=12 KiB` | `<=12 KiB` | `<=16 KiB` |

Document count and payload-byte totals by family are immutable manifest inputs, not post-run observations used to widen bounds. Any exceeded count/byte/operation ceiling is a failed proof requiring protocol review.

## Provider evidence instrumentation

Logical query, point-read, insert, replace, and delete counts come from a reviewed counting wrapper around the exact `IStorageTransaction` instance supplied by each pinned provider. Logical transaction bytes are the sum of encoded `StorageDocument.Payload` bytes crossing that wrapper, with document IDs/index scalars counted by their canonical encoded byte length. Independent final-state enumeration recomputes family counts and bytes; disagreement fails the run.

For MongoDB, a pinned `CommandStartedEvent` subscriber additionally records redacted command type, command count, and `command.ToBson().Length`; no command payload is committed. For LiteDB, the wrapper counts calls at `LiteDbTransactionalDocumentStore.Transaction`, and before/after file length plus independent post-state enumeration are recorded. These provider-specific values are evidence, not alternate limits; a wrapper/provider discrepancy, hidden retry, or unclassified command fails the case. The evidence report hashes the exact wrapper/provider source files.

## Database setup and cache state

Seeding occurs in a separate setup process that exits after schema/fixture verification and durable flush. The measured worker never seeds or mutates warm-up data.

- **Warm posture:** after setup durability/closure, a separate preparer deterministically reads every measured family/key in final query order, exits, and the measured worker opens the same database. This is a reproducible fully warmed OS/server-cache posture.
- **Cold posture:** a controlled disposable VM is restored to the same named clean snapshot, the already-built immutable fixture is attached without prior guest access, and the measured worker is the first process to open/read it. Mongo uses a freshly started pinned replica-set VM/container and attached seeded volume; LiteDB uses the attached closed seeded file. Snapshot ID/hash, attachment hash, boot counter, and first-open proof are evidence. A local host reboot or best-effort cache purge is not a substitute.

Every case runs in both postures and the larger elapsed/memory observation controls. If the controlled cold VM/snapshot is unavailable, evidence is `PARTIAL` and cannot approve `512`; warm-only results do not prove the deadline.

JIT/provider warm-up executes in a separate process that exits. The fresh measured worker performs no setup/warm-up mutation, opens only the seeded measured database, validates pins, performs two blocking compacting generation-2 collections with finalizer waits, and records baselines. Startup/JIT work that occurs inside the measured provider call remains counted.

## Peak memory and deadline measurement

The normative worker is assigned to a dedicated Windows Job Object. The authoritative operation-memory value is the greatest of:

- job peak process commit minus post-warm-up `PrivateMemorySize64` baseline; and
- process peak working set minus the pre-call `WorkingSet64` baseline;
- a dedicated `1 ms` managed-live sampler's maximum `GC.GetTotalMemory(false)` minus its pre-call baseline; and
- an explicit native-buffer ownership ledger. Source audit at the exact Common.DataService/Common.Reports pins must prove the measured provider path has no unledgered `Marshal`, `NativeMemory`, `unsafe`, or P/Invoke allocation. Mongo driver command buffers are managed; socket/runtime native growth remains covered by the OS high-water guards.

Negative deltas clamp to zero. Because OS counters are lifetime high-water values, pre-baseline peaks may overstate the operation. Cumulative managed allocation remains a separately frozen throughput guard of `24 GiB` per local call; exceeding it fails even when peak live memory passes, but it is not misreported as simultaneous working memory.

Before any provider run, two separate calibration workers must pass. The first allocates, page-touches, and immediately releases a newly committed `64 MiB` buffer; Job Object high-water must report at least `60 MiB`. The second precommits/resides a `64 MiB` managed arena before baseline, releases it without compacting the segment, then allocates/page-touches/holds a second `64 MiB` buffer for `25 ms` during the measured interval; the managed-live guard must report at least `60 MiB` even if OS commit does not grow. Failure of either calibration or the dedicated Job Object invalidates the run.

The local measured interval starts immediately before the complete provider API call and stops immediately after it returns. Every local call must use at most `80,530,636` bytes (`76.8 MiB`) authoritative memory and `24.000 s`, preserving `20%` reserve below the hard `96 MiB`/`30.000 s` limits. Covered finalization and mirror update each receive separately reported `4.000 s` and `8 MiB` acceptance ceilings.

## Repetition and pass rule

Run three measured repetitions for each of eight cases on both providers under both cache postures. Report every run; no mean, median, outlier removal, retry substitution, or cross-run baseline reuse is permitted. A crash, timeout, cancellation, pin mismatch, cache/setup mismatch, instrumentation discrepancy, unverifiable final state, or exceeded resource ceiling is a failure. The maximum observation controls.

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
- all `96` local-call result records plus the separately gated Covered and mirror phase records for every retirement case;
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
