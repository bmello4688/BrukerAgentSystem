[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSCommandPath
$jsonPath = Join-Path $root 'contract-authority-v1.json'
$matrixPath = Join-Path $root 'conformance-matrix-v1.txt'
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
if ($sealed.capabilityId -ne 'fdrs-annotation-activation-admission-v1' -or
    $sealed.purposeId -ne 'fdrs-annotation-activation-v1' -or
    $sealed.maximumQueries -ne 4 -or $sealed.maximumProjectedRows -ne 4 -or
    $sealed.maximumProjectedPayloadBytes -ne 0 -or
    $sealed.maximumWorkingMemoryBytes -ne 1048576 -or
    $sealed.maximumOperationMilliseconds -ne 5000) { throw 'sealed-bounds' }

$expectedCollections = @('fdrs_records_v1', 'fdrs_append_receipts_v1', 'fdrs_annotation_heads_v1', 'fdrs_annotation_manifest_v1')
$expectedIndexes = @('records-by-payload-kind-id-v1', 'append-receipts-by-payload-kind-id-v1', 'annotation-heads-by-id-v1', 'annotation-manifest-by-id-v1')
if ($sealed.seeks.Count -ne 4) { throw 'seek-count' }
for ($i = 0; $i -lt 4; $i++) {
    $seek = $sealed.seeks[$i]
    if ($seek.ordinal -ne ($i + 1) -or $seek.collection -ne $expectedCollections[$i] -or
        $seek.index -ne $expectedIndexes[$i] -or $seek.limit -ne 1 -or
        $seek.sort -ne 'physical-id-ascending-v1' -or $seek.projection -ne 'physical-id-only-v1') { throw "seek-$($i + 1)" }
}
if ($sealed.seeks[0].filterComparison -ne 'Equal' -or $sealed.seeks[0].filterValue -ne 'event-annotation-added' -or
    $sealed.seeks[1].filterComparison -ne 'Equal' -or $sealed.seeks[1].filterValue -ne 'event-annotation-added' -or
    $null -ne $sealed.seeks[2].filterComparison -or $null -ne $sealed.seeks[2].filterValue -or
    $null -ne $sealed.seeks[3].filterComparison -or $null -ne $sealed.seeks[3].filterValue) { throw 'seek-filters' }

function ConvertTo-LengthPrefixedUtf8([string]$value) {
    $length = [Text.Encoding]::UTF8.GetByteCount($value)
    return ('{0}:{1}' -f $length, $value)
}
$lines = [Collections.Generic.List[string]]::new()
$lines.Add('storage-sealed-admission-descriptor-v1')
$lines.Add("contractVersion=$($sealed.contractVersion)")
foreach ($name in @('capabilityId', 'purposeId', 'declarationRule', 'executionRule', 'resultProjection')) {
    $lines.Add("$name=$(ConvertTo-LengthPrefixedUtf8 ([string]$sealed.$name))")
}
foreach ($seek in $sealed.seeks) {
    $prefix = "seek.$($seek.ordinal)"
    $lines.Add("$prefix.ordinal=$($seek.ordinal)")
    $lines.Add("$prefix.collection=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.collection))")
    $lines.Add("$prefix.index=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.index))")
    $lines.Add("$prefix.filterField=$(if ($null -eq $seek.filterField) { 'null' } else { ConvertTo-LengthPrefixedUtf8 ([string]$seek.filterField) })")
    $lines.Add("$prefix.filterComparison=$(if ($null -eq $seek.filterComparison) { 'null' } else { ConvertTo-LengthPrefixedUtf8 ([string]$seek.filterComparison) })")
    $lines.Add("$prefix.filterValue=$(if ($null -eq $seek.filterValue) { 'null' } else { ConvertTo-LengthPrefixedUtf8 ([string]$seek.filterValue) })")
    $lines.Add("$prefix.sort=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.sort))")
    $lines.Add("$prefix.limit=$($seek.limit)")
    $lines.Add("$prefix.projection=$(ConvertTo-LengthPrefixedUtf8 ([string]$seek.projection))")
}
foreach ($name in @('maximumQueries', 'maximumProjectedRows', 'maximumProjectedPayloadBytes', 'maximumWorkingMemoryBytes', 'maximumOperationMilliseconds')) {
    $lines.Add("bounds.$name=$($sealed.$name)")
}
$descriptorBytes = [Text.Encoding]::UTF8.GetBytes(($lines -join "`n") + "`n")
$descriptorHash = [Security.Cryptography.SHA256]::Create()
try {
    $actualDescriptorFingerprint = ($descriptorHash.ComputeHash($descriptorBytes) | ForEach-Object { $_.ToString('x2') }) -join ''
} finally {
    $descriptorHash.Dispose()
}
if ($actualDescriptorFingerprint -ne $sealed.descriptorFingerprint -or
    $actualDescriptorFingerprint -ne '8590a9bf0017330d5b0a5731d00a91676498af41b208a67c554a094ac8af1c8c') { throw 'descriptor-fingerprint' }

$rows = Get-Content -LiteralPath $matrixPath | Where-Object { $_ -and -not $_.StartsWith('#') }
$parsed = foreach ($row in $rows) {
    $parts = $row.Split('|')
    if ($parts.Count -ne 4) { throw "matrix-format:$row" }
    [pscustomobject]@{ Outcome = $parts[0]; Name = $parts[1]; Category = $parts[2]; Detail = $parts[3] }
}
if (($parsed.Name | Select-Object -Unique).Count -ne $parsed.Count) { throw 'matrix-duplicate-name' }
if (($parsed | Where-Object Outcome -eq 'accept').Count -ne 20) { throw 'matrix-accept-count' }
if (($parsed | Where-Object Outcome -eq 'reject').Count -ne 78) { throw 'matrix-reject-count' }

$requiredNames = @(
    'single-partition.compatibility', 'multi-partition.two-declarations',
    'capability.virgin-all-empty', 'capability.all-four-match',
    'declaration.reversed', 'route.undeclared-query', 'guard.int64-max',
    'ambiguous.observation-substitution', 'registration.mutated-restart',
    'capability.runtime-partition-selector', 'seek.early-exit',
    'seek.query-five', 'seek.row-five', 'seek.payload-byte-one',
    'seek.memory-byte-1048577', 'seek.deadline-after-5000ms',
    'disclosure.identity', 'provisional-limit.transaction-byte-16777217',
    'authority.proof-as-production')
foreach ($name in $requiredNames) {
    if ($name -notin $parsed.Name) { throw "matrix-missing:$name" }
}

$contract = Get-Content -LiteralPath $contractPath -Raw
$feasibility = Get-Content -LiteralPath $feasibilityPath -Raw
foreach ($needle in @('ExecuteMultiPartitionV1Async', 'ExecuteSealedAdmissionCapabilityV1Async',
    'StringComparer.Ordinal', 'storage-sealed-admission-descriptor-v1',
    'No shadow projection', '9c61836c7b7e2df72a0b577403b999e6722d1239')) {
    if ($contract.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -lt 0) { throw "contract-missing:$needle" }
}
foreach ($needle in @('LiteDatabase.BeginTrans', 'native snapshot/majority transaction',
    'four seeks', 'zero partial visibility', 'e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5')) {
    if ($feasibility.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -lt 0) { throw "feasibility-missing:$needle" }
}

$hashes = [ordered]@{}
foreach ($path in @($jsonPath, $matrixPath, $contractPath, $feasibilityPath, $PSCommandPath)) {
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
    Accepted = 20
    Rejected = 78
    Total = 98
    Hashes = $hashes
} | ConvertTo-Json -Depth 4
