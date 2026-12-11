# SHR-011D4A lower-maximum exact-proof protocol v1

## State

**Seeded local-restart successor; normative execution remains blocked.** Unanimously reviewed local-Mongo topology/attestor authority `92def652000aeca0b9a63c85e7dd807f181f2444` was published at `fb3d6ec6e5ac1dd1a136f7ca7b166437608acb86`. The exact Windows local-service single-node MongoDB topology remains the only normative Mongo topology; Docker/container Mongo remains exploratory-only. This successor freezes the stopped-service synthetic Mongo attachment and all eight case/database/logical-state/D4V bindings, and replaces the former VM posture with the production-like `local-restart-verified` posture. The Product Owner explicitly accepts its reduced scope: restore verification reads the complete live file set and MongoDB service recovery plus read-only topology attestation occur before the target operation, so it is not evidence for empty OS cache, first file access, or the first database command. It is evidence only for the target application operation after a fully verified local restore/restart on the shipping-like host. No VM is required. Candidate `512` remains unapproved. No normative matrix, bound, vectors, or provider handoff may be published until Domain, UX/Security, and Architecture independently accept this scope and the reviewed local restore evidence.

## Feasibility question

Can exact pinned LiteDB and live MongoDB execute every lower-lane boundary operation with the complete canonical candidate shape while preserving provider parity, atomicity, the `96 MiB` hard operation-memory ceiling, a `30 s` hard local-call deadline, and a `20%` acceptance reserve?

## Frozen execution environment

