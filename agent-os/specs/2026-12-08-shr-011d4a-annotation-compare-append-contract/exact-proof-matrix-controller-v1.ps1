[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('preflight','warm-litedb','warm-mongodb','restart-litedb','restart-mongodb')]
    [string] $Phase,
    [Parameter(Mandatory)]
    [ValidatePattern('(?-i)\Ad4a-[a-z0-9]{8,48}\z')]
    [string] $RunId
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$Spec = Join-Path $Root 'agent-os\specs\2026-12-08-shr-011d4a-annotation-compare-append-contract'
$Harness = Join-Path $Spec 'bin\Release\net9.0\exact-proof-harness-v1.dll'
$Runner = Join-Path $Spec 'exact-proof-cache-runner-v1.ps1'
$Config = Join-Path $Spec 'exact-proof-cache-config-v1.json'
$Manifest = Join-Path $Spec 'mongodb-seeded-data-manifest-v1.json'
$RestoreScript = Join-Path $Spec 'restore-mongodb-seeded-data-v1.ps1'
$Attestor = 'C:\ProgramData\Bruker\D4AProof\normative-artifacts\attestor\attest-mongodb-local-topology-v1.exe'
$SeedRoot = 'C:\ProgramData\Bruker\D4AProof\seed-authority-c511-v1'
$SeedData = Join-Path $SeedRoot 'mongo-data'
$LiveData = 'C:\Program Files\MongoDB\Server\9.0\data'
$MongoBinary = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.exe'
$MongoConfig = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.cfg'
$EvidenceBase = [System.IO.Path]::GetFullPath('C:\ProgramData\Bruker\D4AProof\normative-runs')
$BackupBase = [System.IO.Path]::GetFullPath('C:\ProgramData\Bruker\D4AProof\backups')
$PhaseSequence = @('preflight','warm-litedb','warm-mongodb','restart-litedb','restart-mongodb')

function Assert-NoReparseTraversal([string] $RootPath, [string] $CandidatePath) {
    $rootFull = [System.IO.Path]::GetFullPath($RootPath).TrimEnd([System.IO.Path]::DirectorySeparatorChar,[System.IO.Path]::AltDirectorySeparatorChar)
    $candidateFull = [System.IO.Path]::GetFullPath($CandidatePath)
    if (Test-Path -LiteralPath $rootFull) {
        $rootItem = Get-Item -LiteralPath $rootFull -Force
        if (($rootItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw "Reparse-point roots are forbidden for normative proof paths: $rootFull"
        }
    }
    $relative = $candidateFull.Substring($rootFull.Length).TrimStart([System.IO.Path]::DirectorySeparatorChar,[System.IO.Path]::AltDirectorySeparatorChar)
    $current = $rootFull
    $segments = @($relative -split '[\\/]' | Where-Object { $_.Length -gt 0 -and $_ -ne '.' })
    foreach ($segment in $segments) {
        $current = Join-Path $current $segment
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Reparse points are forbidden in normative proof paths: $current"
            }
        }
    }
}

function Assert-StrictChildPath([string] $RootPath, [string] $CandidatePath) {
    $rootFull = [System.IO.Path]::GetFullPath($RootPath).TrimEnd([System.IO.Path]::DirectorySeparatorChar,[System.IO.Path]::AltDirectorySeparatorChar)
    $candidateFull = [System.IO.Path]::GetFullPath($CandidatePath)
    $prefix = $rootFull + [System.IO.Path]::DirectorySeparatorChar
    if (-not $candidateFull.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Normative proof path is not a strict child of its fixed root: $candidateFull"
    }
    Assert-NoReparseTraversal $rootFull $candidateFull
    return $candidateFull
}

function Get-StrictChildPath([string] $RootPath, [string] $ChildPath) {
    if ([System.IO.Path]::IsPathRooted($ChildPath)) { throw "Rooted child path is forbidden: $ChildPath" }
    return Assert-StrictChildPath $RootPath (Join-Path $RootPath $ChildPath)
}

