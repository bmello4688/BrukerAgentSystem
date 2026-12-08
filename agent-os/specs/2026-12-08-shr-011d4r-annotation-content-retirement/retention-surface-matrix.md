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

## Control classes

- **A — D4C provider-implemented:** the provider exposes and D4C enforces the control directly.
- **B — externally implemented, verifier-consumed:** a named deployment/operations authority implements the control and D4V publishes authenticated evidence consumed by D4C/readiness.
- **C — operational activation evidence:** a named Security/Governance/Operations authority supplies controlled evidence checked before activation/release; Common.Reports does not pretend to implement it.

## Required surface decisions

| Surface | Class | Named owning authority | LiteDB control | Mongo control | Maximum residual lifetime | D4V/readiness evidence and failure disposition |
|---|---|---|---|---|---|---|
| Authoritative live document/collection | A |  |  |  |  |  |
| Provider transaction journal/WAL/oplog | A or B, selected per provider capability |  |  |  |  |  |
| Provider free pages/compaction residue | A or B, selected per provider capability |  |  |  |  |  |
| Application/provider temporary files and caches | A |  |  |  |  |  |
| OS/process/crash/memory dumps | C |  |  |  |  |  |
| Replicas and delayed replicas | B |  |  |  |  |  |
| Filesystem/VM/storage snapshots | B |  |  |  |  |  |
| Onsite/offsite backups | B |  |  |  |  |  |
| Exported support/diagnostic artifacts | C |  |  |  |  |  |
| Retired/replaced media and decommissioned hosts | C |  |  |  |  |  |

## Fingerprint/commitment risk

- Attacker and role assumptions:
- Evidence exposed to each role:
- Short/common-text test corpus and result:
- Accepted residual offline-guessing risk or replacement commitment model:
- Key custody/rotation/destruction rules if keyed commitments are selected:

## Rollback-resistant checkpoint

- Required-intent and checkpoint identity/canonical binding:
- Authority/storage outside provider rollback unit:
- Contiguous ordinal, cumulative chain/root/count, and replication rule:
- Prepare/local-commit/finalize/local-mirror order:
- Disaster-recovery and stale-checkpoint behavior:
- Eligible backup/snapshot rule:
- Quarantine/destruction rule for ineligible copies:
- Readiness behavior when checkpoint proof is missing/stale/contradictory:

No blank row may be inferred by engineering. B-L does not authorize claims of physical non-recoverability; B-P does not become feasible merely through logical document deletion.