- Agent-system lane authority: `cefbf2ed3476935d6c8d54152061707eb4689b41`.
- Common.Reports baseline: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService baseline: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- .NET SDK `10.0.301` commit `96856fd726`; effective runtime `Microsoft.NETCore.App 9.0.17` commit `f2c8152eed158e72950025393fde498c90a57a6b`; target `net9.0`; `win-x64` process architecture. `Environment.Version`, loaded `System.Private.CoreLib` product version, target framework, and process architecture must match before setup or measurement; major roll-forward is prohibited.
- OS: Windows 11 Enterprise `10.0.22631`, build `22631`, x64.
- CPU class: Intel Core i7-10850H, six cores/twelve logical processors; visible memory `33,178,736 KiB`.
- GC: workstation GC, concurrent GC enabled, no process/container heap hard limit and no runtime GC environment overrides. MongoDB runs as the reviewed native Windows service, not in a container. The harness records and fails on any mismatch.
- LiteDB: exact provider project at the DataService pin.
- MongoDB is the locally installed Windows service `MongoDB`, version `9.0.9`, configured as a localhost-only single-node replica set so the required multi-document transactions are available. The reviewed installer is `mongodb-windows-x86_64-9.0.9-signed.msi` (`0400f920eb5ef3c187cc9ba8a95680049c4b97de8a03bc8673c435db3128da4e`); `mongod.exe` is `8a3fe3ee33999bee35553e7c1862f4ceff4e4591d5727ac8c66a9cf4a9e25c0b`; the service is Automatic under the hashed `NetworkService` account class; and [`mongod-local-replica-set-v1.cfg`](mongod-local-replica-set-v1.cfg) (`94a4e0449e7bdde5fe15b16bc9f6b2632c91611202c6bdb11af030016b71c48c`) freezes `wiredTiger`, replica set `d4a-proof-rs0`, `127.0.0.1`, and port `27017`. The service command must equal the reviewed three-token form `"<reviewed mongod.exe>" --config "<reviewed mongod.cfg>" --service`; any extra command-line argument or override fails. The pinned [`initialize-mongodb-local-replica-set-v1.cs`](initialize-mongodb-local-replica-set-v1.cs) (`930e12d1e35b1b5dec2498be505fcd8a6e2c6fe9ab33e732195656f35a5b9485`) and [project](initialize-mongodb-local-replica-set-v1.csproj) (`1bd97cff28311e53bfa69d00ac46f5a8be2eea54d8ea92b727705783aa192dae`) are one-time setup/validation artifacts: they initialize or re-attest the exact topology and prove a disposable two-collection transaction. They are not invoked by a normative proof run and make no authority claim about the pre-install or pre-configuration predecessor. The normative runner instead invokes the hash-pinned, read-only single-file [`attest-mongodb-local-topology-v1.cs`](attest-mongodb-local-topology-v1.cs) (`c9d0aabc2cb50a97b3aef57d582fa91d13ec790262c513c08515889093cf6b1d`) and [project](attest-mongodb-local-topology-v1.csproj) (`cf2f5c6783a1609b259ba181d4527de0c5064b5787cebdc1d4af6dd1efd646bc`). The project disables Git source-revision stamping with `IncludeSourceRevisionInInformationalVersion=false`. From the directory containing that project, SDK `10.0.301` must publish it into a new empty output directory with exactly `dotnet publish .\attest-mongodb-local-topology-v1.csproj --configuration Release --runtime win-x64 --self-contained false --property:PublishSingleFile=true --output <empty-reviewed-output-directory> --nologo`; repeated publishes inside the checkout and from the same two reviewed files outside any Git checkout produce ProductVersion `1.0.0` and executable SHA-256 `0ab6b654aca4d9386af83ef04d602ae3f087aab05898c4dc586ea5dff3bfdfaa`. It reads, but never mutates, live configuration/status/options and requires exactly one configured/status member, member `_id=0`, host/name `127.0.0.1:27017`, self `PRIMARY`, `wiredTiger`, and the reviewed effective replica-set/bind/port. Its canonical live-topology digest is `03a37b1439f7683eece724b62e51845c87a27ad38cf2ea0ef62d528765cd960b`; the runner binds that digest into both deployment identity and cache proof for every warm run and after every local-restart service start. The runner also requires the listener-owning PID to equal the reviewed service PID and enumerates that PID's complete TCP listener set: exactly one listener, `127.0.0.1:27017`, is permitted. The reviewed installer hash remains part of the deployment identity. Any Docker/container-hosted MongoDB evidence is exploratory only.
- Mongo seeded attachment: [`mongodb-seeded-data-plan-v1.json`](mongodb-seeded-data-plan-v1.json) (`3faad0b133fb7cfda2e89d3ed3504ada5d05dfde3c861da3261f6e6a98fa6edc`) fixes the eight case/database/logical-state/Required-log identities. Hash-pinned [`generate-mongodb-seeded-data-manifest-v1.ps1`](generate-mongodb-seeded-data-manifest-v1.ps1) (`0bffd21bcf51bd797aed193ceadb0aeac128be3c0f1842f7ccb06079adca9293`) requires the service stopped and emits [`mongodb-seeded-data-manifest-v1.json`](mongodb-seeded-data-manifest-v1.json) (`40b90623a96925b948468251e5dd594152c3472d010ece62bc021fd6e58fb525`, `232,021` bytes). The manifest binds `597` stopped-service WiredTiger files totaling `237,257,807` bytes through ordered root `f1485a1be11792858556493347a6074ebffc7bc506233a3bf5b8d3a1237a72a9`, plus the five deterministic retirement Required logs. It contains only synthetic database names, relative file paths, byte lengths, hashes, and fixture metadata. It was regenerated byte-identically from the separately staged clean-shutdown attachment. The reviewed local restore step supplies that exact attachment before every local-restart call; repetitions `1/2/3` never reuse mutated state. Seeded Required-log files are immutable authority: before each Mongo retirement repetition, the controller verifies the manifest length/hash, creates a new per-call working copy with create-new semantics, verifies that copy before handoff, gives only the working copy to the measured runner, and re-attests the strict-child/non-reparse seed source unchanged after the call. Phase evidence binds the seed file/hash and the working copy's initial/final hashes. Final aggregation requires those exact fields only on all `15` restart-Mongo retirement coordinates, proves `15` unique exact state-root working-copy paths, re-attests all manifest-mapped seed sources, and re-hashes each still-present working copy to its recorded final SHA-256. The restore step intentionally enumerates and hashes the complete staged and post-swap live data directories before service startup; those reads are part of the declared `local-restart-verified` posture and may warm OS cache.
- Synthetic controlled data only; no product, customer, instrument, runtime, credential, authentication secret, or company dataset.

Any pin mismatch invalidates the run. A later environment requires renewed Architecture acceptance; results do not silently transfer.

## Reproducible executable

Build only against the exact detached dependency pins:

```powershell
dotnet build .\\exact-proof-harness-v1.csproj -c Release `
  -p:CommonDataServiceRoot=C:\\Git\\Common.DataService-shr011d3 `
  -p:CommonReportsRoot=C:\\Git\\Common.Reports
```

The named worktrees must resolve to Common.DataService `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` and Common.Reports `a000f3e7e044826ab42b64b170fe7b4c4059eea7`. A bare build is invalid because the project intentionally has no ambient dependency-root fallback.

