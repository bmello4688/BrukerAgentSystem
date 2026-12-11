# SHR-011D4A canonical vector authority v2

## State

**Proposed replacement authority; binary generation and downstream handoff remain blocked.** The historical v1 authority/manifest are a prohibited non-retirement `1,024/1,025` baseline. This successor consumes the unanimously accepted candidate-511 proof/contract, preserves posture-B retirement and D4V binding semantics, and freezes the exact byte profile plus fixture-name matrix that an independent generator must implement. Product, Domain, UX/Security, and Architecture must accept this exact authority before any v2 binary is treated as normative.

This authority does not name or approve a deployment checkpoint authority, Data Governance/Security signatory, credential, transport, backup product, or product activation. Controlled fixture identities are synthetic canonical inputs only. The named posture-B and external D4V authorities remain separate Development/activation gates.

## Exact predecessor authority

- Common.Reports base: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Published CBE-v1 authority at that exact commit: `docs/report-source-control/v1/canonical-encoding.md` SHA-256 `b101ac3e9bd2e810afdd6d6209f1ce65c397c52b451329c719bb423b2737b34d`; `Reports.ReportSourceControl.Contracts/CanonicalEncodingV1.cs` SHA-256 `f3435ec470d2cf5c17fcd74bc17db1c3e6f4d1466517eeab9f9b3dcc89bca955`.
- Candidate-511 proof authority: `b8770ae497da075b4d36defe346eade3872b55e3`.
- Accepted corrected proof packet: `7449af82714dff3371d898c9d6679ab2c1d4964c`.
- Acceptance closure: `06aa52f16302414f6c3d3c1a9f1361237261b656`.
- Normative aggregate SHA-256: `0231e5135794fc6eff1a70cf73bef880b6daa55ecee2e101107d12eae85bb6f1`.
- Permanent operator maximum: `511`; legal append boundary `510 -> 511`; permanent pre-D3 limit `511 -> 512`; stored generation `512` is integrity failure. Candidate `512` is rejected and D4P is inactive.
- Reviewed resource contract remains unchanged: complete-operation acceptance `80,530,636` bytes, executable hard boundary `100,663,296` bytes, Covered `8,388,608` bytes / `4` seconds, mirror complete-operation envelope / `4` seconds, D3 complete-operation envelope / `24` seconds, no retry/substitution, and all-run/create-once aggregation.

## D4A named-record CBE-v1 profile

The existing published CBE frame is unchanged:

`F(tag,payload) = tag:u8 || payloadLength:u32be || payload`.

Existing tags retain their exact published payloads: `01` NFC UTF-8 text, `02` canonical UTC text, `03` lower-kebab enum, `04` lowercase GUID `D`, `05` shortest invariant signed decimal integer, `06` one-byte boolean, `07` zero-length null, and `08` list (`count:u32be` plus framed items). D4A adds exactly one tag:

| Tag | Value |
|---:|---|
| `09` | exact raw SHA-256 value; payload length must be `32` |

A D4A logical record is:

`ASCII(discriminator) || 00 || U32BE(field-count) || (T(field-name) || F(value))*`

where `T(x) = U32BE(NFC-UTF8-byte-count(x)) || NFC-UTF8(x)`. Field names are exact case-sensitive ASCII from the reviewed story table and appear once in that exact order. They make unknown, missing, reordered, and duplicate fields independently rejectable. A present optional value uses its ordinary tag; absence is tag `07`. Empty text, zero GUID, zero hash, zero integer, or an empty list never substitutes for null.

Every `SelfFingerprint`, when present, is last. Its preimage is the same discriminator and ordered record with `SelfFingerprint` removed and field-count reduced by one. It is `SHA256(preimage)` encoded as tag `09`. Fingerprints that have a separately stated domain/preimage follow that recipe instead. Provider BSON/LiteDB bytes, JSON, reflection order, locale, platform endianness, serializer defaults, and rendered hexadecimal never enter a fingerprint.

All records are strict current-version values and are at most `16,384` bytes. Decoding consumes the entire byte sequence. The first invalid byte offset is zero-based. Rejection categories are exact lower-kebab tokens frozen by the completed manifest.

## Fixed domains and sentinels

