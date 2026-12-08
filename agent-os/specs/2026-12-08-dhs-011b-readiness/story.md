# DHS-011B Readiness — Product Prerequisites

## State

**Ready for Domain, User Experience/Security, and Coordinator Architecture triad review.** DHS-011B implementation remains blocked.

## Stakeholder goal and product outcome

Connect the accepted DHS post-cutover producers to the published report-source stack without inventing actor identity, alarm meaning, machine/time/version context, or recovery behavior. Reporting must fail closed when product-owned evidence is absent or inconsistent while existing DHS operation, authentication, acquisition, analysis, UI, printer, and hardware behavior remains unchanged.

## Verified authority

- DHS-GUI `master`: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`.
- Common.Reports published `master`: `a000f3e7e044826ab42b64b170fe7b4c4059eea7` (accepted SHR-011D1/D3/D2 stack).
- Common.DataService published dependency: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- Published DHS-011A planning authority: agent-system `cf6ba76389a84c01b7a7f5cdb5164cbb7445323c`.

Any advancement of these bases returns the dependency pins to Architecture review before product implementation.

## Prioritized prerequisite stories

| Order | Story | Priority | Points | Outcome |
|---|---|---:|---:|---|
| 1A | [DHS-011B0A](../2026-12-08-dhs-011b0a-session-identity-bridge/story.md) | P0 | 5 | Publish a stable UserId/SessionId lifecycle bridge and denied-session policy. |
| 1B | [DHS-011B0B](../2026-12-08-dhs-011b0b-alarm-mapping/story.md) | P0 | 3 | Publish the Bruker-approved encoded alarm-code/strength mapper and canonical vectors. |
| 2 | [DHS-011B0C](../2026-12-08-dhs-011b0c-reporting-context-profile/story.md) | P0 | 5 | Publish the controlled reporting context and `dhs-report-source-v1` operation/receipt/retry profile using the accepted 0A/0B semantics. |
| 3 | [DHS-011B](../2026-11-23-dhs-011b-report-source-integration/story.md) | P0 | 5 | Compose the published prerequisites and shared report-source stack in DHS. |

0A and 0B may be reviewed and implemented in parallel only after triad closure and exact source ownership claims. 0C consumes their accepted contracts and therefore follows them. DHS-011B follows publication of all three.

## Shared acceptance gates

1. Product code never derives reporting identity from display names, usernames, access tokens, ambient current-user state, machine name, OS time zone, process clock, assembly path, or branch metadata.
2. Missing, unknown, conflicting, corrupt, or unsupported evidence disables reporting or returns the frozen typed outcome; it never fabricates a row or weakens an existing DHS workflow.
3. All new persistence and retry behavior is idempotent, restart-safe, bounded, versioned, and compatible with the published D3 control/profile model.
4. Existing authentication/authorization decisions, instrument communication, acquisition, classification, simulator behavior, algorithms, UI, printing, and report calculations are unchanged.
5. Tests use synthetic identities/data and must not log user IDs, session IDs, machine IDs, alarm codes, protected values, tokens, or raw evidence.

## Non-goals

- Historical import or dual read; DHS-011A selected `ForwardOnlyAtCutover` and DHS-011C is `NotRequired`.
- Report UI, calculation, export, printing, destination, or authorization-policy changes.
- Hardware, instrument, simulator, acquisition, classification, or algorithm behavior changes.
- Changes to Common.Reports or Common.DataService.

## Review classification

- **Contract-first:** all three prerequisites.
- **Security/UX-sensitive:** DHS-011B0A because it touches actor/session evidence and denied access; disclosure behavior requires UX/Security review.
- **SME-dependent:** DHS-011B0B requires Bruker approval of encoded codes and `Low | Medium | High` mapping.
- **Architecture-sensitive:** DHS-011B0C owns startup/readiness, controlled context, operation identity, receipts, retries, release/rollback ownership, and the final source-boundary claim.
- **Hardware-sensitive:** no. Any instrument behavior change is out of scope and requires a separate owner-reviewed story.

## Suggested batch and capacity

- Triad batch: all three prerequisite stories together so their boundaries and cross-contracts close coherently.
- Engineering batch: at most two Feature Engineers for 0A and 0B after triad GO; one Reviewer Integration lane.
- 0C and DHS-011B are sequential because they compose the accepted predecessor contracts and share the product-edge integration boundary.
- Capacity risks: User Management ownership, Bruker SME availability, release-owner assignment, and live Mongo/internal-service validation. These are blockers, not reasons to infer defaults.
