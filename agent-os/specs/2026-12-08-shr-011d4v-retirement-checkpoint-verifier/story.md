# SHR-011D4V — Retirement Checkpoint Verifier

## State

**D4A byte authority published; D4V remains blocked on the named external authority.** D4V pins Agent OS publication `7f2b8984f91f201d75f99a6ab5d95f78a0bf9352`, package tree `992f0ee9cb1a60808d97b7cd7da1865b7a695799`, and completed-manifest SHA-256 `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596` for the product-neutral Required/Covered/ProvenNotCommitted and local-mirror byte bindings. The named deployment/operations checkpoint authority must still identify the controlled system of record, authentication mechanism, replication/DR behavior, rollback detection, and credential rotation; synthetic D4A fixture identities do not select that authority. D4V is independently publishable, must not depend on later DHS 0C2, and remains Development NO-GO until the named authority and this exact repin receive independent acceptance.

## Outcome

Publish the authenticated monotonic retirement-checkpoint evidence and verifier boundary that D4C and readiness use to prevent stale backup, snapshot, replica, or replacement media from resurrecting retired annotation content.

## Acceptance criteria

1. Publish logical `RetirementIntentV1` and `RetirementCheckpointAttestationV1` plus a provider-neutral begin/finalize/read-delta/verify interface. The external authority allocates a contiguous provider-scope retirement ordinal and a monotonic checkpoint generation; no gap, reuse, rollback, or cross-scope substitution is legal.
2. A Required intent is durably recorded **before** local deletion. It binds authority/version, provider scope and instance/continuity epoch, retirement ordinal, deterministic operation key, expected retained-head fingerprint, policy revision, issued UTC, previous checkpoint fingerprint/root, and authentication/self binding. Only its durable authenticated acknowledgement authorizes D4C to enter the local Retiring fence/transaction.
3. The local transaction binds the exact Required intent key/ordinal/fingerprint. After local commit, the authority appends a Covered transition bound to the exact retirement evidence/receipt fingerprints. `ProvenNotCommitted` is legal only from conclusive no-possible-commit proof on the same continuously attested provider instance/epoch. Cancellation, timeout, unavailable or restored provider, and ambiguous evidence leave the intent Required.
4. Every Required/Covered/ProvenNotCommitted transition advances an append-only checkpoint generation and binds the previous checkpoint fingerprint plus a cumulative provider-scope intent-chain root/count. The root commits in ordinal/transition order to every intent and status; latest checkpoint therefore covers all earlier retirements, not only the last operation. Contradictory same ordinal/generation or a gap is integrity blocked.
5. D4C stores a provider-local checkpoint mirror only after verifying the external transition. Provider readiness, content projection, export, backup eligibility, and further retirement remain blocked while the external generation/root is ahead, unavailable, stale, unauthenticated, future-version, contradictory, or contains any unresolved Required intent.
6. Restore comparison uses bounded authenticated delta pages/manifests from the restored local generation/root to the external latest generation/root. Every Covered intent missing locally and every Required intent must be satisfied before readiness. On provider loss/restore, the controlled recovery authority may apply the same Required/Covered retirement intent to the restored target under its original identity before content exposure, then attest/finalize/mirror it; this is explicit recovery, never caller retry, silent repair, or a replacement operation. A stale backup can never prove `ProvenNotCommitted`.
7. Freeze interface authentication, bounded page size/count/bytes/time, freshness/availability, replication, disaster recovery, key/credential rotation, authority rollback detection, and safe opaque correlation. D4A freezes Common.Reports intent/mirror bindings and exact vectors; the external authority owns authenticated transport and system of record.
8. Keep the authoritative checkpoint and intent chain outside the provider backup/snapshot/replacement rollback unit. Publish separate evidence for class-B external controls and consume class-C operational attestations without claiming Common.Reports implements them.
9. If no existing controlled authority can meet this boundary, split and independently review a new durable checkpoint service before D4C. Do not hide a new service inside D4C or DHS 0C2.

## Validation

- Crash/cancel before Required prepare, after Required/before local fence, after fence/before local commit, after local commit/before Covered, after Covered/before local mirror, and after mirror; provider loss at every boundary.
- Cumulative ordinals/generations `0/1/2`, gaps, duplicate/contradictory transition, equal/lower replay, root/count mismatch, bounded delta paging N/N+1, authentication failure, unavailable authority, stale/future version, key rotation, replica lag, DR failover, and authority rollback/replacement.
- Provider current/stale/torn/offsite/snapshot/replica/replacement restore eligibility, including controlled same-intent retirement of resurrected content before readiness.
- Cross-scope substitution, one-bit tamper, disclosure redaction, bounded timeout, opaque correlation, and no content projection.
- Detached security/architecture review and exact publication pin consumed by D4C.

## Non-goals

- Provider deletion, backup product implementation, media destruction, DHS UI/readiness policy, Common.DataService API changes, or inferring the external authority.

**Priority:** P0. **Size:** 5 points for an adapter to an existing controlled authority; re-estimate/split if a new durable service or cryptographic authority is required. **Hardware:** none.
