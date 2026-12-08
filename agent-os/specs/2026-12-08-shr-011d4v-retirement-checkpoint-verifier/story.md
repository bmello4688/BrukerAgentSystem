# SHR-011D4V — Retirement Checkpoint Verifier

## State

**Contract-first predecessor; blocked on signed D4R authority inputs.** The named deployment/operations checkpoint authority must identify the controlled system of record and authentication mechanism. D4V is product-neutral, independently publishable, and must not depend on later DHS 0C2.

## Outcome

Publish the authenticated monotonic retirement-checkpoint evidence and verifier boundary that D4C and readiness use to prevent stale backup, snapshot, replica, or replacement media from resurrecting retired annotation content.

## Acceptance criteria

1. Publish a provider-neutral verifier interface and logical `RetirementCheckpointAttestationV1` containing authority/version, provider scope, monotonic checkpoint sequence, covered retirement-operation/evidence binding, issued UTC, policy revision, authentication metadata, and self-fingerprint/signature binding. D4A freezes any Common.Reports canonical binding; the external authority owns its authenticated transport and system of record.
2. Freeze update order: a retirement transaction commits locally; the external authority advances monotonically to cover its exact receipt/evidence; D4C remains not-ready for restore/export until coverage is proven. A lower/equal replay never removes coverage; contradictory same-sequence evidence is integrity blocked.
3. Freeze read/verify behavior, authentication, freshness/availability, replication, disaster recovery, key/credential rotation, and safe correlation. Missing, stale, unauthenticated, future-version, or contradictory evidence fails closed and projects no content.
4. Keep the authoritative checkpoint outside the provider backup/snapshot/replacement rollback unit. Restore eligibility compares the restored provider's proven retirements with the external checkpoint before readiness.
5. Publish separate evidence for class-B external controls and consume class-C operational attestations without claiming Common.Reports implements them.
6. If no existing controlled authority can meet this boundary, split and independently review a new durable checkpoint service before D4C. Do not hide a new service inside D4C or DHS 0C2.

## Validation

- Monotonic advance, equal replay, lower replay, contradictory sequence, authentication failure, unavailable authority, stale/future version, key rotation, replica lag, DR failover, and complete authority replacement.
- Provider current/stale/torn/offsite/snapshot/replica/replacement restore eligibility.
- Cross-scope substitution, one-bit tamper, disclosure redaction, bounded timeout, opaque correlation, and no content projection.
- Detached security/architecture review and exact publication pin consumed by D4C.

## Non-goals

- Provider deletion, backup product implementation, media destruction, DHS UI/readiness policy, Common.DataService API changes, or inferring the external authority.

**Priority:** P0. **Size:** 5 points for an adapter to an existing controlled authority; re-estimate/split if a new durable service or cryptographic authority is required. **Hardware:** none.
