# DHS-011B — DHS Production Report-Source Integration

## State

**Blocked on product and shared prerequisites.** DHS-011B is not development-ready until SHR-011D4A/B, DHS-011B0A0, DHS-011B0B0, DHS-011B0A, DHS-011B0B, DHS-011B0C1, DHS-011B0C2, and DHS-011B0D are accepted and published.

## Exact current authority

- DHS-GUI base: `c060f9db8e2f476b5a50b15d6e9c23e39c24b804`.
- Common.Reports: `a000f3e7e044826ab42b64b170fe7b4c4059eea7`.
- Common.DataService: `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5`.
- DHS-011A agent-system authority: `cf6ba76389a84c01b7a7f5cdb5164cbb7445323c`.

Any base advancement returns this story to dependency review.

## Outcome

Implement the authoritative post-cutover DHS producer/query composition selected by DHS-011A and expose complete Equipment, Event, and User source projections through the published SHR-011D contracts and provider.

## Dependencies

1. [DHS-011B0A0 authoritative User lifecycle](../2026-12-08-dhs-011b0a0-user-lifecycle-authority/story.md), then [DHS-011B0A reporting adapter](../2026-12-08-dhs-011b0a-session-identity-bridge/story.md).
2. [DHS-011B0B0 signed alarm authority](../2026-12-08-dhs-011b0b0-alarm-mapping-authority/story.md), then [DHS-011B0B mapper](../2026-12-08-dhs-011b0b-alarm-mapping/story.md).
3. [SHR-011D4A contract](../2026-12-08-shr-011d4a-annotation-compare-append-contract/story.md), then [SHR-011D4B provider](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md), independently reviewed and published in Common.Reports.
4. [DHS-011B0C1 reporting profile/context](../2026-12-08-dhs-011b0c1-reporting-profile-context/story.md), repinned to exact SHR-011D4B publication.
5. [DHS-011B0C2 readiness/release/recovery](../2026-12-08-dhs-011b0c2-readiness-release-recovery/story.md) and [DHS-011B0D annotation conflict workflow](../2026-12-08-dhs-011b0d-annotation-conflict-workflow/story.md).

## Scope

- Use a new clean worktree `C:\Git\DHS-GUI-dhs011b-report-source` on branch `feature/dhs-011b-fdrs-producers-and-report-source`; never use or reset the dirty canonical checkout.
- Advance `CommonLibraries/Reports` and `CommonLibraries/DataService` only to the exact reviewed publications above after confirming remotely available child commits.
- Own only the final composition project and exact hook/registration files published by Architecture. Predecessor projects retain exclusive identity, mapping, profile, and readiness ownership.
- Write/query terminal events, restart pairs, completed/open/incomplete/denied sessions, current annotations, and encoded alarm reasons through the accepted boundaries.
- Enforce generation-1 forward-only cutover, snapshot-consistent paging, source ordering, gap detection, and every published D1/D2/D3 limit/outcome.

## Acceptance criteria

1. Equipment queries return complete terminal events and completed restart pairs; zero events is a valid no-events result.
2. Event query uses exact positive FDRS event identity and returns current annotation plus every encoded alarm reason; an absent exact event returns typed not-found with no value.
3. User queries return intersecting completed/open/incomplete/denied lifecycles and join events only by stable non-null session ID; zero sessions returns no rows without fabrication.
4. Unknown/corrupt identity, duplicate/collision, source gap, machine/session mismatch, unknown code, invalid zone, unavailable source, unsupported version, or overflow fails closed with no value.
5. Cutover, restart, backup/restore, reconciliation, concurrency, paging/cursor, cancellation, deadline, N/N+1, disclosure, and all 29 legal outcome fixtures match the published contracts and DHS-011A.
6. Direct access to provider schemas, legacy files/repositories, environment identity, ambient clock/zone, display-user state, or raw alarm evidence is impossible.
7. Existing report calculations, authorization policy, destinations, printers, hardware, classifier, simulator, acquisition, and analysis remain unchanged. Workflow changes are limited to the accepted 0C2 post-T0 fail-closed gate and 0D's authorized stale-annotation review/reapply interaction.

## Validation and delivery

- Priority P0; 5 points after all prerequisites publish.
- Build/test the new integration projects, affected composition tests, and `Applications\CompoundAnalyzer\CompoundAnalyzer.sln` in Release.
- Run published D1/D2/D3 conformance, producer fault injection, cutover/restart/rollback, disclosure, protected-path, recursive submodule, exact-gitlink, formatting, diff, and clean-worktree gates.
- No real hardware validation is required because the story observes accepted boundaries and changes no instrument behavior.
- Mandatory detached Reviewer Integration GO precedes any merge/push.

## Non-goals

- Legacy history import or dual read; DHS-011C is `NotRequired`.
- UI changes outside 0D, or report calculation/export/printing/authorization/hardware changes.
- Common.Reports or Common.DataService source changes outside their separately reviewed predecessor stories.
