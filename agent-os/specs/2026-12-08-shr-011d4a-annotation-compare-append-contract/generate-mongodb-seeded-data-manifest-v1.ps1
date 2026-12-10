[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $DataDirectory,
    [Parameter(Mandatory)] [string] $D4vDirectory,
    [Parameter(Mandatory)] [string] $PlanPath,
    [Parameter(Mandatory)] [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-Sha256Bytes([byte[]] $Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace('-', '').ToLowerInvariant() }
    finally { $sha.Dispose() }
}

function Get-Sha256File([string] $Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-RelativePath([string] $Root, [string] $Path) {
    $fullRoot = [System.IO.Path]::GetFullPath($Root).TrimEnd([char[]]@('\','/')) + [System.IO.Path]::DirectorySeparatorChar
    $fullPath = [System.IO.Path]::GetFullPath($Path)
    if (-not $fullPath.StartsWith($fullRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'Manifest input escaped its reviewed root.'
    }
    return $fullPath.Substring($fullRoot.Length).Replace('\','/')
}

$service = Get-CimInstance Win32_Service -Filter "Name='MongoDB'"
if ($null -eq $service -or [string]$service.State -ne 'Stopped' -or [int]$service.ProcessId -ne 0) {
    throw 'MongoDB service must be cleanly stopped before hashing the seeded attachment.'
}

$dataRoot = [System.IO.Path]::GetFullPath($DataDirectory)
$d4vRoot = [System.IO.Path]::GetFullPath($D4vDirectory)
$planFullPath = [System.IO.Path]::GetFullPath($PlanPath)
$outputFullPath = [System.IO.Path]::GetFullPath($OutputPath)
if (-not [System.IO.Directory]::Exists($dataRoot) -or -not [System.IO.Directory]::Exists($d4vRoot) -or -not [System.IO.File]::Exists($planFullPath)) {
    throw 'Seeded data, D4V, or plan authority is missing.'
}

$planBytes = [System.IO.File]::ReadAllBytes($planFullPath)
$plan = [System.Text.Encoding]::UTF8.GetString($planBytes) | ConvertFrom-Json
if ([string]$plan.contract -ne 'd4a-mongodb-seeded-data-plan-v1' -or @($plan.cases).Count -ne 8) {
    throw 'Seeded-data plan contract or case count mismatch.'
}

$expectedCases = @('append:511','corrupt:513','limit:512','retire:0','retire:1','retire:2','retire:511','retire:512')
$actualCases = @($plan.cases | ForEach-Object { "$($_.case_name):$($_.count)" })
[Array]::Sort($actualCases, [System.StringComparer]::Ordinal)
if (($actualCases -join "`n") -ne ($expectedCases -join "`n")) { throw 'Seeded-data plan case identity mismatch.' }

$caseEntries = @()
foreach ($case in $plan.cases) {
    $logicalSha = [string]$case.logical_state_sha256
    if ($logicalSha -notmatch '^[0-9a-f]{64}$') { throw 'Invalid logical-state SHA-256 in seeded-data plan.' }
    $d4vEntry = $null
    if ([string]$case.case_name -eq 'retire') {
        $logName = [string]$case.d4v_log
        if ([System.IO.Path]::GetFileName($logName) -ne $logName) { throw 'D4V log name must be relative and flat.' }
        $logPath = [System.IO.Path]::Combine($d4vRoot, $logName)
        if (-not [System.IO.File]::Exists($logPath)) { throw "Missing D4V log $logName." }
        $logSha = Get-Sha256File $logPath
        if ($logSha -ne [string]$case.d4v_log_sha256) { throw "D4V log hash mismatch for $logName." }
        $logInfo = Get-Item -LiteralPath $logPath
        $d4vEntry = [ordered]@{ file = $logName; length = [long]$logInfo.Length; sha256 = $logSha }
    }
    elseif ($null -ne $case.d4v_log -or $null -ne $case.d4v_log_sha256) {
        throw 'Non-retirement seeded cases must not carry D4V evidence.'
    }
    $caseEntries += [ordered]@{
        case_name = [string]$case.case_name
        count = [int]$case.count
        database = [string]$case.database
        repetitions = @(1,2,3)
        logical_state_sha256 = $logicalSha
        d4v_required_log = $d4vEntry
    }
}

$paths = @(Get-ChildItem -LiteralPath $dataRoot -File -Recurse | ForEach-Object { $_.FullName })
[Array]::Sort($paths, [System.StringComparer]::Ordinal)
if ($paths.Count -eq 0) { throw 'Seeded MongoDB data directory is empty.' }
$fileEntries = @()
$rootRecords = New-Object System.Collections.Generic.List[string]
$totalBytes = 0L
foreach ($path in $paths) {
    $relative = Get-RelativePath $dataRoot $path
    if ($relative.Contains("`t") -or $relative.Contains("`n") -or $relative.Contains("`r")) { throw 'Invalid manifest path.' }
    $info = Get-Item -LiteralPath $path
    $sha256 = Get-Sha256File $path
    $length = [long]$info.Length
    $totalBytes += $length
    $rootRecords.Add("$relative`t$length`t$sha256")
    $fileEntries += [ordered]@{ path = $relative; length = $length; sha256 = $sha256 }
}
$rootBytes = [System.Text.Encoding]::UTF8.GetBytes(($rootRecords -join "`n") + "`n")
$dataRootSha256 = Get-Sha256Bytes $rootBytes

$manifest = [ordered]@{
    contract = 'd4a-mongodb-seeded-data-manifest-v1'
    plan_sha256 = Get-Sha256Bytes $planBytes
    fixture_authority_sha256 = [string]$plan.fixture_authority_sha256
    server_version = [string]$plan.server_version
    storage_engine = [string]$plan.storage_engine
    replica_set_name = [string]$plan.replica_set_name
    bind_ip = [string]$plan.bind_ip
    port = [int]$plan.port
    service_state = 'Stopped'
    restore_rule = [string]$plan.local_restart_restore_rule
    cases = $caseEntries
    data_directory = [ordered]@{
        file_count = $fileEntries.Count
        total_bytes = $totalBytes
        root_preimage = 'UTF8(relative-path<TAB>length<TAB>lowercase-sha256<LF>) in ordinal full-path order'
        root_sha256 = $dataRootSha256
        files = $fileEntries
    }
}

$json = ($manifest | ConvertTo-Json -Depth 10).Replace("`r`n", "`n") + "`n"
$outputDirectory = [System.IO.Path]::GetDirectoryName($outputFullPath)
if (-not [string]::IsNullOrWhiteSpace($outputDirectory)) { [System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null }
[System.IO.File]::WriteAllText($outputFullPath, $json, [System.Text.UTF8Encoding]::new($false))
$outputInfo = Get-Item -LiteralPath $outputFullPath
[ordered]@{
    contract = 'd4a-mongodb-seeded-data-manifest-generation-v1'
    manifest_sha256 = Get-Sha256File $outputFullPath
    manifest_length = [long]$outputInfo.Length
    data_directory_root_sha256 = $dataRootSha256
    data_directory_file_count = $fileEntries.Count
    data_directory_total_bytes = $totalBytes
} | ConvertTo-Json -Compress
