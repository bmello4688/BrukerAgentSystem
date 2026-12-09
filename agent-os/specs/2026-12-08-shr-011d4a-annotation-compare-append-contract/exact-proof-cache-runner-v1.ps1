[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidateSet('warm','cold-controlled-vm-snapshot')] [string] $CachePosture,
    [Parameter(Mandatory)] [ValidateSet('litedb','mongodb')] [string] $Provider,
    [Parameter(Mandatory)] [ValidateSet('append','limit','corrupt','retire')] [string] $CaseName,
    [Parameter(Mandatory)] [ValidateSet(0,1,2,511,512,513)] [int] $Count,
    [Parameter(Mandatory)] [ValidateRange(1,3)] [int] $Repetition,
    [Parameter(Mandatory)] [string] $AttachmentPath,
    [Parameter(Mandatory)] [string] $ConfigPath,
    [Parameter(Mandatory)] [string] $OutputProof,
    [Parameter(Mandatory)] [string] $HarnessDll,
    [string] $LogicalStateSha256,
    [string] $DbPath,
    [string] $Database,
    [string] $D4vLog,
    [string] $ReviewedAttachmentSha256,
    [long] $ReviewedAttachmentLength,
    [ValidateRange(1,65535)] [int] $MongoLocalPort = 27017,
    [string] $SnapshotId = 'warm-not-applicable',
    [string] $SnapshotSha256 = ('0' * 64),
    [int] $BootCounter = 0,
    [string] $FirstOpenMarker
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Assert-Sha256([string] $Name, [string] $Value) {
    if ($Value -notmatch '^[0-9a-fA-F]{64}$') { throw "$Name must be a SHA-256 value" }
}

