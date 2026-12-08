# DHS-011B0A — Reporting Actor/Session Adapter

## State

**Blocked on published DHS-011B0A0 and exact Architecture ownership.** Adapter-only, contract-first, and Security/UX-sensitive.

## Outcome

Adapt the accepted User Management lifecycle contract to reporting evidence without modifying User Management service contracts, persistence, schemas, login behavior, or authorization semantics.

## Published inputs

- 0A0 supplies versioned opaque `UserId`, allocated opaque `SessionId`, authoritative `DecidedUtc`, immutable decision/lifecycle identity, lifecycle transition/end reason, and durable acknowledgement.
- D3 supplies `ReportSourceControlContractV1.MaximumOperationAttempts == 32`; attempt 32 terminalizes, and attempt 33/replacement identity is prohibited.
- The adapter never owns an ambient clock or retry ceiling.

## Acceptance criteria

1. `SessionId` is allocated once by 0A0, persisted before publication, and returned unchanged across acknowledgement loss, retry, and restart. It is non-derivable. Only D3 operation/idempotency identity is deterministic.
2. Successful admitted lifecycle evidence contains the accepted opaque IDs and timestamps unchanged. Display username, role, email, token, current-user UI state, and process-local objects are prohibited.
3. A denied lifecycle is emitted only for an authoritative opaque `UserId`; `SessionId` is null. Unknown/nonexistent attempted actors remain protected audit-only, emit no lifecycle value or D1 tuple, and receive timing-equivalent normal denial.
4. Ambiguous/corrupt authoritative resolution emits no lifecycle value and is a producer/readiness integrity failure. D1 `IntegrityBlocked / CorruptIdentity / DoNotRetry` is returned only if corrupt/ambiguous persisted evidence is later discovered by a query. No response, log, metric, exception, or support surface reveals whether an account exists.
5. Completed, open, and proven-incomplete states follow the accepted D1 rules. Missing/ambiguous/corrupt joins fail closed and are never reclassified as incomplete.
6. Sample start captures initiating `UserId`/`SessionId` once; completion, annotation, and query joins prove the same values. Cross-user/session drift returns the legal integrity tuple with zero row.
7. Duplicate/retry/restart/cancellation obey D3's fixed 32-attempt authority. Identity collision and contradictory terminal evidence fail closed.
8. Existing login, MFA, lockout, role/capability authorization, account management, and UI behavior is unchanged.

## Ownership

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.Identity/**`.
- Read-only consumption of the published 0A0 client contract.
- No edits to `UserManagement.Identity.Service`, its database/migrations, or `UserManagement.Client` are authorized in this story.
- Exact sample/session hook files remain blocked until Architecture publishes the accepted ownership table.

## Validation

- Contract/serialization vectors for completed, open, incomplete, authoritative denied, unknown/nonexistent audit-only denial, and ambiguous/corrupt integrity cases.
- Session opacity/non-derivation, allocation acknowledgement loss, timeout/forced-end/process-loss, duplicate/retry/cancellation/collision, and cross-user/session drift.
- Timing-equivalence and log/metric/exception/support-correlation redaction fixtures.
- Focused adapter build/tests plus affected CompoundAnalyzer Release build.

## Non-goals and dependencies

- No User Management service/schema/store changes, authorization policy, MFA, UI, FDRS operation-profile, or legacy repository changes.
- Depends on accepted/published 0A0. Enables 0C1 only after independent review/publication.

**Size:** 3 points after 0A0 publication. **SME:** DHS User Management owner and Security/UX. **Hardware:** none.
