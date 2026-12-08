# D4 retirement maximum-transaction feasibility — 2026-12-08

## Verdict

**FAILED TO PROVE the current direct-row maximum-`1,024` design within its accepted bound.** Both exact pinned providers preserve synthetic transaction atomicity, and both reject row `1,025` before retirement mutation. MongoDB remains within the provisional `96 MiB` operation-memory envelope at the surrogate maximum row size. LiteDB exceeds it. This blocks Development, but exact canonical full-shape proof is still required before final product-bound selection.

## Exact scope

- Common.DataService: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`
- .NET SDK `10.0.301`, target `net9.0`
- LiteDB provider from the exact pinned source checkout
- MongoDB provider from the same checkout against a disposable localhost-only `mongo:7.0` single-node replica set
- Synthetic data only; no product, customer, instrument, or runtime data
- One synthetic transaction reads the bounded target chain, rejects N+1 before writes, or deletes every raw row and atomically writes evidence/receipt plus head/sample replacements
- The spike does not yet encode the final canonical annotation, manifest, append-receipt, retirement evidence/receipt, Retiring fence, or D4V-mirror DTOs; it is a conservative storage/provider gate, not the immutable D4A conformance corpus

The disposable spike is retained outside production source at `.openclaw/role-workspaces/product-owner/.tmp/openclaw-spikes/d4-retirement-1024`. It is evidence only and is not eligible for product merge.

## Maximum-size result

Each raw row used the published `16 KiB` decoded ceiling.

| Provider | Rows | Result | Elapsed | Cumulative allocation | Peak process delta | Peak managed delta | Verified final state |
|---|---:|---|---:|---:|---:|---:|---|
| LiteDB | `1,024` | Success | `25.3 s` | `44.87 GiB` | **`100.77 MiB`** | **`105.03 MiB`** | zero raw rows; evidence and receipt present |
| LiteDB | `1,025` | `Unavailable / retirement-record-limit` | `28.7 s` | `44.84 GiB` | `94.13 MiB` | **`105.72 MiB`** | all `1,025` rows remain; no evidence or receipt |
| MongoDB | `1,024` | Success | `3.77 s` | `230.93 MiB` | `38.05 MiB` | `30.67 MiB` | zero raw rows; evidence and receipt present |
| MongoDB | `1,025` | `Unavailable / retirement-record-limit` | `0.20 s` | `21.64 MiB` | `0 MiB` observed | `22.23 MiB` | all `1,025` rows remain; no evidence or receipt |

Repeated `4 KiB` baselines also proved LiteDB `1,024` atomic success and `1,025` zero mutation, but LiteDB required about `17.5–18.5 s` and `19.6 GiB` cumulative allocation for `1,024`. The maximum-size result is controlling.

The published `96 MiB` ceiling is `100,663,296` bytes. LiteDB's maximum-size process working-set growth was `105,668,608` bytes and managed-memory growth was `110,131,912` bytes. It therefore fails the accepted bound even though the transaction commits atomically.

## Reduced-bound probes

Isolated-process LiteDB runs at the `16 KiB` row ceiling produced:

| Rows | Elapsed | Cumulative allocation | Peak process delta | Peak managed delta |
|---:|---:|---:|---:|---:|
| `768` | `15.8 s` | `25.45 GiB` | `80.07 MiB` | `76.53 MiB` |
| `832` | `17.8 s` | `29.78 GiB` | `82.76 MiB` | `88.60 MiB` |
| `896` | `20.1 s` | `34.44 GiB` | `88.64 MiB` | `92.31 MiB` |
| `1,024` | `25.3 s` | `44.87 GiB` | `100.77 MiB` | `105.03 MiB` |

`896` leaves less than `4 MiB` managed-memory margin and is not a safe candidate. `768` is evidence only and is not approved.

A focused candidate-bound run at the same `16 KiB` surrogate row ceiling then proved:

| Provider | Boundary | Result | Elapsed | Peak process delta | Peak managed delta | Verified final state |
|---|---:|---|---:|---:|---:|---|
| LiteDB | `512` | Success | `10.6 s` | `61.50 MiB` | `66.88 MiB` | zero rows; evidence and receipt present |
| LiteDB | `513` | `Unavailable / retirement-record-limit` | `5.47 s` | `8.24 MiB` | `43.32 MiB` | all `513` rows remain; no evidence or receipt |
| MongoDB | `512` | Success | `3.59 s` | `30.23 MiB` | `22.11 MiB` | zero rows; evidence and receipt present |
| MongoDB | `513` | `Unavailable / retirement-record-limit` | `0.14 s` | `0 MiB` observed | `10.37 MiB` | all `513` rows remain; no evidence or receipt |

This makes `512` a technically credible candidate with material synthetic margin; it does not select the product maximum or establish the final canonical deadline/memory result.

## Decision required

The accepted D4R rule applies: do not implement the unproven direct-row D4C at `1,024`. Product, Domain, UX/Security, and Architecture must select and renew structural review for either:

1. bounded content indirection that preserves the `1,024` product maximum and makes retirement transaction size independent of raw-chain length. This activates separately reviewed D4P, which must publish the append-storage/canonical layout and provider feasibility before revised D4A; D4A/B/C are re-estimated and repinned; or
2. a lower product maximum selected explicitly by all four roles, followed by direct D4A revision and repeated provider-parity N-1/N/N+1 stress with explicit working-memory and deadline reserve. Synthetic `512/513` passes, but `512` is not selected by this report.

This current-design failure evidence is sufficient for four-role lane selection and D4R semantic/selected-lane publication. It is not the exact selected-lane proof: after D4R publishes, D4P owns that proof for indirection, while revised D4A owns it for a lower maximum. Partial staged deletion is prohibited. D4A vectors and D4B/D4C implementation remain blocked. The applicable successor must freeze the authoritative operation-memory metric, warm-up/GC/sampling/repetition method, required safety reserve, and exact canonical full transaction shape before its measurements are normative. If the selected successor cannot pass, the result returns to renewed Product, Domain, UX/Security, and Architecture lane selection; no fallback option or bound is inferred.

## Validation and cleanup

- Spike build: passed with zero warnings and zero errors.
- LiteDB and MongoDB committed/unchanged state was read back after each operation.
- Maximum and overflow cases used fresh isolated databases.
- MongoDB ran only in a disposable localhost-bound container; the container was removed after the test.
- Common.DataService, Common.Reports, TripleQuadUI, runtime configuration, and dependency pins were not modified.
