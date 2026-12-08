# DHS-011B0B — Approved Alarm Mapper

## State

**Blocked on published DHS-011B0B0 and exact completion-boundary ownership.** Contract-first and Bruker SME-dependent.

## Outcome

Implement the accepted signed mapping authority as a deterministic mapper from its named non-display source key/type to encoded alarm codes and `Low | Medium | High`.

## Acceptance criteria

1. The mapper accepts only the 0B0 versioned input type/key at the Architecture-approved completion acknowledgement. It never interprets display text, compound names, quantities, thresholds, UI state, or classifier internals.
2. Output strength is exactly `Low | Medium | High` and follows the signed artifact's provenance rule.
3. Non-alarm completion produces an available empty ordered list. Alarm completion commits one or more approved encoded reasons atomically with the terminal event.
4. Ordering, duplicate handling, serialization, and canonical vectors are deterministic, ordinal, and culture-independent.
5. Unknown key returns `IntegrityBlocked / UnknownSourceCode / DoNotRetry`; malformed/contradictory known-v1 evidence returns `IntegrityBlocked / DiscontinuousSource / DoNotRetry`; a valid future version returns `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry`. All are zero-advance with `ContactSupport` guidance.
6. Mapping version/vector identity is bound into the product profile/configuration revision and cannot change silently after activation.
7. Logs, exceptions, diagnostics, support correlation, and fixtures disclose no raw key/code/mapping, substance/customer data, or classifier evidence.
8. Existing classification, thresholds, alarm UI, instrument behavior, and report calculations remain unchanged.

## Ownership

- Exclusive new project: `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.AlarmMapping/**`.
- Read-only adapter at the exact Architecture-approved completion acknowledgement.
- No edits to classifier models, Algorithms, hardware, simulator, legacy EventReporter, views, or view models.

## Validation

- Signed synthetic canonical vectors for every supported mapping plus unknown/malformed/future/missing boundaries.
- Empty/nonempty, order, duplicate, culture, serialization, atomic zero-advance, redaction, and support-correlation fixtures.
- Focused mapper tests and affected CompoundAnalyzer Release build.

## Dependencies

- Depends on accepted/published 0B0. Enables 0C1 only after independent review/publication.

**Size:** 3 points after the signed artifact and exact seam are published. **SME:** Bruker alarm/domain owner. **Hardware:** none.
