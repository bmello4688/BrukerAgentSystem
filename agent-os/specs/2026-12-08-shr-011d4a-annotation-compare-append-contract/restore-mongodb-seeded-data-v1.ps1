[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $SourceDataDirectory,
    [Parameter(Mandatory)] [string] $DestinationDataDirectory,
    [Parameter(Mandatory)] [string] $BackupDirectory,
    [Parameter(Mandatory)] [string] $ManifestPath,
    [Parameter(Mandatory)] [string] $ConfigPath,
    [Parameter(Mandatory)] [string] $OutputProof,
    [Parameter(Mandatory)] [ValidateRange(1,2147483647)] [int] $RestartSequence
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

function Assert-DirectoryMatchesManifest([string] $Root, [object] $Manifest) {
    $rootFullPath = [System.IO.Path]::GetFullPath($Root).TrimEnd([char[]]@('\','/'))
    if (-not [System.IO.Directory]::Exists($rootFullPath)) { throw 'Seeded-data directory is missing.' }
    $expected = @($Manifest.data_directory.files)
    $actualFiles = @(Get-ChildItem -LiteralPath $rootFullPath -File -Recurse)
    if ($actualFiles.Count -ne $expected.Count) { throw 'Seeded-data directory file count mismatch.' }
    $records = New-Object System.Collections.Generic.List[string]
    foreach ($entry in $expected) {
        $relative = [string]$entry.path
        if ([string]::IsNullOrWhiteSpace($relative) -or [System.IO.Path]::IsPathRooted($relative) -or $relative.Contains('..')) {
            throw 'Seeded-data manifest contains an unsafe relative path.'
        }
        $path = [System.IO.Path]::GetFullPath([System.IO.Path]::Combine($rootFullPath, $relative.Replace('/', '\')))
        if (-not $path.StartsWith($rootFullPath + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw 'Seeded-data manifest path escaped its root.'
        }
        if (-not [System.IO.File]::Exists($path)) { throw "Seeded-data file is missing: $relative" }
        $info = Get-Item -LiteralPath $path
        $sha256 = Get-Sha256File $path
        if ([long]$info.Length -ne [long]$entry.length -or $sha256 -ne [string]$entry.sha256) {
            throw "Seeded-data file evidence mismatch: $relative"
        }
        $records.Add("$relative`t$($info.Length)`t$sha256")
    }
    $rootSha256 = Get-Sha256Bytes ([System.Text.Encoding]::UTF8.GetBytes(($records -join "`n") + "`n"))
    if ($rootSha256 -ne [string]$Manifest.data_directory.root_sha256) { throw 'Seeded-data directory root mismatch.' }
    return $rootSha256
}

$service = Get-CimInstance Win32_Service -Filter "Name='MongoDB'"
if ($null -eq $service -or [string]$service.State -ne 'Stopped' -or [int]$service.ProcessId -ne 0) {
    throw 'MongoDB service must be cleanly stopped before local seeded-data restoration.'
}

$source = [System.IO.Path]::GetFullPath($SourceDataDirectory).TrimEnd([char[]]@('\','/'))
$destination = [System.IO.Path]::GetFullPath($DestinationDataDirectory).TrimEnd([char[]]@('\','/'))
$backup = [System.IO.Path]::GetFullPath($BackupDirectory).TrimEnd([char[]]@('\','/'))
$manifestFullPath = [System.IO.Path]::GetFullPath($ManifestPath)
$configFullPath = [System.IO.Path]::GetFullPath($ConfigPath)
$outputFullPath = [System.IO.Path]::GetFullPath($OutputProof)
$staging = "$destination.restore-$RestartSequence.staging"
if ($source -eq $destination -or $source -eq $backup -or $destination -eq $backup) { throw 'Source, destination, and backup directories must be distinct.' }
if ([System.IO.Directory]::Exists($backup) -or [System.IO.Directory]::Exists($staging)) { throw 'Backup or staging directory already exists.' }
if (-not [System.IO.Directory]::Exists($destination)) { throw 'Live destination is missing; its reviewed service ACL cannot be preserved.' }
if (-not [System.IO.File]::Exists($manifestFullPath) -or -not [System.IO.File]::Exists($configFullPath)) { throw 'Restore manifest or configuration is missing.' }

$configBytes = [System.IO.File]::ReadAllBytes($configFullPath)
$config = [System.Text.Encoding]::UTF8.GetString($configBytes) | ConvertFrom-Json
if ([string]$config.contract -ne 'd4a-cache-config-v1' -or $destination -ne [System.IO.Path]::GetFullPath([string]$config.mongodb_data_directory).TrimEnd([char[]]@('\','/'))) {
    throw 'Destination data directory does not match the reviewed configuration.'
}
$manifestBytes = [System.IO.File]::ReadAllBytes($manifestFullPath)
$manifestSha256 = Get-Sha256Bytes $manifestBytes
if ($manifestSha256 -ne [string]$config.mongodb_seeded_data_manifest_sha256 -or [long]$manifestBytes.Length -ne [long]$config.mongodb_seeded_data_manifest_length) {
    throw 'Restore manifest does not match the reviewed configuration.'
}
$manifest = [System.Text.Encoding]::UTF8.GetString($manifestBytes) | ConvertFrom-Json
$sourceRootSha256 = Assert-DirectoryMatchesManifest $source $manifest
$liveAcl = Get-Acl -LiteralPath $destination
$liveAclSddl = $liveAcl.GetSecurityDescriptorSddlForm([System.Security.AccessControl.AccessControlSections]::All)
$liveAclSha256 = Get-Sha256Bytes ([System.Text.Encoding]::UTF8.GetBytes($liveAclSddl))

[System.IO.Directory]::CreateDirectory($staging) | Out-Null
Set-Acl -LiteralPath $staging -AclObject $liveAcl
Get-ChildItem -LiteralPath $source -Force | Copy-Item -Destination $staging -Recurse -Force
$stagingRootSha256 = Assert-DirectoryMatchesManifest $staging $manifest
if ($stagingRootSha256 -ne $sourceRootSha256) { throw 'Staged restore root mismatch.' }

if ([System.IO.Directory]::Exists($destination)) { Move-Item -LiteralPath $destination -Destination $backup }
try { Move-Item -LiteralPath $staging -Destination $destination }
catch {
    if ([System.IO.Directory]::Exists($backup) -and -not [System.IO.Directory]::Exists($destination)) {
        Move-Item -LiteralPath $backup -Destination $destination
    }
    throw
}
$destinationRootSha256 = Assert-DirectoryMatchesManifest $destination $manifest
$destinationAcl = Get-Acl -LiteralPath $destination
$destinationAclSddl = $destinationAcl.GetSecurityDescriptorSddlForm([System.Security.AccessControl.AccessControlSections]::All)
if ($destinationAclSddl -ne $liveAclSddl) { throw 'Restored destination did not preserve the reviewed live service ACL.' }

$proof = [ordered]@{
    contract = 'd4a-mongodb-local-restore-proof-v1'
    restart_sequence = $RestartSequence
    manifest_sha256 = $manifestSha256
    data_root_sha256 = $destinationRootSha256
    config_sha256 = Get-Sha256Bytes $configBytes
    restore_script_sha256 = Get-Sha256File $PSCommandPath
    destination_acl_sha256 = $liveAclSha256
    destination_identity_sha256 = Get-Sha256Bytes ([System.Text.Encoding]::UTF8.GetBytes($destination.ToLowerInvariant()))
    previous_state_backup_identity_sha256 = Get-Sha256Bytes ([System.Text.Encoding]::UTF8.GetBytes($backup.ToLowerInvariant()))
}
$json = ($proof | ConvertTo-Json -Compress) + "`n"
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($outputFullPath)) | Out-Null
[System.IO.File]::WriteAllText($outputFullPath, $json, [System.Text.UTF8Encoding]::new($false))
$proof