Execution is explicit and fail-closed: `--mode=setup` seeds, verifies the immutable logical root, durably writes and rereads distinct D4V predecessor and authenticated Required frames for retirement cases, closes, and exits. The committed cache runner invokes `--mode=prepare` for warm runs or validates externally reviewed restored-attachment evidence for local-restart runs, verifies the reviewed Windows MongoDB service installation, exclusive listener, and hash-pinned read-only live topology attestation when Mongo is selected, writes the bound cache proof, and directly launches and waits for the fresh `--mode=measure` worker without exiting. For Mongo it parses only the reviewed manifest file and requires the exact selected case/count/database/logical-root/Required-log tuple. The worker verifies the proof, database identity, local-service deployment and live-topology evidence, and exact Required-log hash before the local call. `--mode=combined` is exploratory and reports `protocol_candidate=exploratory-non-normative`; it can never contribute a normative record.

## Immutable fixture authority

[`exact-proof-fixture-manifest-v1.txt`](exact-proof-fixture-manifest-v1.txt) (`f7204cede72a7d208efb92f7a12f04ddd6cb341ec062ff6aa2f0b629ca513624`), its regenerated [`--describe` output](exact-proof-fixture-v1.json) (`923731141595554a7a2e32a22b9dbe8794572573f99c1d0563aee07ef76c0cd1`), the reviewed [`exact-proof-harness-v1.cs`](exact-proof-harness-v1.cs) (`4aa2f1e9f551d6c8599b384ec7a58a2641179f99fc14d0a3fda87bab0e25d8cd`), [`exact-proof-harness-v1.csproj`](exact-proof-harness-v1.csproj) (`5348d530a5e414eae19197a15d8e03448d7a6c5dabb3b6e8cf3d3b281f808eaf`), committed [cache runner](exact-proof-cache-runner-v1.ps1) (`e0efb05f2bd8f7c71488783515f07caa515b5e571387d2a39c8bcfedfb91e027`), reviewed [cache configuration](exact-proof-cache-config-v1.json) (`09c1d52aa92cc5719432d5ad634516d5531955ce70a950c48fd97e9a02a65375`), reviewed [matrix controller](exact-proof-matrix-controller-v1.ps1) (`bb241992439b7ac50b567375c2317507b4597bb07398291293b2e9689f004464`), hash-pinned recoverable [local restore script](restore-mongodb-seeded-data-v1.ps1) (`d77f07f336e9d4f7e2685ad2e5c2cab00eb765f08f67182ab2401c9fb3b7aff8`), and hash-pinned [weakened-ACL negative verifier](verify-mongodb-restore-acl-negative-v1.ps1) (`595ad546511fa85438a54f620eb79faeac37f05a526baf879f85af565311f8b2`) are one immutable input set with the three seeded-attachment artifacts above. The measured worker has the reviewed runner/configuration hashes compiled in and rejects any cache proof carrying different values. The controller verifies its own configured hash before preflight or measurement. The worker also reports the built harness assembly SHA-256. A source/project/runner/controller/configuration/restore/topology-attestor/describe-output/seed-plan/seed-generator/seed-manifest/assembly mismatch invalidates the run.

The manifest freezes deterministic field recipes, per-case `0/1/2/511/512/513` counts, exact logical-state roots, Empty/Bound slot shapes, heterogeneous D3 evidence, candidate D4V shapes, and encoded-size maxima before a normative run. `--describe` sets both case and count for every case and restores them afterward; each setup worker compares the independently generated pre-provider root with full post-seed enumeration. The generator uses published production FDRS codecs where a DTO exists and exact candidate D4A CBE-v1 field order/codecs where publication is the subject of proof. Provider BSON/LiteDB bytes never enter logical fingerprints.

Maximum annotation content is exactly `512` occurrences of Unicode scalar `U+10FFFF`; the manifest records the resulting production-codec byte length. Maximum controlled IDs are exactly 128 legal ASCII characters with family-specific prefixes. UUIDs, UTC values, integer boundaries, hashes, and record ordering come only from the deterministic manifest seeds. Test-only row padding is prohibited.

The case-specific fixture includes:

1. one activation boundary, one provider-state row, four provider slots, one available target fence, one retained sample, and one retained head;
2. exactly `N` manifest entries, complete raw `event-annotation-added` records, and append receipts, where every manifest binds its raw record, predecessor, operation identity, previous chain, and result chain and every receipt binds that exact manifest/raw/chain tuple;
3. retirement `N=0` uses no D3 operation rows and exact virgin pointer/ledger roots; retained nonzero retirement and limit/integrity fixtures use one Accepted operation header, immutable `ProvenNotAccepted / RetrySameIdentity / retry-exhausted-v1` attempts `1..31`, Accepted attempt `32`, and one resolved quiescence row (`34` rows total); historical partition versions increase in exact lifecycle order, the current header and attempt carry the same partition version, and the legal append seed uses the same immutable attempts `1..31` plus one Pending header at current attempt `32`, Pending attempt `32`, and pending quiescence (`34` rows total); terminalization first compares all `34` pending rows plus the exact pending ledger and pointer, then and only then replaces attempt `32`, header, quiescence, ledger, and pointer with the Accepted terminal state;
4. retirement cases only include one provider-local Required intent and predecessor mirror plus a rollback-external, durably flushed and reread predecessor frame followed by a distinct authenticated Required transition; Required allocates retirement ordinal `1`, advances checkpoint generation `0 -> 1`, and advances the cumulative transition root/count `0 -> 1`, while append/limit/integrity cases contain no D4V Required/mirror state;
5. candidate retirement evidence bound to the full record-set root, Evicted head, sample-eviction receipt, retirement receipt, final target fence/state, one Covered attestation bound to the exact Required/evidence/receipt tuple, and the separately advanced verified mirror.

D4V authority/service selection remains a Development gate. For feasibility only, the manifest freezes a product-neutral candidate envelope of at most `4 KiB` each for Required, Covered, and mirror rows and at most `12 KiB` aggregate. If the later reviewed D4V contract exceeds or changes that envelope, this proof is invalid and must be rerun; it cannot constrain D4V by inference.

## Operation matrix

Every case runs three times on each provider under each of the two cache postures below, in a fresh worker process and fresh measured database: `96` measured local calls total. No case or cache posture may substitute for another.

### A. Last legal append: retained `511 -> 512`

Seed a legal retained generation-`511` chain. Measure the complete local FDRS compare-and-append transaction that validates the admitted reservation/head/chain and atomically inserts raw record `512`, append receipt `512`, manifest `512`, and retained head `512`. After the measured local call, the separate D3 Accepted terminalization re-attests all `34` pending rows plus the pending ledger and pointer inside its transaction before performing exactly five replacements. Any mismatch fails with zero D3 writes. Final state must be one legal `512` chain with no duplicate head/current leaf and exact D3 quiescence.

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

## Typed result boundary

The pinned generic storage SPI has only infrastructure categories, so its deliberate transaction-abort carrier remains `Unavailable / annotation-chain-limit-v1` for the ordinary pre-D3 limit and `Corruption / annotation-chain-integrity-v1` for persisted known-v1 over-cap evidence. The proof output must map those carriers at the product boundary to exactly `LimitExceeded / DoNotRetry` and `DataIntegrityBlocked / DoNotRetry`. Provider carrier values are reported separately and may never leak as the product/operator taxonomy. Limit must have zero writes/deletes, no D3 operation, and byte-identical logical and LiteDB physical evidence; integrity must have the same zero-mutation guarantees but remain support-required and distinct from an ordinary completed limit.

## Complete local retirement call

The measured transaction starts with an available fence, not a pre-acquired Retiring fence. Before the call, the worker rereads the rollback-external log and requires the exact predecessor-plus-Required chain whose hash was bound into the cache proof. In one serializable call it:

1. validates boundary/state/four slots/available target fence, target eligibility, retained head, Required acknowledgement, and predecessor mirror;
2. atomically acquires the target-level Retiring admission fence and final quiescence/head snapshot in the same CAS domain;
3. reconstructs and validates all `N` manifest entries and append receipts plus the case-appropriate D3 state in deterministic key order; raw records are decoded and validated while the record-set root first commits the exact head key and then streams ordered `(generation, record ID, committed-record fingerprint)` entries;
4. treats `N=0` as exact virgin state with the published zero-chain and virgin-head sentinels, not a synthetic generation-one operation;
5. inserts retirement evidence, deletes all `N` raw records, replaces the head with the exact Evicted head, performs sample eviction, inserts the sample-eviction receipt and retirement receipt, and replaces provider state/fence with exact committed bindings;
6. commits all mutations or none.

The local transaction binds the Required intent and predecessor mirror but **does not** write the advanced mirror. After the measured local commit, an external verifier test double performs one separately measured one-write append of the exact Covered transition for the same retirement ordinal; Covered names the Required checkpoint/root/count as its predecessor and advances checkpoint generation `1 -> 2` plus cumulative transition root/count `1 -> 2`. A second separately measured one-write provider call verifies Covered and updates the local mirror. Covered independently must remain within `4.000 s` and `8,388,608` bytes. The verified mirror independently must remain within `4.000 s` and the `80,530,636`-byte acceptance ceiling, while an installed and re-attested phase-dedicated Job Object enforces the absolute `100,663,296`-byte hard boundary derived from the frozen pre-phase private-commit baseline. The phases cannot share, borrow, or average a budget. End-to-end acceptance requires both phases plus final verification; unavailable, contradictory, missing, or gapped verifier evidence fails the case. External finalization and mirror-update resources cannot reduce the local-call peak.

