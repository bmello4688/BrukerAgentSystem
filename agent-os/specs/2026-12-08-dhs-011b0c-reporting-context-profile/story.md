# DHS-011B0C — Controlled Reporting Profile Program

## State

**Split by triad remediation; no direct implementation.** The original 0C mixed profile/context with readiness, cutover, release, and recovery responsibilities and was under-sized.

## Child stories

1. [DHS-011B0C1](../2026-12-08-dhs-011b0c1-reporting-profile-context/story.md) — controlled context and `dhs-report-source-v1` profile.
2. [DHS-011B0C2](../2026-12-08-dhs-011b0c2-readiness-release-recovery/story.md) — readiness, post-T0 workflow gating, release/rollback, backup/restore, and recovery.

0C1 begins only after accepted/published 0A, 0B, and mandatory [SHR-011D4B](../2026-12-08-shr-011d4b-annotation-compare-append-provider/story.md). 0C2 follows published 0C1 and requires the named configuration and release/backup/restore authorities. [DHS-011B0D](../2026-12-08-dhs-011b0d-annotation-conflict-workflow/story.md) follows published 0C2's stable readiness interface and exact editor ownership. DHS-011B remains blocked until all publish.