| Authority | Exact value |
|---|---|
| Boundary | `fdrs-annotation-boundary-v1` |
| Provider state | `fdrs-annotation-provider-state-v1` |
| Provider slot | `fdrs-annotation-provider-slot-v1` |
| Target fence | `fdrs-annotation-target-fence-v1` |
| Head | `fdrs-annotation-head-v1` |
| Manifest | `fdrs-annotation-manifest-v1` |
| Append receipt | `fdrs-annotation-append-receipt-v1` |
| Acceptance | `fdrs-annotation-acceptance-v1` |
| Retirement evidence | `fdrs-annotation-content-retirement-v1` |
| Retirement receipt | `fdrs-annotation-content-retirement-receipt-v1` |
| D4V Required intent binding | `fdrs-retirement-intent-v1` |
| D4V Covered transition | `fdrs-retirement-checkpoint-covered-v1` |
| D4V ProvenNotCommitted transition | `fdrs-retirement-checkpoint-proven-not-committed-v1` |
| Provider-local checkpoint mirror | `fdrs-retirement-checkpoint-mirror-v1` |
| Ordered record-set root | `fdrs-retirement-record-set-root-v1` |
| Activation-state aggregate | `fdrs-annotation-activation-state-v1` |
| Zero-chain sentinel | `057c4a66e4b7b746c37716c87eae9e117414cca2d017b49abe2d770bef8d17e5` = SHA-256 of ASCII `fdrs-annotation-zero-chain-v1` |
| Virgin-head sentinel | `e5a607b0f2851f99a2e124f3cc08a35e2813034b938c67f4b0eb725cad667f79` = SHA-256 of ASCII `fdrs-annotation-virgin-head-v1` |

The activation-state aggregate remains `ASCII("fdrs-annotation-activation-state-v1") || 00 || F(hash32 state-self) || F(hash32 empty-slot-0-self) || ... || F(hash32 empty-slot-3-self)` in ordinal order.

## Deterministic fixture inputs

- Base UTC: `2026-12-11T12:00:00.0000000Z`; later controlled instants add exact ticks stated by the generator.
- MachineId: `machine.vector`; SampleEventId: `42`.
- Provider scope, provider instance, policy, checkpoint, root, authentication, record, receipt, and content fingerprints are SHA-256 of their exact lowercase ASCII fixture labels.
- UUID inputs are fixed lowercase RFC-4122 `D` values listed in generator source; no random input is legal.
- Controlled IDs are lowercase ASCII fixture values and remain within the story bounds.
- Ordinary generation is `42`; N-1/N/N+1 are `510/511/512`.
- External checkpoint predecessor is generation/count `0/0`; Required is generation/count `1/1`; Covered is generation/count `2/2`. Retirement ordinal is `1`.
- Fixture authority IDs are synthetic and cannot be used as deployment defaults.

## Exact keys, roots, and enum compatibility

Every rendered key is lowercase hexadecimal SHA-256 of the strict UTF-8/ASCII preimage below. Braces show the canonical text rendering of the already validated controlled value; no whitespace, alternate case, sign, leading zero, or normalization is legal.

| Key/root | Exact preimage |
|---|---|
| Head key | UTF-8 `annotation-head-v1\n{MachineId}\n{SampleEventId invariant decimal}` |
| Manifest key | UTF-8 `annotation-manifest-v1\n{head-key lowercase hex}\n{Generation invariant decimal}` |
| Retirement operation key | UTF-8 `annotation-retirement-operation-v1\n{head-key lowercase hex}\n{PolicyRevision}\n{RequiredIntentFingerprint lowercase hex}` |
| Retirement evidence key | UTF-8 `annotation-retirement-evidence-v1\n{head-key lowercase hex}\n{retirement-operation-key lowercase hex}` |
| Retirement receipt key | UTF-8 `annotation-retirement-receipt-v1\n{retirement-operation-key lowercase hex}` |
| Required-intent key | UTF-8 `annotation-retirement-required-v1\n{ProviderScopeFingerprint lowercase hex}\n{ContinuityEpoch invariant decimal}\n{RetirementOrdinal invariant decimal}` |
| Checkpoint-mirror key | UTF-8 `annotation-retirement-checkpoint-mirror-v1\n{ProviderScopeFingerprint lowercase hex}\n{ProviderInstanceId}\n{ContinuityEpoch invariant decimal}` |
| Ordered record-set root | SHA-256 of the named-record domain `fdrs-retirement-record-set-root-v1` with `HeadKey:hash32` and `Entries:list`; each entry is a nested list of `Generation:int`, `RecordId:controlled-id`, and `RecordFingerprint:hash32` in ascending generation order |

Exact additive enum values are:

