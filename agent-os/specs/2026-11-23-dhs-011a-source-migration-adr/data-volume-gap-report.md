# Sanitized legacy data-volume and gap report

## Structural volume evidence

| Source | Bounded evidence | Migration consequence |
|---|---|---|
| `SampleDataRepo` | Reads at most the last three discovered scan-series JSON files into a process-static list | Not a retained history inventory; cannot establish completeness, ordering, or deployed volume |
| `HistoryEventRepo` | Initializes three synthetic restart rows on every construction; appends new rows to dated text but does not load those files | In-memory rows are synthetic and persisted rows are write-only to the report repository |
| User sessions | Model has user text and login/logout timestamps only | No stable session identity, denied/open lifecycle, or trustworthy join cardinality |
| Alarm reasons | Legacy source has display compound and quantity | No approved encoded code/strength mapping or lossless conversion |

## Deployed-volume evidence

No sanitized production inventory was available in the reviewed repositories. No customer system was queried. Consequently there is no defensible deployed count, byte volume, retention horizon, duplicate rate, gap rate, timestamp-quality distribution, or identity-collision distribution.

This absence is decisive against migration: a migration cannot prove completeness or size itself against the SHR-011D1 limits.

## SHR-011D1 bounded target

| Limit | Frozen value |
|---|---:|
| Inclusive date span | 3,660 days |
| Identifier length | 128 Unicode scalars |
| Annotation/controlled-source string | 4,096 Unicode scalars |
| Page size | 1–500 |
| Cursor | 512 UTF-8 bytes |
| Rows per snapshot | 10,000 |
| Work per snapshot | 20,000 |
| Provider call | 30 seconds monotonic |
| Snapshot lease | 5 minutes absolute |
| Active snapshots | 4, atomic admission, no queue |

Forward-only production starts with zero imported rows. Post-cutover data must satisfy these limits as written; limit breach returns the closed `LimitExceeded` result and no source page.

## Gap conclusions

- Legacy sample coverage is deliberately truncated.
- Legacy history startup rows are synthetic.
- Persisted history text is not read back by the repository.
- Event identities may collide, be zero, exceed the signed range, or contain gaps; no proof was found.
- User/session identity and event association are absent.
- Local/unspecified timestamps have no documented zone provenance.
- Alarm code and strength mapping is absent.

No tolerance can convert these gaps into canonical facts. The selected forward-only cutover avoids fabricating data.