function Get-StrictChildTreeInventory([string] $RootPath, [string] $CandidatePath) {
    $safePath = Assert-StrictChildPath $RootPath $CandidatePath
    if (-not (Test-Path -LiteralPath $safePath)) { return @() }

    $rootItem = Get-Item -LiteralPath $safePath -Force
    if (($rootItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
        ($rootItem.Attributes -band [System.IO.FileAttributes]::Directory) -eq 0) {
        throw "Backup cleanup root must be a non-reparse directory: $safePath"
    }

    $pending = [System.Collections.Generic.Stack[string]]::new()
    $inventory = [System.Collections.Generic.List[object]]::new()
    $pending.Push($safePath)
    while ($pending.Count -gt 0) {
        $currentPath = Assert-StrictChildPath $RootPath $pending.Pop()
        $currentItem = Get-Item -LiteralPath $currentPath -Force
        if (($currentItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
            ($currentItem.Attributes -band [System.IO.FileAttributes]::Directory) -eq 0) {
            throw "Backup cleanup traversal encountered an invalid directory: $currentPath"
        }

        foreach ($entry in @($currentItem.EnumerateFileSystemInfos())) {
            $entryPath = Assert-StrictChildPath $RootPath $entry.FullName
            $entryItem = Get-Item -LiteralPath $entryPath -Force
            if (($entryItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Refusing backup cleanup with reparse-point descendant: $entryPath"
            }
            $isDirectory = ($entryItem.Attributes -band [System.IO.FileAttributes]::Directory) -ne 0
            $inventory.Add([pscustomobject]@{ Path=$entryPath; IsDirectory=$isDirectory })
            if ($isDirectory) { $pending.Push($entryPath) }
        }
    }
    return @($inventory)
}

function Remove-StrictChildTree([string] $RootPath, [string] $CandidatePath) {
    $safePath = Assert-StrictChildPath $RootPath $CandidatePath
    if (-not (Test-Path -LiteralPath $safePath)) { return }

    $inventory = @(Get-StrictChildTreeInventory $RootPath $safePath)
    foreach ($entry in @($inventory | Where-Object { -not $_.IsDirectory })) {
        $entryPath = Assert-StrictChildPath $RootPath ([string]$entry.Path)
        if (-not (Test-Path -LiteralPath $entryPath)) { continue }
        $entryItem = Get-Item -LiteralPath $entryPath -Force
        if (($entryItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
            ($entryItem.Attributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
            throw "Backup cleanup entry changed after inventory: $entryPath"
        }
        Remove-Item -LiteralPath $entryPath -Force
    }
    foreach ($entry in @($inventory | Where-Object { $_.IsDirectory } | Sort-Object { ([string]$_.Path).Length } -Descending)) {
        $entryPath = Assert-StrictChildPath $RootPath ([string]$entry.Path)
        if (-not (Test-Path -LiteralPath $entryPath)) { continue }
        $entryItem = Get-Item -LiteralPath $entryPath -Force
        if (($entryItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
            ($entryItem.Attributes -band [System.IO.FileAttributes]::Directory) -eq 0 -or
            @($entryItem.EnumerateFileSystemInfos()).Count -ne 0) {
            throw "Backup cleanup directory changed or is not empty after inventory: $entryPath"
        }
        Remove-Item -LiteralPath $entryPath -Force
    }

    $safePath = Assert-StrictChildPath $RootPath $safePath
    $rootItem = Get-Item -LiteralPath $safePath -Force
    if (($rootItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
        ($rootItem.Attributes -band [System.IO.FileAttributes]::Directory) -eq 0 -or
        @($rootItem.EnumerateFileSystemInfos()).Count -ne 0) {
        throw "Backup cleanup root changed or is not empty after inventory: $safePath"
    }
    Remove-Item -LiteralPath $safePath -Force
}

[System.IO.Directory]::CreateDirectory($EvidenceBase) | Out-Null
[System.IO.Directory]::CreateDirectory($BackupBase) | Out-Null
$EvidenceRoot = Get-StrictChildPath $EvidenceBase $RunId
$BackupRoot = Get-StrictChildPath $BackupBase ("normative-" + $RunId)
$PhaseRoot = Get-StrictChildPath $EvidenceRoot $Phase
$RawRoot = Get-StrictChildPath $PhaseRoot 'raw'
$ProofRoot = Get-StrictChildPath $PhaseRoot 'proofs'
$StateRoot = Get-StrictChildPath $PhaseRoot 'state'
$RunManifestPath = Get-StrictChildPath $EvidenceRoot 'run.json'
$RunLockPath = Get-StrictChildPath $EvidenceRoot 'run.lock'
$AggregatePath = Get-StrictChildPath $EvidenceRoot 'aggregate.json'
$PhaseRecordPath = Get-StrictChildPath $PhaseRoot 'phase.json'
$cases = @(
    [pscustomobject]@{ Name='append'; Count=510 },
    [pscustomobject]@{ Name='limit'; Count=511 },
    [pscustomobject]@{ Name='corrupt'; Count=512 },
    [pscustomobject]@{ Name='retire'; Count=0 },
    [pscustomobject]@{ Name='retire'; Count=1 },
    [pscustomobject]@{ Name='retire'; Count=2 },
    [pscustomobject]@{ Name='retire'; Count=510 },
    [pscustomobject]@{ Name='retire'; Count=511 }
)

$manifestObject = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
$configObject = Get-Content -LiteralPath $Config -Raw | ConvertFrom-Json
$manifestInfo = Get-Item -LiteralPath $Manifest
$manifestSha = (Get-FileHash -LiteralPath $Manifest -Algorithm SHA256).Hash.ToLowerInvariant()
$configSha = (Get-FileHash -LiteralPath $Config -Algorithm SHA256).Hash.ToLowerInvariant()
$controllerSha = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()
$harnessSha = (Get-FileHash -LiteralPath $Harness -Algorithm SHA256).Hash.ToLowerInvariant()
$runnerSha = (Get-FileHash -LiteralPath $Runner -Algorithm SHA256).Hash.ToLowerInvariant()
$restoreSha = (Get-FileHash -LiteralPath $RestoreScript -Algorithm SHA256).Hash.ToLowerInvariant()
$attestorSha = (Get-FileHash -LiteralPath $Attestor -Algorithm SHA256).Hash.ToLowerInvariant()
$utf8 = [System.Text.UTF8Encoding]::new($false)

if ([string]$configObject.matrix_controller_sha256 -ne $controllerSha) {
    throw 'Matrix controller hash does not match reviewed configuration.'
}
if ([string]$configObject.matrix_run_id_pattern -ne '(?-i)\Ad4a-[a-z0-9]{8,48}\z' -or
    [int]$configObject.matrix_preflight_check_count -ne 4 -or [int]$configObject.matrix_measured_call_count -ne 96 -or
    [System.IO.Path]::GetFullPath([string]$configObject.matrix_evidence_root) -ne $EvidenceBase -or
    [System.IO.Path]::GetFullPath([string]$configObject.matrix_backup_root) -ne $BackupBase) {
    throw 'Matrix run identity, count, or fixed-root configuration mismatch.'
}
if (-not [System.Text.RegularExpressions.Regex]::IsMatch(
        $RunId,
        '(?-i)\Ad4a-[a-z0-9]{8,48}\z',
        [System.Text.RegularExpressions.RegexOptions]::CultureInvariant)) {
    throw 'RunId does not match the reviewed case-sensitive opaque identifier pattern.'
}
$configuredPhaseSequence = @($configObject.matrix_phase_sequence | ForEach-Object { [string]$_ })
if ($configuredPhaseSequence.Count -ne $PhaseSequence.Count -or (Compare-Object $configuredPhaseSequence $PhaseSequence -SyncWindow 0)) {
    throw 'Matrix phase sequence configuration mismatch.'
}

$authorityCommit = [string](& git -C $Root rev-parse HEAD)
if ($LASTEXITCODE -ne 0 -or $authorityCommit -notmatch '^[0-9a-f]{40}$') { throw 'Cannot resolve exact proof authority commit.' }

function Get-FileSha256([string] $Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Copy-ReviewedFileNew(
    [string] $SourcePath,
    [string] $DestinationPath,
    [string] $ExpectedSha256,
    [long] $ExpectedLength) {
    $source = Get-Item -LiteralPath $SourcePath -Force
    if (($source.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
        [long]$source.Length -ne $ExpectedLength -or
        (Get-FileSha256 $SourcePath) -ne $ExpectedSha256) {
        throw 'Reviewed source file does not match its immutable authority.'
    }
    $input = [System.IO.FileStream]::new($SourcePath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
    try {
        $output = [System.IO.FileStream]::new($DestinationPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
        try {
            $input.CopyTo($output)
            $output.Flush($true)
        }
        finally {
            $output.Dispose()
        }
    }
    finally {
        $input.Dispose()
    }
    $copy = Get-Item -LiteralPath $DestinationPath -Force
    if ([long]$copy.Length -ne $ExpectedLength -or (Get-FileSha256 $DestinationPath) -ne $ExpectedSha256) {
        throw 'Per-call file copy does not match its immutable source authority.'
    }
}

function Write-BytesNew([string] $Path, [byte[]] $Bytes) {
    $stream = [System.IO.FileStream]::new($Path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $stream.Write($Bytes, 0, $Bytes.Length)
        $stream.Flush($true)
    }
    finally {
        $stream.Dispose()
    }
}

function Write-JsonNew([string] $Path, [object] $Value) {
    $bytes = $utf8.GetBytes(($Value | ConvertTo-Json -Depth 20 -Compress) + "`n")
    Write-BytesNew $Path $bytes
}

function Write-JsonAtomic([string] $Path, [object] $Value) {
    $directory = [System.IO.Path]::GetDirectoryName($Path)
    $temporary = Get-StrictChildPath $directory ('.atomic-' + [Guid]::NewGuid().ToString('N') + '.json')
    $backup = Get-StrictChildPath $directory ('.replaced-' + [Guid]::NewGuid().ToString('N') + '.json')
    $bytes = $utf8.GetBytes(($Value | ConvertTo-Json -Depth 20 -Compress) + "`n")
    try {
        Write-BytesNew $temporary $bytes
        [System.IO.File]::Replace($temporary, $Path, $backup, $true)
        Remove-Item -LiteralPath $backup -Force
    }
    finally {
        if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
        if (Test-Path -LiteralPath $backup) { Remove-Item -LiteralPath $backup -Force }
    }
}

function Write-LinesNew([string] $Path, [object[]] $Lines) {
    $text = (@($Lines | ForEach-Object { [string]$_ }) -join [Environment]::NewLine) + [Environment]::NewLine
    Write-BytesNew $Path ($utf8.GetBytes($text))
}

function Get-RelativeEvidencePath([string] $Path) {
    $safe = Assert-StrictChildPath $EvidenceRoot $Path
    $rootFull = [System.IO.Path]::GetFullPath($EvidenceRoot).TrimEnd([System.IO.Path]::DirectorySeparatorChar,[System.IO.Path]::AltDirectorySeparatorChar)
    return ($safe.Substring($rootFull.Length).TrimStart([System.IO.Path]::DirectorySeparatorChar,[System.IO.Path]::AltDirectorySeparatorChar) -replace '\\','/')
}

function Resolve-EvidenceRelativePath([string] $RelativePath) {
    return Get-StrictChildPath $EvidenceRoot ($RelativePath -replace '/','\')
}

function ConvertTo-OrderedDictionary([object] $Value) {
    if ($null -eq $Value) { return $null }
    if ($Value -is [string] -or $Value -is [System.ValueType]) { return $Value }
    if ($Value -is [System.Collections.IDictionary]) {
        $result = [ordered]@{}
        foreach ($key in $Value.Keys) { $result[[string]$key] = ConvertTo-OrderedDictionary $Value[$key] }
        return $result
    }
    if ($Value -is [pscustomobject]) {
        $result = [ordered]@{}
        foreach ($property in $Value.PSObject.Properties) { $result[$property.Name] = ConvertTo-OrderedDictionary $property.Value }
        return $result
    }
    if ($Value -is [System.Collections.IEnumerable] -and $Value -isnot [string]) {
        return @($Value | ForEach-Object { ConvertTo-OrderedDictionary $_ })
    }
    return $Value
}

function Read-JsonHashtable([string] $Path) {
    return ConvertTo-OrderedDictionary (Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json)
}

function Save-PhaseRecord {
    Write-JsonAtomic $PhaseRecordPath $script:phaseRecord
}

function Save-RunRecord {
    Write-JsonAtomic $RunManifestPath $script:runRecord
}

function Invoke-DotNetCaptured([string] $Label, [string[]] $Arguments) {
    $path = Get-StrictChildPath $RawRoot ($Label + '.log')
    if (Test-Path -LiteralPath $path) { throw "Raw evidence already exists: $Label" }
    $created = $false
    try {
        $output = @(& dotnet @Arguments 2>&1)
        Write-LinesNew $path $output
        $created = $true
        if ($LASTEXITCODE -ne 0) { throw "$Label exited $LASTEXITCODE" }
        return $output
    }
    catch {
        if ($created) { [System.IO.File]::AppendAllText($path, "`nCONTROLLER_EXCEPTION=$($_.Exception.Message)`n", $utf8) }
        throw
    }
}

function Invoke-RunnerCaptured([string] $Label, [hashtable] $Arguments) {
    $path = Get-StrictChildPath $RawRoot ($Label + '.log')
    if (Test-Path -LiteralPath $path) { throw "Raw evidence already exists: $Label" }
    $created = $false
    try {
        $output = @(& $Runner @Arguments 2>&1)
        Write-LinesNew $path $output
        $created = $true
        if ($LASTEXITCODE -ne 0) { throw "$Label exited $LASTEXITCODE" }
        $last = [string]($output | Select-Object -Last 1)
        $record = $last | ConvertFrom-Json
        return [pscustomobject]@{ Output=$output; Record=$record; RawPath=$path }
    }
    catch {
        if ($created) { [System.IO.File]::AppendAllText($path, "`nCONTROLLER_EXCEPTION=$($_.Exception.Message)`n", $utf8) }
        throw
    }
}

function Get-ManifestCase([string] $Name, [int] $Count) {
    $matches = @($manifestObject.cases | Where-Object { [string]$_.case_name -eq $Name -and [int]$_.count -eq $Count })
    if ($matches.Count -ne 1) { throw "Manifest case lookup failed for $Name-$Count" }
    return $matches[0]
}

function Assert-RunAuthority([System.Collections.IDictionary] $Record) {
    if ([string]$Record.schema -ne 'd4a-exact-proof-run-v1' -or [string]$Record.run_id -ne $RunId -or
        [string]$Record.authority_commit -ne $authorityCommit -or [string]$Record.controller_sha256 -ne $controllerSha -or
        [string]$Record.config_sha256 -ne $configSha -or [string]$Record.harness_sha256 -ne $harnessSha -or
        [string]$Record.runner_sha256 -ne $runnerSha -or [string]$Record.seed_manifest_sha256 -ne $manifestSha -or
        [string]$Record.restore_script_sha256 -ne $restoreSha -or [string]$Record.topology_attestor_sha256 -ne $attestorSha) {
        throw 'Run manifest authority does not match the current immutable proof authority.'
    }
    $recordSequence = @($Record.phase_sequence)
    if ($recordSequence.Count -ne $PhaseSequence.Count -or (Compare-Object $recordSequence $PhaseSequence -SyncWindow 0)) {
        throw 'Run manifest phase sequence does not match the reviewed sequence.'
    }
}

function Add-PreflightCheck([System.Collections.IDictionary] $Check) {
    $script:phaseRecord['checks'] = @($script:phaseRecord['checks']) + @($Check)
    $script:phaseRecord['completed_calls'] = @($script:phaseRecord['checks']).Count
    Save-PhaseRecord
}

function Add-MeasuredCall([System.Collections.IDictionary] $Call) {
    $script:phaseRecord['calls'] = @($script:phaseRecord['calls']) + @($Call)
    $script:phaseRecord['completed_calls'] = @($script:phaseRecord['calls']).Count
    Save-PhaseRecord
}

function New-FinalAggregate {
    $actualPhaseDirectories = @(Get-ChildItem -LiteralPath $EvidenceRoot -Directory | ForEach-Object { $_.Name } | Sort-Object)
    $expectedPhaseDirectories = @($PhaseSequence | Sort-Object)
    if ($actualPhaseDirectories.Count -ne $expectedPhaseDirectories.Count -or
        (Compare-Object $actualPhaseDirectories $expectedPhaseDirectories -SyncWindow 0)) {
        throw 'Final aggregation found missing or unexpected phase directories.'
    }

    $expectedPreflightChecks = @(
        'calibrate-job-high-water',
        'calibrate-managed-reuse',
        'probe-d3-index-drift-litedb',
        'probe-d3-index-drift-mongodb'
    )
    $phaseSummaries = @()
    $preflightChecks = @()
    $allCalls = @()
    $callKeys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $rawEvidencePaths = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $proofEvidencePaths = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $d4vWorkingCopyPaths = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $d4vEvidenceCount = 0
    $d4vFieldNames = @(
        'd4v_seed_source_file',
        'd4v_seed_source_sha256',
        'd4v_working_copy_path',
        'd4v_working_copy_initial_sha256',
        'd4v_working_copy_final_sha256'
    )

    foreach ($phaseName in $PhaseSequence) {
        $phaseDirectory = Get-StrictChildPath $EvidenceRoot $phaseName
        $recordPath = Get-StrictChildPath $phaseDirectory 'phase.json'
        if (-not (Test-Path -LiteralPath $recordPath -PathType Leaf)) { throw "Missing phase record: $phaseName" }
        $record = Read-JsonHashtable $recordPath
        if ([string]$record.schema -ne 'd4a-exact-proof-phase-v1' -or [string]$record.run_id -ne $RunId -or
            [string]$record.phase -ne $phaseName -or [string]$record.authority_commit -ne $authorityCommit -or
            [string]$record.controller_sha256 -ne $controllerSha -or [string]$record.config_sha256 -ne $configSha -or
            [string]$record.status -ne 'passed') {
            throw "Phase record authority or status mismatch: $phaseName"
        }
        $phaseSummaries += [ordered]@{
            phase = $phaseName
            record_path = Get-RelativeEvidencePath $recordPath
            record_sha256 = Get-FileSha256 $recordPath
            completed_calls = [int]$record.completed_calls
        }

        if ($phaseName -eq 'preflight') {
            $checks = @($record.checks)
            if ($checks.Count -ne 4 -or [int]$record.completed_calls -ne 4) {
                throw 'Final aggregation requires exactly four preflight checks.'
            }
            $actualCheckNames = @($checks | ForEach-Object { [string]$_.name } | Sort-Object)
            $expectedCheckNames = @($expectedPreflightChecks | Sort-Object)
            if ((Compare-Object $actualCheckNames $expectedCheckNames -SyncWindow 0)) {
                throw 'Final aggregation found missing, duplicate, or unexpected preflight checks.'
            }
            foreach ($check in $checks) {
                $rawPath = Resolve-EvidenceRelativePath ([string]$check.raw_path)
                if (-not (Test-Path -LiteralPath $rawPath -PathType Leaf) -or
                    (Get-FileSha256 $rawPath) -ne [string]$check.raw_sha256 -or [string]$check.outcome -ne 'passed') {
                    throw "Preflight evidence hash or outcome mismatch: $($check.name)"
                }
                if ([string]$check.kind -eq 'memory-calibration') {
                    if ([long]$check.delta_bytes -lt 60L * 1024L * 1024L) {
                        throw "Preflight memory calibration fell below the reviewed detection floor: $($check.name)"
                    }
                }
                elseif ([string]$check.kind -eq 'd3-index-drift') {
                    if ([string]$check.category -ne 'Corruption' -or
                        [string]$check.diagnostic -ne 'd3-index-identity-mismatch-v1' -or
                        [int]$check.writes -ne 0 -or [int]$check.deletes -ne 0) {
                        throw "Preflight D3 drift outcome mismatch: $($check.name)"
                    }
                }
                else { throw "Unexpected preflight check kind: $($check.kind)" }
                $preflightChecks += $check
            }
            continue
        }

        $calls = @($record.calls)
        if ($calls.Count -ne 24 -or [int]$record.completed_calls -ne 24) {
            throw "Measured phase does not contain exactly 24 calls: $phaseName"
        }
        $expectedProvider = if ($phaseName.EndsWith('litedb')) { 'litedb' } else { 'mongodb' }
        $expectedPosture = if ($phaseName.StartsWith('warm-')) { 'warm' } else { 'local-restart-verified' }
        $expectedOrdinal = 0
        foreach ($expectedCase in $cases) {
            foreach ($expectedRepetition in 1..3) {
                $expectedOrdinal++
                $expectedKey = '{0}|{1}|{2}|{3}' -f $phaseName,$expectedCase.Name,$expectedCase.Count,$expectedRepetition
                $matches = @($calls | Where-Object { [string]$_.call_key -eq $expectedKey })
                if ($matches.Count -ne 1) { throw "Missing or duplicate measured call: $expectedKey" }
                $call = $matches[0]
                if ([int]$call.ordinal -ne $expectedOrdinal -or [string]$call.phase -ne $phaseName -or
                    [string]$call.case_name -ne [string]$expectedCase.Name -or [int]$call.count -ne [int]$expectedCase.Count -or
                    [int]$call.repetition -ne $expectedRepetition -or [string]$call.provider -ne $expectedProvider -or
                    [string]$call.cache_posture -ne $expectedPosture) {
                    throw "Measured call coordinate mismatch: $expectedKey"
                }
                if (-not $callKeys.Add($expectedKey)) { throw "Duplicate measured call key: $expectedKey" }
                $rawRelativePath = [string]$call.raw_path
                $proofRelativePath = [string]$call.proof_path
                if (-not $rawEvidencePaths.Add($rawRelativePath) -or -not $proofEvidencePaths.Add($proofRelativePath)) {
                    throw "Measured call reuses raw or proof evidence from another coordinate: $expectedKey"
                }
                $rawPath = Resolve-EvidenceRelativePath $rawRelativePath
                $proofPath = Resolve-EvidenceRelativePath $proofRelativePath
                if (-not (Test-Path -LiteralPath $rawPath -PathType Leaf) -or
                    -not (Test-Path -LiteralPath $proofPath -PathType Leaf) -or
                    (Get-FileSha256 $rawPath) -ne [string]$call.raw_sha256 -or
                    (Get-FileSha256 $proofPath) -ne [string]$call.proof_sha256) {
                    throw "Measured call evidence hash mismatch: $expectedKey"
                }
                $isRestartMongoRetirement = $phaseName -eq 'restart-mongodb' -and $expectedCase.Name -eq 'retire'
                $presentD4vFields = @($d4vFieldNames | Where-Object { $call.Contains($_) })
                if ($isRestartMongoRetirement) {
                    if ($presentD4vFields.Count -ne $d4vFieldNames.Count) {
                        throw "Restart-Mongo retirement D4V evidence is incomplete: $expectedKey"
                    }
                    $manifestCase = Get-ManifestCase $expectedCase.Name $expectedCase.Count
                    $expectedSeedFile = [string]$manifestCase.d4v_required_log.file
                    $expectedSeedSha256 = ([string]$manifestCase.d4v_required_log.sha256).ToLowerInvariant()
                    $expectedSeedLength = [long]$manifestCase.d4v_required_log.length
                    if ([string]$call.d4v_seed_source_file -ne $expectedSeedFile -or
                        [string]$call.d4v_seed_source_sha256 -ne $expectedSeedSha256 -or
                        [string]$call.d4v_working_copy_initial_sha256 -ne $expectedSeedSha256) {
                        throw "Restart-Mongo retirement D4V seed identity mismatch: $expectedKey"
                    }
                    $seedDirectory = Get-StrictChildPath $SeedRoot 'd4v'
                    $seedPath = Get-StrictChildPath $seedDirectory $expectedSeedFile
                    $seedItem = Get-Item -LiteralPath $seedPath -Force
                    if (($seedItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
                        [long]$seedItem.Length -ne $expectedSeedLength -or
                        (Get-FileSha256 $seedPath) -ne $expectedSeedSha256) {
                        throw "Restart-Mongo retirement D4V seed source changed before aggregate PASS: $expectedKey"
                    }
                    $workingRelativePath = [string]$call.d4v_working_copy_path
                    $workingPath = Resolve-EvidenceRelativePath $workingRelativePath
                    $stateDirectory = Get-StrictChildPath $phaseDirectory 'state'
                    $expectedSlug = '{0}-{1}-r{2}' -f $expectedCase.Name,$expectedCase.Count,$expectedRepetition
                    $expectedWorkingPath = Get-StrictChildPath $stateDirectory ($expectedSlug + '.d4v.log')
                    if (-not $workingPath.Equals($expectedWorkingPath, [System.StringComparison]::OrdinalIgnoreCase) -or
                        -not $d4vWorkingCopyPaths.Add($workingRelativePath)) {
                        throw "Restart-Mongo retirement D4V working-copy path is unexpected or reused: $expectedKey"
                    }
                    $workingItem = Get-Item -LiteralPath $workingPath -Force
                    $finalSha256 = [string]$call.d4v_working_copy_final_sha256
                    if (($workingItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
                        $finalSha256 -cnotmatch '^[0-9a-f]{64}$' -or
                        (Get-FileSha256 $workingPath) -ne $finalSha256) {
                        throw "Restart-Mongo retirement D4V working-copy final evidence mismatch: $expectedKey"
                    }
                    $d4vEvidenceCount++
                }
                elseif ($presentD4vFields.Count -ne 0) {
                    throw "Unexpected D4V working-copy evidence on non-restart-Mongo-retirement call: $expectedKey"
                }
                $allCalls += $call
            }
        }
    }

    if ($preflightChecks.Count -ne 4 -or $allCalls.Count -ne 96 -or $callKeys.Count -ne 96 -or
        $rawEvidencePaths.Count -ne 96 -or $proofEvidencePaths.Count -ne 96 -or
        $d4vEvidenceCount -ne 15 -or $d4vWorkingCopyPaths.Count -ne 15) {
        throw 'Final aggregate completeness failed: expected four preflight checks, 96 unique measured calls/raw records/proofs, and 15 unique restart-Mongo retirement D4V copies.'
    }

    return [ordered]@{
        schema = 'd4a-exact-proof-aggregate-v1'
        run_id = $RunId
        status = 'passed'
        completed_utc = [DateTime]::UtcNow.ToString('O')
        authority_commit = $authorityCommit
        reviewed_protocol_commit = $authorityCommit
        controller_sha256 = $controllerSha
        config_sha256 = $configSha
        phase_sequence = $PhaseSequence
        phase_records = $phaseSummaries
        preflight_check_count = 4
        calibration_count = 2
        drift_probe_count = 2
        measured_call_count = 96
        unique_measured_call_count = 96
        unique_raw_record_count = 96
        unique_proof_record_count = 96
        restart_mongodb_retirement_d4v_copy_count = 15
        unique_restart_mongodb_retirement_d4v_copy_count = 15
        preflight_checks = $preflightChecks
        calls = $allCalls
    }
}

function Complete-CurrentPhase {
    $script:phaseRecord['status'] = 'passed'
    $script:phaseRecord['completed_utc'] = [DateTime]::UtcNow.ToString('O')
    Save-PhaseRecord

    $completed = @($script:runRecord['completed_phases'])
    if ($completed -contains $Phase) { throw "Run manifest already contains completed phase: $Phase" }
    $script:runRecord['completed_phases'] = $completed + @($Phase)
    if ($Phase -eq 'preflight') {
        if (@($script:phaseRecord['checks']).Count -ne 4) { throw 'Preflight completion requires exactly four checks.' }
        $script:runRecord['preflight_check_count'] = 4
    }
    else {
        if (@($script:phaseRecord['calls']).Count -ne 24) { throw 'Measured phase completion requires exactly 24 calls.' }
        $script:runRecord['measured_call_count'] = [int]$script:runRecord['measured_call_count'] + 24
    }

    $phaseIndex = [Array]::IndexOf($PhaseSequence, $Phase)
    if ($phaseIndex -lt $PhaseSequence.Count - 1) {
        $script:runRecord['next_phase'] = $PhaseSequence[$phaseIndex + 1]
        Save-RunRecord
        return
    }

    if ([int]$script:runRecord['preflight_check_count'] -ne 4 -or
        [int]$script:runRecord['measured_call_count'] -ne 96 -or
        @($script:runRecord['completed_phases']).Count -ne 5) {
        throw 'Run manifest is incomplete before final aggregation.'
    }
    $aggregate = New-FinalAggregate
    Write-JsonNew $AggregatePath $aggregate
    $script:runRecord['aggregate_sha256'] = Get-FileSha256 $AggregatePath
    $script:runRecord['status'] = 'passed'
    $script:runRecord['next_phase'] = $null
    $script:runRecord['completed_utc'] = [DateTime]::UtcNow.ToString('O')
    Save-RunRecord
}

$runLock = $null
try {
if ($Phase -eq 'preflight') {
    if (Test-Path -LiteralPath $EvidenceRoot) { throw 'RunId evidence root already exists; normative runs are create-once.' }
    if (Test-Path -LiteralPath $BackupRoot) { throw 'RunId backup root already exists; normative runs are create-once.' }
    [System.IO.Directory]::CreateDirectory($EvidenceRoot) | Out-Null
    [System.IO.Directory]::CreateDirectory($BackupRoot) | Out-Null
    $runLock = [System.IO.FileStream]::new($RunLockPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
    $runRecord = [ordered]@{
        schema = 'd4a-exact-proof-run-v1'
        run_id = $RunId
        created_utc = [DateTime]::UtcNow.ToString('O')
        authority_commit = $authorityCommit
        reviewed_protocol_commit = $authorityCommit
        controller_sha256 = $controllerSha
        config_sha256 = $configSha
        harness_sha256 = $harnessSha
        runner_sha256 = $runnerSha
        seed_manifest_sha256 = $manifestSha
        restore_script_sha256 = $restoreSha
        topology_attestor_sha256 = $attestorSha
        phase_sequence = $PhaseSequence
        completed_phases = @()
        next_phase = 'preflight'
        preflight_check_count = 0
        measured_call_count = 0
        status = 'running'
        aggregate_sha256 = $null
    }
    Write-JsonNew $RunManifestPath $runRecord
}
else {
    if (-not (Test-Path -LiteralPath $EvidenceRoot -PathType Container) -or
        -not (Test-Path -LiteralPath $BackupRoot -PathType Container) -or
        -not (Test-Path -LiteralPath $RunManifestPath -PathType Leaf) -or
        -not (Test-Path -LiteralPath $RunLockPath -PathType Leaf)) {
        throw 'A measured phase requires a previously created same-RunId preflight authority.'
    }
    $runLock = [System.IO.FileStream]::new($RunLockPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
    $runRecord = Read-JsonHashtable $RunManifestPath
}

Assert-RunAuthority $runRecord
if ([string]$runRecord.status -ne 'running' -or [string]$runRecord.next_phase -ne $Phase) {
    throw "Run phase order violation: expected '$($runRecord.next_phase)', received '$Phase'."
}
if (Test-Path -LiteralPath $AggregatePath) { throw 'Aggregate evidence already exists; the run cannot accept another phase.' }
if (Test-Path -LiteralPath $PhaseRoot) { throw "Phase evidence already exists and cannot be reused: $Phase" }
[System.IO.Directory]::CreateDirectory($PhaseRoot) | Out-Null
[System.IO.Directory]::CreateDirectory($RawRoot) | Out-Null
[System.IO.Directory]::CreateDirectory($ProofRoot) | Out-Null
[System.IO.Directory]::CreateDirectory($StateRoot) | Out-Null

$phaseRecord = [ordered]@{
    schema = 'd4a-exact-proof-phase-v1'
    run_id = $RunId
    phase = $Phase
    started_utc = [DateTime]::UtcNow.ToString('O')
    authority_commit = $authorityCommit
    reviewed_protocol_commit = $authorityCommit
    controller_sha256 = $controllerSha
    config_sha256 = $configSha
    completed_calls = 0
    checks = @()
    calls = @()
    status = 'running'
}
Write-JsonNew $PhaseRecordPath $phaseRecord

$callOrdinal = 0
try {
    if ($Phase -eq 'preflight') {
        $calibration = Invoke-DotNetCaptured 'calibrate-job-high-water' @($Harness,'--calibrate')
        $reuse = Invoke-DotNetCaptured 'calibrate-managed-reuse' @($Harness,'--calibrate-reuse')
        $calibrationRecord = ([string]($calibration | Select-Object -Last 1)) | ConvertFrom-Json
        $reuseRecord = ([string]($reuse | Select-Object -Last 1)) | ConvertFrom-Json
        if ([string]$calibrationRecord.calibration -ne 'job-peak-64mib-touch' -or [long]$calibrationRecord.delta_bytes -lt 60L * 1024L * 1024L) {
            throw 'Job high-water calibration did not meet the reviewed detection floor.'
        }
        if ([string]$reuseRecord.calibration -ne 'managed-precommitted-reuse-immediate-release-64mib' -or [long]$reuseRecord.delta_bytes -lt 60L * 1024L * 1024L) {
            throw 'Managed-reuse calibration did not meet the reviewed detection floor.'
        }
        foreach ($calibrationEvidence in @(
            [ordered]@{ Name='calibrate-job-high-water'; Record=$calibrationRecord },
            [ordered]@{ Name='calibrate-managed-reuse'; Record=$reuseRecord })) {
            $rawPath = Get-StrictChildPath $RawRoot ([string]$calibrationEvidence.Name + '.log')
            Add-PreflightCheck ([ordered]@{
                name = [string]$calibrationEvidence.Name
                kind = 'memory-calibration'
                outcome = 'passed'
                calibration = [string]$calibrationEvidence.Record.calibration
                delta_bytes = [long]$calibrationEvidence.Record.delta_bytes
                raw_path = Get-RelativeEvidencePath $rawPath
                raw_sha256 = Get-FileSha256 $rawPath
            })
        }
        $liteProbe = Invoke-DotNetCaptured 'probe-d3-index-drift-litedb' @(
            $Harness,'--mode=combined','--case=append','--count=511','--repetition=1','--verify-d3-index-drift')
        $mongoProbe = Invoke-DotNetCaptured 'probe-d3-index-drift-mongodb' @(
            $Harness,'--mode=combined','--case=append','--count=511','--repetition=1','--verify-d3-index-drift',
            '--mongo=mongodb://127.0.0.1:27017/?replicaSet=d4a-proof-rs0&directConnection=true')
        foreach ($probeEvidence in @(
            [ordered]@{ Name='probe-d3-index-drift-litedb'; Provider='litedb'; Output=$liteProbe },
            [ordered]@{ Name='probe-d3-index-drift-mongodb'; Provider='mongodb'; Output=$mongoProbe })) {
            $probe = ([string]($probeEvidence.Output | Select-Object -Last 1)) | ConvertFrom-Json
            if ([string]$probe.category -ne 'Corruption' -or
                [string]$probe.diagnostic -ne 'd3-index-identity-mismatch-v1' -or
                [int]$probe.terminalization_writes -ne 0 -or [int]$probe.terminalization_deletes -ne 0) {
                throw 'D3 index-drift preflight did not produce the exact reviewed zero-write outcome.'
            }
            $rawPath = Get-StrictChildPath $RawRoot ([string]$probeEvidence.Name + '.log')
            Add-PreflightCheck ([ordered]@{
                name = [string]$probeEvidence.Name
                kind = 'd3-index-drift'
                outcome = 'passed'
                provider = [string]$probeEvidence.Provider
                category = [string]$probe.category
                diagnostic = [string]$probe.diagnostic
                writes = [int]$probe.terminalization_writes
                deletes = [int]$probe.terminalization_deletes
                raw_path = Get-RelativeEvidencePath $rawPath
                raw_sha256 = Get-FileSha256 $rawPath
            })
        }
        Complete-CurrentPhase
        Write-Host 'PREFLIGHT PASS calibrations=2 drift-probes=2'
        return
    }
    foreach ($case in $cases) {
        foreach ($repetition in 1..3) {
            $callOrdinal++
            $slug = '{0}-{1}-r{2}' -f $case.Name,$case.Count,$repetition
            $proof = Get-StrictChildPath $ProofRoot ($slug + '.json')
            $marker = Get-StrictChildPath $StateRoot ($slug + '.handoff')
            $d4v = Get-StrictChildPath $StateRoot ($slug + '.d4v.log')
            $d4vSeedSource = $null
            $d4vSeedFile = $null
            $d4vSeedSha256 = $null
            $d4vSeedLength = 0L
            $common = @{
                CaseName = $case.Name
                Count = [int]$case.Count
                Repetition = $repetition
                ConfigPath = $Config
                OutputProof = $proof
                HarnessDll = $Harness
            }

            if ($Phase -eq 'warm-litedb' -or $Phase -eq 'restart-litedb') {
                $db = Get-StrictChildPath $StateRoot ($slug + '.db')
                $setupArgs = @($Harness,'--mode=setup',"--case=$($case.Name)","--count=$($case.Count)","--repetition=$repetition","--db-path=$db")
                if ($case.Name -eq 'retire') { $setupArgs += "--d4v-log=$d4v" }
                $setupOutput = Invoke-DotNetCaptured ("setup-" + $slug) $setupArgs
                $setup = ([string]($setupOutput | Select-Object -Last 1)) | ConvertFrom-Json
                $common.Provider = 'litedb'
                $common.AttachmentPath = $db
                $common.DbPath = $db
                if ($case.Name -eq 'retire') { $common.D4vLog = $d4v }
                if ($Phase -eq 'warm-litedb') {
                    $common.CachePosture = 'warm'
                }
                else {
                    $item = Get-Item -LiteralPath $db
                    $common.CachePosture = 'local-restart-verified'
                    $common.LogicalStateSha256 = [string]$setup.logical_state_sha256
                    $common.ReviewedAttachmentSha256 = (Get-FileHash -LiteralPath $db -Algorithm SHA256).Hash.ToLowerInvariant()
                    $common.ReviewedAttachmentLength = [long]$item.Length
                    $common.RestartAuthorityId = 'd4a-local-restart-verified-v1'
                    $common.RestartSequence = 20000 + $callOrdinal
                    $common.RestartHandoffMarker = $marker
                }
            }
            elseif ($Phase -eq 'warm-mongodb') {
                $database = ('d4a_norm_{0}_{1}_{2}_{3}' -f $RunId.Replace('-','_'),$case.Name,$case.Count,$repetition).ToLowerInvariant()
                $setupArgs = @($Harness,'--mode=setup',"--case=$($case.Name)","--count=$($case.Count)","--repetition=$repetition","--mongo=mongodb://127.0.0.1:27017/?replicaSet=d4a-proof-rs0&directConnection=true","--database=$database")
                if ($case.Name -eq 'retire') { $setupArgs += "--d4v-log=$d4v" }
                [void](Invoke-DotNetCaptured ("setup-" + $slug) $setupArgs)
                $common.CachePosture = 'warm'
                $common.Provider = 'mongodb'
                $common.AttachmentPath = $Manifest
                $common.Database = $database
                $common.MongoBinaryPath = $MongoBinary
                $common.MongoConfigPath = $MongoConfig
                $common.MongoTopologyAttestorPath = $Attestor
                if ($case.Name -eq 'retire') { $common.D4vLog = $d4v }
            }
            else {
                $manifestCase = Get-ManifestCase $case.Name $case.Count
                $service = Get-Service -Name MongoDB
                if ($service.Status -ne 'Stopped') {
                    Stop-Service -Name MongoDB -Force
                    $service.WaitForStatus([System.ServiceProcess.ServiceControllerStatus]::Stopped, [TimeSpan]::FromSeconds(30))
                }
                $backup = Get-StrictChildPath $BackupRoot $slug
                $restoreProof = Get-StrictChildPath $ProofRoot ($slug + '.restore.json')
                if (Test-Path -LiteralPath $backup) { throw "Backup evidence already exists and cannot be reused: $slug" }
                $common.CachePosture = 'local-restart-verified'
                $common.Provider = 'mongodb'
                $common.AttachmentPath = $Manifest
                $common.LogicalStateSha256 = [string]$manifestCase.logical_state_sha256
                $common.Database = [string]$manifestCase.database
                $common.ReviewedAttachmentSha256 = $manifestSha
                $common.ReviewedAttachmentLength = [long]$manifestInfo.Length
                $common.MongoBinaryPath = $MongoBinary
                $common.MongoConfigPath = $MongoConfig
                $common.MongoRestoreScriptPath = $RestoreScript
                $common.MongoSeedSourceDirectory = $SeedData
                $common.MongoLiveDataDirectory = $LiveData
                $common.MongoBackupDirectory = $backup
                $common.MongoRestoreProof = $restoreProof
                $common.RestartAuthorityId = 'd4a-local-restart-verified-v1'
                $common.RestartSequence = 30000 + $callOrdinal
                $common.RestartHandoffMarker = $marker
                $common.MongoTopologyAttestorPath = $Attestor
                if ($case.Name -eq 'retire') {
                    $d4vSeedFile = [string]$manifestCase.d4v_required_log.file
                    $d4vSeedSha256 = ([string]$manifestCase.d4v_required_log.sha256).ToLowerInvariant()
                    $d4vSeedLength = [long]$manifestCase.d4v_required_log.length
                    $d4vSeedRoot = Get-StrictChildPath $SeedRoot 'd4v'
                    $d4vSeedSource = Get-StrictChildPath $d4vSeedRoot $d4vSeedFile
                    Copy-ReviewedFileNew $d4vSeedSource $d4v $d4vSeedSha256 $d4vSeedLength
                    $common.D4vLog = $d4v
                }
            }

            Write-Host ("START {0} {1}/{2}" -f $Phase,$callOrdinal,($cases.Count * 3))
            $result = Invoke-RunnerCaptured $slug $common
            $expectedProvider = if ($Phase.EndsWith('litedb')) { 'litedb' } else { 'mongodb' }
            $expectedPosture = if ($Phase.StartsWith('warm-')) { 'warm' } else { 'local-restart-verified' }
            if ([string]$result.Record.provider -ne $expectedProvider -or
                [string]$result.Record.case_name -ne [string]$case.Name -or [int]$result.Record.count -ne [int]$case.Count -or
                [int]$result.Record.repetition -ne $repetition -or [string]$result.Record.cache_posture -ne $expectedPosture -or
                -not [bool]$result.Record.normative) {
                throw "Measured result coordinates do not match the requested call for $slug"
            }
            if ($case.Name -eq 'retire') {
                if ([long]$result.Record.covered_memory_bytes -gt [long]$configObject.covered_memory_acceptance_bytes) {
                    throw "Covered memory acceptance failure for $slug"
                }
                if (-not [bool]$result.Record.mirror_job_hard_limit_verified -or
                    [long]$result.Record.mirror_configured_hard_limit_delta_bytes -ne [long]$configObject.mirror_memory_hard_bytes -or
                    [long]$result.Record.mirror_memory_bytes -gt [long]$configObject.mirror_memory_acceptance_bytes -or
                    [int]$result.Record.mirror_queries -ne 0 -or [int]$result.Record.mirror_point_reads -ne 4 -or
                    [int]$result.Record.mirror_writes -ne 1 -or [int]$result.Record.mirror_deletes -ne 0 -or
                    [long]$result.Record.mirror_logical_bytes -gt 16384) {
                    throw "Mirror hard-limit identity, acceptance, or operation evidence mismatch for $slug"
                }
                if ($expectedProvider -eq 'litedb' -and
                    ($null -eq $result.Record.mirror_litedb_file_entry_length -or $null -eq $result.Record.mirror_litedb_file_exit_length)) {
                    throw "LiteDB mirror file-size evidence missing for $slug"
                }
            }
            if ($null -ne $d4vSeedSource) {
                $revalidatedSeedSource = Get-StrictChildPath $d4vSeedRoot $d4vSeedFile
                $sourceAfter = Get-Item -LiteralPath $revalidatedSeedSource -Force
                if (-not $revalidatedSeedSource.Equals($d4vSeedSource, [System.StringComparison]::OrdinalIgnoreCase) -or
                    ($sourceAfter.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or
                    [long]$sourceAfter.Length -ne $d4vSeedLength -or
                    (Get-FileSha256 $revalidatedSeedSource) -ne $d4vSeedSha256) {
                    throw "Immutable seeded D4V Required log changed during $slug"
                }
            }
            if (-not (Test-Path -LiteralPath $proof -PathType Leaf)) { throw "Measured proof file is missing for $slug" }
            $callEvidence = [ordered]@{
                call_key = ('{0}|{1}|{2}|{3}' -f $Phase,$case.Name,$case.Count,$repetition)
                phase = $Phase
                ordinal = $callOrdinal
                case_name = [string]$case.Name
                count = [int]$case.Count
                repetition = $repetition
                provider = $expectedProvider
                cache_posture = $expectedPosture
                raw_path = Get-RelativeEvidencePath $result.RawPath
                raw_sha256 = Get-FileSha256 $result.RawPath
                proof_path = Get-RelativeEvidencePath $proof
                proof_sha256 = Get-FileSha256 $proof
            }
            if ($null -ne $d4vSeedSource) {
                $callEvidence['d4v_seed_source_file'] = $d4vSeedFile
                $callEvidence['d4v_seed_source_sha256'] = $d4vSeedSha256
                $callEvidence['d4v_working_copy_path'] = Get-RelativeEvidencePath $d4v
                $callEvidence['d4v_working_copy_initial_sha256'] = $d4vSeedSha256
                $callEvidence['d4v_working_copy_final_sha256'] = Get-FileSha256 $d4v
            }
            Add-MeasuredCall $callEvidence
            Write-Host ("PASS {0} {1}/{2}" -f $Phase,$callOrdinal,($cases.Count * 3))

            if ($Phase -eq 'restart-mongodb') {
                if ((Get-Service -Name MongoDB).Status -ne 'Running') { throw "MongoDB did not remain running after $slug" }
                if (Test-Path -LiteralPath $backup) {
                    Remove-StrictChildTree $BackupRoot $backup
                }
            }
        }
    }
    Complete-CurrentPhase
    Write-Host "PHASE PASS $Phase calls=$callOrdinal"
}
catch {
    $phaseRecord['status'] = 'failed'
    $phaseRecord['failed_utc'] = [DateTime]::UtcNow.ToString('O')
    $phaseRecord['failure'] = $_.Exception.Message
    Save-PhaseRecord
    $runRecord['status'] = 'failed'
    $runRecord['next_phase'] = $null
    $runRecord['failed_phase'] = $Phase
    $runRecord['failed_utc'] = [DateTime]::UtcNow.ToString('O')
    $runRecord['failure'] = $_.Exception.Message
    Save-RunRecord
    Write-Error $_
    exit 1
}
}
finally {
    if ($null -ne $runLock) { $runLock.Dispose() }
}
