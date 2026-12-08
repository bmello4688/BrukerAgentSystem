# D4R retention-surface authority matrix

This is a controlled-decision template, not an approval. Product/Data Governance/Security must select one guarantee and complete every row for LiteDB and live Mongo before D4R design GO.

## Guarantee selection

| Choice | Meaning | Required controls |
|---|---|---|
| B-L | Logical deletion from the authoritative live store; residual media copies may persist only within signed bounded retention and access controls. | Provider deletion proof, bounded residual-copy retention, access/audit controls, monotonic restore guard, quarantine/destruction schedule, and explicit residual-risk acceptance. |
| B-P | Physical non-recoverability after the approved deadline. | Enforceable purge/compaction/media controls or per-target cryptographic erasure, key custody/rotation/destruction, replica/snapshot propagation, failure semantics, and provider proof. |

- Selected guarantee:
- Accountable Product authority:
- Accountable Data Governance authority:
- Accountable Security authority:
- Controlled artifact/version/effective date:

## Required surface decisions

| Surface | LiteDB authority/control | Mongo authority/control | Maximum residual lifetime | Verification evidence | Failure/readiness disposition |
|---|---|---|---|---|---|
| Authoritative live document/collection |  |  |  |  |  |
| Transaction journal/WAL/oplog/change history |  |  |  |  |  |
| Free pages/compaction residue |  |  |  |  |  |
| Temporary files and application/provider caches |  |  |  |  |  |
| Process/crash/memory dumps |  |  |  |  |  |
| Replicas and delayed replicas |  |  |  |  |  |
| Filesystem/VM/storage snapshots |  |  |  |  |  |
| Onsite/offsite backups |  |  |  |  |  |
| Exported support/diagnostic artifacts |  |  |  |  |  |
| Retired/replaced media and decommissioned hosts |  |  |  |  |  |

## Fingerprint/commitment risk

- Attacker and role assumptions:
- Evidence exposed to each role:
- Short/common-text test corpus and result:
- Accepted residual offline-guessing risk or replacement commitment model:
- Key custody/rotation/destruction rules if keyed commitments are selected:

## Rollback-resistant checkpoint

- Checkpoint identity and canonical binding:
- Authority/storage outside provider rollback unit:
- Monotonic update and replication rule:
- Disaster-recovery and stale-checkpoint behavior:
- Eligible backup/snapshot rule:
- Quarantine/destruction rule for ineligible copies:
- Readiness behavior when checkpoint proof is missing/stale/contradictory:

No blank row may be inferred by engineering. B-L does not authorize claims of physical non-recoverability; B-P does not become feasible merely through logical document deletion.
