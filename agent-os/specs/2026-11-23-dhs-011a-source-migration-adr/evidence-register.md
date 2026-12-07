# DHS-011A evidence register

All evidence was read-only. Every authority below is an immutable commit; no feature branch, unpublished draft, deployed customer record, or machine-local runtime value is evidence for this ADR.

| ID | Repository / immutable commit | Path and lines | Verified claim |
|---|---|---|---|
| E01 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Service/Repos/SampleDataRepo.cs:21-46` | Legacy sample source enumerates JSON files, keeps only the last three, reads them directly, and assigns ambient machine name. |
| E02 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Models/SampleData.cs:31-48` | Legacy event ID is sample number; timestamp is culture-parsed; GUID is generated at load; alarm data is display compound/quantity. |
| E03 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Service/Repos/HistoryEventRepo.cs:44-53,74-114` | Inserts append local-time text, while initialization does not read it and instead creates three synthetic startup entries. |
| E04 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Models/UserSession.cs:6-15` | Legacy session has user text and login/logout times but no durable session identity or lifecycle state. |
| E05 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `docs/report-domain/dhs-v1/inventory.md:5-9,54-97,107-124` | Legacy behavior is characterization only; calculations, ordering, machine/time, alarm, and sessions are incomplete or ambient. |
| E06 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `docs/fdrs/v1/current-state-mapping.md:7-59,102-108` | Legacy identity/time/alarm/session fields require proof or fail closed; display compounds and quantities are prohibited canonical alarm inputs. |
| E07 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `Reports.Fdrs.Application/FdrsPersistenceContracts.cs:25-69` and `Reports.Fdrs.Contracts/Payloads.cs:18-148,202-213` | FDRS supplies transactional sample identities/record IDs and typed restart, session, configuration, and annotation records; persistence query primitives are not the report-source API. |
| E08 | Common.Reports accepted SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895` | `Reports.ReportSources.Contracts/SourceQueryPrimitives.cs:7-77,80-163` | D1 freezes version/limits, closed status-reason-retry enums, controlled source identity, request fingerprint, opaque cursor, and absolute snapshot lease. |
| E09 | Common.Reports accepted SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895` | `Reports.ReportSources.Contracts/SourceProjections.cs:20-186` and `SourceFieldAvailability.cs:6-66` | Every event/restart/session has immutable source identity; field availability is closed, including `session.endUtc=Incomplete`. |
| E10 | Common.Reports accepted SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895` | `Reports.ReportSources.Contracts/SourcePagesAndResults.cs:6-155` and `SourceQueryRequests.cs:6-169` | D1 freezes request/page/fingerprint/snapshot metadata and all 29 legal query-result tuples; every non-completed result has no page. |
| E11 | Common.Reports accepted SHR-011D1 `2176bb072fe9b4c263296c1d3b27c481c822b895` | `docs/report-sources/v1/contract.md:1-68` | `Unavailable / HistoryUnavailable / DoNotRetry` is the sole permanent zero-page history-coverage result, distinct from transient source unavailability. |
| E12 | Common.Reports published SHR-011D3a/D3b merge `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a` | `Reports.ReportSourceControl.Contracts/ActivationContracts.cs:7-216` and `ControlEnums.cs:3-62` | D3 freezes initial/successor/rollback activation generations, T0, machine/zone/profile/source/config/version bindings, quiescence reasons, and closed control results. |
| E13 | Common.Reports published SHR-011D3a/D3b merge `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a` | `docs/report-source-control/v1/contract.md:1-51` and `Reports.ReportSourceControl.Contracts/LeaseContracts.cs:5-151` | D3 owns durable producer operations and five-minute query leases bound to activation-history fingerprint; no default producer profile or incompatible rollback exists. |
| E14 | Common.Reports published SHR-011D3a/D3b merge `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a` | `Reports.Persistence.DataService/DataServiceFdrsControlReadModelV1.cs:47-307` | D3b evaluates bounded FDRS/control evidence, raw-state presence, machine differences, unsupported versions, relationships, and integrity before activation decisions. |

## Authority and discrepancy record

- E08-E11 replace the rejected draft citation. `2176bb072fe9b4c263296c1d3b27c481c822b895` is accepted D1 authority and is contained in published Common.Reports history.
- `4ffc279fdf46194d7c36930fa30bb2a24df8bd6a` is the current published D3 authority. SHR-011D3c was still under implementation when this ADR was remediated, so no D3c branch, candidate, or copied assumption is treated as accepted evidence.
- Current shared D3 has no DHS producer profile. DHS-011B therefore owns the separately reviewed `dhs-report-source-v1` edge profile; Common.Reports must not acquire DHS literals.
- No published D2 provider exists in the reviewed authority. DHS-011B may implement its product provider only after the exact published D3c and D2 descendant SHAs are frozen in its story.

## Evidence integrity and disclosure

- No customer/sample value, user or session identity, path, credential, SSI, provider endpoint, or infrastructure detail was copied into this specification.
- Volume evidence is structural or sanitized aggregate only. No deployed system was queried.
- Repository paths are review provenance only and must never appear in runtime outcomes or operator diagnostics.
