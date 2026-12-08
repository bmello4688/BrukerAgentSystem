# DHS-011B authority decision packet

## Purpose

This packet converts the external gates in the structurally accepted DHS-011B prerequisite plan into signable decisions. It does not authorize implementation and does not supply missing names, values, or approvals.

Published posture-B structural authority: agent-system `main` at `58572c1aea1014ba46442de2ae8393a69885308e`. Later feasibility/remediation commits remain unpublished review targets until renewed unanimous Structural GO and publication.

## Critical-path decision: raw annotation-content retention

### Decision required

Choose exactly one posture and identify the accountable Product/Data Governance/Security approver.

| Posture | Decision | Delivery effect |
|---|---|---|
| A | Raw annotation content may remain indefinitely with immutable D4 evidence. | The accepted D4A canonical model can proceed after the controls below are signed. |
| B | Raw annotation content leaves the authoritative live store with the retained sample, under one signed residual-copy guarantee. | D4R defines semantics/authority and feasibility; Product, Domain, UX/Security, and Architecture select the storage lane. A lower maximum proceeds to revised D4A; bounded indirection requires D4P publication before revised D4A and D4A/B/C re-estimation/repinning. D4C implements provider retirement only after the selected lane publishes. |

### Product direction

The project owner selected **posture B** provisionally on 2026-12-08. Current TripleQuadUI stores annotation with the sample and removes the sample through the sample repository; retaining a second indefinite raw-content copy would be a new privacy and capacity obligation. The provisional direction starts contract refinement only. It is not the required controlled Product/Data Governance/Security approval.

### Required signature record

- Selected posture: `B` (provisional product direction)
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
- selection of B-L logical deletion or B-P physical non-recoverability in the D4R retention-surface matrix;
- journal/WAL/oplog/free-page, temp/cache/dump, replica, snapshot/backup, support-artifact, and retired-media controls;
- legal retirement evidence/receipt and content-fingerprint commitments;
- D1 projection and D3 continuity after retirement;
- external monotonic checkpoint, backup/restore eligibility, and anti-resurrection behavior;
- tamper versus authorized-retirement distinction.
- whether retained unkeyed content/draft/record fingerprints are acceptable despite offline guessing risk;
- proof-only post-retirement audit and its non-enumerating authorization/disclosure boundary.

No D4A binary fixtures should be generated until posture B is ratified, SHR-011D4R publishes with maximum-chain feasibility evidence, Product/Domain/UX/Security/Architecture select the storage lane, and—if bounded indirection is selected—SHR-011D4P publishes before revised D4A. D4A's canonical manifest must then be replaced because content retirement and the selected storage lane change the canonical bytes and required vector matrix.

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

1. Obtain controlled Product/Data Governance/Security ratification of posture B, one completed retention-surface matrix, and the rollback-resistant checkpoint rule.
2. Complete maximum-chain LiteDB/live-Mongo feasibility evidence; review and publish SHR-011D4R.
3. Product, Domain, UX/Security, and Architecture select the lower-maximum or bounded-indirection lane. For a lower maximum, revise D4A directly and replace every bound/vector/provider/operator contract. For bounded indirection, review and publish D4P first, then re-estimate and repin D4A/B/C.
4. Revise and complete D4A canonical binaries and immutable review; publish D4A and D4B. D4V may publish against the named external checkpoint authority after D4R without bypassing the selected storage lane. Implement/review D4C only against the applicable D4P/D4A/D4B publications plus D4V.
5. In parallel, obtain the User Management and alarm-mapping authorities so 0A and 0B can start after their contract gates.
6. Name controlled configuration, release/rollback, backup/restore/capacity, protected-draft, and exact Architecture ownership before 0C1/0C2/0D.
7. Repin downstream stories only to exact published predecessor commits.

## Decision status

Posture B is the current provisional product direction. No controlled governance/security approval is signed yet. Development remains **NO-GO**.
