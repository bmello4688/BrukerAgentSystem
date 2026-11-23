# DHS-011 implementation handoff

## DHS-011B — required

### Exact bases

- DHS-GUI base: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`.
- Common.Reports minimum published base: `664a09a9427cf2ade7fc155a1844c6505890c2bc` plus the independently accepted SHR-011D1 descendant.
- SHR-011D1 exact publication SHA must be inserted into the DHS-011B story before it becomes Development-ready; absence is a hard dependency blocker, not a value to infer.

### Branch and ownership

- Branch: `feature/dhs-011b-fdrs-producers-and-report-source`.
- Clean isolated worktree from the exact DHS base; never use the dirty canonical checkout.
- Owned production path: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`.
- Owned tests: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Tests/**` and narrowly scoped composition tests.
- Narrow composition-root hookup only after producer/query conformance passes.
- No WPF page/view-model, hardware/instrument communication, analysis algorithm, printer, or legacy report-repository changes.

### Required implementation

1. Reference the published `Reports.ReportSources.Contracts` and implement the DHS provider for `IFdrsReportSourceQuery`.
2. Compose FDRS sample, restart, annotation, and session producers at the boundaries frozen in the ADR.
3. Compose controlled machine/zone/time/source-version configuration and readiness.
4. Enforce forward-only coverage at trusted `T0`; no legacy read or import code is permitted.
5. Preserve cancellation shielding, receipt idempotency, exact outcome precedence, and zero-value failure behavior.

### Blocking prerequisites

- Published SHR-011D1 exact SHA.
- Published authoritative DHS User Management/session bridge with stable `UserId`/`SessionId`; legacy display-user state is insufficient.
- Bruker-approved encoded alarm-code/strength mapper. Without it, alarm sample completion and report readiness fail closed.
- Named DHS release/rollback owner.

### Validation matrix

- Contract/provider conformance for all SHR-011D1 outcomes, limits, cursors, ordering, snapshot leases, and N/N+1 boundaries.
- Producer failure injection: pre/post commit cancellation, ambiguous commit, restart recovery, collision, contradictory terminal, configuration mismatch.
- Equipment: events/no-events/restarts/gaps/multipage/limit.
- Event: exact event/not found/annotation/alarm reasons/unknown mapping.
- User: completed/open/denied sessions, cross-boundary sessions, no rows, stable event association.
- Cutover and rollback simulation, mixed-version rejection, forward-only history disclosure.
- DHS solution/project Release build and focused integration tests.
- Common.Reports conformance suite against the exact gitlink.
- Protected repository/gitlink and disclosure scans.

### Readiness and rollback

- Readiness states: `Disabled`, `Unavailable`, `Ready`; only `Ready` serves source values.
- Invalid/missing settings disable reporting without crashing unrelated DHS workflows.
- Pre-cutover rollback may revert the composition change.
- Post-cutover rollback must retain producers or disable reports; it cannot restore legacy reads.
- Responsible rollback owner: DHS product release owner named in the release record.

## DHS-011C — not required

Decision: `NotRequired` for v1 because `ForwardOnlyAtCutover` imports no legacy history.

No branch, worktree, migration executable, checkpoint store, or data mutation is authorized. A future migration request requires a new owner-approved ADR, data inventory, identity proof, Security review, and independently sized implementation story.
