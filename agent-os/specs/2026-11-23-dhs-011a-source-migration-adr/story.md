# DHS-011A — DHS Report Source and Migration ADR

## State

Review-ready planning decision. Implementation remains blocked until SHR-011D1 is independently accepted and published and the DHS-011B prerequisites in the implementation handoff are satisfied.

## Outcome

Publish one accepted ADR that names every authoritative DHS producer/source needed by SHR-011D and makes a binary, testable decision between forward-only report history and controlled legacy-history migration.

## Decision summary

- History: `ForwardOnlyAtCutover`.
- Legacy files and repositories are characterization evidence only and are never a production query path.
- Post-cutover query API: `Reports.ReportSources.Contracts.IFdrsReportSourceQuery` from SHR-011D1.
- DHS-011C: `NotRequired` because no legacy records are imported.
- DHS-011B: required to compose controlled FDRS producers and the DHS query provider.
- No runtime, product source, gitlink, configuration, or data changes are made by this story.

## Deliverables

- [Accepted decision record](ADR-DHS-011A.md)
- [Evidence register](evidence-register.md)
- [Field/source/identity mapping](field-source-mapping.md)
- [Sequence diagrams](sequence-diagrams.md)
- [Sanitized data-volume and gap report](data-volume-gap-report.md)
- [Cutover/restart/rollback/support runbooks](runbooks.md)
- [Closed outcome table](outcomes.md)
- [DHS-011B and DHS-011C implementation handoff](implementation-handoff.md)

## Acceptance criteria

1. Every SHR-011D1 input field has exactly one authoritative post-cutover source or an explicit fail-closed disposition.
2. Legacy repositories/files are never approved as an ongoing report query path.
3. The selected option has exact cutover, restart, reconciliation, rollback, and history-coverage behavior with every required decision closed.
4. Unknown/corrupt identity, gaps, duplicate/collision, machine mismatch, zone failure, or inconsistent session/event joins fail closed.
5. Evidence and outcomes contain no customer/sample values, credentials, paths from deployed systems, identities, exception text, or provider details.

## Delivery

- Priority P0; fixed size 3 points.
- Planning artifacts only under this specification directory.
- Agent-system base: `8f99be2529ec7be4a17efb498719471a77fb82d8`.
- Branch: `feature/dhs-011a-source-migration-adr`.
- Worktree: `C:\Git\Commercial\MrmETDSpec-dhs011a-source-migration-adr`.
- Publication requires independent Reviewer Integration acceptance of the exact planning commit.
- Rollback reverts only the accepted agent-system planning commit.