## Pre-frozen resource ceilings

The harness fails before execution if its generated manifest exceeds any ceiling.

| Case | Page queries | Point reads | Writes | Deletes | Stored target payload | Decoded payload | Provider transaction material |
|---|---:|---:|---:|---:|---:|---:|---:|
| Append `511 -> 512` | `<=7` | `<=11` | `4` | `0` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| Limit `512 -> 513` | `0` | `<=9` | `0` | `0` | `<=8 MiB` | `<=1 MiB` | `<=1 MiB` |
| Corrupt stored `513` | `<=2` | `<=9` | `0` | `0` | `<=8 MiB` | `<=8 MiB` | `<=8 MiB` |
| Retirement `0/1/2/511/512` | `<=7` | `<=13` | `7` | exact `N` | `<=8 MiB` | `<=8 MiB` | `<=16 MiB` |
| D3 Accepted terminalization | `0` | `36` | `5` | `0` | re-attest exact ID + payload + `target`/`ordinal` index map for header + attempts `1..32` + quiescence, and exact ID + payload + empty index map for ledger/pointer; replace current attempt `32` + header/quiescence/ledger/pointer | `<=1 MiB` | `<=1 MiB` |
| Covered append | `0` | `<=1` | `1` | `0` | exact manifest shape, `<=4 KiB` | `<=4 KiB` | `<=8 KiB` |
| Verified mirror update | `0` | `<=5` | `1` | `0` | exact manifest shapes, aggregate `<=12 KiB` | `<=12 KiB` | `<=16 KiB` |

Document count and payload-byte totals by family are immutable manifest inputs, not post-run observations used to widen bounds. Any exceeded count/byte/operation ceiling is a failed proof requiring protocol review.

Before a proof package can be accepted, the same immutable harness must run the `--verify-d3-index-drift` negative probe on both pinned providers. The probe changes one pending D3 row's `target` index while preserving its ID, ordinal, payload, and version. Terminalization must return exactly `Corruption / d3-index-identity-mismatch-v1` before any replace/delete, emit that category and diagnostic in the probe evidence, report zero writes, and prove the complete logical state root is byte-identical before and after the rejected call. Any other failure category or diagnostic fails the probe even when no write occurred. This harness-conformance probe is not one of the 96 resource measurements and cannot contribute a passing timing or memory result.

## Provider evidence instrumentation

Logical query, point-read, insert, replace, and delete counts come from a reviewed counting wrapper around the exact `IStorageTransaction` instance supplied by each pinned provider. Logical transaction bytes are the sum of encoded `StorageDocument.Payload` bytes crossing that wrapper, with document IDs/index scalars counted by their canonical encoded byte length. Independent final-state enumeration rereads every defined collection in deterministic ID order, recomputes the complete logical root/counts/bytes, and verifies every document ID, payload, index-field name, index scalar, and absence of undeclared index fields. Disagreement fails the run.

For MongoDB, a pinned `CommandStartedEvent` subscriber records only command class, command count, and `command.ToBson().Length`; no command payload is committed. The reviewed classes are `find`, `aggregate`, `getMore`, `listIndexes`, `insert`, `update`, `delete`, `commitTransaction`, `abortTransaction`, and `killCursors`. Any other command is recorded as `unclassified:<name>` and fails after the provider call instead of being hidden behind a provider-level unavailable result. Any command failure or more than one commit/abort command fails as a hidden retry. For LiteDB, the wrapper counts calls at `LiteDbTransactionalDocumentStore.Transaction`; the store is disposed before final file evidence is read, and limit/integrity cases directly assert identical closed-file length and SHA-256 in addition to the complete logical root. These provider-specific values are evidence, not alternate limits.

The manifest hashes the exact LiteDB, MongoDB, and storage-contract source files. A source audit at those pinned files found zero `Marshal`, `NativeMemory`, `unsafe`, `DllImport`, or `LibraryImport` allocation paths. The explicit native-ownership ledger is therefore expected to remain zero; any later provider/native path requires a named acquire/release ledger entry and renewed review rather than an inferred zero.

## Database setup and cache state

