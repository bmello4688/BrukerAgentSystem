# DHS-011B0C — Controlled Reporting Context and Product Profile

## State

**Ready for triad review.** Contract-first and architecture-sensitive. Starts implementation only after accepted/published DHS-011B0A and DHS-011B0B contracts.

## Outcome

Publish the controlled DHS reporting context and product-edge `dhs-report-source-v1` profile version `1`, including every operation kind, logical identity, receipt, retry rule, readiness input, and release/rollback responsibility required by DHS-011B.

## Acceptance criteria

1. Controlled providers supply active D3 `MachineId`, reporting-zone ID/fingerprint/version, injected UTC time, configuration revision, source component/SemVer, writer/query/provider/control versions, and activation-history fingerprint. Ambient machine name, OS zone, `DateTime.Now`/`UtcNow`, assembly path/version, branch, or environment fallback is prohibited.
2. The profile freezes sample start/completion, annotation, restart start/completion, and session start/decision/end operation codes; logical-ID grammar; deterministic operation identity; accepted/proven-not-accepted receipt fields; attempt ceiling; ambiguity recovery; and exhaustion outcome.
3. Profile vectors consume the published stable actor/session bridge and encoded alarm mapper. Their versions are bound into activation/configuration evidence and cannot change silently.
4. Startup/readiness is exactly `Disabled | Unavailable | Ready`; missing/invalid/mismatched context disables reporting without crashing unrelated DHS workflows. Empty D3 control evidence never means Ready.
5. Reconciliation, conformance, successful restart receipt, writer enablement, and query enablement follow the accepted order. Writers enable before queries.
6. Generation 1 uses `Initial / ForwardOnlyCutover`; no legacy import, fallback, partial pre/post-T0 page, or dual read is present.
7. A controlled release record names the DHS release/rollback owner and approval reference. Rollback before T0 requires zero D3/FDRS evidence; after T0 only a compatible accepted stack may run.
8. Configuration, zone, version, machine, identity, receipt, and profile mismatch cases return the frozen typed outcome with zero state advance.

## Affected ownership candidates

- New contracts/profile/context/tests under `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`.
- Narrow composition registration in the exact CompoundAnalyzer host frozen by Architecture.
- Controlled configuration source selected during triad; no ad hoc edits to `appsettings`, resources, installer, or user settings.

## Validation

- Canonical vectors for every operation/receipt/retry and all version/context fingerprints.
- Startup, cutover, reconciliation, restart, cancellation, ambiguous commit, exhaustion, rollback, and mixed-version tests.
- Invalid/missing machine/zone/time/config/version/profile tests with zero state advance.
- Release-owner and rollback runbook validation.
- Focused projects plus CompoundAnalyzer Release solution build; no real hardware required.

## Non-goals and dependencies

- No Common.Reports/DataService change, public endpoint, UI, printer, authorization, report calculation, hardware, simulator, acquisition, or algorithm change.
- Depends on independently accepted/published DHS-011B0A and DHS-011B0B.
- Enables DHS-011B after independent review and publication.

**Size:** 5 points. **SME:** release owner plus DHS configuration/zone owner. **Hardware:** none.
