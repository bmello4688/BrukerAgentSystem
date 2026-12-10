[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('preflight','warm-litedb','warm-mongodb','restart-litedb','restart-mongodb')]
    [string] $Phase,
    [Parameter(Mandatory)] [string] $RunId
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
$SeedRoot = 'C:\ProgramData\Bruker\D4AProof\seed-authority-v1'
$SeedData = Join-Path $SeedRoot 'mongo-data'
$LiveData = 'C:\Program Files\MongoDB\Server\9.0\data'
$MongoBinary = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.exe'
$MongoConfig = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.cfg'
$EvidenceRoot = Join-Path 'C:\ProgramData\Bruker\D4AProof\normative-runs' $RunId
$PhaseRoot = Join-Path $EvidenceRoot $Phase
$RawRoot = Join-Path $PhaseRoot 'raw'
$ProofRoot = Join-Path $PhaseRoot 'proofs'
$StateRoot = Join-Path $PhaseRoot 'state'
$BackupRoot = Join-Path 'C:\ProgramData\Bruker\D4AProof\backups' ("normative-" + $RunId)

foreach ($path in @($EvidenceRoot,$PhaseRoot,$RawRoot,$ProofRoot,$StateRoot,$BackupRoot)) {
    [System.IO.Directory]::CreateDirectory($path) | Out-Null
}

$cases = @(
    [pscustomobject]@{ Name='append'; Count=511 },
    [pscustomobject]@{ Name='limit'; Count=512 },
    [pscustomobject]@{ Name='corrupt'; Count=513 },
    [pscustomobject]@{ Name='retire'; Count=0 },
    [pscustomobject]@{ Name='retire'; Count=1 },
    [pscustomobject]@{ Name='retire'; Count=2 },
    [pscustomobject]@{ Name='retire'; Count=511 },
    [pscustomobject]@{ Name='retire'; Count=512 }
)

$manifestObject = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
$configObject = Get-Content -LiteralPath $Config -Raw | ConvertFrom-Json
$manifestInfo = Get-Item -LiteralPath $Manifest
$manifestSha = (Get-FileHash -LiteralPath $Manifest -Algorithm SHA256).Hash.ToLowerInvariant()
$controllerSha = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()
$utf8 = [System.Text.UTF8Encoding]::new($false)

if ([string]$configObject.matrix_controller_sha256 -ne $controllerSha) {
    throw 'Matrix controller hash does not match reviewed configuration.'
}

function Write-Lines([string] $Path, [object[]] $Lines) {
    [System.IO.File]::WriteAllLines($Path, @($Lines | ForEach-Object { [string]$_ }), $utf8)
}

function Invoke-DotNetCaptured([string] $Label, [string[]] $Arguments) {
    $path = Join-Path $RawRoot ($Label + '.log')
    try {
        $output = @(& dotnet @Arguments 2>&1)
        Write-Lines $path $output
        if ($LASTEXITCODE -ne 0) { throw "$Label exited $LASTEXITCODE" }
        return $output
    }
    catch {
        [System.IO.File]::AppendAllText($path, "`nCONTROLLER_EXCEPTION=$($_.Exception.Message)`n", $utf8)
        throw
    }
}

function Invoke-RunnerCaptured([string] $Label, [hashtable] $Arguments) {
    $path = Join-Path $RawRoot ($Label + '.log')
    try {
        $output = @(& $Runner @Arguments 2>&1)
        Write-Lines $path $output
        if ($LASTEXITCODE -ne 0) { throw "$Label exited $LASTEXITCODE" }
        $last = [string]($output | Select-Object -Last 1)
        $record = $last | ConvertFrom-Json
        return [pscustomobject]@{ Output=$output; Record=$record; RawPath=$path }
    }
    catch {
        [System.IO.File]::AppendAllText($path, "`nCONTROLLER_EXCEPTION=$($_.Exception.Message)`n", $utf8)
        throw
    }
}

function Get-ManifestCase([string] $Name, [int] $Count) {
    $matches = @($manifestObject.cases | Where-Object { [string]$_.case_name -eq $Name -and [int]$_.count -eq $Count })
    if ($matches.Count -ne 1) { throw "Manifest case lookup failed for $Name-$Count" }
    return $matches[0]
}

$authorityCommit = [string](& git -C $Root rev-parse HEAD)
if ($LASTEXITCODE -ne 0 -or $authorityCommit -notmatch '^[0-9a-f]{40}$') { throw 'Cannot resolve exact proof authority commit.' }
$phaseRecord = [ordered]@{
    run_id = $RunId
    phase = $Phase
    started_utc = [DateTime]::UtcNow.ToString('O')
    authority_commit = $authorityCommit
    reviewed_protocol_commit = $authorityCommit
    controller_sha256 = $controllerSha
    completed_calls = 0
    status = 'running'
}
[System.IO.File]::WriteAllText((Join-Path $PhaseRoot 'phase.json'), (($phaseRecord | ConvertTo-Json -Depth 8) + "`n"), $utf8)