Seeding occurs in a separate setup process that exits after schema/fixture verification and durable flush. The measured worker never seeds or mutates warm-up data. Mongo restart authority seeds all eight databases, re-attests all eight logical roots after a real service restart, cleanly stops the service, and copies the stable data directory before hashing. The committed cache runner creates a compact proof binding provider, case, count, repetition, exact logical-state root, attachment SHA-256 and byte length, exact database identity, D4V Required-log SHA-256 for retirement cases, restart authority/sequence/restore-proof/restart-handoff evidence, reviewed MongoDB local-service deployment identity/version and canonical live-topology SHA-256 when applicable, reviewed configuration SHA-256, and its own reviewed runner SHA-256. The measured worker hashes the proof file and rejects any identity/root/runner/configuration/restore/database/D4V/deployment/topology mismatch.

- **Warm posture:** after setup durability/closure, the reviewed local MongoDB Windows service is already running. The committed runner verifies the exact manifest/case logical root, binary/configuration/service identity, exact service command, and that its PID owns exactly one TCP listener (`127.0.0.1:27017`), then executes the hash-pinned read-only topology attestor and requires the reviewed canonical digest before launching a separate preparer that deterministically reads every measured family/key in final query order, verifies the exact logical root, exits, writes the proof, then directly launches and waits for the measured worker. This is a reproducible fully warmed OS/server-cache posture.
- **Local restart / verified posture:** before any directory mutation, the runner attests the complete reviewed stopped-service deployment: exact service/start/account/command, binary/config hashes and version, replica-set/storage/bind/port configuration, zero process identity, and stopped state. The hash-pinned restore script then verifies every staged Mongo file against the reviewed manifest and requires the live data directory's canonical Windows security descriptor to match the immutable `Owner|Group|Access` SDDL SHA-256 `5536414d35f5754d304f29fb958577658c2afbc5a2557750291a196fd4e8796a`. This explicitly binds owner, primary group, DACL protection/inheritance, and access rules; no SACL/audit authority is claimed. It creates a new staging directory with that exact descriptor, re-attests the pin before copying, copies and verifies the staged root, moves the previous live data directory to an explicit recoverable backup, atomically moves the verified staging directory into place, fully re-hashes the live root, and re-attests the same ACL pin after the swap. The restore proof carries the exact ACL scope and digest. The runner then re-attests the complete stopped-service deployment and requires byte-identical stopped deployment identity; any post-swap failure leaves the named prior-state backup recoverable and the service stopped. LiteDB uses an externally reviewed pristine closed file and its exact hash as restore evidence. The runner validates the reviewed attachment/manifest identity, exact selected case/count/database/logical-root/Required-log tuple and restore proof before service startup, creates and durably flushes a `CreateNew` restart-handoff marker, starts the reviewed service, revalidates the exact service command and exclusive listener, executes the read-only live-topology attestor, writes the cache proof, and directly launches the measured worker. MongoDB service startup performs provider recovery/file access and the attestor performs read-only database commands before the target application operation; the restore verification may warm the live files. Restart authority ID/sequence, restore-proof hash, service/deployment/topology identity, attachment identity, database binding, and restart-handoff proof are evidence. This posture deliberately makes no empty-OS-page-cache, first-file-access, or first-database-command claim and requires no VM, host reboot, or best-effort cache purge.
- **ACL negative gate:** the hash-pinned verifier installs an isolated `Everyone`-full-control test descriptor, invokes the exact restore script and reviewed configuration, and requires the exact diagnostic `MongoDB data-directory ACL does not match the reviewed SDDL authority.` It also requires zero backup, zero staging directory, zero restore proof, and unchanged MongoDB service state/process ID, proving rejection occurs before restore, startup, or measurement while the prior live state remains untouched.

Every case runs in both postures and the larger elapsed/memory observation controls. The Product Owner accepts the reduced `local-restart-verified` deadline scope described above; Domain, UX/Security, and Architecture acceptance remain required before execution. The committed configuration assigns the local restart authority and both runner and measured worker fail closed on posture, attachment, database, restart-sequence, restart-handoff, deployment, or topology mismatch. Evidence remains `PARTIAL` until this successor and the reviewed local restore evidence receive independent approval; warm-only results cannot approve `512`.

JIT/provider warm-up executes in a separate process that exits. The fresh measured worker performs no setup/warm-up mutation, opens only the seeded measured database, validates pins, performs two blocking compacting generation-2 collections with finalizer waits, and records baselines. Startup/JIT work that occurs inside the measured provider call remains counted.

## Peak memory and deadline measurement

