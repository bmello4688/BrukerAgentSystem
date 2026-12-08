# DHS-011B source-hook and ownership inventory

## Scope and baseline

Read-only inspection of TripleQuadUI `master`/`origin/master` at `3b1950de5fee87690ffc4de1e58a723aadef5302`. The parent checkout has pre-existing CommonLibraries submodule pointer differences; this inventory made no application or submodule change.

The ownership rows below are evidence for Coordinator Architecture. They are not implementation authorization.

## Findings

### 1. The planning proposal names a path that does not exist in TripleQuadUI

`Applications/CompoundAnalyzer/ReportingSystem/Dhs.FdrsIntegration.*` is not present under the TripleQuadUI repository. It resembles the legacy DHS-GUI layout and cannot become authoritative ownership for the rewrite without an explicit Architecture project-placement decision.

The rewrite's active product surfaces are under:

- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer` for Uno presentation/composition;
- `CoreLogicLayer/SubstanceAnalyzerCore.Client` for the UI-to-core client;
- `CoreLogicLayer/SubstanceAnalyzerCore.Service` for the local core service and sample workflow.

### 2. Current sample persistence seam

The accepted sample flow currently is:

1. `CoreLogicLayer/SubstanceAnalyzerCore.Service/App/SampleCollectionManager.cs:138` decides whether to save a collected sample.
2. `SampleCollectionManager.cs:147` passes the selected annotation to `SampleDataAnalyzer.SaveSample`.
3. `CoreLogicLayer/SubstanceAnalyzerCore.Service/App/SampleDataAnalyzer.cs:115` binds the annotation, and line 125 calls repository persistence.
4. `CoreLogicLayer/SubstanceAnalyzerCore.Service/App/SampleManager.cs:51` selects create versus update; lines 58 and 62 perform the repository mutation.

Architecture must choose the exact post-persistence acknowledgement seam. D4 evidence must not be emitted before repository persistence is durably acknowledged, and product code must not infer completion from the `SampleCollected` notification at `SampleCollectionManager.cs:163`.

### 3. Current annotation UI is a placeholder

- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer/Presentation/CollectedSamplesAnnotationPage.xaml:12` renders only `Bulk Collected Samples Annotation Page`.
- `Presentation/Models/CollectedSamplesAnnotationModel.cs:6` exposes collector-state feeds only; it has no sample selection, annotation load, update, conflict, authorization, or protected-draft state.
- `App.xaml.cs:157` and `App.xaml.cs:174` already register the page/model and route.

0D therefore requires a real editor workflow rather than a localized amendment to an existing editor.

### 4. No annotation update application API exists

`CoreLogicLayer/SubstanceAnalyzerCore.Service/Protos/sampleCollectionService.proto:41-57` exposes collected-sample metadata, scan-data read, reanalysis, delete, and export operations, but no annotation read/update/compare-and-append operation. The corresponding service and client provide only those operations:

- `CoreLogicLayer/SubstanceAnalyzerCore.Service/Services/SampleCollectionService.cs:629-666`;
- `CoreLogicLayer/SubstanceAnalyzerCore.Client/SampleCollectionServiceClient.cs:616-646`.

`CoreLogicLayer/SubstanceAnalyzerCore.Service/Security/ProtectedOperationAuthorization.cs:67-76` has protected requirements for delete/export only; it has no annotation permission entry.

The existing 0D estimate cannot assume this boundary already exists. Architecture must choose one reviewed application-adapter boundary and include its authorization, generated contract, service/client, cancellation, redaction, and compatibility ownership. If the existing gRPC service is extended, the slice includes at least:

- `CoreLogicLayer/SubstanceAnalyzerCore.Service/Protos/sampleCollectionService.proto` and generated outputs;
- `CoreLogicLayer/SubstanceAnalyzerCore.Service/Services/SampleCollectionService.cs`;
- `CoreLogicLayer/SubstanceAnalyzerCore.Client/SampleCollectionServiceClient.cs`;
- `CoreLogicLayer/SubstanceAnalyzerCore.Service/Security/ProtectedOperationAuthorization.cs`;
- exact service application-adapter files named by Architecture.

This is shared-contract work and requires re-estimation; it must not be hidden inside a UI-only 5-point story.

### 5. Candidate presentation ownership

Subject to Architecture approval, one exclusive 0D owner would need:

- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer/Presentation/CollectedSamplesAnnotationPage.xaml`;
- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer/Presentation/CollectedSamplesAnnotationPage.xaml.cs` only if unavoidable; prefer model/behavior code;
- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer/Presentation/Models/CollectedSamplesAnnotationModel.cs`;
- new focused conflict-state, protected-draft, and application-adapter files beside that model;
- `MrmEtdMassSpecAnalyzer/MrmEtdMassSpecAnalyzer/App.xaml.cs` only through the single assigned shared-registration owner if new DI registrations are needed.

The existing route does not imply that navigation, authorization, or editor behavior is complete.

## Planning consequences

1. Keep Development **NO-GO**.
2. Replace the legacy-style ownership proposal with rewrite-native exact projects/files only after Architecture accepts the application boundary.
3. Split 0D if the annotation application API is not published by an earlier story:
   - contract/service/client/authorization adapter;
   - protected Uno conflict workflow and accessibility validation.
4. Re-estimate the combined work above 5 points unless an already published compatible adapter is identified.
5. Keep sample-persistence, annotation-update, readiness, shared registration, and post-T0 gating file ownership collision-free.

## Validation performed

- Verified TripleQuadUI parent `master` equals `origin/master` at `3b1950de5fee87690ffc4de1e58a723aadef5302`.
- Confirmed the proposed `Applications/CompoundAnalyzer/ReportingSystem` path is absent.
- Confirmed the annotation page/model is a placeholder and the existing SampleCollectionService proto/client/service has no annotation update RPC.
- Confirmed no application or submodule file was edited.
