# Sanitized legacy data-volume and gap report

## Structural aggregate evidence

| Source | Sanitized bounded evidence | Migration consequence |
|---|---|---|
| `SampleDataRepo` | Reads at most the last three discovered scan-series JSON files into a process-static list | Not a retained-history inventory; cannot establish completeness, order, or deployed volume |
| `HistoryEventRepo` | Creates three synthetic restart rows on construction; appended dated text is not loaded back | Startup rows are synthetic and persisted history is not a query authority |
| User sessions | Model has user text and login/logout timestamps only | No stable user/session identity, denied/open/incomplete lifecycle, or trustworthy event join |
| Alarm reasons | Legacy source has display compound and quantity | No approved encoded code/strength mapping or lossless conversion |

## Deployed-volume evidence

No sanitized production inventory was available in the reviewed repositories, and no customer/deployed system was queried. Therefore no defensible deployed count, byte volume, retention horizon, duplicate/gap rate, timestamp-quality distribution, or identity-collision distribution exists.

This is decisive against migration: a migration cannot prove its own completeness, identity, or size. The absence is recorded as evidence, not replaced by fabricated estimates.

## Accepted D1 bounds

Authority: Common.Reports `2176bb072fe9b4c263296c1d3b27c481c822b895`.

| Boundary | Frozen value |
|---|---:|
| Inclusive date span | 3,660 days |
| Identifier | 128 Unicode scalars |
| Annotation/source string | 4,096 Unicode scalars |
| Page | 1-500 top-level rows |
| Cursor | 512 UTF-8 bytes |
| Snapshot rows | 10,000 |
| Snapshot work | 20,000 |
| Provider call | 30 seconds monotonic |
| Snapshot lease | 5 minutes absolute |
| Active snapshots | 4, atomic admission, no queue |

Forward-only production imports zero rows. Post-cutover sources must satisfy these limits exactly; a limit failure uses its legal zero-page D1 tuple.

## Published D3 bounds relevant to cutover

Authority: Common.Reports `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`.

| Boundary | Frozen value |
|---|---:|
| Activation history | 1,024 complete generations |
| Producer attempts | 32 per immutable operation identity |
| Active query leases | 4 per machine |
| Query lease | 5 minutes absolute |
| Operation epoch | 100,000 retained rows before controlled rollover |
| Lease epoch | 10,000 retained rows before controlled rollover |

These are post-cutover control bounds, not evidence that legacy history is complete or migratable.

## Gap conclusions

- Legacy sample coverage is deliberately truncated.
- Legacy restart startup rows are synthetic and persisted history is not read back.
- Legacy event identity may collide, be missing/invalid, or contain unprovable gaps; no mapping to canonical FDRS `SampleEventId` exists.
- User/session identity, denied/open/incomplete lifecycle, and stable event association are absent.
- Local/unspecified timestamps have no controlled zone-rule provenance.
- Approved alarm code/strength mapping is absent.
- No sanitized aggregate can prove retained completeness or a lossless migration.

No tolerance converts these gaps into canonical facts. `ForwardOnlyAtCutover` avoids fabrication and starts with a controlled, zero-import history boundary.

## Disclosure rule

Validation/support may retain only aggregate counts, stable reason codes, controlled versions, and canonical hashes. It must not retain source record values, customer/sample data, identities, paths, provider details, SSI, credentials, or exception text.
