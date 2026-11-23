# DHS report-source operational runbooks

## Cutover

Owner: named DHS product release owner. Two-person verification is required for the production cutover record.

1. Confirm the released DHS-011B commit, Common.Reports SHR-011D1 SHA, configuration revision, and rollback package.
2. Confirm `ReportsV1:MachineId`, `ReportsV1:ReportingZoneId`, source ID/version, authoritative session bridge, and approved alarm-code mapper.
3. Disable report-source readiness and wait for active source snapshots to drain.
4. Quiesce sample submission; require no active FDRS sample and no unresolved receipt.
5. Initialize FDRS and run provider conformance/readiness checks.
6. Record controlled configuration activation and trusted cutover instant `T0`.
7. Enable producers, then execute one synthetic/non-customer conformance flow for restart, session, clear event, alarm event, and annotation.
8. Reconcile exact counts, canonical field hashes, machine/version, and absence of gaps/collisions.
9. Enable query readiness only after all checks pass.
10. Publish the pre-cutover history disclosure through the approved product/release channel.

Failure at steps 1–6: abort before cutover and use the pre-cutover rollback. Failure at steps 7–10: keep producers active, keep queries disabled, and use post-cutover recovery; do not restore legacy reads.

## Reconciliation

1. Verify imported legacy count is zero.
2. Enumerate bounded post-cutover producer receipts and corresponding records without exposing values in the result log.
3. Verify one start and one allowed terminal per event, paired restart boundaries, session lifecycle legality, annotation target existence, and approved alarm reason legality.
4. Query the same bounded window through `IFdrsReportSourceQuery`.
5. Compare counts and canonical SHA-256 field manifests; tolerance is zero.
6. Record only pass/fail, controlled counts, hashes, versions, and stable reason codes.

Any mismatch keeps readiness disabled and returns the closed outcome from [outcomes.md](outcomes.md).

## Restart/recovery

1. Keep report queries disabled during startup.
2. Initialize FDRS and resolve ambiguous receipts using non-cancelable acceptance resolution.
3. Recover any interrupted sample using the same accepted identity and terminal failure semantics.
4. Validate controlled configuration and producer version against the activation record.
5. Re-run reconciliation from the last accepted checkpoint through current high water.
6. Enable readiness only after exact pass.

No checkpoint is inferred from legacy files, current time, filenames, or enumeration order.

## Rollback

### Before `T0`

1. Keep report queries disabled.
2. Revert the DHS composition change and gitlinks to the recorded release base.
3. Verify no FDRS activation record was accepted.
4. Legacy product operation may resume, but legacy report repositories remain non-authoritative for the new reports.

### After `T0`

1. Disable report queries.
2. Preserve the FDRS writer and all committed records.
3. Deploy only a rollback package compatible with the active producer or keep report generation disabled.
4. Reconcile all records written after `T0` before later re-enablement.
5. Never delete post-cutover FDRS data, reassign IDs, or dual-read legacy data.

## Support

- Operator guidance uses only stable categories.
- Support evidence may include controlled component/version, configuration hash, cutover time, bounded counts, canonical hashes, and reason codes.
- It must not include customer/sample values, record payloads, identities, SSI, credentials, paths, printer names, provider details, or exception text.
- `HistoryUnavailable` is expected policy behavior, not a data-recovery incident.