function Get-BytesSha256([byte[]] $Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return ([BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace('-', '').ToLowerInvariant()
    }
    finally { $sha.Dispose() }
}

Assert-Sha256 'SnapshotSha256' $SnapshotSha256
$attachmentFullPath = [System.IO.Path]::GetFullPath($AttachmentPath)
$harnessFullPath = [System.IO.Path]::GetFullPath($HarnessDll)
if (-not [System.IO.File]::Exists($harnessFullPath)) { throw 'HarnessDll must identify the reviewed harness assembly.' }
$AttachmentSha256 = $null
$AttachmentLength = 0L
if ($CachePosture -eq 'warm') {
    if (-not [System.IO.File]::Exists($attachmentFullPath)) { throw 'AttachmentPath must identify the closed warm attachment.' }
    $attachmentInfo = Get-Item -LiteralPath $attachmentFullPath
    $AttachmentLength = [long]$attachmentInfo.Length
    $AttachmentSha256 = (Get-FileHash -LiteralPath $attachmentFullPath -Algorithm SHA256).Hash.ToLowerInvariant()
}
else {
    Assert-Sha256 'ReviewedAttachmentSha256' $ReviewedAttachmentSha256
    if ($ReviewedAttachmentLength -le 0) { throw 'Cold posture requires a positive externally reviewed attachment length.' }
    $AttachmentSha256 = $ReviewedAttachmentSha256.ToLowerInvariant()
    $AttachmentLength = $ReviewedAttachmentLength
}
$configFullPath = [System.IO.Path]::GetFullPath($ConfigPath)
if (-not [System.IO.File]::Exists($configFullPath)) { throw 'ConfigPath must identify the reviewed cache configuration.' }
$configSha256 = (Get-FileHash -LiteralPath $configFullPath -Algorithm SHA256).Hash.ToLowerInvariant()
$runnerSha256 = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()
$config = Get-Content -LiteralPath $configFullPath -Raw | ConvertFrom-Json
if ($config.contract -ne 'd4a-cache-config-v1') { throw 'Cache configuration contract mismatch.' }

if ($CachePosture -eq 'warm') {
    $prepareArguments = @($harnessFullPath, '--mode=prepare', "--case=$CaseName", "--count=$Count", "--repetition=$Repetition")
    if ($Provider -eq 'litedb') {
        if ([string]::IsNullOrWhiteSpace($DbPath)) { throw 'Warm LiteDB posture requires DbPath.' }
        $prepareArguments += "--db-path=$([System.IO.Path]::GetFullPath($DbPath))"
    }
    else {
        if ([string]::IsNullOrWhiteSpace($Database)) { throw 'Warm Mongo posture requires Database.' }
        $prepareArguments += "--database=$Database"
        $prepareArguments += "--mongo=mongodb://127.0.0.1:$MongoLocalPort/?replicaSet=rs0&directConnection=true"
    }
    $prepareOutput = & dotnet @prepareArguments
    if ($LASTEXITCODE -ne 0) { throw "Warm preparer failed with exit code $LASTEXITCODE." }
    $prepared = $prepareOutput | Select-Object -Last 1 | ConvertFrom-Json
    if ($prepared.mode -ne 'prepare' -or $prepared.provider -ne $Provider -or $prepared.case_name -ne $CaseName -or [int]$prepared.count -ne $Count -or [int]$prepared.repetition -ne $Repetition) { throw 'Warm preparer identity mismatch.' }
    $LogicalStateSha256 = [string]$prepared.logical_state_sha256
}
if ([string]::IsNullOrWhiteSpace($LogicalStateSha256)) { throw 'Cold posture requires the reviewed setup logical-state SHA-256.' }
Assert-Sha256 'LogicalStateSha256' $LogicalStateSha256

if ($Provider -eq 'litedb') {
    if ([string]::IsNullOrWhiteSpace($DbPath)) { throw 'LiteDB posture requires DbPath.' }
    $databaseIdentity = "litedb:$([System.IO.Path]::GetFullPath($DbPath))"
    if ($CachePosture -eq 'cold-controlled-vm-snapshot' -and [System.IO.Path]::GetFullPath($DbPath) -ne $attachmentFullPath) { throw 'Cold LiteDB attachment and measured DbPath must be identical.' }
}
else {
    if ([string]::IsNullOrWhiteSpace($Database)) { throw 'Mongo posture requires Database.' }
    $databaseIdentity = "mongodb:$Database"
}
$DatabaseIdentitySha256 = Get-BytesSha256 ([System.Text.Encoding]::UTF8.GetBytes($databaseIdentity))
$D4vLogSha256 = ('0' * 64)
if ($CaseName -eq 'retire') {
    if ([string]::IsNullOrWhiteSpace($D4vLog) -or -not [System.IO.File]::Exists([System.IO.Path]::GetFullPath($D4vLog))) { throw 'Retirement posture requires the durable Required log.' }
    $D4vLogSha256 = (Get-FileHash -LiteralPath ([System.IO.Path]::GetFullPath($D4vLog)) -Algorithm SHA256).Hash.ToLowerInvariant()
}

if ($CachePosture -eq 'cold-controlled-vm-snapshot') {
    if ([string]::IsNullOrWhiteSpace($FirstOpenMarker)) { throw 'Cold posture requires FirstOpenMarker.' }
    if ($SnapshotId -eq 'warm-not-applicable' -or $SnapshotId.Length -gt 128) { throw 'Cold posture requires the reviewed snapshot ID.' }
    if ($BootCounter -le 0) { throw 'Cold posture requires a positive reviewed boot counter.' }
    if ($config.cold_snapshot_id -eq 'UNASSIGNED' -or $config.cold_snapshot_sha256 -eq 'UNASSIGNED' -or $config.cold_boot_counter_min -eq 'UNASSIGNED') { throw 'Cold cache configuration is not assigned/reviewed.' }
    if ($SnapshotId -ne [string]$config.cold_snapshot_id -or $SnapshotSha256 -ne [string]$config.cold_snapshot_sha256 -or $BootCounter -lt [int]$config.cold_boot_counter_min) { throw 'Cold snapshot/boot values do not match the reviewed configuration.' }
    $markerFullPath = [System.IO.Path]::GetFullPath($FirstOpenMarker)
    $markerDirectory = [System.IO.Path]::GetDirectoryName($markerFullPath)
    [System.IO.Directory]::CreateDirectory($markerDirectory) | Out-Null
    $stream = [System.IO.File]::Open($markerFullPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $marker = [System.Text.Encoding]::UTF8.GetBytes("d4a-first-open-v1`n$SnapshotId`n$BootCounter`n$AttachmentSha256`n")
        $stream.Write($marker, 0, $marker.Length)
        $stream.Flush($true)
    }
    finally { $stream.Dispose() }
    $firstOpenBytes = [System.IO.File]::ReadAllBytes($markerFullPath)
}
else {
    if ($SnapshotId -ne 'warm-not-applicable' -or $SnapshotSha256 -ne ('0' * 64) -or $BootCounter -ne 0) {
        throw 'Warm posture requires the published warm snapshot sentinels.'
    }
    $firstOpenBytes = [System.Text.Encoding]::UTF8.GetBytes("d4a-warm-preparer-v1`n$Provider`n$CaseName`n$Count`n$Repetition`n$LogicalStateSha256`n$AttachmentSha256`n")
}

$firstOpenSha256 = Get-BytesSha256 $firstOpenBytes
$proof = [ordered]@{
    contract = 'd4a-cache-proof-v1'
    cache_posture = $CachePosture
    provider = $Provider
    case_name = $CaseName
    count = $Count
    repetition = $Repetition
    logical_state_sha256 = $LogicalStateSha256.ToLowerInvariant()
    attachment_sha256 = $AttachmentSha256.ToLowerInvariant()
    attachment_length = $AttachmentLength
    database_identity_sha256 = $DatabaseIdentitySha256
    d4v_log_sha256 = $D4vLogSha256
    snapshot_id = $SnapshotId
    snapshot_sha256 = $SnapshotSha256.ToLowerInvariant()
    boot_counter = $BootCounter
    first_open_proof_sha256 = $firstOpenSha256
    config_sha256 = $configSha256
    runner_sha256 = $runnerSha256
}
$json = ($proof | ConvertTo-Json -Compress) + "`n"
$outputFullPath = [System.IO.Path]::GetFullPath($OutputProof)
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($outputFullPath)) | Out-Null
[System.IO.File]::WriteAllText($outputFullPath, $json, [System.Text.UTF8Encoding]::new($false))
$proofSha256 = (Get-FileHash -LiteralPath $outputFullPath -Algorithm SHA256).Hash.ToLowerInvariant()

# The reviewed runner owns the prepare/proof/measure handoff and does not exit between them.
$measureArguments = @($harnessFullPath, '--mode=measure', "--case=$CaseName", "--count=$Count", "--repetition=$Repetition", "--cache-posture=$CachePosture", "--cache-proof-sha256=$proofSha256", "--cache-proof-file=$outputFullPath")
if ($Provider -eq 'litedb') { $measureArguments += "--db-path=$([System.IO.Path]::GetFullPath($DbPath))" }
else {
    $measureArguments += "--database=$Database"
    $measureArguments += "--mongo=mongodb://127.0.0.1:$MongoLocalPort/?replicaSet=rs0&directConnection=true"
}
if ($CaseName -eq 'retire') { $measureArguments += "--d4v-log=$([System.IO.Path]::GetFullPath($D4vLog))" }
$measurementOutput = & dotnet @measureArguments
if ($LASTEXITCODE -ne 0) { throw "Measured worker failed with exit code $LASTEXITCODE." }
$measurementOutput
