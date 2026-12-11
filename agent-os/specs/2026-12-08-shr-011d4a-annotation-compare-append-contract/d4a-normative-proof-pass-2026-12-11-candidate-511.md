# D4A candidate-511 normative proof pass — 2026-12-11

## Verdict

**COMPLETE AGGREGATE PASS / FOUR-ROLE ACCEPTANCE PENDING.** The published candidate-`511` authority completed its fresh preflight and all `96` measured calls without retry, substitution, or omitted evidence. This packet records Product's recommendation to accept `511` as the permanent operator maximum; the bound, proof/contract, vectors, downstream repins, and Development remain unapproved until exact-packet Product, Domain, UX/Security, and Architecture acceptance.

Candidate `512` remains rejected. No result from an invalidated or validation-only run contributes to this proof.

## Frozen run identity

- Published authority: `b8770ae497da075b4d36defe346eade3872b55e3`
- Run ID: `d4a-b8770aen1`
- Reviewed protocol commit: `b8770ae497da075b4d36defe346eade3872b55e3`
- Controller SHA-256: `0c6de4776d7ebb9cf0f37eace8cc3ff11a83832a51f7dac6b2cf8379b6150ddf`
- Configuration SHA-256: `be14c7fc769340bf7f81f3f1568b5cbc69b73d03d10d24f63c888699436fbcd8`
- Harness SHA-256: `ce6539ef9907f8e891d5789bf5157e47c9bb42e9acba8ac88214a8d5f1982dca`
- Runner SHA-256: `e5fed7618ad9e91f7a77d35f2c1dd1ca5740e332a7a60231f79535b7d4ab6bf4`
- Seed manifest SHA-256: `d30a0a5e3ed61dffe9c1ca286e37bb3377b6c78b489986b4e1132160c21d9b4f`
- Restore script SHA-256: `d77f07f336e9d4f7e2685ad2e5c2cab00eb765f08f67182ab2401c9fb3b7aff8`
- Topology attestor SHA-256: `0ab6b654aca4d9386af83ef04d602ae3f087aab05898c4dc586ea5dff3bfdfaa`
- Completed UTC: `2026-12-11T14:43:59.4468884Z`

## Frozen evidence

| Evidence | Bytes | SHA-256 |
|---|---:|---|
| `run.json` | 1,262 | `bd7a7af7e4f74b8e77b10a001bd7b87b19165e792e19cb75ae8009e7da2a48c3` |
| `aggregate.json` | 51,405 | `0231e5135794fc6eff1a70cf73bef880b6daa55ecee2e101107d12eae85bb6f1` |
| `preflight/phase.json` | 1,792 | `97188bf3467e36c0198343f1fbf4241872b124db888482742436a26c49eaad36` |
| `warm-litedb/phase.json` | 10,731 | `ea9ce0c6554d34fc2e230a870f71bd5d217a8c62ffe38e20c470a141b9781026` |
| `warm-mongodb/phase.json` | 10,852 | `88e059772937be7649812c15af67190b6194a1ba7701e03e1b54795d7f17d703` |
| `restart-litedb/phase.json` | 11,454 | `96466844b8af7a2c4ac043bc7ed3ab2ebfe3028a162e49920351ec3abd0c8612` |
| `restart-mongodb/phase.json` | 17,569 | `ebe48b2698044888ec10e6b1629aa626d862ddc651596b4952a75b64a7553e72` |

The terminal `run.json` binds the aggregate SHA-256 above and reports `passed`, all five phases complete, no next phase, and no failure.

## Aggregate completeness

The create-once controller independently re-read and re-hashed the complete evidence set before writing aggregate PASS:

| Gate | Accepted count |
|---|---:|
| Preflight checks | 4 |
| Memory calibrations | 2 |
| Both-provider zero-write drift probes | 2 |
| Measured calls | 96 |
| Unique measured call coordinates | 96 |
| Unique raw records | 96 |
| Unique proof records | 96 |
| Restart-Mongo retirement D4V copies | 15 |
| Unique restart-Mongo retirement D4V copies | 15 |
| Phase records | 5 |

All four measured phases passed `24/24`: warm LiteDB, warm MongoDB, local-restart-verified LiteDB, and local-restart-verified MongoDB. No empty-OS-cache, first-file-access, or first-database-command claim is made.

## Observed maxima

The following maxima were recomputed from all `96` hash-bound raw records:

| Metric | Maximum | Coordinate |
|---|---:|---|
| Complete-operation authoritative memory | 26,677,792 bytes | `warm-litedb|retire|511|1` |
| Complete-operation elapsed time | 1,164.241 ms | `warm-mongodb|retire|511|2` |
| Covered-phase memory | 937,984 bytes | `warm-litedb|retire|1|3` |
| Mirror-phase memory | 978,944 bytes | `restart-litedb|retire|2|1` |
| D3-phase memory | 6,031,824 bytes | `restart-mongodb|append|510|3` |

The complete-operation maximum is `53,852,844` bytes below the unchanged `80,530,636`-byte acceptance ceiling and remains below the `100,663,296`-byte hard boundary. Covered remains below `8,388,608` bytes; mirror and D3 remain below their reviewed envelopes. All deadline, operation-counter, logical-material, zero-retry/substitution, and all-run gates passed.

Outcome accounting across all `96` calls is exact: `72` Success, `12` Corruption, and `12` Unavailable; `24` permanent outcomes are `DoNotRetry`, and `72` successful outcomes require no retry. The legal-`511` attempted-`512` limit remains pre-D3, zero-mutation, neutral, and permanent, with no new/replacement identity and no support-raiseable-cap suggestion. Persisted known-v1 generation `512` remains a distinct integrity-blocking case.

## Post-run state

- MongoDB is Running.
- The pinned read-only attestor reproduced topology digest `03a37b1439f7683eece724b62e51845c87a27ad38cf2ea0ef62d528765cd960b` for the exact one-member self-PRIMARY `wiredTiger` localhost deployment.
- The per-run backup authority directory exists and is empty after successful cleanup: zero direct children, zero recursive files, and zero recursive directories. No prior-state backup content remains for this successful run.
- Published authority and live `origin/main` both remain `b8770ae497da075b4d36defe346eade3872b55e3` before this evidence packet.

## Product recommendation and remaining gate

Product recommends accepting `511` as the permanent annotation-chain operator maximum under the reviewed contract and unchanged envelopes. Candidate `512` remains rejected. D4P remains inactive.

This recommendation is not unilateral approval. Exact evidence-packet Product, Domain, UX/Security, and Architecture acceptance is required before publishing proof/contract acceptance, vectors, provider/downstream repins, or authorizing Development. Any evidence mismatch returns to renewed selection without inferring another bound or fallback.
