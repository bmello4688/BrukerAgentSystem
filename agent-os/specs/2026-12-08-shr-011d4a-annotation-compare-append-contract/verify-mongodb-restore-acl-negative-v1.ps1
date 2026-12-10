[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $RestoreScriptPath,
    [Parameter(Mandatory)] [string] $SourceDataDirectory,
    [Parameter(Mandatory)] [string] $ManifestPath,
    [Parameter(Mandatory)] [string] $ReviewedConfigPath,
    [Parameter(Mandatory)] [string] $ScratchRoot
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-Sha256Bytes([byte[]] $Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace('-', '').ToLowerInvariant() }
    finally { $sha.Dispose() }
}

$scratch = [System.IO.Path]::GetFullPath($ScratchRoot).TrimEnd([char[]]@('\','/'))
if ([System.IO.Directory]::Exists($scratch) -or [System.IO.File]::Exists($scratch)) { throw 'Negative-test scratch root must not already exist.' }
$live = [System.IO.Path]::Combine($scratch, 'live')
$backup = [System.IO.Path]::Combine($scratch, 'backup')
$proof = [System.IO.Path]::Combine($scratch, 'restore-proof.json')
$configPath = [System.IO.Path]::Combine($scratch, 'weakened-acl-config.json')
$staging = "$live.restore-1.staging"
[System.IO.Directory]::CreateDirectory($live) | Out-Null

& icacls.exe $live /inheritance:r /grant:r '*S-1-1-0:(OI)(CI)F' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Failed to install the weakened Everyone-full-control test ACL.' }
$weakAcl = Get-Acl -LiteralPath $live
$weakSections = [System.Security.AccessControl.AccessControlSections]::Owner -bor [System.Security.AccessControl.AccessControlSections]::Group -bor [System.Security.AccessControl.AccessControlSections]::Access
$weakSddl = $weakAcl.GetSecurityDescriptorSddlForm($weakSections)
$weakAclSha256 = Get-Sha256Bytes ([System.Text.Encoding]::UTF8.GetBytes($weakSddl))

$config = Get-Content -LiteralPath $ReviewedConfigPath -Raw | ConvertFrom-Json
$config.mongodb_data_directory = $live
$configJson = ($config | ConvertTo-Json -Depth 16) + "`n"
[System.IO.File]::WriteAllText($configPath, $configJson, [System.Text.UTF8Encoding]::new($false))

$before = Get-CimInstance Win32_Service -Filter "Name='MongoDB'"
$message = $null
try {
    & ([System.IO.Path]::GetFullPath($RestoreScriptPath)) `
        -SourceDataDirectory $SourceDataDirectory `
        -DestinationDataDirectory $live `
        -BackupDirectory $backup `
        -ManifestPath $ManifestPath `
        -ConfigPath $configPath `
        -OutputProof $proof `
        -RestartSequence 1 | Out-Null
    throw 'Weakened ACL negative case unexpectedly succeeded.'
}
catch { $message = $_.Exception.Message }
$after = Get-CimInstance Win32_Service -Filter "Name='MongoDB'"

if ($message -ne 'MongoDB data-directory ACL does not match the reviewed SDDL authority.') { throw "Unexpected weakened-ACL result: $message" }
if ([System.IO.Directory]::Exists($backup) -or [System.IO.Directory]::Exists($staging) -or [System.IO.File]::Exists($proof)) {
    throw 'Weakened ACL negative case mutated restore state.'
}
if ([string]$before.State -ne [string]$after.State -or [int]$before.ProcessId -ne [int]$after.ProcessId) {
    throw 'Weakened ACL negative case changed MongoDB service state.'
}

[ordered]@{
    contract = 'd4a-mongodb-restore-acl-negative-v1'
    outcome = 'blocked-before-restore-and-startup'
    diagnostic = $message
    weakened_acl_sha256 = $weakAclSha256
    backup_created = $false
    staging_created = $false
    restore_proof_created = $false
    service_state_unchanged = $true
    service_process_id_unchanged = $true
} | ConvertTo-Json -Compress