The normative worker is assigned to a dedicated Windows Job Object. The authoritative operation-memory value is the greatest of:

- job peak process commit minus post-warm-up `PrivateMemorySize64` baseline; and
- process peak working set minus the pre-call `WorkingSet64` baseline;
- a dedicated highest-priority busy managed-live sampler's maximum `GC.GetTotalMemory(false)` minus its pre-call baseline; and
- an explicit native-buffer ownership ledger. Exact pinned provider-source audit must prove the measured path has no unledgered `Marshal`, `NativeMemory`, `unsafe`, `DllImport`, or `LibraryImport` allocation. The current audit is zero-match and therefore the ledger must be exactly zero; Mongo driver command buffers are managed while socket/runtime native growth remains covered by the OS high-water guards.

Negative deltas clamp to zero. Because OS counters are lifetime high-water values, pre-baseline peaks may overstate the operation. Cumulative managed allocation remains a separately frozen throughput guard of `24 GiB` per local call; exceeding it fails even when peak live memory passes, but it is not misreported as simultaneous working memory.

Before any provider run, two separate calibration workers must pass. The first allocates, page-touches, and immediately releases a newly committed `64 MiB` buffer; Job Object high-water must report at least `60 MiB`. The second precommits/resides a `64 MiB` managed arena before baseline, releases it without compacting the segment, and immediately allocates/page-touches/releases a second `64 MiB` buffer while the same highest-priority busy sampler runs; the managed-live guard must report at least `60 MiB` without relying on a 25 ms hold. Failure of either calibration or the dedicated Job Object invalidates the run. Exploratory successor calibration observed `67,260,416` job bytes and `67,141,784` managed-live bytes, but these observations are smoke evidence only and are rerun at normative execution.

The local measured interval starts immediately before the complete provider API call and stops immediately after it returns. Every local call must use at most `80,530,636` bytes (`76.8 MiB`) authoritative memory and `24.000 s`, preserving `20%` reserve below the hard `96 MiB`/`30.000 s` limits. D3 Accepted terminalization is a separate complete phase with the same `80,530,636`-byte/`24.000 s` acceptance limits. Covered durable append and verified mirror update each create a new phase-dedicated nested Windows Job Object immediately before execution and use its non-sampling process-commit high-water together with managed-live, private, working-set, and explicit-native guards. Covered retains its independent `8,388,608`-byte/`4.000 s` acceptance gate. Mirror uses the independent `80,530,636`-byte/`4.000 s` acceptance gate and the executable `100,663,296`-byte hard boundary. The mirror call cannot begin unless the Job limit is installed and read back exactly. A missing phase result or Job termination is an immediate failed call. No phase may borrow or average another phase's reserve.

Every successful mirror result records the managed-live, private, working-set, Job commit peak/delta, explicit-native, configured hard-limit, aggregate-authoritative, operation-counter/material, and LiteDB file-size entry/exit evidence. Any phase failure emits a classified phase-local record containing those available fields plus elapsed time and diagnostic before controller termination. Above `80,530,636` bytes is a proof failure even when below the hard boundary; exceeding or being terminated at `100,663,296` bytes is an immediate hard-stop.

## Repetition and pass rule

Run three measured repetitions for each of eight cases on both providers under both cache postures. Report every run; no mean, median, outlier removal, retry substitution, or cross-run baseline reuse is permitted. A crash, timeout, cancellation, pin mismatch, cache/setup mismatch, instrumentation discrepancy, unverifiable final state, or exceeded resource ceiling is a failure. The maximum observation controls.

The hash-pinned matrix controller is the only normative orchestration entry point. `RunId` is a canonical opaque lowercase identifier matching case-sensitive `(?-i)\Ad4a-[a-z0-9]{8,48}\z`; separators, traversal segments, uppercase, whitespace, and overlength values fail both parameter binding and an independent runtime check. A `preflight` invocation requires both its exact evidence root and exact backup root to be absent, creates them once, acquires an exclusive run lock, and creates `run.json` with create-new semantics. That manifest binds the exact authority commit plus controller, configuration, harness, runner, seeded-manifest, restore-script, and topology-attestor hashes. Duplicate RunId creation, missing authority roots, lock conflict, pre-phase authority mismatch, phase-order violation, completed/failed status, existing aggregate, or existing phase evidence is a non-mutating admission rejection: it cannot create or overwrite evidence, cannot make a run pass, and does not poison an otherwise valid run. A lock conflict in particular never mutates the run without owning the lock. After the controller creates the admitted phase record, any execution or validation failure marks both phase and run failed, clears `next_phase`, and permanently prevents aggregate PASS.

