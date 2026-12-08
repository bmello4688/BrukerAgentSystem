# D4 retirement maximum-transaction feasibility — 2026-12-08

## Verdict

**INVALIDATED for the current direct-row maximum-`1,024` design.** Both exact pinned providers preserve atomicity, and both reject row `1,025` before retirement mutation. MongoDB remains within the provisional `96 MiB` operation-memory envelope at maximum row size. LiteDB exceeds it.

## Exact scope

- Common.DataService: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`
- .NET SDK `10.0.301`, target `net9.0`
- LiteDB provider from the exact pinned source checkout
- MongoDB provider from the same checkout against a disposable localhost-only `mongo:7.0` single-node replica set
- Synthetic data only; no product, customer, instrument, or runtime data
- One transaction reads the bounded target chain, rejects N+1 before writes, or deletes every raw row and atomically writes evidence/receipt plus head/sample replacements

The disposable spike is retained outside production source at `.openclaw/role-workspaces/product-owner/.tmp/openclaw-spikes/d4-retirement-1024`. It is evidence only and is not eligible for product merge.

## Maximum-size result

Each raw row used the published `16 KiB` decoded ceiling.

| Provider | Rows | Result | Elapsed | Cumulative allocation | Peak process delta | Peak managed delta | Verified final state |
|---|---:|---|---:|---:|---:|---:|---|
| LiteDB | `1,024` | Success | `25.3 s` | `44.87 GiB` | **`100.77 MiB`** | **`105.03 MiB`** | zero raw rows; evidence and receipt present |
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

`896` leaves less than `4 MiB` managed-memory margin and is not a safe candidate. `768` is the first measured point with material margin, but no replacement maximum is approved by this spike.

## Decision required

The accepted D4R rule applies: do not implement direct-row D4C at `1,024`. Product/Domain/Architecture must select and renew structural review for either:

1. bounded content indirection that preserves the `1,024` product maximum and makes retirement transaction size independent of raw-chain length; or
2. a lower product maximum supported by repeated provider-parity N/N+1 stress with explicit working-memory and deadline reserve.

Partial staged deletion is prohibited. D4A vectors and D4C implementation remain blocked.

## Validation and cleanup

- Spike build: passed with zero warnings and zero errors.
- LiteDB and MongoDB committed/unchanged state was read back after each operation.
- Maximum and overflow cases used fresh isolated databases.
- MongoDB ran only in a disposable localhost-bound container; the container was removed after the test.
- Common.DataService, Common.Reports, TripleQuadUI, runtime configuration, and dependency pins were not modified.
