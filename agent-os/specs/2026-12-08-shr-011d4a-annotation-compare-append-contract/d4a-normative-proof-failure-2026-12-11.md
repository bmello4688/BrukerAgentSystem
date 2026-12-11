# D4A normative proof failure — 2026-12-11

## Verdict

**INVALIDATED.** Candidate `512` remains proof input only. No result from this run may be reused for acceptance.

## Frozen run identity

- Published authority: `f756c1b59f299dd43b8c6623677f599defd5e2c0`
- Run ID: `d4a-f756c1b1`
- Fresh preflight: PASS (two calibrations and both-provider D3 index-drift probes)
- Completed measured calls: `82/96`
- Aggregate: absent
- Terminal status: `failed`

## Frozen terminal evidence

| Evidence | Bytes | SHA-256 |
|---|---:|---|
| `run.json` | 1,289 | `f7f54f1179277b0d7a9d5f40f0df8f7b7419927d8926bb2ecc8d347e281c68a4` |
| `preflight/phase.json` | 1,791 | `8f6e310ce4bf888ea98705ac8f09482841470ba5915a9d9a7a5af79046323a20` |
| `warm-litedb/phase.json` | 10,730 | `4e7c2a244865d63e4306b7d45a19c2a8c8a15c6f0408d438c827d62b621ccfb5` |
| `warm-mongodb/phase.json` | 10,851 | `85df5726c74fc611d8ab427e967f5bcfd5dd284ac76aacf117932b26a9219613` |
| `restart-litedb/phase.json` | 11,453 | `b6bea1613f780c5e2fedd299b9bcdc3da13ec255abe615d5b2c5368a73c771f8` |
| `restart-mongodb/phase.json` | 5,231 | `fddc68b8a44b28cde83f4c6d7aefdf551b5d6136834a25b98d4b84220e9529e8` |
| `restart-mongodb/proofs/retire-0-r2.restore.json` | 761 | `25549b395edec2d9dab18f6db99f6cf4e1f40e7d1e54eb967d2f02dbb5a07508` |

Call 83 failed after the recoverable restore proof but before measured-worker evidence was admitted. Therefore `restart-mongodb/raw/retire-0-r2.log` and `restart-mongodb/proofs/retire-0-r2.json` are absent, and the run has no `aggregate.json`.

## Exact failure

The first three phases passed `24/24` each. MongoDB `local-restart-verified` calls `73..82` also passed. Call `83/96` was `restart-mongodb | retire | 0 | repetition 2` and failed before measurement with:

`MongoDB D4V Required log does not match the reviewed seeded case.`

The terminal run and phase records preserve `completed_calls=10`, `measured_call_count=72`, `failed_phase=restart-mongodb`, and no `aggregate.json`.

## Diagnosis

The published controller passed the immutable seeded Required-log path directly to the measured retirement runner. Call 82 (`retire-0`, repetition 1) correctly appended Covered and verified-mirror frames, changing `retire-0.log` from the reviewed Required authority (`851` bytes, SHA-256 `2c929b6b8440e896d2124da1768a5191f10b405547a78023079075cfe1c06dfc`) to a completed three-phase log (`1,390` bytes, SHA-256 `0a32b7e918a4d8528fb3a1564e2bfb12cb59ca95616d3afd45da547959dadeaa`). Call 83 then re-read that shared file; the runner correctly rejected it before measurement.

This is controller state-isolation failure, not candidate-bound or provider-operation evidence. Calls `1..82` cannot be combined with any successor run.

## Recovery and successor requirement

- MongoDB service was restarted and exact topology digest `03a37b1439f7683eece724b62e51845c87a27ad38cf2ea0ef62d528765cd960b` re-attested.
- The call-83 prior-state backup remains recoverable under the failed RunId.
- The mutated synthetic log was retained separately with its exact hash; deterministic regeneration reproduced the reviewed `851`-byte Required authority, and all five seeded Required logs again match the manifest.
- A successor must verify the immutable seed log, create and verify a create-new per-call copy, pass only that working copy to the runner, re-attest the seed source unchanged afterward, and bind initial/final copy evidence.
- After exact successor review/publication, both mandatory calibrations, both-provider drift probes, and all `96` measured calls must run from scratch under one new create-once RunId.