| Enum | Values |
|---|---|
| `ProviderSlotStateV1` | `Empty=0`, `Reserved=1`, `Bound=2` |
| `AnnotationTargetFenceStateV1` | `Available=0`, `AppendReserved=1`, `Retiring=2`, `Retired=3` |
| `AnnotationTargetStateV1` | `Retained=1`, `Evicted=2` |
| `RetirementCheckpointStatusV1` | `Required=1`, `Covered=2`, `ProvenNotCommitted=3` |
| `AnnotationRetirementOutcomeV1` | `Accepted=1`, `Busy=2`, `Conflict=3`, `CommitUnconfirmed=4`, `StorageUnavailable=5`, `IntegrityBlocked=6`, `Unsupported=7`, `AlreadyRetired=8` |
| `FdrsFailureCategory` additions | existing `0..9` unchanged; `Unsupported=10`, `LimitExceeded=11` |
| D3 additions | `PermanentRejectionCodeV1.StaleAnnotationHead=2`; `NotAcceptedDispositionV1.StartNewIdentityAfterRefresh=3`; all existing values unchanged |

Canonical enum bytes always use the exact lower-kebab token, never the numeric value. The accepted enum table fixture freezes both representations. `RetirementReason` and `PolicyRevision` are controlled authority-supplied identifiers, not engineering enums or defaults; fixture values are synthetic.

## Required accepted fixtures

The proposed [`canonical-vector-manifest-v2.txt`](canonical-vector-manifest-v2.txt) freezes every fixture name. Its matrix-only SHA-256 is `dfa60aa16413bdc0a636479031bc08a62f040eb916a644cd17987bebf045390b`: `72` accepted binary fixtures, `8` scenario/result fixtures, and `200` explicit rejection fixtures. The completed publication must provide each `accept.*` canonical `.bin` preimage plus a lowercase one-line `<64 hex>  <filename>` `.sha256` sidecar. It must also provide deterministic scenario/result JSON for every `scenario.*` row.

Accepted families cover:

- immutable activation boundary and aggregate before/after provider-state mutations;
- provider state generation/clock boundaries and all four slot ordinals/states/proof/transfer limits;
- target fence Available, AppendReserved, Retiring, and Retired shapes;
- head/manifest/append-receipt/acceptance/key boundaries at generation `1`, ordinary, `510`, and legal maximum `511`;
- retirement evidence/receipt and ordered record-set roots at `1`, `510`, and `511`;
- Required, Covered, ProvenNotCommitted, predecessor/Required/Covered mirror states and cumulative checkpoint roots;
- exact enum numeric/token compatibility and closed semantic result tuples;
- retained versus legally retired projection, exact replay, current restore, and same-intent pre-readiness recovery scenarios.

## Required rejection fixtures

Every record family must include binary fixtures and sidecars for: wrong discriminator, one-bit self/fingerprint mutation, missing field, reordered field, duplicate field, illegal null, wrong tag/length, noncanonical ID/UTC/UTF-8/integer/enum, trailing byte, future version, and `16 KiB + 1` row. The completed manifest records exact SHA-256, length, zero-based rejection offset, and category for every negative.

Additional exact negatives cover partial activation namespace; mutable activation-boundary substitution; state generation overflow/backward clock; illegal slot tuple/proof `7`/transfer `6`/deadline/stale fence; illegal target-fence tuple; generation `512`; wrong zero-chain/predecessor/chain/head/key link; Evicted head missing any retirement/eviction binding; Retained head carrying one; acceptance using current Evicted head instead of historical append-time head; changed ordered record-set root/policy/Required intent; retirement receipt evidence/head/sample/intent mismatch; D4V gap/reuse/rollback/cross-scope/authentication/future-version/contradictory status; stale/torn checkpoint mirror; and key case/whitespace/decimal ambiguity.

## Generator and review rule

The normative generator is a standalone package-free .NET CLI committed beside the authority. It must not reference the production D4 codec or provider assemblies. It must:

1. generate into a previously absent directory using create-new semantics;
2. validate every generated accepted record with its own strict decoder;
3. prove every negative fails at the manifest offset/category;
4. emit deterministic binary files, sidecars, scenario JSON, and a completed manifest;
5. support a read-only verify mode that regenerates in memory and checks every committed byte, sidecar, manifest row, unique path, and absence of extra files;
6. include a field-mutation test proving every immutable field changes its owning fingerprint/root;
7. include an independent second implementation or reviewer reproduction for the manifest root and a representative accepted/rejected fixture from every family.

The reviewed matrix-only manifest is not a publication. After Structural GO on this authority, vector generation, deterministic regeneration, negative stress, and downstream repins form a new exact immutable review target. D4B cannot begin from the matrix alone, generator alone, proof harness, or unreviewed binaries.

## Non-goals

- Production DTO/provider implementation.
- Selecting or implementing the external D4V authority/transport.
- Ratifying posture-B governance, backup/media policy, or activation.
- Product UI/readiness/support behavior.
- Common.DataService changes.
