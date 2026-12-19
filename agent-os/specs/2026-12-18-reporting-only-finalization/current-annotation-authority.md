# Current-annotation authority and negative dependency manifest

## Baseline authority and required compatible successor

The first reporting release consumes the current-annotation projection only, but it may not ship directly on the baseline materializer below. REP-F0P must first publish a compatible Common.Reports successor that binds each annotation payload target machine to its enclosing record machine before projection.

- Common.Reports semantic authority: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.Reports runnable baseline: `6da36377d828535e4c7b623ac9fe56ea1457f0db`, which contains `a000f3e7...` and adds the reviewed deterministic storage-query ordering required by the pinned storage dependency. It is evidence input, not the final release pin.
- Common.DataService implementation dependency: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Target: `net9.0`, Release.
- Reference build toolchain used to reproduce the hashes below: .NET SDK `10.0.301`.
- `Reports.ReportSources.Contracts` and `Reports.Persistence.DataService` have no NuGet package references at this authority; their resolved graph is project-only.

The accepted identities remain `ReportSourceAnnotationV1`, `ReportSourceEventV1`, the D1 Event request/result taxonomy, `ReportSourceQueryMaterializerV1`, and `DataServiceFdrsReportSourceQueryV1`. Baseline `6da36377...` groups annotation payloads by `TargetSampleEventId` and loses the enclosing record machine before resolution. REP-F0P must preserve the record envelope long enough to require ordinal equality among the query machine, `FdrsRecord.MachineId`, and `EventAnnotation.TargetMachineId`; any mismatch closes the complete query as exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry` before a current value is projected, with no annotation value, report-source page, report document, or partial output. No other integrity reason or retry disposition is legal for this mismatch. After that check, an empty Event group maps to `ReportSourceAnnotationV1.Absent()`, exactly one candidate whose `AnnotationId` is not referenced by another record in that group maps to `Present(value)`, and zero or multiple such candidates map to a closed integrity failure. Global annotation-ID uniqueness and orphan-predecessor validation remain outside this current-only release, and no history is exposed.

REP-F0P changes only the existing Common.Reports materializer and focused tests. It adds no public DTO, storage API, schema, index, migration, write path, or D4 dependency. Because Equipment, Event, and User queries all call the shared `BuildEvents` path, it must prove on LiteDB and MongoDB that every same-numeric-Event cross-machine case returns exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry` with no annotation value, report-source page, report document, or partial output. It must also preserve unchanged present, accepted-null, zero-current, and multiple-current behavior for all three projections, refresh the exact source/reference-artifact manifest, and receive independent review before REP-F0C/F0D/F0E begin.

## Source identity

The following SHA-256 values bind the consumed source bytes at `6da36377...`. The first six files retain the semantic bytes from `a000f3e7...` and have the same Git blob identity at later published REP-F0A commit `cd984b757d64c5640d25d45bb05a9f43d1d28f2f`; byte identity does not authorize consuming REP-F0A.

| File | SHA-256 |
|---|---|
| `Reports.ReportSources.Contracts/SourceProjections.cs` | `651380cfa18be1a6d42275a79a9757c1c3681cb639b47c008222c1eaae0fc195` |
| `Reports.ReportSources.Contracts/SourceQueryRequests.cs` | `6fd753081e439ec2d9c54a8c3be11c326509160593386f6a787ca055d2e75d94` |
| `Reports.ReportSources.Contracts/SourceQueryPrimitives.cs` | `9027fc38edee9cd716a4fee770839523de319dbc5e70a358558ad0c267498b6c` |
| `Reports.ReportSources.Contracts/SourcePagesAndResults.cs` | `37bac2c850ad7f8351d9390a9a19c85bab0a9c9fbcb1e4ffa7b80cc2a6ca09d1` |
| `Reports.Persistence.DataService/ReportSourceQueryMaterializerV1.cs` | `ea6d387cc23797af0ecb05bb6f6e2d96ace95ca481af097e1255bda6623446f3` |
| `Reports.Persistence.DataService/DataServiceFdrsReportSourceQueryV1.cs` | `51718e5436e8cce1a672fe9f95ed6d6bd4824bdc8a6f260a1dcaada2180ca970` |
| `Reports.Persistence.DataService/DataServiceFdrsRepository.cs` | `a67a0b7d5aa2e231a0f910a7018cd818e79260ed141c6abaec6dfb408925162f` |
| `Reports.Persistence.DataService/DataServiceFdrsImportService.cs` | `0a90b9554f6c16d30856fb676ab506883884c97d74225a8b5ff192582d1a8986` |

