# SHR-011D4 — Atomic Annotation Compare-and-Append Program

## State

**Split by renewed triad review; no direct implementation.** The original eight-point story mixed additive contract/canonical/migration decisions with two-provider persistence implementation and was not one reviewable slice.

## Child stories

1. [SHR-011D4R](../2026-12-08-shr-011d4r-annotation-content-retirement/story.md) — publish the posture-B content-retirement, audit, backup/restore, and tamper contract.
2. [SHR-011D4P](../2026-12-08-shr-011d4p-annotation-content-indirection/story.md) — conditional predecessor that publishes the append-storage/canonical indirection contract only if bounded indirection is selected.
3. [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) — freeze the provider-neutral compare-and-append contract, numeric bounds, canonical head/manifest/retirement evidence, FDRS-to-D3 state machine, virgin/migration posture, and closed outcomes.
4. [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) — implement and publish compare-and-append in Common.Reports with LiteDB/MongoDB parity.
5. [SHR-011D4V](../2026-12-08-shr-011d4v-retirement-checkpoint-verifier/story.md) — publish the external monotonic checkpoint verifier independently of DHS readiness.
6. [SHR-011D4C](../2026-12-08-shr-011d4c-annotation-content-retirement-provider/story.md) — implement and publish the separately bounded retirement provider against D4B and D4V.

The project owner selected posture B provisionally on 2026-12-08. Controlled Product/Data Governance/Security ratification plus reviewed current-design failure evidence precede Product, Domain, UX/Security, and Architecture selection of the retirement-storage path. D4R then publishes semantic/selected-lane authority. A lower maximum proceeds to revised D4A, which owns exact selected-lane proof; bounded indirection proceeds through separately reviewed D4P, which owns the append-storage/canonical contract and exact proof before revised D4A and triggers D4A/B/C re-estimation/repinning. D4B follows the applicable predecessors; D4V may proceed after D4R against the selected authority; D4C follows both D4B and D4V. DHS-011B0C1 and DHS-011B remain blocked until D4C publishes and their Common.Reports pin is reviewed and updated. No Common.DataService interface or domain change is authorized.

**Priority:** P0 shared prerequisite. **Hardware:** none.
