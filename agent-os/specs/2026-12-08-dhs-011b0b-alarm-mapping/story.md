# DHS-011B0B — Encoded Alarm Code and Strength Mapping

## State

**Ready for triad review.** Contract-first and Bruker SME-dependent; production mappings require explicit owner approval.

## Outcome

Publish a deterministic DHS mapper from authoritative alarm evidence to encoded alarm codes and the frozen strengths `Low`, `Medium`, and `High`, with canonical vectors suitable for FDRS completion and report-source conformance.

## Acceptance criteria

1. A Bruker SME-approved table identifies every supported source condition, encoded code, strength, version, ordering, and duplicate rule. Production code never infers meaning from display text.
2. Strength is exactly `Low | Medium | High`; numeric quantities, thresholds, classifier internals, raw compound names, and customer-facing descriptions are not persisted or disclosed through this contract.
3. Non-alarm completion maps to an available empty ordered list. Alarm completion requires one or more approved encoded reasons committed atomically with the terminal event.
4. Ordering and duplicate handling are deterministic and culture-independent. Equivalent input produces byte-identical canonical output.
5. Unknown, missing, contradictory, malformed, or unsupported-version input fails closed as the frozen unknown-source-code/integrity outcome; it cannot complete an alarm event or enable report readiness.
6. Mapping version and canonical vector identity are bound into the DHS product profile/configuration revision and cannot change silently after activation.
7. Logs, exceptions, diagnostics, and fixtures exclude raw protected substance names, quantities, customer data, and classifier evidence.
8. Existing classification, thresholds, alarms shown to operators, instrument behavior, and report calculations remain unchanged.

## Affected ownership candidates

- New mapper/contracts/tests under `Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration/**`.
- Read-only adapters at the accepted DataAnalyzer/DE-SCION completion boundary only after Architecture freezes the exact seam.

No edits to classifier models, Algorithms, hardware, simulator, legacy EventReporter repositories, views, or view models are allowed.

## Validation

- SME-signed canonical vectors for every supported mapping plus unknown/malformed/version boundaries.
- Empty/nonempty, order, duplicate, culture, serialization, and disclosure fixtures.
- Atomic completion failure tests proving no partial terminal event on mapping failure.
- Focused mapper tests and affected CompoundAnalyzer Release build.

## Non-goals and dependencies

- No production threshold selection, classifier retraining, new alarm semantics, UI text, or hardware validation.
- Enables DHS-011B0C only after independent review and publication.

**Size:** 3 points after the SME table is supplied; otherwise blocked. **SME:** Bruker alarm/domain owner. **Hardware:** none.