## Reference artifacts and resolved project graph

| Artifact | Bytes | SHA-256 |
|---|---:|---|
| `Reports.ReportDomain.dll` | 73,216 | `44f7424889f4a8d0799613d25e4e19abbb46d1c3db3219db5a78bb366aa3653e` |
| `Reports.ReportSources.Contracts.dll` | 66,048 | `55ce2881d93430841abc2a23e0f0e360df0254a3b64bb4031ee6b3cfc3dd9342` |
| `Reports.ReportSourceControl.Contracts.dll` | 89,600 | `a76255868b36439719cc05f2d834ed88c1f21b8d4d7d1d7ee283493b318b503e` |
| `Reports.Fdrs.Contracts.dll` | 86,528 | `f7f889d51127438d0f48eff70dc5874c12e969805e97e22b1772e9a3e1f97ed3` |
| `Reports.Fdrs.Application.dll` | 32,768 | `78eced7dfe53c81c62167f53d7227ee14896aebcace50b82e4cfb51d567b0e0b` |
| `Reports.Fdrs.Import.dll` | 12,800 | `2d0998756c23756631fcda8a3346233b8587c019c2eed7a441f053591cca62d0` |
| `Reports.Persistence.DataService.dll` | 333,312 | `8567da745301a62a99a09fac57943bafeaf848ea1fd9b9a765f5da33deffebc7` |
| `DataService.Storage.Abstractions.dll` | 41,984 | `2f3c9dbf9e497887159ee396a5788b085efba06741fc6612d657e1925bbf9f7e` |

Resolved project graph:

1. `Reports.ReportSources.Contracts -> Reports.ReportDomain`.
2. `Reports.Persistence.DataService -> Reports.Fdrs.Application -> Reports.Fdrs.Contracts`.
3. `Reports.Persistence.DataService -> Reports.Fdrs.Import -> Reports.Fdrs.Contracts`.
4. `Reports.Persistence.DataService -> Reports.ReportSources.Contracts -> Reports.ReportDomain`.
5. `Reports.Persistence.DataService -> Reports.ReportSourceControl.Contracts`.
6. `Reports.Persistence.DataService -> DataService.Storage.Abstractions` from exact Common.DataService `e67bd8e0...`.

These hashes reproduce the reviewed baseline and identify the exact bytes REP-F0P must supersede. REP-F0P publishes the replacement Common.Reports commit and changed source/artifact hashes. REP-F0G re-attests that successor plus unchanged dependencies. If a different SDK legitimately changes a reference artifact hash, the complete replacement artifact manifest requires independent review before REP-F1; silent substitution is prohibited.

## Current-value bounds and disclosure

- The accepted FDRS `EventAnnotation` source normalizes CRLF/lone CR to LF, rejects controls other than LF, and limits content to 512 Unicode scalar values. The broader report-source string envelope does not increase this effective annotation limit.
- The derived maximum valid UTF-8 payload is 2,048 bytes. Conformance covers 512/513 scalars and the 2,048-byte maximum.
- Empty or whitespace-only content is invalid; it is not accepted absence.
- `Available` plus null is the only accepted no-current-value state.
- `Unknown`, incomplete, unauthorized, unavailable, malformed, unsupported, or record-machine/annotation-target-machine mismatch outcomes block the Event report and produce no partial output. Within the Event group, zero current candidates from a non-empty set and multiple current candidates also block. Global duplicate identities and orphan predecessors are not independently attested and are not claimed as first-release reporting guarantees.

## Context-safe output encoding

Annotation content is untrusted text. One accepted semantic value is shared across formats, but each format applies its own non-executable transport encoding.

