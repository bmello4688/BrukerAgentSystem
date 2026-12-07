# DHS-011A — DHS Report Source and Migration ADR

## State

Review-ready planning decision. Implementation remains dependency-blocked until the exact published SHR-011D3c and SHR-011D2 descendant SHAs, the authoritative DHS session bridge, approved alarm mapper, reviewed DHS D3 profile, and release owner are frozen in DHS-011B.

## Outcome

Publish one accepted ADR that names every authoritative DHS producer/source needed by SHR-011D and makes a binary, testable decision between forward-only report history and controlled legacy-history migration.

## Decision summary

- History: `ForwardOnlyAtCutover`.
- Legacy files/repositories: characterization evidence only; never a production query path.
- Accepted query authority: SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895`.
- Current published control authority: SHR-011D3a/D3b `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`; unaccepted D3c work is not authority.
- DHS-011B: required for product-edge D3 profile, controlled FDRS producers, and D1 query provider after D3c/D2 publication.
- DHS-011C: `NotRequired`; no legacy record is imported.
- No runtime, product source, Common.Reports, DataService, gitlink, configuration, UI, printer, hardware, or data change is made by this story.

## Deliverables

- [Decision record](ADR-DHS-011A.md)
- [Evidence register](evidence-register.md)
- [Field/source/disposition matrix](field-source-mapping.md)
- [Sequence diagrams](sequence-diagrams.md)
- [Sanitized volume/gap evidence](data-volume-gap-report.md)
- [Operational runbooks](runbooks.md)
- [Closed readiness and D1 outcome mapping](outcomes.md)
- [DHS-011B and optional-C handoff](implementation-handoff.md)

## Required decisions

- **History:** exactly `ForwardOnlyAtCutover` or `MigrateLegacyHistory`; indefinite dual-read is prohibited.
- **Store/API:** exact FDRS, D3 control, and D1 query boundaries.
- **Identity:** exact post-cutover projection identity and explicit no legacy mapping.
- **Producers:** exact event/session/restart/annotation/alarm commit boundaries.
- **Machine/zone/time/version:** controlled D3 binding and injected TimeProvider sources; ambient sources prohibited.
- **Cutover/reconciliation/restart/rollback:** one closed procedure and zero tolerance.
- **History disclosure:** one stable permanent D1 tuple and safe operator meaning.
- **DHS-011C:** explicit Required or NotRequired decision.

## Acceptance criteria

1. Every D1 request, projection, availability, page, fingerprint, snapshot, cursor, and result field has one authoritative post-cutover source or explicit legal fail-closed disposition.
2. All 29 legal accepted D1 result tuples, including `Unavailable / HistoryUnavailable / DoNotRetry`, map without invented codes or page-bearing failures.
3. Legacy repositories/files are never approved as an ongoing report query or identity source.
4. The binary option has exact D3-controlled cutover, restart, reconciliation, rollback, and history coverage with every required decision closed.
5. Unknown/corrupt identity, gap, collision, machine/zone/version mismatch, or inconsistent join fails closed and is never converted to field-level unavailability.
6. Evidence and outcomes contain no customer/sample value, credential, deployed path, identity, exception text, SSI, provider detail, or infrastructure secret.
7. DHS-011B handoff freezes exact accepted bases/owned paths/tests/build/rollback boundaries and explicit D3c/D2 publication gates; optional DHS-011C receives an explicit disposition.

## Delivery

- Priority P0; fixed size 3 points.
- Planning artifacts only under this specification directory; application/shared source and runtime data/config remain protected.
- Agent-system base: `8f99be2529ec7be4a17efb498719471a77fb82d8`.
- Branch: `feature/dhs-011a-source-migration-adr`.
- Worktree: `C:\Git\Commercial\MrmETDSpec-dhs011a-source-migration-adr`.
- Focused validation: immutable evidence citations, links, tables, Mermaid fences, unresolved-marker scan, exhaustive D1 tuple count, owned-path diff, `git diff --check`, exact clean commit, and no co-author trailer.
- Publication requires independent Reviewer Integration acceptance of the exact planning commit. Do not merge or push during remediation.
- ADR rollback reverts only the accepted planning commit; it changes no product repository, dependency gitlink, runtime configuration, or data.
