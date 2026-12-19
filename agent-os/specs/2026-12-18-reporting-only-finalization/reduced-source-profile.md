# Reduced reporting source profile

## Scope

This profile is the mandatory REP-F0G predecessor for Equipment, Event, and User reporting. REP-F0P first publishes the compatible current-annotation target-binding successor. REP-F0C..F0F then publish exact source/version pins, adapters, producer implementations, and forward-only cutover/readiness evidence. REP-F0G publishes populated conformance fixtures before downstream report implementation.

Every preview, CSV, PDF, and print output states:

> Only accepted reporting data committed on or after the bound reporting cutover is represented. Unavailable fields or report families are unavailable, not empty. The Event annotation field is the current accepted annotation at the report-source snapshot; it is not annotation history and a missing current value does not prove that no annotation existed previously.

## Fixed family schemas

| Family | Required accepted fields | Eligibility and empty meaning |
|---|---|---|
| Equipment | Stable source identity, controlled machine, positive Event ID, terminal UTC, result, opaque User ID, stable session ID, encoded alarm reasons; completed restart pairs with machine/start/end UTC. | Zero rows is valid only after ready post-cutover source completion. Missing terminal, identity, alarm, restart, profile, or cutover evidence makes Equipment unavailable. |
| Event | Exactly one accepted terminal Event with the Equipment Event fields plus versioned `ReportSourceAnnotationV1` current annotation mapping. Delivered annotation field is normalized content only. | Absent Event is typed not-found. REP-F0P first requires exact query/record/annotation target-machine equality. Within that Event group, exactly one unreferenced current candidate renders its value and an empty group renders **No current annotation was available at the report snapshot. This does not mean an annotation never existed.** A target mismatch, non-empty group with zero or multiple current candidates, or provider-declared malformed, unavailable, or unsupported outcome blocks the Event report and is never represented as null. |
| User | Completed/open/incomplete/denied lifecycle rows with stable source identity, controlled machine, opaque User ID, stable session ID where legal, trusted start UTC, end UTC plus availability state, and Events joined only by stable non-null session ID. Joined Events use the Equipment projection. | Unknown, corrupt, ambiguous, or unjoined identity blocks the page/family; it is never omitted or synthesized. Annotation is not part of the User family. |

The schema is versioned and fixed during REP-F1. After publication, a missing mandatory field blocks the family; runtime may not remove fields or vary the schema by deployment.

## Source and write ownership

1. REP-F0P owns only Common.Reports current-annotation record/target-machine validation and focused tests; it changes no public DTO, storage API/schema, or writer.
2. REP-F0C owns User lifecycle authority/adapter only.
3. REP-F0D owns alarm authority/mapper only.
4. REP-F0E owns product context, authorization, D3 control/cutover/readiness only.
5. REP-F0F owns non-D4 report-source producer hooks and integration of the REP-F0P current-annotation projection only; it does not own a new annotation mapper or read/write path.
6. REP-F0G owns populated conformance evidence only and changes no production source.

REP-F0F may write accepted non-D4 report-source rows and durable receipts; REP-F0E may write D3 control/cutover state. All report query, composition, preview, export, print, and UI paths are zero-write. No story creates, edits, appends, retires, migrates, or backfills annotation records or calls D4.

## Current-annotation authority

- Exact baseline: Common.Reports semantic authority `a000f3e7e044826ab42b64b170fe7b4c4059eea7`, runnable baseline `6da36377d828535e4c7b623ac9fe56ea1457f0db`, and Common.DataService `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`, as pinned in [current-annotation-authority.md](current-annotation-authority.md). Release consumption requires the published REP-F0P replacement pin.
- REP-F0P must reject any annotation whose enclosing record machine or payload target machine differs from the exact requested machine, including the same numeric Event ID on another machine, as exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry`. No substituted integrity reason or retry disposition is legal, and the result carries no annotation value, report-source page, report document, or partial output.
- The materializer must return exactly one unreferenced current candidate within the selected Event group or an accepted null for an empty group.
- Record/query/annotation target-machine mismatch, a non-empty group with zero or multiple current candidates, unsupported source version, missing required content, or unavailable/malformed provider state closes the Event report. Global duplicate identity and orphan predecessor validation remain outside the first-release guarantee.
- The delivered field contains normalized annotation content only. Actor, session, annotation, predecessor, record, receipt, machine, Event, storage, and query identities are not displayed, exported, printed, or content-logged.
- Present/null annotation results bind the exact Event request, source profile, cutover, and immutable query snapshot through the accepted existing report-source result.
- Effective accepted content is bounded by FDRS to 512 Unicode scalars and a derived maximum of 2,048 valid UTF-8 bytes. CRLF/lone CR normalizes to LF; tab and other controls are prohibited. Empty/whitespace-only content is invalid, not absence.
- Published REP-F0A is preserved but not consumed; REP-F0B is abandoned. Product code cannot access raw annotation persistence or provider schema.

## Required conformance evidence

- deterministic ordering, paging, totals, User/session joining, and alarm mapping;
- current annotation present, accepted-null, zero-current non-empty, multiple-current, malformed-provider, unsupported, unavailable, denied, cancellation, and provider-failure cases; each Equipment/Event/User x LiteDB/Mongo same-numeric-Event cross-machine mismatch must assert exactly `IntegrityBlocked / InconsistentMachine / DoNotRetry` and zero annotation/page/document/partial output;
- identical current-annotation projection and wording across preview, CSV, PDF, and print;
- text-only UI, literal PDF/print, exact UTF-8 CSV quoting plus unconditional apostrophe formula neutralization, prohibited-control/bidi closure, and semantic round-trip vectors from [current-annotation-authority.md](current-annotation-authority.md);
- proof that annotation content reaches no log, diagnostic, metadata field, filename, link, formula, URI, cache key, or support identifier;
- restart/replay/idempotency and forward-only D3 cutover/readiness;
- zero report-path writes, zero history-provider calls, and zero D4 calls;
- exact source/artifact/dependency pins and negative history-provider manifest from [current-annotation-authority.md](current-annotation-authority.md), focused tests, primary solution build, and independent review.
