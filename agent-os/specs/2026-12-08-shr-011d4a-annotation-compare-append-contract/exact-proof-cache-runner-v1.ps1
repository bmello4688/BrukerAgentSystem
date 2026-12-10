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
    [string] $MongoBinaryPath,
    [string] $MongoConfigPath,
    [string] $SnapshotId = 'warm-not-applicable',
    [string] $SnapshotSha256 = ('0' * 64),
    [int] $BootCounter = 0,
    [string] $FirstOpenMarker,
    [string] $MongoTopologyAttestorPath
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

function Assert-AssignedText([string] $Name, [object] $Value) {
    $text = [string]$Value
    if ([string]::IsNullOrWhiteSpace($text) -or $text -eq 'UNASSIGNED') { throw "$Name is not assigned/reviewed." }
    return $text
}

function Get-MongoTopologyEvidence([object] $ConfigObject, [string] $AttestorPath) {
    $expectedAttestorFileName = Assert-AssignedText 'mongodb_topology_attestor_file_name' $ConfigObject.mongodb_topology_attestor_file_name
    $expectedAttestorSha256 = Assert-AssignedText 'mongodb_topology_attestor_binary_sha256' $ConfigObject.mongodb_topology_attestor_binary_sha256
    $expectedTopologySha256 = Assert-AssignedText 'mongodb_topology_sha256' $ConfigObject.mongodb_topology_sha256
    Assert-Sha256 'mongodb_topology_attestor_binary_sha256' $expectedAttestorSha256
    Assert-Sha256 'mongodb_topology_sha256' $expectedTopologySha256
    if ([string]::IsNullOrWhiteSpace($AttestorPath)) { throw 'MongoTopologyAttestorPath is required for normative MongoDB evidence.' }
    $attestorFullPath = [System.IO.Path]::GetFullPath($AttestorPath)
    if (-not [System.IO.File]::Exists($attestorFullPath)) { throw 'Reviewed MongoDB topology attestor is missing.' }
    if ([System.IO.Path]::GetFileName($attestorFullPath) -ne $expectedAttestorFileName) { throw 'MongoDB topology attestor file name mismatch.' }
    $attestorSha256 = (Get-FileHash -LiteralPath $attestorFullPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($attestorSha256 -ne $expectedAttestorSha256.ToLowerInvariant()) { throw 'MongoDB topology attestor hash mismatch.' }

    $attestorOutput = @(& $attestorFullPath 2>&1)
    $attestorExitCode = $LASTEXITCODE
    if ($attestorExitCode -ne 0 -or $attestorOutput.Count -ne 1) { throw 'MongoDB topology attestor did not produce one successful canonical record.' }
    $attestation = $attestorOutput[0] | ConvertFrom-Json
    if ([string]$attestation.contract -ne 'd4a-mongodb-topology-attestation-v1' -or
        [string]$attestation.replica_set -ne [string]$ConfigObject.mongodb_replica_set_name -or
        [int]$attestation.configured_member_count -ne 1 -or [int]$attestation.configured_member_id -ne 0 -or
        [string]$attestation.configured_member_host -ne '127.0.0.1:27017' -or
        [int]$attestation.status_member_count -ne 1 -or [int]$attestation.status_member_id -ne 0 -or
        [string]$attestation.status_member_name -ne '127.0.0.1:27017' -or [bool]$attestation.status_member_self -ne $true -or
        [int]$attestation.status_member_state -ne 1 -or [string]$attestation.status_member_state_text -ne 'PRIMARY' -or
        [string]$attestation.storage_engine -ne 'wiredTiger' -or
        [string]$attestation.effective_replica_set -ne [string]$ConfigObject.mongodb_replica_set_name -or
        [string]$attestation.effective_bind_ip -ne '127.0.0.1' -or [int]$attestation.effective_port -ne [int]$ConfigObject.mongodb_local_port -or
        [string]$attestation.topology_sha256 -ne $expectedTopologySha256.ToLowerInvariant()) {
        throw 'Live MongoDB topology attestation does not exactly match the reviewed authority.'
    }
    [pscustomobject]@{
        AttestorSha256 = $attestorSha256
        TopologySha256 = ([string]$attestation.topology_sha256).ToLowerInvariant()
    }
}

function Get-MongoLocalServiceEvidence(
    [object] $ConfigObject,
    [ValidateSet('Running','Stopped')] [string] $ExpectedState,
    [string] $BinaryPath,
    [string] $MongoConfigurationPath,
    [int] $LocalPort,
    [string] $TopologyAttestorPath) {
    if ([string]$ConfigObject.mongodb_normative_deployment -ne 'windows-local-service-single-node-replica-set') {
        throw 'Normative MongoDB deployment must be the reviewed Windows local-service single-node replica set.'
    }
    $serviceName = Assert-AssignedText 'mongodb_service_name' $ConfigObject.mongodb_service_name
    $expectedVersion = Assert-AssignedText 'mongodb_server_version' $ConfigObject.mongodb_server_version
    $expectedInstallerSha256 = Assert-AssignedText 'mongodb_installer_sha256' $ConfigObject.mongodb_installer_sha256
    $expectedBinarySha256 = Assert-AssignedText 'mongodb_binary_sha256' $ConfigObject.mongodb_binary_sha256
    $expectedConfigSha256 = Assert-AssignedText 'mongodb_config_sha256' $ConfigObject.mongodb_config_sha256
    $expectedAccountSha256 = Assert-AssignedText 'mongodb_service_account_sha256' $ConfigObject.mongodb_service_account_sha256
    $expectedServiceCommand = Assert-AssignedText 'mongodb_service_command' $ConfigObject.mongodb_service_command
    $replicaSetName = Assert-AssignedText 'mongodb_replica_set_name' $ConfigObject.mongodb_replica_set_name
    $seededManifestSha256 = Assert-AssignedText 'mongodb_seeded_data_manifest_sha256' $ConfigObject.mongodb_seeded_data_manifest_sha256
    Assert-Sha256 'mongodb_installer_sha256' $expectedInstallerSha256
    Assert-Sha256 'mongodb_binary_sha256' $expectedBinarySha256
    Assert-Sha256 'mongodb_config_sha256' $expectedConfigSha256
    Assert-Sha256 'mongodb_service_account_sha256' $expectedAccountSha256
    Assert-Sha256 'mongodb_seeded_data_manifest_sha256' $seededManifestSha256
    if ([string]$ConfigObject.mongodb_storage_engine -ne 'wiredTiger') { throw 'Normative MongoDB storage engine must be wiredTiger.' }
    if ([string]$ConfigObject.mongodb_bind_ip -ne '127.0.0.1') { throw 'Normative MongoDB must bind only the reviewed IPv4 loopback address.' }
    if ([int]$ConfigObject.mongodb_local_port -le 0 -or [int]$ConfigObject.mongodb_local_port -ne $LocalPort) { throw 'MongoLocalPort does not match the reviewed local-service configuration.' }
    if ([string]::IsNullOrWhiteSpace($BinaryPath) -or [string]::IsNullOrWhiteSpace($MongoConfigurationPath)) { throw 'MongoBinaryPath and MongoConfigPath are required for normative MongoDB evidence.' }
    $binaryFullPath = [System.IO.Path]::GetFullPath($BinaryPath)
    $mongoConfigFullPath = [System.IO.Path]::GetFullPath($MongoConfigurationPath)
    if (-not [System.IO.File]::Exists($binaryFullPath) -or -not [System.IO.File]::Exists($mongoConfigFullPath)) { throw 'Reviewed MongoDB binary/configuration files are missing.' }
    $binarySha256 = (Get-FileHash -LiteralPath $binaryFullPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $mongoConfigSha256 = (Get-FileHash -LiteralPath $mongoConfigFullPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($binarySha256 -ne $expectedBinarySha256.ToLowerInvariant() -or $mongoConfigSha256 -ne $expectedConfigSha256.ToLowerInvariant()) { throw 'MongoDB binary/configuration hash mismatch.' }

    $service = Get-CimInstance Win32_Service | Where-Object { $_.Name -eq $serviceName } | Select-Object -First 1
    if ($null -eq $service) { throw 'Reviewed MongoDB Windows service is not installed.' }
    if ([string]$service.State -ne $ExpectedState) { throw "MongoDB Windows service must be $ExpectedState for this cache posture." }
    if ([string]$service.StartMode -ne [string]$ConfigObject.mongodb_service_start_mode) { throw 'MongoDB Windows service start mode mismatch.' }
    $accountSha256 = Get-BytesSha256 ([System.Text.Encoding]::UTF8.GetBytes(([string]$service.StartName).ToLowerInvariant()))
    if ($accountSha256 -ne $expectedAccountSha256.ToLowerInvariant()) { throw 'MongoDB Windows service account authority mismatch.' }
    $serviceCommand = ([string]$service.PathName).Trim()
    if (-not $serviceCommand.Equals($expectedServiceCommand, [System.StringComparison]::Ordinal)) { throw 'MongoDB Windows service command does not exactly match the reviewed command.' }
    $expectedCanonicalCommand = '"' + $binaryFullPath + '" --config "' + $mongoConfigFullPath + '" --service'
    if (-not $serviceCommand.Equals($expectedCanonicalCommand, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'MongoDB Windows service command contains an unreviewed path, argument, or override.' }
    $serviceCommandSha256 = Get-BytesSha256 ([System.Text.Encoding]::UTF8.GetBytes($serviceCommand))
    $versionOutput = (& $binaryFullPath --version 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 0 -or $versionOutput -notmatch ('db version v' + [regex]::Escape($expectedVersion) + '(\s|$)')) { throw 'MongoDB server version mismatch.' }

    $processId = 0
    $attestorSha256 = ('0' * 64)
    $topologySha256 = ('0' * 64)
    if ($ExpectedState -eq 'Running') {
        $processId = [int]$service.ProcessId
        if ($processId -le 0) { throw 'Running MongoDB Windows service has no process identity.' }
        $listeners = @(Get-NetTCPConnection -State Listen -OwningProcess $processId -ErrorAction Stop)
        if ($listeners.Count -ne 1 -or
            [string]$listeners[0].LocalAddress -ne '127.0.0.1' -or
            [int]$listeners[0].LocalPort -ne $LocalPort) {
            throw 'Reviewed MongoDB Windows service has an unauthorized listener or does not exclusively own the configured loopback endpoint.'
        }
        $topologyEvidence = Get-MongoTopologyEvidence $ConfigObject $TopologyAttestorPath
        $attestorSha256 = [string]$topologyEvidence.AttestorSha256
        $topologySha256 = [string]$topologyEvidence.TopologySha256
    }
    $preimage = "windows-local-service-single-node-replica-set`n$serviceName`n$expectedVersion`n$expectedInstallerSha256`n$binarySha256`n$mongoConfigSha256`n$accountSha256`n$serviceCommandSha256`n$replicaSetName`nwiredTiger`n127.0.0.1`n$LocalPort`n$ExpectedState`n$processId`n$seededManifestSha256`n$attestorSha256`n$topologySha256`n"
    [pscustomobject]@{
        DeploymentSha256 = Get-BytesSha256 ([System.Text.Encoding]::UTF8.GetBytes($preimage))
        ReplicaSetName = $replicaSetName
        ServerVersion = $expectedVersion
        ServiceName = $serviceName
        TopologySha256 = $topologySha256
    }
}

function Start-ReviewedMongoService([string] $ServiceName, [int] $LocalPort) {
    Start-Service -Name $ServiceName -ErrorAction Stop
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    do {
        $service = Get-CimInstance Win32_Service | Where-Object { $_.Name -eq $ServiceName } | Select-Object -First 1
        $listeners = if ($null -ne $service -and [int]$service.ProcessId -gt 0) { @(Get-NetTCPConnection -State Listen -OwningProcess ([int]$service.ProcessId) -ErrorAction SilentlyContinue) } else { @() }
        if ($null -ne $service -and [string]$service.State -eq 'Running' -and $listeners.Count -eq 1 -and [string]$listeners[0].LocalAddress -eq '127.0.0.1' -and [int]$listeners[0].LocalPort -eq $LocalPort) { return }
        Start-Sleep -Milliseconds 200
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'Reviewed MongoDB Windows service did not acquire its localhost listener within 30 seconds.'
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
$mongoDeploymentClass = 'not-applicable'
$mongoDeploymentSha256 = ('0' * 64)
$mongoServerVersion = 'not-applicable'
$mongoReplicaSetName = $null
$mongoServiceName = $null
$mongoTopologySha256 = ('0' * 64)
if ($Provider -eq 'mongodb') {
    $reviewedMongoManifestSha256 = Assert-AssignedText 'mongodb_seeded_data_manifest_sha256' $config.mongodb_seeded_data_manifest_sha256
    Assert-Sha256 'mongodb_seeded_data_manifest_sha256' $reviewedMongoManifestSha256
    if ($AttachmentSha256 -ne $reviewedMongoManifestSha256.ToLowerInvariant()) { throw 'MongoDB seeded-data manifest does not match the reviewed local-service configuration.' }
    $expectedServiceState = if ($CachePosture -eq 'warm') { 'Running' } else { 'Stopped' }
    $mongoEvidence = Get-MongoLocalServiceEvidence $config $expectedServiceState $MongoBinaryPath $MongoConfigPath $MongoLocalPort $MongoTopologyAttestorPath
    $mongoDeploymentClass = [string]$config.mongodb_normative_deployment
    $mongoReplicaSetName = [string]$mongoEvidence.ReplicaSetName
    $mongoServiceName = [string]$mongoEvidence.ServiceName
    if ($CachePosture -eq 'warm') {
        $mongoDeploymentSha256 = [string]$mongoEvidence.DeploymentSha256
        $mongoServerVersion = [string]$mongoEvidence.ServerVersion
        $mongoTopologySha256 = [string]$mongoEvidence.TopologySha256
    }
}

if ($CachePosture -eq 'warm') {
    $prepareArguments = @($harnessFullPath, '--mode=prepare', "--case=$CaseName", "--count=$Count", "--repetition=$Repetition")
    if ($Provider -eq 'litedb') {
        if ([string]::IsNullOrWhiteSpace($DbPath)) { throw 'Warm LiteDB posture requires DbPath.' }
        $prepareArguments += "--db-path=$([System.IO.Path]::GetFullPath($DbPath))"
    }
    else {
        if ([string]::IsNullOrWhiteSpace($Database)) { throw 'Warm Mongo posture requires Database.' }
        $prepareArguments += "--database=$Database"
        $prepareArguments += "--mongo=mongodb://127.0.0.1:$MongoLocalPort/?replicaSet=$mongoReplicaSetName&directConnection=true"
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
    if ($Provider -eq 'mongodb') {
        Start-ReviewedMongoService $mongoServiceName $MongoLocalPort
        $runningMongoEvidence = Get-MongoLocalServiceEvidence $config 'Running' $MongoBinaryPath $MongoConfigPath $MongoLocalPort $MongoTopologyAttestorPath
        $mongoDeploymentSha256 = [string]$runningMongoEvidence.DeploymentSha256
        $mongoServerVersion = [string]$runningMongoEvidence.ServerVersion
        $mongoTopologySha256 = [string]$runningMongoEvidence.TopologySha256
    }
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
    mongodb_deployment_class = $mongoDeploymentClass
    mongodb_deployment_sha256 = $mongoDeploymentSha256
    mongodb_server_version = $mongoServerVersion
    mongodb_topology_sha256 = $mongoTopologySha256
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
    $measureArguments += "--mongo=mongodb://127.0.0.1:$MongoLocalPort/?replicaSet=$mongoReplicaSetName&directConnection=true"
}
if ($CaseName -eq 'retire') { $measureArguments += "--d4v-log=$([System.IO.Path]::GetFullPath($D4vLog))" }
$measurementOutput = & dotnet @measureArguments
if ($LASTEXITCODE -ne 0) { throw "Measured worker failed with exit code $LASTEXITCODE." }
$measurementOutput
