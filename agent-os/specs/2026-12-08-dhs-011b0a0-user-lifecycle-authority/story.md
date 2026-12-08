# DHS-011B0A0 — Authoritative User Lifecycle Contract

## State

**Blocked on DHS User Management owner decision and Architecture ownership.** This is a contract/service prerequisite, not reporting adapter work.

## Outcome

Publish a versioned User Management authority for opaque actor identity, durable session lifecycle identity, trusted access-decision time, and lifecycle transitions that reporting can consume without usernames, tokens, UI state, or inferred timestamps.

## Required owner decisions

The DHS User Management owner must publish and sign:

1. Exact service/client/store projects and files, persistence/schema impact, and compatibility/migration policy.
2. Versioned method/event shapes for admission decision, session allocation acknowledgement, session start, end, forced end, timeout, process-loss recovery, and authoritative read/replay.
3. `UserId`: existing authoritative opaque stable ID only; never username/email/display value or a hash of attempted input.
4. `SessionId`: opaque, unique, non-derivable, allocated once, persisted before response/publication, and returned unchanged after acknowledgement loss/retry/restart.
5. `DecidedUtc`/lifecycle timestamps: authoritative UTC instants from a controlled injected time source at the service boundary.
6. Immutable decision/lifecycle identity, legal monotonic transition table, terminal/end-reason enum, contradiction/collision behavior, and durable acknowledgement.
7. Unknown/nonexistent actor policy: protected audit-only, no lifecycle value, no fabricated/hashed ID, no D1 tuple, and timing-equivalent normal denial. Separately define ambiguous/corrupt authoritative resolution as a producer/readiness integrity failure; D1 `CorruptIdentity` applies only if such evidence was persisted and a query discovers it.

## Acceptance criteria

1. The accepted contract distinguishes allocated `SessionId` from deterministic operation/idempotency identity.
2. Denied lifecycle evidence requires authoritative opaque `UserId` and null `SessionId`. Unknown/nonexistent attempts never create D1-projectable lifecycle evidence. Ambiguous/corrupt authoritative resolution cannot create a denied lifecycle and follows the separately published integrity policy.
3. Lifecycle transitions cover completed, open, and proven-incomplete recovery without converting missing/ambiguous evidence into incomplete.
4. Duplicate calls, acknowledgement loss, restart, cancellation, timeout, forced logoff, and process loss are idempotent and monotonic.
5. No operator response or timing difference discloses whether an account exists.
6. Existing login, MFA, lockout, authorization, account-management, and UI semantics remain unchanged unless a separate approved story explicitly changes them.

## Validation and sizing gate

- Contract vectors, persistence/replay, migration/compatibility if required, concurrency, restart, acknowledgement-loss, timing-equivalence, and redaction tests.
- If this requires a new durable store/schema or cross-service protocol, Architecture must size it independently before implementation. It cannot be hidden inside 0A's adapter estimate.
- Mandatory independent review/publication precedes 0A.

**Size:** not estimable until owner design closes. **SME:** DHS User Management owner plus Security/UX. **Hardware:** none.
