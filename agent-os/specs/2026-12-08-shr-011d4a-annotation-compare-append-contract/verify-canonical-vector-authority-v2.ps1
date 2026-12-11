[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSCommandPath
$manifestPath = Join-Path $root 'canonical-vector-manifest-v2.txt'
$authorityPath = Join-Path $root 'canonical-vector-authority-v2.md'
$storyPath = Join-Path $root 'story.md'

$expectedManifestSha256 = 'dfa60aa16413bdc0a636479031bc08a62f040eb916a644cd17987bebf045390b'
$actualManifestSha256 = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualManifestSha256 -cne $expectedManifestSha256) {
    throw "Vector matrix SHA-256 mismatch. Expected $expectedManifestSha256, got $actualManifestSha256."
}

$lines = @(Get-Content -LiteralPath $manifestPath | Where-Object { $_ -and -not $_.StartsWith('#') })
$accept = @($lines | Where-Object { $_.StartsWith('accept.') })
$scenario = @($lines | Where-Object { $_.StartsWith('scenario.') })
$reject = @($lines | Where-Object { $_.StartsWith('reject.') })

if ($accept.Count -ne 72) { throw "Expected 72 accepted fixtures, found $($accept.Count)." }
if ($scenario.Count -ne 8) { throw "Expected 8 scenario fixtures, found $($scenario.Count)." }
if ($reject.Count -ne 200) { throw "Expected 200 rejection fixtures, found $($reject.Count)." }

$fixtureNames = @($accept + $scenario + $reject)
$duplicates = @($fixtureNames | Group-Object | Where-Object Count -ne 1)
if ($duplicates.Count -ne 0) { throw "Duplicate fixture names: $($duplicates.Name -join ', ')." }

$requiredFamilies = @(
    'boundary', 'state', 'slot', 'fence', 'head', 'manifest', 'append-receipt',
    'acceptance', 'retirement-evidence', 'retirement-receipt', 'd4v-required',
    'd4v-covered', 'd4v-proven-not-committed', 'd4v-mirror'
)
$genericFailures = @(
    'wrong-discriminator', 'one-bit-fingerprint', 'missing-field', 'reordered-field',
    'duplicate-field', 'illegal-null', 'wrong-tag-length', 'noncanonical-value',
    'trailing-byte', 'future-version', 'row-16kib-plus-1'
)
foreach ($family in $requiredFamilies) {
    foreach ($failure in $genericFailures) {
        $name = "reject.$family.$failure"
        if ($fixtureNames -cnotcontains $name) { throw "Missing required fixture $name." }
    }
}

$authority = Get-Content -LiteralPath $authorityPath -Raw
$story = Get-Content -LiteralPath $storyPath -Raw
foreach ($required in @(
    $expectedManifestSha256,
    '80,530,636',
    '100,663,296',
    'Candidate `512` is rejected',
    'tag `09`',
    '72` accepted binary fixtures',
    '200` explicit rejection fixtures'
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
