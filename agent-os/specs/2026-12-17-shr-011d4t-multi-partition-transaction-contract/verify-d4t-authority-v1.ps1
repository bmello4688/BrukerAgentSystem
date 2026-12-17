[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSCommandPath
$jsonPath = Join-Path $root 'contract-authority-v1.json'
$matrixPath = Join-Path $root 'conformance-matrix-v1.txt'
$vectorsPath = Join-Path $root 'conformance-vectors-v1.json'
$modelVerifierPath = Join-Path $root 'verify-d4t-model-v1.ps1'
$contractPath = Join-Path $root 'contract-authority-v1.md'
$feasibilityPath = Join-Path $root 'provider-feasibility-v1.md'
$storyPath = Join-Path $root 'story.md'

$authority = Get-Content -LiteralPath $jsonPath -Raw | ConvertFrom-Json
if ($authority.contract -ne 'shr-011d4t-contract-authority-v1') { throw 'contract-id' }
if ($authority.commonDataServiceBaseline -ne 'e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5') { throw 'baseline' }
if ($authority.maximumDeclaredPartitions -ne 2 -or $authority.maximumAttempts -ne 3) { throw 'transaction-bounds' }
$provisional = $authority.provisionalD4ProofBounds
if ($provisional.maximumMaterializedRows -ne 1585 -or
    $provisional.maximumProviderQueries -ne 16 -or
    $provisional.maximumDecodedDocumentBytes -ne 67108864 -or
    $provisional.maximumProviderTransactionMaterialBytes -ne 16777216 -or
    $provisional.maximumWorkingMemoryAcceptanceBytes -ne 80530636 -or
    $provisional.maximumWorkingMemoryHardBytes -ne 100663296 -or
    $provisional.maximumOperationAcceptanceMilliseconds -ne 24000 -or
    $provisional.maximumOperationHardMilliseconds -ne 30000) { throw 'provisional-operation-bounds' }

$sealed = $authority.sealedAdmission
$sealedNames = @($sealed.PSObject.Properties.Name | Sort-Object)
$expectedSealedNames = @('bounds','capabilityId','contractVersion','declarationRule','descriptorFingerprint','noEarlyExit','purposeId','reduction','seeks') | Sort-Object
if (($sealedNames -join '|') -ne ($expectedSealedNames -join '|')) { throw 'sealed-dto-shape' }
if ($sealed.capabilityId -ne 'fdrs-annotation-activation-admission-v1' -or
    $sealed.purposeId -ne 'fdrs-annotation-activation-v1' -or
    -not $sealed.noEarlyExit -or $sealed.reduction -ne 1 -or
    $sealed.bounds.maximumQueries -ne 4 -or $sealed.bounds.maximumProjectedRows -ne 4 -or
    $sealed.bounds.maximumProjectedPayloadBytes -ne 0 -or
    $sealed.bounds.maximumWorkingMemoryBytes -ne 1048576 -or
    $sealed.bounds.maximumOperationMilliseconds -ne 5000) { throw 'sealed-bounds' }

$expectedCollections = @('fdrs_records_v1', 'fdrs_append_receipts_v1', 'fdrs_annotation_heads_v1', 'fdrs_annotation_manifest_v1')
$expectedIndexes = @('records-by-payload-kind-id-v1', 'append-receipts-by-payload-kind-id-v1', 'annotation-heads-by-id-v1', 'annotation-manifest-by-id-v1')
if ($sealed.seeks.Count -ne 4) { throw 'seek-count' }
for ($i = 0; $i -lt 4; $i++) {
    $seek = $sealed.seeks[$i]
    $seekNames = @($seek.PSObject.Properties.Name | Sort-Object)
    $expectedSeekNames = @('collection','index','limit','ordinal','predicate','projection','sort') | Sort-Object
    if (($seekNames -join '|') -ne ($expectedSeekNames -join '|')) { throw "seek-shape-$($i + 1)" }
    if ($seek.ordinal -ne ($i + 1) -or $seek.collection -ne $expectedCollections[$i] -or
        $seek.index -ne $expectedIndexes[$i] -or $seek.limit -ne 1 -or
        $seek.sort -ne 1 -or $seek.projection -ne 1) { throw "seek-$($i + 1)" }
}
$boundsNames = @($sealed.bounds.PSObject.Properties.Name | Sort-Object)
$expectedBoundsNames = @('maximumOperationMilliseconds','maximumProjectedPayloadBytes','maximumProjectedRows','maximumQueries','maximumWorkingMemoryBytes') | Sort-Object
if (($boundsNames -join '|') -ne ($expectedBoundsNames -join '|')) { throw 'bounds-shape' }
foreach ($seek in @($sealed.seeks | Where-Object { $null -ne $_.predicate })) {
    if ((@($seek.predicate.PSObject.Properties.Name | Sort-Object) -join '|') -ne ((@('comparison','field','value') | Sort-Object) -join '|')) { throw 'predicate-shape' }
    if ((@($seek.predicate.value.PSObject.Properties.Name | Sort-Object) -join '|') -ne ((@('canonicalValue','kind') | Sort-Object) -join '|')) { throw 'scalar-shape' }
}
if ($sealed.seeks[0].predicate.comparison -ne 1 -or $sealed.seeks[0].predicate.value.kind -ne 1 -or $sealed.seeks[0].predicate.value.canonicalValue -ne 'event-annotation-added' -or
    $sealed.seeks[1].predicate.comparison -ne 1 -or $sealed.seeks[1].predicate.value.kind -ne 1 -or $sealed.seeks[1].predicate.value.canonicalValue -ne 'event-annotation-added' -or
    $null -ne $sealed.seeks[2].predicate -or $null -ne $sealed.seeks[3].predicate) { throw 'seek-predicates' }
if ($authority.schemaRegistration.lifecycleVersion -ne 1 -or
    $authority.schemaRegistration.transition -ne 'uninitialized-to-sealed-atomic-v1' -or
    -not $authority.schemaRegistration.persistedSealRequired -or
    $authority.schemaRegistration.runtimeRegistrationSurface) { throw 'schema-registration' }
if ($authority.fingerprintDomains.executionTrace -ne 'storage-sealed-admission-execution-trace-v1') { throw 'execution-trace-domain' }

function ConvertTo-LengthPrefixedUtf8([string]$value) {
    $length = [Text.Encoding]::UTF8.GetByteCount($value)
    return ('{0}:{1}' -f $length, $value)
}
$lines = [Collections.Generic.List[string]]::new()
$lines.Add('storage-sealed-admission-descriptor-v1')
$lines.Add("contractVersion=$($sealed.contractVersion)")
foreach ($name in @('capabilityId', 'purposeId', 'declarationRule')) {
    $lines.Add("$name=$(ConvertTo-LengthPrefixedUtf8 ([string]$sealed.$name))")
}
foreach ($seek in $sealed.seeks) {
    $prefix = "seek.$($seek.ordinal)"
    $lines.Add("$prefix.ordinal=$($seek.ordinal)")
    $lines.Add("$prefix.collection=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.collection))")
    $lines.Add("$prefix.index=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.index))")
    if ($null -eq $seek.predicate) {
        $lines.Add("$prefix.predicate.field=null")
        $lines.Add("$prefix.predicate.comparison=null")
        $lines.Add("$prefix.predicate.value.kind=null")
        $lines.Add("$prefix.predicate.value.canonicalValue=null")
    } else {
        $lines.Add("$prefix.predicate.field=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.predicate.field))")
        $lines.Add("$prefix.predicate.comparison=$($seek.predicate.comparison)")
        $lines.Add("$prefix.predicate.value.kind=$($seek.predicate.value.kind)")
        $lines.Add("$prefix.predicate.value.canonicalValue=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.predicate.value.canonicalValue))")
    }
    $lines.Add("$prefix.sort=$($seek.sort)")
    $lines.Add("$prefix.limit=$($seek.limit)")
    $lines.Add("$prefix.projection=$($seek.projection)")
}
$lines.Add("noEarlyExit=$(if ($sealed.noEarlyExit) { 1 } else { 0 })")
$lines.Add("reduction=$($sealed.reduction)")
foreach ($name in @('maximumQueries', 'maximumProjectedRows', 'maximumProjectedPayloadBytes', 'maximumWorkingMemoryBytes', 'maximumOperationMilliseconds')) {
    $lines.Add("bounds.$name=$($sealed.bounds.$name)")
}
$descriptorBytes = [Text.Encoding]::UTF8.GetBytes(($lines -join "`n") + "`n")
$descriptorHash = [Security.Cryptography.SHA256]::Create()
try {
    $actualDescriptorFingerprint = ($descriptorHash.ComputeHash($descriptorBytes) | ForEach-Object { $_.ToString('x2') }) -join ''
} finally {
    $descriptorHash.Dispose()
}
if ($actualDescriptorFingerprint -ne $sealed.descriptorFingerprint -or
    $actualDescriptorFingerprint -ne 'a4ec96069d9f849a5d84d03f0f1a4473ff6c60598a45add05eb5791dde5891dd') { throw 'descriptor-fingerprint' }

$rows = Get-Content -LiteralPath $matrixPath | Where-Object { $_ -and -not $_.StartsWith('#') }
$parsed = foreach ($row in $rows) {
    $parts = $row.Split('|')
    if ($parts.Count -ne 4) { throw "matrix-format:$row" }
    [pscustomobject]@{ Outcome = $parts[0]; Name = $parts[1]; Category = $parts[2]; Detail = $parts[3] }
}
if (($parsed.Name | Select-Object -Unique).Count -ne $parsed.Count) { throw 'matrix-duplicate-name' }
if (($parsed | Where-Object Outcome -eq 'accept').Count -ne 39) { throw 'matrix-accept-count' }
if (($parsed | Where-Object Outcome -eq 'reject').Count -ne 93) { throw 'matrix-reject-count' }

$requiredNames = @(
    'single-partition.compatibility', 'multi-partition.two-declarations',
    'capability.virgin-all-empty', 'capability.all-four-match',
    'capability.record-predicate-nonmatch', 'capability.physical-id-order',
    'capability.record-predicate-case-distinct', 'capability.physical-id-ordinal-culture-distinct',
    'capability.collection-case-distinct', 'capability.field-name-case-distinct',
    'capability.provider-partition-case-distinct', 'multi-partition.ordinal-culture-order',
    'state-root.ordinal-culture-distinct',
    'declaration.reversed', 'route.undeclared-query', 'guard.int64-max',
    'ambiguous.observation-substitution', 'registration.mutated-restart',
    'registration.unauthorized-composer', 'registration.concurrent-different-descriptor',
    'registration.missing-seal-restart', 'registration.rollback-seal-generation',
    'capability.runtime-partition-selector', 'seek.early-exit',
    'capability.cross-deployment-observation-replay', 'capability.cross-attempt-observation-replay',
    'descriptor.scalar-kind-substitution', 'descriptor.reduction-enum-substitution',
    'seek.query-five', 'seek.row-five', 'seek.payload-byte-one',
    'seek.memory-byte-1048577', 'seek.deadline-after-5000ms',
    'disclosure.identity', 'provisional-limit.transaction-byte-16777217',
    'authority.proof-as-production')
foreach ($name in $requiredNames) {
    if ($name -notin $parsed.Name) { throw "matrix-missing:$name" }
}

$modelResult = & $modelVerifierPath | ConvertFrom-Json
if ($modelResult.Result -ne 'PASS' -or $modelResult.Accepted -ne 39 -or $modelResult.Rejected -ne 93 -or $modelResult.Total -ne 132) {
    throw 'model-verifier'
}
$vectors = Get-Content -LiteralPath $vectorsPath -Raw | ConvertFrom-Json
$capabilityCases = @($vectors.cases | Where-Object { $_.input.invocation.enabled })
foreach ($case in $capabilityCases) {
    $executionNames = @($case.input.execution.PSObject.Properties.Name)
    foreach ($forbidden in @('existingEvidence','matchedSeekOrdinals','selectedPhysicalIds')) {
        if ($forbidden -in $executionNames) { throw "trusted-execution-input:$($case.name):$forbidden" }
    }
    $usageNames = @($case.input.usage.PSObject.Properties.Name)
    foreach ($forbidden in @('queries','projectedRows','projectedPayloadBytes')) {
        if ($forbidden -in $usageNames) { throw "trusted-usage-input:$($case.name):$forbidden" }
    }
    if ($null -ne $case.expected.executionTrace -and
        [string]$case.expected.executionTrace.fingerprint -notmatch '^[0-9a-f]{64}$') {
        throw "execution-trace-fingerprint:$($case.name)"
    }
}
$inputHashes = foreach ($case in $vectors.cases) {
    $canonical = [ordered]@{ input = $case.input; preState = $case.preState; injection = $case.injection } | ConvertTo-Json -Depth 100 -Compress
    $sha = [Security.Cryptography.SHA256]::Create()
    try { (($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($canonical)) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha.Dispose() }
}
if (($inputHashes | Select-Object -Unique).Count -ne $vectors.cases.Count) { throw 'vector-duplicate-input' }
function Get-Vector([string]$name) {
    $matches = @($vectors.cases | Where-Object name -eq $name)
    if ($matches.Count -ne 1) { throw "vector-name:$name" }
    $matches[0]
}
$nonmatch = Get-Vector 'capability.record-predicate-nonmatch'
$nonmatchDocuments = @((@($nonmatch.preState.partitions | Where-Object key -eq 'provider/a'))[0].documents)
if ($nonmatchDocuments.Count -ne 1 -or
    $nonmatchDocuments[0].collection -ne 'fdrs_records_v1' -or
    $nonmatchDocuments[0].fields.payloadKind -ne 'event-other' -or
    $nonmatch.expected.existingEvidence -ne $false -or
    $nonmatch.expected.executionTrace.queries -ne 4 -or
    @($nonmatch.expected.executionTrace.selectedPhysicalIds).Count -ne 0) { throw 'predicate-nonmatch-vector' }

$physicalOrder = Get-Vector 'capability.physical-id-order'
$physicalDocuments = @((@($physicalOrder.preState.partitions | Where-Object key -eq 'provider/a'))[0].documents)
if ($physicalDocuments.Count -ne 2 -or
    @($physicalOrder.expected.executionTrace.selectedPhysicalIds).Count -ne 1 -or
    $physicalOrder.expected.executionTrace.selectedPhysicalIds[0] -ne 'record-a' -or
    $physicalOrder.expected.executionTrace.queries -ne 4 -or
    $physicalOrder.expected.executionTrace.projectedRows -ne 1) { throw 'physical-id-order-vector' }

$caseDistinct = Get-Vector 'capability.record-predicate-case-distinct'
$caseDistinctDocuments = @((@($caseDistinct.preState.partitions | Where-Object key -eq 'provider/a'))[0].documents)
if ($caseDistinctDocuments.Count -ne 1 -or
    $caseDistinctDocuments[0].fields.payloadKind -ne 'EVENT-ANNOTATION-ADDED' -or
    $caseDistinct.expected.existingEvidence -ne $false -or
    $caseDistinct.expected.executionTrace.queries -ne 4 -or
    @($caseDistinct.expected.executionTrace.selectedPhysicalIds).Count -ne 0) { throw 'predicate-case-distinct-vector' }

$cultureDistinct = Get-Vector 'capability.physical-id-ordinal-culture-distinct'
$cultureDistinctDocuments = @((@($cultureDistinct.preState.partitions | Where-Object key -eq 'provider/a'))[0].documents)
$cultureDistinctIds = @($cultureDistinctDocuments | ForEach-Object { [string]$_.id })
foreach ($requiredId in @('record-B','record-a','record-z',('record-' + [string][char]0x00e4))) {
    if ($requiredId -notin $cultureDistinctIds) { throw 'physical-id-culture-distinct-input' }
}
if ($cultureDistinctDocuments.Count -ne 4 -or
    @($cultureDistinct.expected.executionTrace.selectedPhysicalIds).Count -ne 1 -or
    $cultureDistinct.expected.executionTrace.selectedPhysicalIds[0] -ne 'record-B' -or
    $cultureDistinct.expected.executionTrace.queries -ne 4 -or
    $cultureDistinct.expected.executionTrace.projectedRows -ne 1) { throw 'physical-id-culture-distinct-vector' }

$collectionCase = Get-Vector 'capability.collection-case-distinct'
$collectionCaseDocuments = @((@($collectionCase.preState.partitions | Where-Object { [StringComparer]::Ordinal.Equals([string]$_.key, 'provider/a') }))[0].documents)
if ($collectionCaseDocuments.Count -ne 1 -or
    -not ([StringComparer]::Ordinal.Equals([string]$collectionCaseDocuments[0].collection, 'FDRS_RECORDS_V1')) -or
    $collectionCase.expected.existingEvidence -ne $false -or
    @($collectionCase.expected.executionTrace.selectedPhysicalIds).Count -ne 0) { throw 'collection-case-distinct-vector' }

$fieldCase = Get-Vector 'capability.field-name-case-distinct'
$fieldCaseDocument = (@($fieldCase.preState.partitions | Where-Object { [StringComparer]::Ordinal.Equals([string]$_.key, 'provider/a') }))[0].documents[0]
if (@($fieldCaseDocument.fields.PSObject.Properties.Name | Where-Object { [StringComparer]::Ordinal.Equals([string]$_, 'PayloadKind') }).Count -ne 1 -or
    @($fieldCaseDocument.fields.PSObject.Properties.Name | Where-Object { [StringComparer]::Ordinal.Equals([string]$_, 'payloadKind') }).Count -ne 0 -or
    $fieldCase.expected.existingEvidence -ne $false -or
    @($fieldCase.expected.executionTrace.selectedPhysicalIds).Count -ne 0) { throw 'field-name-case-distinct-vector' }

$providerCase = Get-Vector 'capability.provider-partition-case-distinct'
$providerUpper = @($providerCase.preState.partitions | Where-Object { [StringComparer]::Ordinal.Equals([string]$_.key, 'provider/A') })
if ($providerUpper.Count -ne 1 -or @($providerUpper[0].documents).Count -ne 1 -or
    $providerCase.expected.existingEvidence -ne $false -or
    @($providerCase.expected.executionTrace.selectedPhysicalIds).Count -ne 0) { throw 'provider-partition-case-distinct-vector' }

$ordinalRequest = Get-Vector 'multi-partition.ordinal-culture-order'
if ((@($ordinalRequest.input.request.partitions.key) -join ',') -ne 'provider/B,provider/a' -or
    (@($ordinalRequest.expected.committedVersions.partition) -join ',') -ne 'provider/B,provider/a') { throw 'ordinal-request-commit-order-vector' }

$ordinalRoot = Get-Vector 'state-root.ordinal-culture-distinct'
$ordinalRootKeys = @($ordinalRoot.preState.partitions.key)
foreach ($requiredKey in @('provider/B','provider/a','provider/z',('provider/' + [string][char]0x00e4))) {
    if (-not (@($ordinalRootKeys | Where-Object { [StringComparer]::Ordinal.Equals([string]$_, $requiredKey) }).Count -eq 1)) { throw 'ordinal-state-root-input' }
}
if ([string]$ordinalRoot.expected.preStateRoot -notmatch '^[0-9a-f]{64}$' -or
    [string]$ordinalRoot.expected.postStateRoot -notmatch '^[0-9a-f]{64}$') { throw 'ordinal-state-root-vector' }

$allFour = Get-Vector 'capability.all-four-match'
if (($allFour.expected.executionTrace.matchedSeekOrdinals -join ',') -ne '1,2,3,4' -or
    ($allFour.expected.executionTrace.selectedPhysicalIds -join ',') -ne 'record-001,receipt-001,head-001,manifest-001' -or
    $allFour.expected.executionTrace.queries -ne 4 -or
    $allFour.expected.executionTrace.projectedRows -ne 4 -or
    $allFour.expected.executionTrace.projectedPayloadBytes -ne 0 -or
    $allFour.expected.executionTrace.earlyExit) { throw 'all-four-derived-trace' }

$earlyExit = Get-Vector 'seek.early-exit'
if (-not $earlyExit.expected.executionTrace.earlyExit -or
    $earlyExit.expected.executionTrace.queries -ne 1 -or
    $earlyExit.expected.category -ne 'Corruption' -or
    -not $earlyExit.expected.zeroMutation) { throw 'early-exit-derived-trace' }

foreach ($traceName in @('seek.early-exit','seek.query-five','seek.row-five','seek.payload-byte-one')) {
    $traceCase = Get-Vector $traceName
    if ($null -eq $traceCase.expected.executionTrace -or
        [string]$traceCase.expected.executionTrace.fingerprint -notmatch '^[0-9a-f]{64}$') {
        throw "rejected-execution-trace:$traceName"
    }
}

$boundaryPairs = @(
    @('multi-partition.two-declarations','input.request.partitions',2,'declaration.third','input.request.partitions',3),
    @('boundary.provisional-materialized-row-1585','input.usage.materializedRows',1585,'provisional-limit.materialized-row-1586','input.usage.materializedRows',1586),
    @('boundary.provisional-provider-query-16','input.usage.providerQueries',16,'provisional-limit.provider-query-17','input.usage.providerQueries',17),
    @('boundary.provisional-decoded-byte-67108864','input.usage.decodedDocumentBytes',67108864,'provisional-limit.decoded-byte-67108865','input.usage.decodedDocumentBytes',67108865),
    @('boundary.provisional-transaction-byte-16777216','input.usage.transactionMaterialBytes',16777216,'provisional-limit.transaction-byte-16777217','input.usage.transactionMaterialBytes',16777217),
    @('boundary.provisional-memory-acceptance-80530636','input.usage.workingMemoryAcceptanceBytes',80530636,'provisional-limit.memory-acceptance-byte-80530637','input.usage.workingMemoryAcceptanceBytes',80530637),
    @('boundary.provisional-memory-hard-100663296','input.usage.workingMemoryHardBytes',100663296,'provisional-limit.memory-hard-byte-100663297','input.usage.workingMemoryHardBytes',100663297),
    @('boundary.provisional-deadline-acceptance-24000ms','input.usage.operationAcceptanceMilliseconds',24000,'provisional-limit.deadline-acceptance-after-24000ms','input.usage.operationAcceptanceMilliseconds',24001),
    @('boundary.provisional-deadline-hard-30000ms','input.usage.operationHardMilliseconds',30000,'provisional-limit.deadline-hard-after-30000ms','input.usage.operationHardMilliseconds',30001),
    @('capability.virgin-all-empty','expected.executionTrace.queries',4,'seek.query-five','expected.executionTrace.queries',5),
    @('capability.all-four-match','expected.executionTrace.projectedRows',4,'seek.row-five','expected.executionTrace.projectedRows',5),
    @('capability.virgin-all-empty','expected.executionTrace.projectedPayloadBytes',0,'seek.payload-byte-one','expected.executionTrace.projectedPayloadBytes',1),
    @('boundary.seek-memory-1048576','input.usage.workingMemoryBytes',1048576,'seek.memory-byte-1048577','input.usage.workingMemoryBytes',1048577),
    @('boundary.seek-deadline-5000ms','input.usage.elapsedMilliseconds',5000,'seek.deadline-after-5000ms','input.usage.elapsedMilliseconds',5001)
)
foreach ($pair in $boundaryPairs) {
    $acceptedCase = Get-Vector $pair[0]; $rejectedCase = Get-Vector $pair[3]
    $acceptedValue = $acceptedCase; foreach ($part in $pair[1].Split('.')) { $acceptedValue = $acceptedValue.$part }
    $rejectedValue = $rejectedCase; foreach ($part in $pair[4].Split('.')) { $rejectedValue = $rejectedValue.$part }
    if ($acceptedValue -is [array]) { $acceptedValue = $acceptedValue.Count }
    if ($rejectedValue -is [array]) { $rejectedValue = $rejectedValue.Count }
    if ([long]$acceptedValue -ne [long]$pair[2] -or [long]$rejectedValue -ne [long]$pair[5]) { throw "boundary:$($pair[0])" }
}

$contract = Get-Content -LiteralPath $contractPath -Raw
$feasibility = Get-Content -LiteralPath $feasibilityPath -Raw
foreach ($needle in @('ExecuteMultiPartitionV1Async', 'ExecuteSealedAdmissionCapabilityV1Async',
    'StringComparer.Ordinal', 'storage-sealed-admission-descriptor-v1',
    'storage-sealed-admission-execution-trace-v1', 'model evidence only',
    'No shadow projection', '9c61836c7b7e2df72a0b577403b999e6722d1239')) {
    if ($contract.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -lt 0) { throw "contract-missing:$needle" }
}
foreach ($needle in @('LiteDatabase.BeginTrans', 'native snapshot/majority transaction',
    'four seeks', 'no supplied result', 'zero partial visibility', 'e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5')) {
    if ($feasibility.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -lt 0) { throw "feasibility-missing:$needle" }
}

$hashes = [ordered]@{}
foreach ($path in @($jsonPath, $matrixPath, $vectorsPath, $contractPath, $feasibilityPath, $modelVerifierPath, $PSCommandPath)) {
    $hashes[(Split-Path -Leaf $path)] = (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant()
}
$story = Get-Content -LiteralPath $storyPath -Raw
foreach ($entry in $hashes.GetEnumerator()) {
    $pattern = [regex]::Escape('| `' + $entry.Key + '` | `') + '([0-9a-f]{64})` \|'
    $match = [regex]::Match($story, $pattern)
    if (-not $match.Success -or $match.Groups[1].Value -ne $entry.Value) { throw "artifact-pin:$($entry.Key)" }
}

[pscustomobject]@{
    Result = 'PASS'
    Accepted = 39
    Rejected = 93
    Total = 132
    VectorSha256 = $modelResult.VectorSha256
    Hashes = $hashes
} | ConvertTo-Json -Depth 4
