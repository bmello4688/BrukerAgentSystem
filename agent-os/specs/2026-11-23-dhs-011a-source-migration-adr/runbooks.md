# DHS report-source operational runbooks

Owner: named DHS product release owner. Production cutover and rollback require two-person verification in the controlled release record. Runtime/operator output uses stable codes only.

## Forward-only cutover

1. Verify the exact released DHS-011B SHA, published Common.Reports D1/D3c/D2 SHA, DataService dependency selected by that publication, DHS profile vectors, configuration revision, approval reference, and compatible rollback package.
2. Verify the active inputs for D3 machine/mapping version, zone ID/fingerprint/version, `dhs-report-source-v1` v1, `dhs.fdrs.integration` SemVer, writer/query/provider/control versions, authoritative session bridge, and approved alarm mapper.
3. Set product report readiness to `Disabled`; reject new requests and drain/release every D3/D1 lease.
4. Quiesce sample submission and evaluate the complete D3 predicate in one machine-partition transaction. Any active event, open/incomplete session, pending/ambiguous operation, lease, source boundary conflict, import evidence, unsupported version, machine difference, or integrity defect aborts cutover with zero activation writes.
5. Initialize the composed FDRS/D3 schema and run exact D1/D3/D2 conformance/readiness checks. Empty control state is not Ready.
6. Accept generation 1 as `Initial / ForwardOnlyCutover`. Record its trusted `ActivatedUtc` as T0 and retain the complete canonical activation-history fingerprint.
7. Enable DHS producers only after the activation receipt is proven accepted.
8. Execute sanitized non-customer operations for restart, completed/open/incomplete/denied session coverage as available in the fixture, clear event, alarm event, and annotation.
9. Reconcile exact operation/receipt/record counts, identities, availability, ordering, machine/profile/version/config/zone bindings, candidate coverage, and canonical manifests with zero tolerance.
10. Enable query readiness only after reconciliation passes; publish the approved pre-cutover history disclosure through the controlled product/release channel.

Failure before step 6 uses pre-T0 rollback after proving zero D3/FDRS writes. Failure after step 6 keeps producers active and queries disabled; it never restores legacy reads.

## Reconciliation

1. Prove imported legacy count is zero and that no import state, receipt, quarantine, or migration profile exists.
2. Read the complete bounded D3 activation/operation/attempt/lease evidence and corresponding FDRS control evidence in the same machine partition.
3. Verify one legal accepted/proven-not-accepted history for every producer operation; one start and one allowed terminal per event; legal restart/session boundaries; annotation target/supersession; and encoded alarm legality.
4. Reconstruct the exact D1 candidate ledgers for events, restarts, and sessions. Validate source identities, field availability, stable session joins, ordering, no omission/overlap, and active generation/history fingerprint.
5. Query the same bounded window through `IFdrsReportSourceQuery` and compare aggregate counts and canonical SHA-256 manifests. Tolerance is zero.
6. Record only pass/fail, stable reason codes, aggregate counts, controlled component/contract versions, and canonical hashes.

Any mismatch keeps readiness disabled and returns the legal zero-value disposition in [outcomes](outcomes.md). Evidence excludes payloads, customer/sample values, machine/user/session IDs, cursors, paths, provider details, SSI, credentials, and exception text.

## Process restart and recovery

1. Start with writers and queries disabled.
2. Initialize the composed FDRS/D3/D2 stack and read the complete active generation/history; empty or successful initialization alone never means Ready.
3. Resolve each pending/ambiguous D3 operation using the same deterministic identity and immutable fingerprint. Once commit may have occurred, resolve with cancellation shielding; never allocate a replacement identity.
4. Recover an interrupted sample using the accepted `SampleEventId` and shared failure semantics. Preserve open/incomplete session classification exactly; never convert a missing join to `Incomplete`.
5. Validate machine/zone/profile/source/contract/configuration bindings and D3 activation-history fingerprint.
6. Reconcile from the last accepted boundary through current high water, then enable writers and queries in order.

No checkpoint or identity is inferred from legacy files, current time, filename, username, or enumeration order.

## Rollback

### Before T0

1. Keep queries disabled and stop producer admission.
2. Prove no D3 activation/operation/attempt/lease row and no FDRS report-source record was accepted.
3. Revert only the reviewed DHS composition and dependency change to the recorded release base.
4. Legacy product operation may resume; legacy report repositories remain non-authoritative for new reports.

### After T0

1. Disable queries; drain/release leases without deleting evidence.
2. Keep compatible FDRS/D3 producers active or stop report-affecting workflows under the release owner’s safety procedure.
3. Deploy only a binary compatible with the active D3 profile/schema/history, or restore the last accepted compatible package.
4. If using a D3 `Rollback` generation, prove complete quiescence, compatible target, and zero writes in the current interval before transition.
5. Reconcile all records written since T0 before re-enablement.

Never delete/rewrite collections, reset operations, reassign IDs, edit T0/history, substitute profiles, restore legacy reads, dual-read, or discard post-cutover data.

## Support and disclosure

- `HistoryUnavailable` is expected permanent policy behavior, not a recovery incident.
- Safe support evidence is limited to stable category/retry, safe support correlation, controlled component/contract versions, aggregate counts, canonical hashes, and pass/fail.
- Protected values and infrastructure details remain absent from operator, log, audit, screenshot, and support exports.
