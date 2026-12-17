# SHR-011D4 — Atomic Annotation Compare-and-Append Program

## State

**Split by renewed triad review; no direct implementation.** The original eight-point story mixed additive contract/canonical/migration decisions with two-provider persistence implementation and was not one reviewable slice.

## Child stories

1. [SHR-011D4R](../2026-12-08-shr-011d4r-annotation-content-retirement/story.md) — publish the posture-B content-retirement, audit, backup/restore, and tamper contract.
2. [SHR-011D4P](../2026-12-08-shr-011d4p-annotation-content-indirection/story.md) — conditional predecessor that publishes the append-storage/canonical indirection contract only if bounded indirection is selected.
3. [SHR-011D4T](../2026-12-17-shr-011d4t-multi-partition-transaction-contract/story.md) — freeze the additive bounded two-partition Common.DataService transaction contract required by D4 atomicity.
4. [SHR-011D4U](../2026-12-17-shr-011d4u-multi-partition-transaction-provider/story.md) — implement and publish the reviewed transaction predecessor for LiteDB and MongoDB.
5. [SHR-011D4A](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md) — freeze and, after D4U, renew the provider-neutral compare-and-append contract, numeric bounds, canonical evidence, exact registered admission-capability fingerprint/proof evidence, FDRS-to-D3 state machine, and closed outcomes. This proof evidence cannot authorize activation.
6. [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md) — implement, accept, and publish compare-and-append in Common.Reports with LiteDB/MongoDB parity against the exact D4U predecessor and D4A capability fingerprint; only the later deployment authority may bind the final D4B commit and unlock activation.
7. [SHR-011D4V](../2026-12-08-shr-011d4v-retirement-checkpoint-verifier/story.md) — publish the external monotonic checkpoint verifier independently of DHS readiness.
8. [SHR-011D4C](../2026-12-08-shr-011d4c-annotation-content-retirement-provider/story.md) — implement and publish the separately bounded retirement provider against D4B, D4U, and D4V.

The project owner selected posture B provisionally on 2026-12-08. Controlled Product/Data Governance/Security ratification plus reviewed current-design failure evidence precede Product, Domain, UX/Security, and Architecture selection of the retirement-storage path. D4R then publishes semantic/selected-lane authority. A lower maximum proceeded through D4A. D4B implementation later proved the single-partition Common.DataService boundary cannot satisfy the published provider-fence plus machine-FDRS atomicity rule. The reviewed successor order is D4T generic sealed-capability contract, Common.Reports descriptor plus D4U provider publication, renewed D4A storage proof/repin against the exact proof-only capability fingerprint, D4B resume/acceptance/publication from validated codec checkpoint `9c61836`, then controlled deployment and issuance of the final D4B-bound writer-exclusion authority. Proof-only evidence, placeholders, and synthetic authorities cannot authorize activation. The final writer-exclusion authority must prove legacy machine-only annotation writers and prior credentials cannot operate; it is distinct from posture-B and D4V authority. D4V may proceed independently after D4R against the selected external authority; D4C follows published D4B plus compatible D4U/D4V. DHS-011B0C1 and DHS-011B remain blocked until D4C publishes and their Common.Reports pin is reviewed and updated. No Common.DataService change is authorized outside the exact product-neutral D4T/D4U predecessor.

**Priority:** P0 shared prerequisite. **Hardware:** none.
