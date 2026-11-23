# DHS-011A evidence register

All evidence was read-only. Line ranges identify the reviewed source at the recorded commit.

| ID | Repository / commit | Path and lines | Verified claim |
|---|---|---|---|
| E01 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Service/Repos/SampleDataRepo.cs:21-46` | Legacy sample source enumerates JSON files, keeps only the last three, reads them directly, and assigns ambient machine name. |
| E02 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Models/SampleData.cs:31-48` | Legacy event ID is sample number; timestamp is culture-parsed; GUID is generated at load; alarm data is display compound/quantity. |
| E03 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Service/Repos/HistoryEventRepo.cs:44-53,74-114` | Inserts append local-time text, while initialization does not read it and instead creates three synthetic startup entries. |
| E04 | DHS-GUI `c060f9db8e2f476b5a50b15d6e9c23e39c24b804` | `Applications/CompoundAnalyzer/ReportingSystem/EventReporter.Models/UserSession.cs:6-15` | Legacy session has user text and login/logout times but no durable session identity or lifecycle state. |
| E05 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `docs/report-domain/dhs-v1/inventory.md:5-9,54-97,107-124` | Legacy behavior is characterization only; calculations, ordering, machine/time, alarm, and sessions are incomplete or ambient. |
| E06 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `docs/fdrs/v1/current-state-mapping.md:7-59,102-108` | Legacy identity/time/alarm/session fields require proof or fail closed; display compounds and quantities are prohibited canonical alarm inputs. |
| E07 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `Reports.ReportDomain/ReportSnapshots.cs:20-90` | Canonical event/session/restart snapshots require controlled machine/event/user/session identities, UTC boundaries, result, annotation, alarm reasons, and lifecycle state. |
| E08 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `Reports.Fdrs.Application/FdrsPersistenceContracts.cs:25-70` | FDRS owns transactional sample start/completion and provider-neutral persistence/query primitives; existing non-sample query is not the full report-source contract. |
| E09 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `Reports.ReportService/ReportServicePorts.cs:8-99,218-256` | Report authorization binds machine/range/event scope before source ports; current source ports consume canonical snapshots and bounded limits. |
| E10 | Common.Reports `664a09a9427cf2ade7fc155a1844c6505890c2bc` | `Reports.ReportService.Contracts/ReportSourceContracts.cs:6-58` | Equipment, Event, and User source snapshots require full canonical events/restarts/sessions. |
| E11 | SHR-011D1 parallel contract package | `Reports.ReportSources.Contracts`, branch `feature/shr-011d1-report-source-contracts` | Freezes provider-neutral paged `IFdrsReportSourceQuery`, closed limits/outcomes, cursor binding, and stable ordering. Publication SHA is a DHS-011B readiness gate. |

## Evidence integrity and disclosure

- No deployed customer, sample, identity, path, credential, or SSI value was copied into this specification.
- Volume evidence is structural/aggregate only.
- Repository paths are source provenance, not runtime diagnostics.
- Evidence E11 is intentionally dependency-bound to its independently reviewed publication; DHS-011B cannot start until its exact SHA is recorded.
