# DHS-011B0D — Annotation Conflict Recovery Workflow

## State

**Blocked on published SHR-011D4B, published 0A/0C1/0C2, exact editor/application ownership, and owner-approved protected-content disposition including an absolute in-memory expiry decision.** UX/Security-sensitive; this is the sole product owner of stale-annotation recovery interaction and consumes the stable published 0C2 readiness interface rather than duplicating readiness policy. No default duration is inferred.

## Outcome

When another authorized writer wins an annotation compare-and-append race, preserve the current operator's draft safely, reauthorize and load the latest annotation, and require an intentional review/reapply using fresh identities without exposing or silently overwriting protected content.

## Acceptance criteria

1. Architecture names the exact annotation editor/ViewModel/application-adapter files and guarantees no concurrent story edits them. Common.Reports owns only the typed stale-head result/evidence; 0D owns the human recovery workflow.
2. On `stale-annotation-head-v1`, keep the losing draft only in the current authorized editor process, scoped to the exact actor, session, machine, and SampleEventId. It never enters persistence, logs, metrics, diagnostics, support correlation, indexes, clipboard automation, crash dumps, D4 evidence, or another target/user/session.
3. Before revealing the latest annotation or enabling reapply, re-check current authorization, authoritative actor/session continuity, exact target, and 0C1/0C2 readiness. Authorization loss, logout, session/actor change, target change, or forced navigation clears the protected draft and reveals no latest content. Voluntary navigation requires an accessible discard confirmation and clears on exit. Readiness loss hides the latest value and disables reapply; criterion 7 governs bounded in-editor preservation.
4. Show retained draft and latest current annotation as distinct labeled values; never silently replace or automatically merge them. Reapply remains disabled until the latest value is successfully loaded and the operator explicitly reviews it.
5. Provide keyboard-reachable `Review latest`, `Reapply`, and `Cancel` actions. Announce conflict, preservation state, load result, and focus destination to assistive technology; use text/status semantics, not color alone; place predictable focus on the review heading or first recovery action without trapping focus.
6. `Reapply` creates a fresh `AnnotationId` and fresh D3 operation identity, names the newly loaded current head as predecessor, reruns authorization/readiness, and submits once through published D4B. The losing operation is never retried. A second conflict repeats the same protected workflow.
7. Cancel/discard clears the draft and produces no annotation/D3 mutation. Only an exact retryable 0C2 result may preserve the draft under the signed expiry and expose a neutral `RetryWhenReady` action. A support-required/non-actionable 0C2 result keeps reapply and latest review disabled, hides latest content, may retain the in-memory draft only while current authorization and every actor/session/target binding remain proven and only until the signed absolute expiry, and exposes only approved neutral `ContactSupport` guidance plus opaque correlation; it never polls or retries. Authorization loss and integrity/unsupported evidence clear protected display as required by the precedence table.
8. `annotation-admission-busy-v1` occurs before any D3/FDRS mutation. While authorization, actor/session/target, loaded head, draft, and 0C2 readiness remain exact, retain the already reviewed latest value and authorized draft in the same editor and show a neutral `Reporting is busy; try again` status with one keyboard-reachable explicit `Try again` action. Do not disclose slot count, expiry, reservations, other machines, users, or targets; do not auto-poll, auto-retry, create repeated identities, discard the draft, or escalate to support. Before explicit retry, rerun authorization, actor/session/target, current-head, and readiness checks. If every binding is unchanged, reuse the same prepared-but-unpublished `AnnotationId` and deterministic D3 operation identity because no D3 operation or FDRS write existed; any binding/content/head/profile/configuration change invalidates those prepared identities and requires a new reviewed submission with fresh identities.

## Authorization and preservation precedence

| Highest qualifying condition | Draft/latest action | Reapply/action surface |
|---|---|---|
| Denied/revoked authorization, stale or changed session, reauthentication required, policy unavailable or otherwise unproven authorization, logout, actor/target change, or forced navigation | Immediately hide latest content and clear the protected draft from process memory; disclose no account/content detail. | No retry/reapply; return to the existing authorized workflow. |
| Known-v1 integrity failure or valid future/unsupported evidence | Hide latest and draft, apply the owner-approved clear disposition, and expose only safe support guidance/correlation. | Disabled; `ContactSupport`; never retry or reveal raw evidence. |
| Authorization remains proven, but 0C2 returns support-required/non-actionable readiness, including missing/inactive/stale/unknown capacity monitor or absent/inactive/non-actionable runbook | Hide latest content. Keep the in-memory draft only in the same active editor until the owner-signed absolute expiry; explicit discard remains available. | Review/reapply disabled; approved neutral `ContactSupport` guidance plus opaque correlation only; no polling or retry. |
| D4 admission busy after a reviewed reapply while authorization and every binding remain exact | Preserve the authorized draft, reviewed latest value, and prepared unpublished identities only until the signed in-memory expiry. Reveal no capacity topology. | Explicit keyboard-accessible `Try again`; no automatic retry, polling, or support escalation; all guards rerun first. |
| Authoritative current authorization is proven, actor/session/target are unchanged, and only an exact retryable non-admission storage or 0C2 readiness result is unavailable | Latest content stays hidden. The in-memory draft may remain only in the same active editor until the owner-signed absolute expiry; explicit discard remains available. | Reapply and latest review disabled; neutral `RetryWhenReady` only. This row explicitly excludes `annotation-admission-busy-v1` and every support-required/non-actionable 0C2 result. |
| Authorization proven and all readiness/storage checks succeed | Load the current annotation, keep latest and draft distinctly labeled, and require explicit review. | Fresh-identity reapply may be enabled only after review. |

Rows are evaluated top-to-bottom. Authorization loss and integrity/unsupported evidence always outrank support-required readiness and admission busy; support-required readiness outranks retryable availability; the specific admission-busy row outranks the generic retryable non-admission row.

Authorization proof precedes readiness/storage classification. A timeout or unavailable policy decision is never treated as continued authorization. The annotation workflow owner and UX/Security must sign one absolute expiry rule for continuously authorized in-editor preservation before Development-ready status; infinite lifetime, session-wide recovery, and an inferred default are prohibited.

## Validation

- Two-editor first-append and correction races; repeated conflict; reload failure; reapply success; cancel/discard; no silent merge/overwrite.
- Provider admission `0/1/4/5` across mixed machines/targets; repeated busy; five-minute expiry/reclaim; explicit retry with unchanged prepared identities; changed head/content/context forcing fresh identities; no reservation-detail disclosure or automatic polling.
- Logout, session/actor/target change, authorization denial/revocation, reauthentication required, policy timeout/unavailability, forced/voluntary navigation, exact retryable readiness/storage loss versus support-required/non-actionable 0C2 readiness while authorization remains proven, owner-signed expiry, restart/crash, and cross-user/target non-disclosure.
- Keyboard-only flow, focus order/restoration, conflict/busy/retry screen-reader announcements, text/non-color semantics, magnification/resizing, and unsaved-work preservation/clearing.
- Redaction tests prove draft/current content and identities never enter diagnostics or support evidence. Host/simulator validation only; no hardware change.

## Non-goals

- General annotation editor redesign, automatic merge, offline drafts, cross-session recovery, Common.Reports/DataService changes, or new authorization policy.

**Priority:** P0. **Size:** 5 points after exact ownership/UX disposition; re-estimate if a new editor surface is required. **Hardware:** none.
