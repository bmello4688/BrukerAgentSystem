# SHR-011D4 Retirement Storage Lane Decision

## State

**Product Owner proposal; awaiting Product, Domain, UX/Security, and Architecture acceptance. Development remains NO-GO.** This document does not select a published numeric contract, authorize D4A vectors, or authorize provider implementation. The accepted structural authority is agent-system `923483b2cc1bf5cd18de7a2b23268089bbf211e4` with reviewed contract SHA `3797d108b0f3383a550acf2eb196c4b3b8841a6a`.

## Proposed decision

Select the **lower-maximum lane** and send a candidate maximum of **`512` annotation generations per retained target** to revised D4A for exact canonical full-shape `511/512/513` LiteDB/live-Mongo proof.

`512` becomes the product maximum only after that proof passes under the frozen measurement protocol and Product, Domain, UX/Security, and Architecture accept the revised contract. A failed proof returns to renewed four-role lane selection; it does not infer another bound or activate bounded indirection.

## Why this lane

| Decision factor | Lower maximum, candidate `512` | Bounded indirection preserving `1,024` |
|---|---|---|
| Product capability | Allows up to `512` immutable annotation generations per retained target. No evidence currently establishes a product need above that value. | Preserves `1,024`. |
| Existing storage model | Preserves the current inline append-only record model. | Replaces append storage with a new page/object indirection model. |
| Contract impact | Revises every affected bound, vector, provider limit, and operator outcome in D4A/B/C/0D. | Requires D4P publication, new canonical layout and roots, changed append and retirement units, migration posture, then D4A/B/C re-estimation and repinning. |
| Privacy/security surface | Keeps the already reviewed posture-B record and retirement surfaces. | Adds storage objects, reconstruction rules, commitment/fingerprint exposure, restore bindings, and retention-surface review. |
| Synthetic feasibility evidence | LiteDB `512` succeeded at `61.50 MiB` process and `66.88 MiB` managed peak; `513` rejected with zero mutation. Mongo `512/513` also passed. | No D4P layout or provider proof exists yet. |
| Delivery risk | Lower, but exact canonical proof may still reject `512`. | Higher because append persistence and retirement both change before provider implementation can begin. |

The synthetic spike is decision evidence only. It used maximum-size surrogate rows rather than the final canonical DTO set and therefore cannot publish `512` by itself.

## Required four-role acceptance

### Product

- Accept `512` as the candidate capability sent to proof.
- Accept that the limit is permanent for a target once reached; retry or support cannot raise it.
- Confirm there is no known requirement for more than `512` annotation generations per retained sample.

### Domain

- Accept positive consecutive generations `1..512`, legal head `512`, and pre-D3 zero-mutation rejection of generation `513`.
- Confirm that lowering the maximum does not change annotation target, supersession, audit, D1, D3, retirement, or anti-resurrection semantics.

### UX/Security

- Accept the revised non-retry chain-limit interaction after replacing all `1,024` references with the selected maximum: preserve protected draft/latest only under the accepted guards and expiry, disable review/reapply, create no D3 operation and no new or replacement identity after the limit result, announce a neutral history-limit state, expose no count or topology, and offer no retry or support action that implies the cap can be raised. An opaque correlation may remain available only through the accepted controlled diagnostic boundary; an unpublished identity prepared before preflight is not evidence of a D3 operation and cannot be submitted or replaced after the limit result.
- Confirm localization, keyboard/focus, assistive announcement, non-enumeration, and safe opaque-correlation requirements.
- Confirm that bounded indirection's additional storage, fingerprint, retention, and restore surfaces are avoided by this choice.

### Architecture

- Accept revised D4A as owner of exact canonical full-shape `511/512/513` proof after D4R publication.
- Freeze the measurement protocol, deadline, authoritative memory metric, repetitions, warm-up/GC/sampling rules, and safety reserve before the proof runs.
- Re-estimate D4A/B/C after the revised bounds and complete file ownership are known.

## Publication and implementation gates after acceptance

1. Publish D4R semantic/selected-lane authority naming the lower-maximum lane and candidate `512`; mark D4P inactive for this lane.
2. Revise every active `1,024/1,025` annotation-chain, manifest, query, row, byte, memory, vector, provider, retirement, and operator boundary consistently to `512/513` or a recalculated aggregate derived from it.
   - The ordinary chain-limit interaction is a completed product-limit outcome, not corruption or availability loss: neutral guidance, no retry, no D3 operation, no new or replacement identity after the limit result, and no claim that the cap can be raised. The accepted controlled diagnostic boundary may expose only neutral `ContactSupport` plus an opaque correlation; it must not imply that support can raise or bypass the cap. Any unpublished identity prepared before preflight remains non-operation state and cannot be submitted or replaced after the limit result.
3. Revised D4A runs exact canonical full-shape `511/512/513` provider proof. No binary vectors or provider handoff occur until it passes.
4. If proof passes, publish immutable D4A binaries/vectors and independently review them before D4B begins.
5. D4B and D4C implement only against the exact published D4A/D4V authorities; downstream product stories repin only after D4C publication.

The signed posture-B guarantee/matrix, named D4V authority or separately reviewed service, exact source ownership, provider publications, downstream repins, and remaining DHS authorities remain separate Development gates.

## Rejection path

If any reviewing role rejects the lower-maximum lane or exact D4A proof fails, return to a new four-role decision. Do not automatically choose a different maximum and do not activate D4P without a new explicit selection.

## Signoff record

| Role | Decision | Name or controlled role | Artifact/date |
|---|---|---|---|
| Product | Proposed GO: lower-maximum lane; candidate `512` for proof | Product Owner | This proposal, 2026-12-08 |
| Domain | Pending |  |  |
| UX/Security | Pending |  |  |
| Architecture | Pending |  |  |
