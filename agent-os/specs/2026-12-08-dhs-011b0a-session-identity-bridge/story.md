# DHS-011B0A — Stable Actor and Session Lifecycle Bridge

## State

**Ready for triad review.** Contract-first and security/UX-sensitive; do not send to Feature Engineering before unanimous Domain, User Experience/Security, and Architecture GO.

## Outcome

Publish one authoritative DHS bridge that supplies stable opaque `UserId` and `SessionId` evidence for completed, open, incomplete, and denied lifecycles. Reporting and FDRS producers consume the bridge without reading display names, access tokens, current-user UI state, or legacy report repositories.

## Acceptance criteria

1. The owning User Management/Identity boundary and exact client/service contracts are named and versioned. `UserId` is stable and opaque; `SessionId` is stable, unique, and non-null only for admitted sessions.
2. Successful access creates or returns one deterministic lifecycle identity that survives restart/retry and is captured at the producer boundary. A display username, role, email, token, or process-local object is never an identity.
3. Denied access records stable `UserId`, trusted decision time, immutable decision identity, and null `SessionId`; no denied session ID is fabricated.
4. Completed, open, and proven-incomplete states are distinct and follow the accepted D1 availability rules. Missing/ambiguous/corrupt joins fail closed and are never reclassified as incomplete.
5. Sample start captures initiating `UserId`/`SessionId` once; completion, annotation, and query joins prove the same values. Cross-session or cross-user drift returns a controlled integrity failure with no report row.
6. Start/decision/end writes are idempotent under duplicate calls, lost acknowledgement, service restart, cancellation, and the published retry ceiling. Identity collision and contradictory terminal evidence fail closed.
7. Existing login, MFA, lockout, role/capability authorization, UI, and account-management behavior is unchanged.
8. Logs, exceptions, metrics, and ordinary diagnostics exclude protected identity values and credentials.

## Affected ownership candidates

- `Applications/CompoundAnalyzer/UserManagement/UserManagement.Client/**`
- `Applications/CompoundAnalyzer/UserManagement/UserManagement.Identity.Service/**`
- A new narrowly owned reporting/session bridge and tests under `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`

Architecture must freeze exact files/projects and prevent overlapping edits with DHS authorization work before development-ready status.

## Validation

- Contract and serialization vectors for all four lifecycle states.
- Duplicate/retry/restart/cancellation/collision and zero-mutation failure tests.
- Stable sample/session association and denied-null-session fixtures.
- Security/disclosure tests proving no protected identity or token output.
- Focused User Management and bridge builds/tests plus the affected CompoundAnalyzer Release build.

## Non-goals and dependencies

- No authorization-policy, capability, MFA, account schema, UI, report calculation, or legacy repository changes.
- Depends on the accepted DHS-011A decision and published report-source contracts.
- Enables DHS-011B0C; DHS-011B remains blocked until this story is independently reviewed and published.

**Size:** 5 points. **SME:** DHS User Management owner. **Hardware:** none.
