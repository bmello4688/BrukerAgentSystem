[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSCommandPath
$manifestPath = Join-Path $root 'canonical-vector-manifest-v2.txt'
$authorityPath = Join-Path $root 'canonical-vector-authority-v2.md'
$inputsPath = Join-Path $root 'canonical-vector-inputs-v2.json'
$storyPath = Join-Path $root 'story.md'
$specsRoot = Split-Path -Parent $root
$d4cStoryPath = Join-Path $specsRoot '2026-12-08-shr-011d4c-annotation-content-retirement-provider/story.md'

$expectedManifestSha256 = '0760512cd15f8629f3b01fa4de7445d3e9fdb0fc43d6582377f3ed2b28f71f0d'
$expectedInputsSha256 = '7d1ee9ef2933c50f09cd05e1c5456802931e00e13a1a075c0b84a17e36617896'
$actualManifestSha256 = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualManifestSha256 -cne $expectedManifestSha256) {
    throw "Vector matrix SHA-256 mismatch. Expected $expectedManifestSha256, got $actualManifestSha256."
}
$actualInputsSha256 = (Get-FileHash -LiteralPath $inputsPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualInputsSha256 -cne $expectedInputsSha256) {
    throw "Vector input-authority SHA-256 mismatch. Expected $expectedInputsSha256, got $actualInputsSha256."
}

$lines = @(Get-Content -LiteralPath $manifestPath | Where-Object { $_ -and -not $_.StartsWith('#') })
$accept = @($lines | Where-Object { $_.StartsWith('accept.') })
$scenario = @($lines | Where-Object { $_.StartsWith('scenario.') })
$reject = @($lines | Where-Object { $_.StartsWith('reject.') })

if ($accept.Count -ne 78) { throw "Expected 78 accepted fixtures, found $($accept.Count)." }
if ($scenario.Count -ne 8) { throw "Expected 8 scenario fixtures, found $($scenario.Count)." }
if ($reject.Count -ne 328) { throw "Expected 328 rejection fixtures, found $($reject.Count)." }

$fixtureNames = @($accept + $scenario + $reject)
$duplicates = @($fixtureNames | Group-Object | Where-Object Count -ne 1)
if ($duplicates.Count -ne 0) { throw "Duplicate fixture names: $($duplicates.Name -join ', ')." }

$inputs = Get-Content -LiteralPath $inputsPath -Raw | ConvertFrom-Json
if ($inputs.contract -cne 'shr-011d4a-canonical-vector-input-authority-v2') { throw 'Input authority contract is invalid.' }
if ($inputs.matrixSha256 -cne $expectedManifestSha256) { throw 'Input authority matrix binding is invalid.' }
if ($inputs.acceptedCount -ne 78 -or @($inputs.accepted).Count -ne 78) { throw 'Input authority must contain all 78 accepted fixtures.' }
if ($inputs.selectedRejectionCount -ne 17 -or @($inputs.selectedRejections).Count -ne 17) { throw 'Input authority must contain 17 selected rejections.' }
if (-not $inputs.purpose.Contains('generator and generated package are forbidden')) { throw 'Input authority must prohibit generator/package byte-authority input.' }
$inputAcceptedNames = @($inputs.accepted | ForEach-Object name)
if (@($inputAcceptedNames | Group-Object | Where-Object Count -ne 1).Count -ne 0) { throw 'Input authority accepted names are not unique.' }
if (@($accept | Where-Object { $inputAcceptedNames -cnotcontains $_ }).Count -ne 0 -or @($inputAcceptedNames | Where-Object { $accept -cnotcontains $_ }).Count -ne 0) { throw 'Input authority accepted names do not exactly match the matrix.' }
$selectedRejectNames = @($inputs.selectedRejections | ForEach-Object name)
if (@($selectedRejectNames | Group-Object | Where-Object Count -ne 1).Count -ne 0) { throw 'Input authority selected rejection names are not unique.' }
if (@($selectedRejectNames | Where-Object { $reject -cnotcontains $_ }).Count -ne 0) { throw 'Input authority contains a selected rejection outside the matrix.' }
$selectedFamilies = @($inputs.selectedRejections | ForEach-Object family | Sort-Object -Unique)
$expectedSelectedFamilies = @('acceptance','append-receipt','boundary','d4v-covered','d4v-intent','d4v-mirror','d4v-proven-not-committed','d4v-required','fence','head','key','manifest','record-set-root','retirement-evidence','retirement-receipt','slot','state')
if (($selectedFamilies -join '|') -cne ($expectedSelectedFamilies -join '|')) { throw 'Input authority does not select exactly one rejection family representative.' }
foreach ($row in $inputs.accepted) {
    if ($row.length -le 0 -or $row.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw "Invalid accepted input row $($row.name)." }
}
foreach ($row in $inputs.selectedRejections) {
    if ($row.length -le 0 -or $row.sha256 -cnotmatch '^[0-9a-f]{64}$' -or $row.expectedZeroBasedOffset -lt 0 -or -not $row.expectedCategory) { throw "Invalid selected rejection input row $($row.name)." }
}

$requiredFamilies = @(
    'boundary', 'state', 'slot', 'fence', 'head', 'manifest', 'append-receipt',
    'acceptance', 'retirement-evidence', 'retirement-receipt', 'd4v-intent',
    'd4v-required', 'd4v-covered', 'd4v-proven-not-committed', 'd4v-mirror',
    'record-set-root'
)
$genericFailures = @(
    'wrong-discriminator', 'one-bit-fingerprint', 'missing-field', 'reordered-field',
    'duplicate-field', 'illegal-null', 'wrong-tag-length', 'noncanonical-value',
    'unknown-field', 'invalid-utf8', 'noncanonical-integer', 'trailing-byte',
    'future-version', 'row-16kib-plus-1'
)
foreach ($family in $requiredFamilies) {
    foreach ($failure in $genericFailures) {
        $name = "reject.$family.$failure"
        if ($fixtureNames -cnotcontains $name) { throw "Missing required fixture $name." }
    }
}

