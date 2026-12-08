# DHS-011B authority decision packet

## Purpose

This packet converts the external gates in the structurally accepted DHS-011B prerequisite plan into signable decisions. It does not authorize implementation and does not supply missing names, values, or approvals.

Planning authority: agent-system `main` at `b4436b7d04efdf370f395a51c8abb5ace755dd40`, whose accepted contract target is `fceb7d70e6874598ab4a7c5813b33adb28a662a7`.

## Critical-path decision: raw annotation-content retention

### Decision required

Choose exactly one posture and identify the accountable Product/Data Governance/Security approver.

| Posture | Decision | Delivery effect |
|---|---|---|
| A | Raw annotation content may remain indefinitely with immutable D4 evidence. | The accepted D4A canonical model can proceed after the controls below are signed. |
| B | Raw annotation content must not outlive the retained sample. | D4A must add a canonical retirement/tombstone model and receive renewed Domain, UX/Security, and Architecture review before vector publication. |

### Product Owner recommendation

Recommend **posture B** unless an existing controlled retention schedule explicitly requires indefinite raw operator text. Current TripleQuadUI stores annotation with the sample and removes the sample through the sample repository; retaining a second indefinite raw-content copy would be a new privacy and capacity obligation. This recommendation is not an approval.

### Required signature record

- Selected posture: `A` or `B`
- Accountable approver name:
- Accountable role and organizational authority:
- Controlled artifact or policy identifier:
- Effective date and version:
- Product scope and environments:
- Approval signature/reference:

### Posture A controls that must be explicit

- authorized readers and purposes;
- access-audit retention and review;
- backup/restore and disaster-recovery treatment;
- disclosure/incident-response treatment;
- capacity ownership and long-term growth obligations;
- confirmation that no delete/repair API is required for v1.

### Posture B design inputs that must be explicit

- exact retirement trigger and authority;
- whether retirement is synchronous with sample eviction;
- legal tombstone/content-fingerprint evidence;
- D1 projection and D3 continuity after retirement;
- backup/restore and disclosure behavior;
- tamper versus authorized-retirement distinction.

No D4A binary fixtures should be generated until this decision is signed because posture B changes the canonical bytes and required vector matrix.

## Other owner decisions

| Gate | Accountable authority must supply | Unblocks |
|---|---|---|
| User lifecycle | Service/client/store ownership, versioned lifecycle shapes, opaque ID allocation, trusted UTC, transition/recovery rules, unknown versus corrupt actor policy | 0A0 then 0A |
| Alarm mapping | Signed non-display source key/type, mapping/disposition table, strength provenance, version, and synthetic canonical vectors | 0B0 then 0B |
| Controlled configuration | Provider/location and provisioning authority for machine, zone, configuration revision, product/profile versions, and shared `TimeProvider` | 0C1/0C2 |
| Release and rollback | Named accountable role, approval/runbook ID, exact rollback package, and signed compatibility attestation | 0C2 |
| Backup/restore and capacity | Controlled monitor states, warning/hard stop, backup headroom, RPO/RTO, write gating, expansion or complete replacement/restore, re-attestation | 0C2 activation/release |
| Protected draft | Absolute in-memory expiry, clear/hide rules, final safe wording/actions, and UX/Security approval | 0D |
| Architecture | Exact source/API ownership, shared-file owner, composition and persistence hooks, live fixtures, and final sizing | Every implementation slice |

## Approval order

1. Sign the annotation retention posture. This is the first unresolved gate on the independent D4 lane.
2. Complete D4A canonical binaries and immutable review; then publish D4A and implement/review D4B.
3. In parallel, obtain the User Management and alarm-mapping authorities so 0A and 0B can start after their contract gates.
4. Name controlled configuration, release/rollback, backup/restore/capacity, protected-draft, and exact Architecture ownership before 0C1/0C2/0D.
5. Repin downstream stories only to exact published predecessor commits.

## Decision status

No decision in this packet is signed yet. Development remains **NO-GO**.