The same RunId must then execute exactly `preflight -> warm-litedb -> warm-mongodb -> restart-litedb -> restart-mongodb`. Each phase directory and initial `phase.json` are create-once; the run manifest admits only its exact next phase. Phase records atomically bind every raw/proof SHA-256. Preflight must contain exactly two named memory calibrations at or above the `60 MiB` detection floor and exactly the named LiteDB/MongoDB D3 index-drift probes with `Corruption / d3-index-identity-mismatch-v1 / zero writes / zero deletes`. Each measured phase must contain exactly the ordered `8 cases x 3 repetitions = 24` unique call coordinates for its reviewed provider/posture. A phase failure marks the run failed and clears the next phase; no later phase can convert it to passing evidence.

Only successful completion of `restart-mongodb` may create `aggregate.json`. Before writing it, the controller independently re-reads all five phase records, rejects missing or unexpected phase directories, re-hashes every referenced raw/proof artifact, verifies the four unique preflight checks, and proves exactly `96` unique measured call keys, `96` unique raw-record paths, and `96` unique proof paths across the four provider/posture phases. It additionally requires exact manifest-bound D4V seed/initial/final fields on all and only the `15` restart-Mongo retirement calls, rejects missing/duplicate/unexpected fields or working-copy paths, re-attests the strict-child/non-reparse seed sources, and re-hashes each exact state-root working copy to the recorded final SHA-256. The aggregate and run manifest report PASS only after those checks; phase-level PASS records or a partial run are never normative acceptance evidence. Every evidence/backup target is normalized and must remain a strict child of its fixed root; existing reparse points are forbidden. Backup cleanup inventories the complete tree without following reparses, rejects any reparse descendant, revalidates each still-present entry as a non-reparse strict child of the same file-or-directory type, deletes files and then empty directories individually without recursive deletion, and fails if a directory is no longer empty. Cleanup makes no claim that same-path regular-file content or filesystem identity remains immutable between inventory and deletion; an already-absent enumerated entry is treated as already removed.

A complete pass may send candidate `512` to revised-contract/four-role acceptance; it does not itself publish the bound. Any failure returns to renewed Product, Domain, UX/Security, and Architecture selection. The harness must not try another maximum or activate D4P automatically.

## Evidence disclosure allowlist

Committed evidence may contain only:

- opaque run ID, provider name/version/digest, case, repetition, exact source pins, and approved host/runtime class above;
- per-family document count and encoded byte totals;
- typed result/reason, elapsed times, high-water/diagnostic memory counters, cumulative allocation, operation counts/bytes, and final-state booleans;
- fixture/generator/executable/result SHA-256 values;
- aggregate min/max summaries and cleanup confirmation.

Do not commit host/user names, absolute paths, endpoints, connection strings, credentials, test authentication bytes, raw DTO/content payloads, stack traces, database files, Windows service-account names, or topology beyond the approved localhost Windows-service single-node class. Docker/container IDs are never normative evidence. Raw artifacts remain in the ignored spike directory and are removed after independent review or preserved only in a controlled evidence location named by the reviewer.

## Required publication evidence

- exact immutable fixture manifest and hashes;
- exact runner/configuration/proof/executable hashes and cache-posture identity for every run;
- job-object calibration output;
- fresh successful results from both mandatory memory calibrations and both-provider D3 index-drift zero-write probes under the same immutable authority;
- create-once `run.json`, all five passed phase records, and the final passed `aggregate.json` proving the reviewed phase order, exact authority hashes, four unique preflight checks, and `96` unique raw/proof-hash-bound calls;
- all `96` new local-call result records plus the separately gated Covered and mirror phase records for every retirement case; no preflight or measured result from an invalidated predecessor run may be reused;
- exact post-state/byte-identity verification for every case;
- source/runtime/local-service pins, native-allocation source audit, classified Mongo command evidence, LiteDB before/after file evidence, and mismatch checks;
- Windows MongoDB installation/configuration hashes, service lifecycle/listener ownership, replica-set identity, clean-shutdown/startup, and seeded-data-manifest evidence;
- `git diff --check`, clean-worktree, and no-product-source-change evidence;
- final spike verdict: `VALIDATED`, `PARTIAL`, or `INVALIDATED`.

## Non-goals

- Production contracts or provider implementation.
- Immutable vector publication.
- Selecting/building the D4V authority or service.
- Posture-B governance/security ratification.
- Hardware, DHS product, Common.DataService interface, or dependency-pin changes.