$typedFailures = @{
    'noncanonical-id' = @(
        'slot', 'head', 'manifest', 'append-receipt', 'acceptance',
        'retirement-evidence', 'retirement-receipt', 'd4v-intent', 'd4v-required',
        'd4v-covered', 'd4v-proven-not-committed', 'd4v-mirror', 'record-set-root'
    )
    'noncanonical-utc' = @(
        'boundary', 'state', 'slot', 'fence', 'head', 'manifest',
        'append-receipt', 'retirement-evidence', 'retirement-receipt', 'd4v-intent'
    )
    'noncanonical-enum' = @(
        'slot', 'fence', 'head', 'd4v-required', 'd4v-covered',
        'd4v-proven-not-committed', 'd4v-mirror'
    )
}
foreach ($failure in $typedFailures.Keys) {
    foreach ($family in $typedFailures[$failure]) {
        $name = "reject.$family.$failure"
        if ($fixtureNames -cnotcontains $name) { throw "Missing required fixture $name." }
    }
}

foreach ($name in @(
    'accept.d4v-intent.generation-1',
    'accept.d4v-required.generation-1',
    'accept.d4v-mirror.proven-not-committed',
    'accept.key.append-operation',
    'accept.key.checkpoint-transition',
    'accept.record-set-root.genesis',
    'accept.record-set-root.generation-511',
    'reject.head.evicted-missing-retirement-evidence-key',
    'reject.head.evicted-missing-retirement-evidence-fingerprint',
    'reject.head.evicted-missing-utc',
    'reject.head.evicted-missing-final-record-fingerprint',
    'reject.head.evicted-missing-last-append-fingerprint',
    'reject.key.hash32-rendered-text',
    'reject.d4v-required.wrong-genesis',
    'reject.d4v-mirror.proven-not-committed.missing-latest-evidence',
    'reject.d4v-mirror.proven-not-committed.nonnull-latest-receipt',
    'reject.d4v-mirror.proven-not-committed.proof-in-latest-receipt',
    'reject.d4v-mirror.proven-not-committed.evidence-substitution',
    'reject.d4v-mirror.proven-not-committed.intent-substitution',
    'reject.key.append-operation.wrong-domain',
    'reject.key.append-operation.reordered-input',
    'reject.key.append-operation.uppercase-head',
    'reject.key.append-operation.uppercase-d3-operation-id',
    'reject.key.append-operation.uppercase-request-fingerprint',
    'reject.key.append-operation.whitespace',
    'reject.key.retirement-operation.intent-fingerprint-substituted',
    'reject.key.retirement-operation.required-intent-key-uppercase',
    'reject.key.retirement-operation.reordered-input',
    'reject.key.checkpoint-transition.uppercase-provider-scope',
    'reject.key.checkpoint-transition.whitespace',
    'reject.key.checkpoint-transition.noncanonical-continuity-epoch',
    'reject.key.checkpoint-transition.noncanonical-generation',
    'reject.key.checkpoint-transition.reordered-input',
    'reject.record-set-root.wrong-genesis',
    'reject.record-set-root.wrong-previous-root',
    'reject.record-set-root.generation-gap',
    'reject.record-set-root.entry-order'
)) {
    if ($fixtureNames -cnotcontains $name) { throw "Missing required fixture $name." }
}

$authority = Get-Content -LiteralPath $authorityPath -Raw
$story = Get-Content -LiteralPath $storyPath -Raw
$d4cStory = Get-Content -LiteralPath $d4cStoryPath -Raw
foreach ($required in @(
    $expectedManifestSha256,
    $expectedInputsSha256,
    '80,530,636',
    '100,663,296',
    'Candidate `512` is rejected',
    'tag `09`',
    '78` accepted binary fixtures',
    '328` explicit rejection fixtures',
    '414` unique fixture names',
    'annotation-append-operation-v1',
    'AppendReserved` uses the append-operation recipe',
    'RequiredIntentKey lowercase hex',
    'fdrs-retirement-record-set-root-step-v1',
    'adc696df6ab9b50c9189a61889623c46d32ec8aacb8e9b72f070d7186180a3b7',
    'fdrs-retirement-checkpoint-transition-body-v1',
    'fdrs-retirement-checkpoint-cumulative-root-step-v1'
)) {
    if (-not $authority.Contains($required)) { throw "Authority is missing exact text: $required" }
}
foreach ($required in @(
    'maximum `511`',
    'stored generation-`512`',
    'canonical-vector-authority-v2.md',
    '80,530,636',
    '100,663,296'
)) {
    if (-not $story.Contains($required)) { throw "Story is missing exact text: $required" }
}
foreach ($required in @(
    'D4A vectors plus published D4B and a named compatible D4V external-authority boundary',
    'signed posture-B authority remains an activation/release gate, not an implementation blocker'
)) {
    if (-not $d4cStory.Contains($required)) { throw "D4C story is missing exact dependency text: $required" }
}

[pscustomobject]@{
    State = 'PASS'
    ManifestSha256 = $actualManifestSha256
    AcceptedFixtures = $accept.Count
    ScenarioFixtures = $scenario.Count
    RejectionFixtures = $reject.Count
    UniqueFixtures = $fixtureNames.Count
    InputAuthoritySha256 = $actualInputsSha256
    InputAcceptedFixtures = @($inputs.accepted).Count
    InputSelectedRejections = @($inputs.selectedRejections).Count
} | ConvertTo-Json -Depth 3
