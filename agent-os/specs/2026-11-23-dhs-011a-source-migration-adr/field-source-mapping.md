# DHS post-cutover field, source, and identity mapping

Legend: **Authoritative** means produced after cutover from a controlled boundary. **Unavailable** means fail closed; no value is fabricated.

## Equipment source

| Canonical input | Post-cutover authoritative source | Legacy disposition |
|---|---|---|
| Request machine | `ReportsV1:MachineId`, matched to authorization and FDRS partition | Ambient machine name prohibited |
| Inclusive date range / division | Validated SHR-011D1 request (`EquipmentReportSourceRequestV1`) | Legacy string/culture dates prohibited |
| Event machine / ID | FDRS sample aggregate machine partition and allocated `SampleEventId` | `SampleNumber` has no accepted mapping |
| Event end UTC / result | Accepted sample-completion record | Culture/local timestamp and inferred result prohibited |
| Event user / session | Sample-start trusted actor/session envelope | Legacy operator text and timestamp pairing prohibited |
| Event annotation | Latest valid append-only annotation for the event | Embedded mutable comment is not migrated |
| Alarm reasons | Approved encoded-code/strength values committed with sample completion | Display compound/quantity is prohibited; missing mapper blocks readiness |
| Restart start/end/completed | Paired FDRS restart lifecycle records | Synthetic `SystemOn` rows and `SystemOff` inference prohibited |
| Ordering identity | SHR-011D1 stable event/restart ordering plus source identity | Repository enumeration order prohibited |

## Event source

| Canonical input | Post-cutover authoritative source | Legacy disposition |
|---|---|---|
| Machine / exact event ID | Authorized machine plus positive FDRS `SampleEventId` | Legacy sample number is not equivalent |
| End UTC / result | Terminal sample-completion record | Legacy timestamp boundary is unresolved |
| Stable user / session | Sample-start trusted envelope | Display operator is not `UserId`; session is missing |
| Annotation | Latest valid append-only annotation | Mutable embedded comment is not migrated |
| Alarm codes / strength | Approved encoded completion reasons | Legacy processor does not project reasons; display names/quantities prohibited |
| Missing event | SHR-011D1 `NotFound/RequestedEventNotFound` | Partial/default report prohibited |

## User source

| Canonical input | Post-cutover authoritative source | Legacy disposition |
|---|---|---|
| Machine / date range / zone | Controlled configuration plus validated SHR-011D1 request | Ambient machine/zone and inclusive local seconds prohibited |
| User / session ID | Authoritative shared User Management session producer | Username and ordinal login/logout pairing prohibited |
| Start/end UTC | Session lifecycle records | Local timestamps with no zone provenance are not migrated |
| Completed/open/denied state | FDRS session lifecycle payload kind/result | Legacy model cannot represent stable open/denied semantics |
| Session events | Terminal events joined only by stable `SessionId` | Whole-range totals assigned to every user are prohibited |
| Empty range | Valid empty page sequence; later report maps to no rows | No fabricated user/session/completion value |

## Cross-cutting sources

| Field | Decision |
|---|---|
| Cutover coverage start | Trusted `T0` from controlled configuration activation |
| Reporting zone rules | `ReportsV1:ReportingZoneId` resolved on supported Windows/.NET runtime; changes require activation/restart |
| Source version | `dhs.fdrs.producer` and assembly informational version |
| Trusted current time | Injected `TimeProvider.GetUtcNow()` at defined commit boundaries |
| Correlation | Fresh controlled correlation per attempt; propagated unchanged through authorization, producer, query, and audit |
| Allowed unavailable | Only closed field-level availability defined by shared contracts; identity, machine, zone, unknown mapping, or inconsistent join failures return no canonical source value |
