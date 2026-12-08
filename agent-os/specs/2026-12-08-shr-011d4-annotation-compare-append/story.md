# SHR-011D4 — Atomic Annotation Compare-and-Append Program

## State

**Split by renewed triad review; no direct implementation.** The original eight-point story mixed additive contract/canonical/migration decisions with two-provider persistence implementation and was not one reviewable slice.

## Child stories

1. [SHR-011D4R](../2026-12-08-shr-011d4r-annotation-content-retirement/story.md) — publish the posture-B content-retirement, audit, backup/restore, and tamper contract.
2. [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) — freeze the provider-neutral compare-and-append contract, numeric bounds, canonical head/manifest/retirement evidence, FDRS-to-D3 state machine, virgin/migration posture, and closed outcomes.
3. [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) — implement and publish compare-and-append in Common.Reports with LiteDB/MongoDB parity.
4. [SHR-011D4C](../2026-12-08-shr-011d4c-annotation-content-retirement-provider/story.md) — implement and publish the separately bounded retirement provider and restore guard.

The project owner selected posture B provisionally on 2026-12-08. D4R requires controlled Product/Data Governance/Security ratification, maximum-chain feasibility evidence, and renewed triad acceptance before D4A can revise/finalize its vector set. D4B begins after D4A publication; D4C follows D4B. DHS-011B0C1 and DHS-011B remain blocked until D4C publishes and their Common.Reports pin is reviewed and updated. No Common.DataService interface or domain change is authorized.

**Priority:** P0 shared prerequisite. **Hardware:** none.
