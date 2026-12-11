# D4A candidate-512 normative proof failure — 2026-12-11

## Verdict

**INVALIDATED.** Candidate `512` is rejected by the reviewed local-operation memory acceptance envelope. No result from this run may be reused for acceptance, and no lower bound is approved by this partial run.

## Frozen run identity

- Published authority: `0241bde59f50b92e9b1b8fd6169b578fb3a86d97`
- Run ID: `d4a-0241bde5n1`
- Fresh preflight: PASS (two calibrations and both-provider D3 index-drift probes)
- Completed measured calls: `21/96`
- Aggregate: absent
- Terminal run/phase status: `failed`

## Frozen terminal evidence

| Evidence | Bytes | SHA-256 |
|---|---:|---|
| `run.json` | 1,283 | `c0965b51c0b6ad9d2bba7353474cd2a6d65dcb673a090f8de36d840834ac963d` |
| `preflight/phase.json` | 1,793 | `bc027ad5f4ebd5706d463a13589d28c8db1fdd0a5b15277bad064d136f4adeb7` |
| `warm-litedb/phase.json` | 9,568 | `6cfe3ef1b43ebb96603b2fffde864735b8b91ed0d509bdfd1ac176e875a100a3` |
| `warm-litedb/proofs/retire-512-r1.json` | 1,203 | `c2d12ed0f079c90d232e770e7b25d2301eed4acd93c96ed2ca2eb71b6b78e493` |
| `warm-litedb/raw/setup-retire-512-r1.log` | 423 | `28f4767577cdbadc8bf7c9af5c56aabf39d9600d880b480e20f00e8673f29db0` |
| `warm-litedb/state/retire-512-r1.db` | 10,412,032 | `4897a810c4e04b3e71d36ee4e3a026ba1a0b5c59483679b3866dd5a80e99c34d` |
| `warm-litedb/state/retire-512-r1.d4v.log` | 1,390 | `9a75975e4b62f78239ca7cbee04a06a6217cf60f74d5e627749f0434b95586cf` |

The call-22 measured raw record is absent because the measured worker threw before emitting an accepted result. `aggregate.json` is absent.

## Exact failure

Warm LiteDB calls `1..21` passed. Call `22/96` was `warm-litedb | retire | 512 | repetition 1` and failed with:

`local authoritative memory 80744448`

The reviewed operation acceptance ceiling is `80,530,636` bytes (`76.8 MiB`). The observation exceeded it by `213,812` bytes. It remained below the `100,663,296`-byte hard boundary, but exceeding the acceptance ceiling is a proof failure.

The harness validates the retirement result, committed final state, and provider/manual counter agreement before applying the local authoritative-memory gate. Those validations passed far enough to reach the exact memory diagnostic; the worker did not emit a normative measured record, and later deadline/allocation/count ceiling checks were not admitted as evidence.

## Boundary evidence and diagnosis

The immediately preceding candidate-`511` retirement boundary passed all three warm-LiteDB repetitions with local authoritative memory:

| Coordinate | Authoritative bytes |
|---|---:|
| `retire-511-r1` | `76,553,416` |
| `retire-511-r2` | `76,488,704` |
| `retire-511-r3` | `75,575,296` |

Their independent mirror phases also passed at `20,016,784`, `20,022,672`, and `20,022,744` bytes. The call-22 failure is therefore the complete local provider-operation envelope at the `512` retirement boundary, not the separately corrected mirror-only gate, controller lifecycle, D4V working-copy isolation, or Mongo topology.

## Required renewed decision

The recommended Product lane is to preserve the reviewed memory/time/security envelopes and select `511` as the next proof candidate. That recommendation is not approval: a successor must regenerate and review exact candidate-`511` fixture/protocol authority, rerun both calibrations and both-provider drift probes, then execute all `96` calls from scratch under one new create-once Run ID. No evidence from `d4a-0241bde5n1` may contribute to acceptance.

Raising the complete-operation acceptance envelope, retrying candidate `512`, inferring a lower approved maximum, or activating another design lane requires renewed Product/Domain/UX-Security/Architecture selection.
