$ErrorActionPreference = 'Stop'

$serviceName = 'MongoDB'
$installedConfig = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.cfg'
$backupConfig = 'C:\Program Files\MongoDB\Server\9.0\bin\mongod.cfg.pre-d4a-replica-set'
$reviewedConfig = Join-Path $PSScriptRoot 'mongod-local-replica-set-v1.cfg'

if (-not (Test-Path -LiteralPath $reviewedConfig -PathType Leaf)) {
    throw 'Reviewed MongoDB configuration is missing.'
}

if (-not (Test-Path -LiteralPath $backupConfig -PathType Leaf)) {
    Copy-Item -LiteralPath $installedConfig -Destination $backupConfig
}

Stop-Service -Name $serviceName
Copy-Item -LiteralPath $reviewedConfig -Destination $installedConfig -Force
Start-Service -Name $serviceName

$service = Get-Service -Name $serviceName
if ($service.Status -ne 'Running') {
    throw 'MongoDB service did not return to Running state.'
}