1. Re-attest the source-normalized value before output. Permit LF; reject tab, NUL, every other C0/C1 control, and every Unicode `Bidi_Control` scalar: U+061C, U+200E, U+200F, U+202A-U+202E, and U+2066-U+2069. CRLF/lone CR acceptance is tested at the FDRS boundary, where it must normalize to LF before projection. Rejection blocks the Event report with no partial output.
2. UI uses a text-only control with markup parsing and hyperlink activation disabled. Markup-like text is displayed literally.
3. PDF and print use literal text/glyph emission through the qualified document renderer. Annotation text cannot create document structure, actions, JavaScript, attachments, links, metadata, or a print command.
4. CSV is UTF-8, comma-delimited, CRLF record-terminated, and every annotation cell is double-quoted with each embedded double quote doubled. Embedded semantic LF remains inside the quoted cell.
5. Before CSV quoting, prefix every non-null annotation cell with one ASCII apostrophe. This unconditional transport marker prevents formula interpretation regardless of leading spaces, LF, `=`, `+`, `-`, or `@`; tab and raw CR are not valid projected inputs. It is not part of the semantic annotation value. The schema-aware conformance decoder removes exactly the one injected apostrophe; an original leading apostrophe therefore round-trips as two transported apostrophes and one semantic apostrophe.
6. Annotation content is never used as a formula, hyperlink target, URI, filename, worksheet name, document title/metadata, diagnostic, correlation value, support code, cache key, or log field.

Vectors cover leading `=`, `+`, `-`, `@`, spaces, comma, double quote, LF/multiline content, source CRLF/lone-CR normalization, original leading apostrophe, markup-like text, tab, NUL, disallowed controls, ALM/LRM/RLM, embeddings/overrides/PDF, isolates/PDI, 512 scalars, 513 scalars, 2,048 UTF-8 bytes, and semantic round-trip parity across UI, CSV, PDF, and print. Dangerous-but-valid text is rendered literally or CSV-neutralized; every `Bidi_Control` and other prohibited control closes the Event report.

## Negative dependency manifest

Production builds for this release must prove all of the following:

1. No dependency, registration, reflection root, serializer context, source-generation input, or runtime type reference contains `AnnotationHistory`, `AnnotationHistoryPageCompletedV1`, `AnnotationHistorySnapshotCompletedV1`, a history cursor/snapshot, a terminal history receipt, or a history signing-key interface.
2. No source or binary from rejected REP-F0B `6c1f360fddbd9312d25b8e50a140ffa4b3d526f5` is merged, packaged, copied, or registered.
3. Published REP-F0A `cd984b757d64c5640d25d45bb05a9f43d1d28f2f` remains historical/non-consumed. Production resolves only the independently accepted REP-F0P successor and its refreshed current-value artifacts, not REP-F0A contract artifacts or baseline `6da36377...` by itself.
4. Product code performs no raw annotation-provider read, provider-schema access, annotation write, history query, Common.DataService API/schema addition, or D4 call.
5. Preview, CSV, PDF, and print consume the same accepted `ReportSourceEventV1.Annotation` semantic value, apply the context-specific encoders above, and preserve separate view/export/print authorization.

REP-F0G publishes the machine-readable dependency/artifact manifest and negative scan. REP-F1 independently re-attests it before report composition begins, and REP-F4 repeats it against the release candidate.

## Deferred immutable-history V2 prerequisite

Immutable annotation history remains outside this release. Reopening it requires a separately reviewed REP-F0A2/V2 authority before any provider implementation:

1. V1 history bytes remain preserved but provider-ineligible. V2 uses a distinct query kind/version, request and descriptor fingerprints, cursor/page/aggregate/terminal domains, and rejects every V1/V2 downgrade, reinterpretation, or replay before snapshot allocation.
2. V2 orders accepted records by non-decreasing `OccurredUtc`, then ordinal `CommittedRecordId`; equal-time committed records remain legal. `OccurredUtc` must still equal payload `CreatedUtc`, and the complete predecessor chain remains mandatory.
3. Common.DataService must first publish product-neutral physical pushdown for the existing AND filters, ordinal sorts, and limits in LiteDB and MongoDB, or an equivalently bounded provider mechanism that exposes no storage schema/selectors to product callers. Logical post-materialization `Limit` is not acceptable evidence.
4. A V2 page attempt executes its exact-time continuation query and later-time query in one immutable provider snapshot. The second query fills only the unused portion of the shared 501-position budget; cancellation or failure between them emits no page. Cursor bindings include `(LastOccurredUtc, LastCommittedRecordId)`, ordinal, cumulative counters, request/snapshot/profile/cutover/provider/key identities, absolute expiry, and ordering version.
5. The contract freezes the resulting worst-case query-operation ceiling, work/deadline accounting, native ordinal-collation proof, page/aggregate/receipt roots, replay separation, 500/501 equal-time and transition vectors, 10,000/10,001 boundaries, and readiness closure when existing fixtures violate predecessor order.

No part of this deferred prerequisite authorizes schema/backfill work, annotation writes, D4, or REP-F0B remediation in the current release.