$callOrdinal = 0
try {
    if ($Phase -eq 'preflight') {
        $calibration = Invoke-DotNetCaptured 'calibrate-job-high-water' @($Harness,'--calibrate')
        $reuse = Invoke-DotNetCaptured 'calibrate-managed-reuse' @($Harness,'--calibrate-reuse')
        $liteProbe = Invoke-DotNetCaptured 'probe-d3-index-drift-litedb' @(
            $Harness,'--mode=combined','--case=append','--count=511','--repetition=1','--verify-d3-index-drift')
        $mongoProbe = Invoke-DotNetCaptured 'probe-d3-index-drift-mongodb' @(
            $Harness,'--mode=combined','--case=append','--count=511','--repetition=1','--verify-d3-index-drift',
            '--mongo=mongodb://127.0.0.1:27017/?replicaSet=d4a-proof-rs0&directConnection=true')
        foreach ($probeOutput in @($liteProbe,$mongoProbe)) {
            $probe = ([string]($probeOutput | Select-Object -Last 1)) | ConvertFrom-Json
            if ([string]$probe.category -ne 'Corruption' -or
                [string]$probe.diagnostic -ne 'd3-index-identity-mismatch-v1' -or
                [int]$probe.terminalization_writes -ne 0 -or [int]$probe.terminalization_deletes -ne 0) {
                throw 'D3 index-drift preflight did not produce the exact reviewed zero-write outcome.'
            }
        }
        $phaseRecord['completed_calls'] = 4
        $phaseRecord['status'] = 'passed'
        $phaseRecord['completed_utc'] = [DateTime]::UtcNow.ToString('O')
        [System.IO.File]::WriteAllText((Join-Path $PhaseRoot 'phase.json'), (($phaseRecord | ConvertTo-Json -Depth 8) + "`n"), $utf8)
        Write-Host 'PREFLIGHT PASS calibrations=2 drift-probes=2'
        return
    }
    foreach ($case in $cases) {
        foreach ($repetition in 1..3) {
            $callOrdinal++
            $slug = '{0}-{1}-r{2}' -f $case.Name,$case.Count,$repetition
            $proof = Join-Path $ProofRoot ($slug + '.json')
            $marker = Join-Path $StateRoot ($slug + '.handoff')
            $d4v = Join-Path $StateRoot ($slug + '.d4v.log')
            $common = @{
                CaseName = $case.Name
                Count = [int]$case.Count
                Repetition = $repetition
                ConfigPath = $Config
                OutputProof = $proof
                HarnessDll = $Harness
            }

            if ($Phase -eq 'warm-litedb' -or $Phase -eq 'restart-litedb') {
                $db = Join-Path $StateRoot ($slug + '.db')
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
                $backup = Join-Path $BackupRoot $slug
                $restoreProof = Join-Path $ProofRoot ($slug + '.restore.json')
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
                    $common.D4vLog = Join-Path (Join-Path $SeedRoot 'd4v') ([string]$manifestCase.d4v_required_log.file)
                }
            }

            Write-Host ("START {0} {1}/{2}" -f $Phase,$callOrdinal,($cases.Count * 3))
            $result = Invoke-RunnerCaptured $slug $common
            $expectedProvider = if ($Phase.EndsWith('litedb')) { 'litedb' } else { 'mongodb' }
            if ([string]$result.Record.provider -ne $expectedProvider) { throw "Provider result mismatch for $slug" }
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
            $phaseRecord['completed_calls'] = $callOrdinal
            [System.IO.File]::WriteAllText((Join-Path $PhaseRoot 'phase.json'), (($phaseRecord | ConvertTo-Json -Depth 8) + "`n"), $utf8)
            Write-Host ("PASS {0} {1}/{2}" -f $Phase,$callOrdinal,($cases.Count * 3))

            if ($Phase -eq 'restart-mongodb') {
                if ((Get-Service -Name MongoDB).Status -ne 'Running') { throw "MongoDB did not remain running after $slug" }
                if (Test-Path -LiteralPath $backup) {
                    Remove-Item -LiteralPath $backup -Recurse -Force
                }
            }
        }
    }
    $phaseRecord['status'] = 'passed'
    $phaseRecord['completed_utc'] = [DateTime]::UtcNow.ToString('O')
    [System.IO.File]::WriteAllText((Join-Path $PhaseRoot 'phase.json'), (($phaseRecord | ConvertTo-Json -Depth 8) + "`n"), $utf8)
    Write-Host "PHASE PASS $Phase calls=$callOrdinal"
}
catch {
    $phaseRecord['status'] = 'failed'
    $phaseRecord['failed_utc'] = [DateTime]::UtcNow.ToString('O')
    $phaseRecord['failure'] = $_.Exception.Message
    [System.IO.File]::WriteAllText((Join-Path $PhaseRoot 'phase.json'), (($phaseRecord | ConvertTo-Json -Depth 8) + "`n"), $utf8)
    Write-Error $_
    exit 1
}

