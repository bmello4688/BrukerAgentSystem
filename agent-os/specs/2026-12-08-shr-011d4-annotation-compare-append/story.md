# SHR-011D4 — Atomic Annotation Compare-and-Append Program

## State

**Split by renewed triad review; no direct implementation.** The original eight-point story mixed additive contract/canonical/migration decisions with two-provider persistence implementation and was not one reviewable slice.

## Child stories

1. [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) — freeze the provider-neutral contract, numeric bounds, canonical head/manifest evidence, FDRS-to-D3 state machine, virgin/migration posture, retention behavior, and closed outcomes.
2. [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) — implement the accepted contract in Common.Reports with LiteDB/MongoDB parity and publish it.

D4B begins only after D4A is independently reviewed and published, including a signed Product/Data Governance/Security decision for raw annotation-content retention or a reviewed canonical retirement design. DHS-011B0C1 and DHS-011B remain blocked until D4B publishes and their Common.Reports pin is reviewed and updated. No Common.DataService interface or domain change is authorized.

**Priority:** P0 shared prerequisite. **Hardware:** none.
