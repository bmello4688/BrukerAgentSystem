# DHS-011 implementation handoff

## DHS-011B — required, dependency-blocked

### Exact accepted bases and publication gates

- DHS-GUI implementation base: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`.
- Accepted D1 authority: Common.Reports `2176bb072fe9b4c263296c1d3b27c481c822b895`.
- Current published D3a/D3b authority: Common.Reports `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a`.
- D3c was not accepted/published at ADR remediation time. Before DHS-011B becomes Development-ready, Coordinator Architecture must replace the Common.Reports base with the exact published D3c SHA and then the exact published D2 descendant SHA; no feature-branch/candidate SHA or equivalent tree is permitted.
- Any DHS base advancement or Common.Reports descendant changes this handoff back to dependency review; agents must not infer compatibility.

### Branch, worktree, and owned paths

- Branch: `feature/dhs-011b-fdrs-producers-and-report-source` from exact DHS base above.
- Worktree: a new clean isolated DHS worktree recorded in the DHS-011B story; never use a dirty canonical checkout.
- Owned production path: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`.
- Owned tests: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Tests/**` plus narrowly scoped composition-root tests.
- Narrow composition-root hookup only after product profile, producer, control, and query conformance pass.
- Prohibited: Common.Reports/DataService edits, product gitlink advancement outside the reviewed branch, legacy repository changes, WPF view/view-model changes, runtime data/config mutation, printer, hardware/instrument, simulator, acquisition, or analysis changes.

### Exact implementation contract

1. Reference the published D1 query contract and published D3c/D2 composition; use the same injected transactional store for FDRS, D3, and D2.
2. Implement the product-edge `dhs-report-source-v1` profile version `1` in the owned DHS path. Register it explicitly; no default/fallback profile and no DHS literal in Common.Reports.
3. Freeze and test the closed DHS operation kinds for sample start/completion, annotation, restart start/completion, and session start/decision/end. For each, freeze logical-ID grammar, deterministic operation identity, exact D3 receipt shape, and retry/exhaustion policy before production composition.
4. Compose FDRS/D3 producers only at the product boundaries in the ADR. Product behavior is observed, not changed.
5. Implement the D1 provider through `IFdrsReportSourceQuery`, including the exact field/source/availability/identity matrix and all 29 legal result tuples in [outcomes](outcomes.md).
6. Bind active D3 machine, mapping version, zone ID/fingerprint/version, profile ID/version, source component/SemVer, writer/query/provider/control versions, configuration revision, and activation-history fingerprint. Ambient machine/zone/time/version sources are forbidden.
7. Enforce generation-1 `Initial / ForwardOnlyCutover` coverage. No legacy read, import, fallback, partial pre/post-T0 page, or dual-read code is permitted.
8. Preserve D3 operation identity, accepted/proven-not-accepted receipts, attempt ceiling, ambiguous-commit resolution, activation quiescence, D3 lease admission, D1 snapshot/cursor binding, cancellation shielding, and zero-value failures.
9. Readiness states are `Disabled`, `Unavailable`, and `Ready`; empty D3 history/lease/operation state never means Ready. Writers enable before queries.

### Blocking prerequisites

- Exact published D3c and D2 descendant SHAs frozen in the story and product gitlink plan.
- Published authoritative DHS User Management/session bridge with stable `UserId`/`SessionId`; display username/current-user state is insufficient.
- Bruker-approved encoded alarm-code/strength mapper. Absence or unknown input blocks alarm completion/report readiness; raw compound names and quantities are prohibited.
- Reviewed product-edge DHS profile table and canonical vectors for every operation/receipt/retry shape.
- Named DHS release/rollback owner and controlled approval reference.

### Validation matrix

- D1 provider conformance: all 29 tuples, exact `HistoryUnavailable`, 4/5 admission, deadline N/N+1, cancellation boundaries, lease/cursor tamper/replay/binding/expiry, source omission/overlap/reorder, field availability order, page/row/work/string limits, and canonical fixtures.
- Field/source tests: source identity algorithms; source/profile/component versions; annotation/alarm availability; completed/open/incomplete/denied sessions; request/page/fingerprint/snapshot metadata; activation-history fingerprint binding.
- D3 profile/control tests: every operation/receipt shape, deterministic retry, attempt 32 exhaustion, accepted/proven-not-accepted recovery, unsupported profile/version, complete quiescence precedence, generation 1 cutover, successor, compatible zero-write rollback, and no-ready empty state.
- Producer fault injection: pre/post commit cancellation, lost acknowledgment, ambiguous commit, restart recovery, identity collision, contradictory terminal, machine/zone/config mismatch, incomplete session, source gap, and import evidence under forward-only policy.
- Report families: Equipment events/no-events/restarts/multipage; Event exact/not-found/annotation/alarm; User completed/open/incomplete/denied/no-row/cross-boundary/stable-session joins.
- Operational simulation: cutover, reconciliation, process restart, mixed-version rejection, pre/post-T0 rollback, query drain, disclosure, and zero legacy reads/imports.
- Build: affected DHS projects and solution in Release; exact published Common.Reports D1/D3/D2 conformance against the reviewed dependency; `git diff --check`; format, owned-path, protected-repository, disclosure, and clean-worktree checks.
- Real hardware is not required for this report integration validation. Any future hook that changes instrument behavior is out of scope and requires a separately reviewed story.

### Readiness and rollback

- Invalid/missing settings or dependencies disable reporting without crashing unrelated DHS workflows.
- Before T0 and with zero D3/FDRS rows, the reviewed composition may be reverted.
- After T0, producers and immutable data remain; only a compatible accepted stack may run, otherwise queries stay disabled.
- Responsible rollback owner: the named DHS product release owner in the controlled release record.

## DHS-011C — not required

Decision: `NotRequired` because `ForwardOnlyAtCutover` imports no legacy history.

No branch, worktree, migration executable, checkpoint store, import profile, product gitlink, or data mutation is authorized. If the owner later selects migration, a new DHS-011C must start from then-current exact published DHS/Common.Reports bases and independently freeze sanitized inventory, identity proof, D3 migration profile/receipt shapes, restart checkpoints, reconciliation, rollback, Security review, and validation. It cannot amend this ADR silently.
