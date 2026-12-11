[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSCommandPath
$manifestPath = Join-Path $root 'canonical-vector-manifest-v2.txt'
$authorityPath = Join-Path $root 'canonical-vector-authority-v2.md'
$storyPath = Join-Path $root 'story.md'

$expectedManifestSha256 = 'd73951b0b5058926a377ccab9eb8c008c6aef9de440e3f4bd976ac6a51ad558e'
$actualManifestSha256 = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualManifestSha256 -cne $expectedManifestSha256) {
    throw "Vector matrix SHA-256 mismatch. Expected $expectedManifestSha256, got $actualManifestSha256."
}

$lines = @(Get-Content -LiteralPath $manifestPath | Where-Object { $_ -and -not $_.StartsWith('#') })
$accept = @($lines | Where-Object { $_.StartsWith('accept.') })
$scenario = @($lines | Where-Object { $_.StartsWith('scenario.') })
$reject = @($lines | Where-Object { $_.StartsWith('reject.') })

if ($accept.Count -ne 74) { throw "Expected 74 accepted fixtures, found $($accept.Count)." }
if ($scenario.Count -ne 8) { throw "Expected 8 scenario fixtures, found $($scenario.Count)." }
if ($reject.Count -ne 306) { throw "Expected 306 rejection fixtures, found $($reject.Count)." }

$fixtureNames = @($accept + $scenario + $reject)
$duplicates = @($fixtureNames | Group-Object | Where-Object Count -ne 1)
if ($duplicates.Count -ne 0) { throw "Duplicate fixture names: $($duplicates.Name -join ', ')." }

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
    'accept.record-set-root.generation-511',
    'reject.head.evicted-missing-retirement-evidence-key',
    'reject.head.evicted-missing-retirement-evidence-fingerprint',
    'reject.head.evicted-missing-utc',
    'reject.head.evicted-missing-final-record-fingerprint',
    'reject.head.evicted-missing-last-append-fingerprint',
    'reject.key.hash32-rendered-text',
    'reject.d4v-required.wrong-genesis'
)) {
    if ($fixtureNames -cnotcontains $name) { throw "Missing required fixture $name." }
}

$authority = Get-Content -LiteralPath $authorityPath -Raw
$story = Get-Content -LiteralPath $storyPath -Raw
foreach ($required in @(
    $expectedManifestSha256,
    '80,530,636',
    '100,663,296',
    'Candidate `512` is rejected',
    'tag `09`',
    '74` accepted binary fixtures',
    '306` explicit rejection fixtures',
    '388` unique fixture names',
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

[pscustomobject]@{
    State = 'PASS'
    ManifestSha256 = $actualManifestSha256
    AcceptedFixtures = $accept.Count
    ScenarioFixtures = $scenario.Count
    RejectionFixtures = $reject.Count
    UniqueFixtures = $fixtureNames.Count
} | ConvertTo-Json -Depth 3
