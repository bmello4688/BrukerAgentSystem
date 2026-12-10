# D4A candidate-512 normative proof failure — 2026-12-10

## Verdict

**INVALIDATED.** Candidate `512` did not pass the published exact-proof protocol. It is not an approved product maximum. Development, vectors, proof/contract acceptance, and downstream provider publication remain **NO-GO**.

Published execution authority: `f916d58c060f82ab8bd624cbdb88a07ee34a9526`

Reviewed protocol authority: `6fb3b0c237b2e0dfc9e51533f62ef6b5286beef7`

Controlled run ID: `d4a-20261210T1838Z-f916d58`

## Immutable failure

- Both mandatory memory calibrations passed.
- The exact D3 index-drift zero-write probe passed on LiteDB and MongoDB.
- Warm LiteDB measured calls `1..18` passed without retry, substitution, or outlier removal.
- Call `19/96`, case `retire-511`, repetition `1`, failed the independently frozen verified-mirror memory gate.
- Authoritative mirror-phase memory: `20,023,008` bytes.
- Allowed mirror-phase memory: `8,388,608` bytes (`8 MiB`).
- The phase passed the independently frozen `4.000 s` deadline; only memory failed.
- The controller stopped immediately. Call `19` was not retried and calls `20..96` did not run.

Evidence hashes:

| Artifact | SHA-256 |
|---|---|
| Matrix controller | `69151677F0BA95FA48AC427243A7496C0CF611CFA79000A0EB17DCF709B3D96D` |
| Warm-LiteDB phase record | `ED244231D967DB7544BC3AFC33AEACB272119F15CBF34B6502BD0D4D559F459B` |
| Failing raw log | `C7FE69782B8F2A2AD71397967C98055F66D2511D511A19C2C7C199881DC2691A` |

The raw evidence remains in the controlled run directory. This packet does not copy host paths, payloads, or connection material into publication evidence.

## Passed-call context

The `18` successful measured calls had these maxima:

| Gate | Maximum observed |
|---|---:|
| Complete local call memory | `75,571,200` bytes |
| Complete local call time | `16,431.663 ms` |
| Covered append memory | `806,912` bytes |
| Covered append time | `10.788 ms` |
| Verified mirror memory | `4,727,648` bytes |
| Verified mirror time | `95.889 ms` |
| D3 terminalization memory | `20,556,400` bytes |
| D3 terminalization time | `120.799 ms` |

Successful retirement mirror observations were stable at `4.71..4.73 MB` for retained `N=0/1/2`. The first large retained-state mirror call failed before it could emit a normal result record.

## Diagnosis

The verified mirror operation did not grow in logical scope at `N=511`:

- four provider point reads;
- one provider write;
- zero deletes;
- no page query;
- at most `16 KiB` provider transaction material;
- one bounded mirror envelope.

The pinned LiteDB provider nevertheless begins and commits a complete provider transaction and revalidates every registered collection. The successful `N=2` database was approximately `0.98 MB`; the failed `N=511` database was approximately `10.40 MB`. The authoritative phase Job Object reported `20.02 MB` incremental process commit at `N=511`.

The evidence therefore supports **provider-level memory amplification as retained database state grows**, not growth in the mirror payload, operation count, or D4V envelope. The measurement is not reused from the retirement call: the harness compacts managed memory, creates a phase-dedicated nested Job Object, records fresh managed/private/working-set baselines, and applies the maximum authoritative guard to the mirror call.

## Product recommendation for renewed selection

Retain the selected lower-maximum lane and retain `512` only as proof input. Replace the non-product `8 MiB` verified-mirror provider-call memory ceiling with the already reviewed complete-provider-call envelope:

- `76.8 MiB` acceptance ceiling;
- `96 MiB` hard ceiling;
- independent `4.000 s` deadline;
- phase-dedicated accounting;
- exactly four reads, one write, zero deletes;
- at most `16 KiB` provider transaction material;
- bounded `4 KiB` mirror envelope;
- three unsuppressed repetitions per case/provider/posture;
- a complete from-scratch `96`-call rerun after renewed four-role acceptance.

This is not approval of `512`, and the failed evidence cannot be converted into a pass. The recommendation corrects a planning gate that measures provider-level amplification rather than the bounded mirror payload. The evidence does not independently isolate a narrower cache mechanism. The full provider-call hard limit remains unchanged.

## Alternatives requiring explicit selection

1. Preserve the `8 MiB` mirror ceiling and run a newly authorized threshold-discovery spike before selecting and exactly proving a lower candidate maximum.
2. Reopen the D4P indirection lane and its storage, migration, retirement, and security surfaces.

No alternative is selected by this packet. Proof failure does not infer a lower maximum and does not activate D4P.

## Required decision

Product, Domain, UX/Security, and Architecture must independently accept or reject:

1. the failure evidence and diagnosis;
2. the recommended provider-call mirror ceiling;
3. the required complete from-scratch rerun;
4. continued Development NO-GO until a replacement proof and contract are accepted.

## Renewed lane selection

Product, Domain, UX/Security, and Architecture accept a prospective successor only under these conditions:

- Covered remains at its independent `8,388,608`-byte / `4.000 s` gate.
- Mirror alone uses the `80,530,636`-byte acceptance ceiling and an executable `100,663,296`-byte hard boundary, while retaining four reads, one write, zero deletes, `<=16 KiB` logical material, the `4 KiB` mirror envelope, and `4.000 s`.
- The mirror hard boundary is installed and read back before the call; missing phase output or Job termination is an immediate failed call.
- Every mirror result emits component, configured-limit, operation, and LiteDB file-size evidence; future failures emit a classified phase record before controller termination when the process remains alive.
- The replacement proof begins with fresh mandatory calibrations and both-provider D3 drift probes, then runs all `96` calls from scratch. No result from run `d4a-20261210T1838Z-f916d58` is reusable.

This selection does not approve candidate `512`, infer a lower maximum, or activate D4P. Any replacement-run failure returns to renewed four-role selection.
