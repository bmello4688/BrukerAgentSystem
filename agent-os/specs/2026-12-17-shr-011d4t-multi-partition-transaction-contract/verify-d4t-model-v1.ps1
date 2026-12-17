[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSCommandPath
$authority = Get-Content -Raw -LiteralPath (Join-Path $root 'contract-authority-v1.json') | ConvertFrom-Json
$package = Get-Content -Raw -LiteralPath (Join-Path $root 'conformance-vectors-v1.json') | ConvertFrom-Json

function Get-Sha256Hex([byte[]]$bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { (($sha.ComputeHash($bytes) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha.Dispose() }
}
function Get-Utf8Hash([string]$value) { Get-Sha256Hex ([Text.Encoding]::UTF8.GetBytes($value)) }
function ConvertTo-Lp([string]$value) { '{0}:{1}' -f [Text.Encoding]::UTF8.GetByteCount($value), $value }
function Copy-Json($value) { ($value | ConvertTo-Json -Depth 100 -Compress | ConvertFrom-Json) }
function ConvertTo-CompactJson($value) { $value | ConvertTo-Json -Depth 100 -Compress }

function Get-DescriptorPreimage($descriptor) {
    $lines = [Collections.Generic.List[string]]::new()
    $lines.Add('storage-sealed-admission-descriptor-v1')
    $lines.Add("contractVersion=$($descriptor.contractVersion)")
    foreach ($name in @('capabilityId','purposeId','declarationRule')) { $lines.Add("$name=$(ConvertTo-Lp ([string]$descriptor.$name))") }
    foreach ($seek in $descriptor.seeks) {
        $prefix = "seek.$($seek.ordinal)"
        $lines.Add("$prefix.ordinal=$($seek.ordinal)")
        $lines.Add("$prefix.collection=$(ConvertTo-Lp ([string]$seek.collection))")
        $lines.Add("$prefix.index=$(ConvertTo-Lp ([string]$seek.index))")
        if ($null -eq $seek.predicate) {
            $lines.Add("$prefix.predicate.field=null")
            $lines.Add("$prefix.predicate.comparison=null")
            $lines.Add("$prefix.predicate.value.kind=null")
            $lines.Add("$prefix.predicate.value.canonicalValue=null")
        } else {
            $lines.Add("$prefix.predicate.field=$(ConvertTo-Lp ([string]$seek.predicate.field))")
            $lines.Add("$prefix.predicate.comparison=$($seek.predicate.comparison)")
            $lines.Add("$prefix.predicate.value.kind=$($seek.predicate.value.kind)")
            $lines.Add("$prefix.predicate.value.canonicalValue=$(ConvertTo-Lp ([string]$seek.predicate.value.canonicalValue))")
        }
        $lines.Add("$prefix.sort=$($seek.sort)")
        $lines.Add("$prefix.limit=$($seek.limit)")
        $lines.Add("$prefix.projection=$($seek.projection)")
    }
    $lines.Add("noEarlyExit=$(if ($descriptor.noEarlyExit) { 1 } else { 0 })")
    $lines.Add("reduction=$($descriptor.reduction)")
    foreach ($name in @('maximumQueries','maximumProjectedRows','maximumProjectedPayloadBytes','maximumWorkingMemoryBytes','maximumOperationMilliseconds')) {
        $lines.Add("bounds.$name=$($descriptor.bounds.$name)")
    }
    (($lines -join "`n") + "`n")
}
function Get-RequestFingerprint($request) {
    $lines = [Collections.Generic.List[string]]::new()
    $lines.Add('storage-multi-partition-request-v1')
    $lines.Add([string]$request.logicalOperationId)
    $lines.Add([string]$request.transactionPurposeId)
    $lines.Add([string]$request.partitions.Count)
    foreach ($p in $request.partitions) {
        $lines.Add((ConvertTo-Lp ([string]$p.key)))
        $lines.Add($(if ($null -eq $p.expectedVersion) { 'null' } else { [string]$p.expectedVersion }))
    }
    Get-Utf8Hash (($lines -join "`n") + "`n")
}
function Get-RegisteredFingerprint([string]$descriptorFingerprint) {
    Get-Utf8Hash ("storage-registered-sealed-admission-capability-v1`n$descriptorFingerprint`n0000000000000000000000000000000000000000`nlitedb`n")
}
function Get-InvocationFingerprint($invocation, [string]$requestFingerprint) {
    $text = @(
        'storage-sealed-admission-invocation-v1', [string]$invocation.contractVersion,
        (ConvertTo-Lp ([string]$invocation.capabilityId)), (ConvertTo-Lp ([string]$invocation.purposeId)),
        [string]$invocation.registeredCapabilityFingerprint, $requestFingerprint,
        [string]$invocation.providerScopeFingerprint, [string]$invocation.storageDeploymentFingerprint,
        [string]$invocation.expectedProviderGuardVersion, [string]$invocation.providerStartGuardVersion,
        [string]$invocation.admissionContextFingerprint, (ConvertTo-Lp ([string]$invocation.logicalOperationId)),
        [string]$invocation.attemptOrdinal
    ) -join "`n"
    Get-Utf8Hash ($text + "`n")
}
function Get-ObservationFingerprint([string]$invocationFingerprint, [bool]$existingEvidence) {
    Get-Utf8Hash ("storage-sealed-admission-observation-v1`n$invocationFingerprint`n$(if ($existingEvidence) { '01' } else { '00' })`n")
}
function Get-StateRoot($state) {
    $lines = [Collections.Generic.List[string]]::new()
    $lines.Add('storage-conformance-state-root-v1')
    foreach ($name in @('status','deploymentFingerprint','schemaCompositionFingerprint','descriptorRegistryFingerprint','sealGeneration','sealFingerprint')) {
        $value = $state.registry.$name
        $lines.Add("registry.$name=$(if ($null -eq $value) { 'null' } else { [string]$value })")
    }
    $partitions = @($state.partitions | Sort-Object key)
    $lines.Add("partition.count=$($partitions.Count)")
    for ($i=0; $i -lt $partitions.Count; $i++) {
        $p=$partitions[$i]
        $lines.Add("partition.$i.key=$(ConvertTo-Lp ([string]$p.key))")
        $lines.Add("partition.$i.guardVersion=$($p.guardVersion)")
        $lines.Add("partition.$i.guardStatus=$($p.guardStatus)")
        $docs=@($p.documents | Sort-Object collection,id)
        $lines.Add("partition.$i.documentCount=$($docs.Count)")
        for ($j=0; $j -lt $docs.Count; $j++) {
            $d=$docs[$j]
            $lines.Add("partition.$i.document.$j.collection=$(ConvertTo-Lp ([string]$d.collection))")
            $lines.Add("partition.$i.document.$j.id=$(ConvertTo-Lp ([string]$d.id))")
            $lines.Add("partition.$i.document.$j.payloadHash=$($d.payloadHash)")
            $fields=@($d.fields.psobject.Properties | Sort-Object Name)
            $lines.Add("partition.$i.document.$j.fieldCount=$($fields.Count)")
            for ($k=0; $k -lt $fields.Count; $k++) {
                $lines.Add("partition.$i.document.$j.field.$k.name=$(ConvertTo-Lp ([string]$fields[$k].Name))")
                $lines.Add("partition.$i.document.$j.field.$k.value=$(ConvertTo-Lp ([string]$fields[$k].Value))")
            }
        }
    }
    Get-Utf8Hash (($lines -join "`n") + "`n")
}

function Invoke-SealedAdmissionSeeks($case) {
    $provider=@($case.preState.partitions | Where-Object key -eq 'provider/a')[0]
    $matched=[Collections.Generic.List[int]]::new()
    $queries=0
    $projectedRows=0
    $selectedPhysicalIds=[Collections.Generic.List[string]]::new()
    $earlyExit=$false
    foreach ($seek in @($case.input.schema.descriptor.seeks | Sort-Object ordinal)) {
        $queries++
        $candidates=@($provider.documents | Where-Object collection -eq $seek.collection)
        if ($null -ne $seek.predicate) {
            $field=[string]$seek.predicate.field
            $value=[string]$seek.predicate.value.canonicalValue
            $candidates=@($candidates | Where-Object {
                $null -ne $_.fields -and
                [StringComparer]::Ordinal.Equals([string]$_.fields.$field, $value)
            })
        }
        $orderedCandidates=[object[]]@($candidates)
        $ordinalIdComparer=[Collections.Generic.Comparer[object]]::Create(
            [Comparison[object]]{
                param($left, $right)
                [StringComparer]::Ordinal.Compare([string]$left.id, [string]$right.id)
            })
        [Array]::Sort($orderedCandidates, $ordinalIdComparer)
        $match=@($orderedCandidates | Select-Object -First ([int]$seek.limit))
        if ($match.Count -gt 0) {
            $matched.Add([int]$seek.ordinal)
            $projectedRows += $match.Count
            foreach ($document in $match) { $selectedPhysicalIds.Add([string]$document.id) }
            if ($case.injection.boundary -eq 'early-exit-after-first-match') { $earlyExit=$true; break }
        }
    }
    $queries += [int]$case.injection.extraQueries
    $projectedRows += [int]$case.injection.extraProjectedRows
    [pscustomobject]@{
        Queries=$queries
        ProjectedRows=$projectedRows
        ProjectedPayloadBytes=[int]$case.injection.extraProjectedPayloadBytes
        MatchedSeekOrdinals=@($matched)
        SelectedPhysicalIds=@($selectedPhysicalIds)
        ExistingEvidence=($matched.Count -gt 0)
        EarlyExit=$earlyExit
    }
}

function Get-ExecutionTraceFingerprint($case, $trace) {
    $text=@(
        'storage-sealed-admission-execution-trace-v1',
        [string]$case.input.schema.descriptor.descriptorFingerprint,
        (Get-StateRoot $case.preState),
        [string]$trace.Queries,
        ((@($trace.MatchedSeekOrdinals) -join ',')),
        ((@($trace.SelectedPhysicalIds) | ForEach-Object { ConvertTo-Lp $_ }) -join ','),
        [string]$trace.ProjectedRows,
        [string]$trace.ProjectedPayloadBytes,
        $(if ($trace.EarlyExit) { '1' } else { '0' })
    ) -join "`n"
    Get-Utf8Hash ($text + "`n")
}
function New-Result([string]$category, [string]$diagnostic, $postState, $case) {
    [pscustomobject]@{
        Category=$category; Diagnostic=$diagnostic; PostState=$postState
        ExistingEvidence=$null; InvocationFingerprint=$null; ObservationFingerprint=$null
        ExecutionTrace=$null
        CommittedVersions=@()
    }
}
function Reject([string]$category, [string]$diagnostic, $case) { New-Result $category $diagnostic (Copy-Json $case.preState) $case }

function Test-DescriptorExact($candidate) {
    $actual = Get-Utf8Hash (Get-DescriptorPreimage $candidate)
    return ($actual -eq $authority.sealedAdmission.descriptorFingerprint -and
        $candidate.descriptorFingerprint -eq $authority.sealedAdmission.descriptorFingerprint)
}

function Invoke-Model($case) {
    $input=$case.input
    $pre=Copy-Json $case.preState
    $requestFingerprint=Get-RequestFingerprint $input.request

    if ($input.mode -eq 'schema') {
        if (-not $input.schema.authorityValid -or $input.schema.authorityDeploymentFingerprint -ne $package.authority.storageDeploymentFingerprint) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-registration-invalid-v1' $case
        }
        if (@($input.schema.descriptorIds | Select-Object -Unique).Count -ne @($input.schema.descriptorIds).Count) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-registration-invalid-v1' $case
        }
        $knownCollections=@('fdrs_records_v1','fdrs_append_receipts_v1','fdrs_annotation_heads_v1','fdrs_annotation_manifest_v1')
        $knownIndexes=@('records-by-payload-kind-id-v1','append-receipts-by-payload-kind-id-v1','annotation-heads-by-id-v1','annotation-manifest-by-id-v1')
        foreach ($seek in $input.schema.descriptor.seeks) {
            if ($seek.collection -notin $knownCollections -or $seek.index -notin $knownIndexes) {
                return Reject 'CapabilityNotSupported' 'sealed-capability-registration-invalid-v1' $case
            }
        }
        if ($pre.registry.status -notin @('uninitialized','sealed') -or
            ($pre.registry.status -eq 'sealed' -and [long]$pre.registry.sealGeneration -lt 1)) {
            return Reject 'Corruption' 'sealed-capability-registration-invalid-v1' $case
        }
        if ($null -ne $input.schema.concurrentDescriptorFingerprint -and $input.schema.concurrentDescriptorFingerprint -ne $authority.sealedAdmission.descriptorFingerprint) {
            return Reject 'Corruption' 'sealed-capability-registration-invalid-v1' $case
        }
        if (-not (Test-DescriptorExact $input.schema.descriptor)) {
            return Reject 'Corruption' 'sealed-capability-registration-invalid-v1' $case
        }
        $post=Copy-Json $pre
        if ($pre.registry.status -eq 'uninitialized') {
            $post.registry.status='sealed'
            $post.registry.descriptorRegistryFingerprint=$package.authority.registryFingerprint
            $post.registry.sealGeneration=1
            $post.registry.sealFingerprint=$package.authority.sealFingerprint
        }
        return New-Result 'Success' 'success-v1' $post $case
    }

    if ($input.schema.runtimeAction -ne 'none') { return Reject 'CapabilityNotSupported' 'sealed-capability-registration-invalid-v1' $case }
    if ($pre.registry.status -ne 'sealed' -or [long]$pre.registry.sealGeneration -lt 1 -or
        $pre.registry.deploymentFingerprint -ne $package.authority.storageDeploymentFingerprint -or
        $pre.registry.descriptorRegistryFingerprint -ne $package.authority.registryFingerprint -or
        $pre.registry.sealFingerprint -ne $package.authority.sealFingerprint) {
        return Reject 'Corruption' 'sealed-capability-registration-invalid-v1' $case
    }

    $parts=@($input.request.partitions)
    if ($parts.Count -lt 1 -or $parts.Count -gt 2) { return Reject 'CapabilityNotSupported' 'multi-partition-declaration-invalid-v1' $case }
    $keys=@($parts | ForEach-Object { [string]$_.key })
    if (@($keys | Where-Object { -not $_ -or $_ -eq '*' }).Count -gt 0) { return Reject 'CapabilityNotSupported' 'multi-partition-declaration-invalid-v1' $case }
    if (($keys | Select-Object -Unique).Count -ne $keys.Count) { return Reject 'CapabilityNotSupported' 'multi-partition-declaration-invalid-v1' $case }
    $sorted=@($keys | Sort-Object)
    if ((ConvertTo-CompactJson $keys) -ne (ConvertTo-CompactJson $sorted)) { return Reject 'CapabilityNotSupported' 'multi-partition-declaration-invalid-v1' $case }
    foreach ($route in $input.routes) {
        if ($route.partition -notin $keys) { return Reject 'CapabilityNotSupported' 'multi-partition-route-undeclared-v1' $case }
    }
    foreach ($p in $pre.partitions) {
        if ($p.key -notin $keys) { continue }
        if ($p.guardStatus -ne 'valid' -or [long]$p.guardVersion -lt 0) { return Reject 'Corruption' 'multi-partition-guard-invalid-v1' $case }
        if ([long]$p.guardVersion -eq [long]::MaxValue) { return Reject 'CapabilityNotSupported' 'multi-partition-guard-overflow-v1' $case }
        $decl=@($parts | Where-Object key -eq $p.key)[0]
        if ($null -ne $decl.expectedVersion -and [long]$decl.expectedVersion -ne [long]$p.guardVersion) { return Reject 'Conflict' 'multi-partition-guard-conflict-v1' $case }
    }
    if ($input.execution.cancellationPoint -eq 'before-commit') { return Reject 'Canceled' 'multi-partition-canceled-v1' $case }
    if ($input.execution.ambiguitySubstitution -ne 'none' -or $input.execution.ambiguousMode -eq 'partition-only') {
        return Reject 'Corruption' 'multi-partition-commit-ambiguous-v1' $case
    }

    $u=$input.usage; $p=$authority.provisionalD4ProofBounds; $b=$authority.sealedAdmission.bounds
    if ([long]$u.materializedRows -gt [long]$p.maximumMaterializedRows -or
        [long]$u.providerQueries -gt [long]$p.maximumProviderQueries -or
        [long]$u.decodedDocumentBytes -gt [long]$p.maximumDecodedDocumentBytes -or
        [long]$u.transactionMaterialBytes -gt [long]$p.maximumProviderTransactionMaterialBytes -or
        [long]$u.workingMemoryAcceptanceBytes -gt [long]$p.maximumWorkingMemoryAcceptanceBytes -or
        [long]$u.workingMemoryHardBytes -gt [long]$p.maximumWorkingMemoryHardBytes -or
        [long]$u.operationAcceptanceMilliseconds -gt [long]$p.maximumOperationAcceptanceMilliseconds -or
        [long]$u.operationHardMilliseconds -gt [long]$p.maximumOperationHardMilliseconds) {
        return Reject 'CapabilityNotSupported' 'multi-partition-request-invalid-v1' $case
    }

    $invFp=$null; $obsFp=$null
    if ($input.invocation.enabled) {
        if ($parts.Count -ne 1 -or $keys[0] -ne 'provider/a' -or $input.execution.domainReadOrdinal -ne 1 -or $input.execution.invocationCount -ne 1) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-invocation-invalid-v1' $case
        }
        $registered=Get-RegisteredFingerprint $authority.sealedAdmission.descriptorFingerprint
        $inv=$input.invocation
        if ($inv.contractVersion -ne 1 -or $inv.capabilityId -ne $authority.sealedAdmission.capabilityId -or
            $inv.purposeId -ne $authority.sealedAdmission.purposeId -or $inv.registeredCapabilityFingerprint -ne $registered) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-mismatch-v1' $case
        }
        if ($inv.providerScopeFingerprint -ne $package.authority.providerScopeFingerprint -or
            $inv.storageDeploymentFingerprint -ne $package.authority.storageDeploymentFingerprint -or
            $inv.admissionContextFingerprint -ne $package.authority.admissionContextFingerprint -or
            $inv.logicalOperationId -ne $input.request.logicalOperationId -or
            [int]$inv.attemptOrdinal -lt 1 -or [int]$inv.attemptOrdinal -gt 3 -or @($inv.forbiddenSelectors).Count -ne 0) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-invocation-invalid-v1' $case
        }
        $provider=@($pre.partitions | Where-Object key -eq 'provider/a')[0]
        if ([long]$inv.expectedProviderGuardVersion -ne [long]$provider.guardVersion -or [long]$inv.providerStartGuardVersion -ne [long]$provider.guardVersion) {
            return Reject 'Conflict' 'multi-partition-guard-conflict-v1' $case
        }
        if (-not (Test-DescriptorExact $input.schema.descriptor)) { return Reject 'Corruption' 'sealed-capability-mismatch-v1' $case }
        $trace=Invoke-SealedAdmissionSeeks $case
        if ($trace.EarlyExit) { return Reject 'Corruption' 'sealed-capability-mismatch-v1' $case }
        if ([long]$trace.Queries -gt [long]$b.maximumQueries -or [long]$trace.ProjectedRows -gt [long]$b.maximumProjectedRows -or
            [long]$trace.ProjectedPayloadBytes -gt [long]$b.maximumProjectedPayloadBytes -or
            [long]$u.workingMemoryBytes -gt [long]$b.maximumWorkingMemoryBytes -or
            [long]$u.elapsedMilliseconds -gt [long]$b.maximumOperationMilliseconds) {
            return Reject 'CapabilityNotSupported' 'sealed-capability-resource-limit-v1' $case
        }
        if (@($input.execution.disclosureFields).Count -ne 0) { return Reject 'Corruption' 'sealed-capability-invocation-invalid-v1' $case }
        if ($input.execution.proofAuthorityUsed) { return Reject 'CapabilityNotSupported' 'sealed-capability-invocation-invalid-v1' $case }
        $invFp=Get-InvocationFingerprint $inv $requestFingerprint
        $obsFp=Get-ObservationFingerprint $invFp $trace.ExistingEvidence
        if ($inv.suppliedInvocationFingerprint -ne $invFp -or $inv.suppliedObservationFingerprint -ne $obsFp) {
            return Reject 'Corruption' 'multi-partition-commit-ambiguous-v1' $case
        }
    }

    if ($input.execution.cancellationPoint -eq 'during-commit') { return Reject 'AmbiguousCommit' 'multi-partition-commit-ambiguous-v1' $case }
    if ($input.execution.ambiguousMode -eq 'not-committed') { return New-Result 'Unavailable' 'safe-retry-disposition' (Copy-Json $pre) $case }

    $post=Copy-Json $pre
    $result=New-Result 'Success' 'success-v1' $post $case
    $result.InvocationFingerprint=$invFp; $result.ObservationFingerprint=$obsFp
    if ($input.invocation.enabled) { $result.ExistingEvidence=$trace.ExistingEvidence }
    if ($input.invocation.enabled) {
        $result.ExecutionTrace=[pscustomobject]@{
            queries=$trace.Queries
            matchedSeekOrdinals=@($trace.MatchedSeekOrdinals)
            selectedPhysicalIds=@($trace.SelectedPhysicalIds)
            projectedRows=$trace.ProjectedRows
            projectedPayloadBytes=$trace.ProjectedPayloadBytes
            earlyExit=$trace.EarlyExit
            fingerprint=(Get-ExecutionTraceFingerprint $case $trace)
        }
    }
    if ($input.execution.commitIntent) {
        foreach ($statePartition in $post.partitions) {
            if ($statePartition.key -in $keys) { $statePartition.guardVersion=[long]$statePartition.guardVersion+1 }
        }
        foreach ($op in $input.operations) {
            $target=@($post.partitions | Where-Object key -eq $op.partition)[0]
            $target.documents += [pscustomobject]@{ collection=$op.collection; id=$op.id; payloadHash=$op.payloadHash }
        }
        $result.CommittedVersions=@($post.partitions | Where-Object { $_.key -in $keys } | Sort-Object key | ForEach-Object { [pscustomobject]@{partition=$_.key;version=$_.guardVersion} })
    }
    $result.PostState=$post
    $result
}

if ($package.format -ne 'shr-011d4t-conformance-vectors-v1') { throw 'vector-format' }
if ($package.authority.commonDataServiceBaseline -ne $authority.commonDataServiceBaseline) { throw 'vector-baseline' }
if ($package.authority.descriptorFingerprint -ne $authority.sealedAdmission.descriptorFingerprint) { throw 'vector-descriptor' }
if (($package.cases.name | Select-Object -Unique).Count -ne $package.cases.Count) { throw 'vector-duplicate-name' }

$accepted=0; $rejected=0
foreach ($case in $package.cases) {
    $computedRequestFingerprint=Get-RequestFingerprint $case.input.request
    if ($case.input.request.requestFingerprint -ne $computedRequestFingerprint -or $case.expected.requestFingerprint -ne $computedRequestFingerprint) {
        throw "request-fingerprint:$($case.name)"
    }
    $actual=Invoke-Model $case
    $preRoot=Get-StateRoot $case.preState
    $postRoot=Get-StateRoot $actual.PostState
    if ($case.expected.preStateRoot -ne $preRoot) { throw "pre-root:$($case.name)" }
    if ($case.expected.postStateRoot -ne $postRoot) { throw "post-root:$($case.name)" }
    if ($case.expected.category -ne $actual.Category) { throw "category:$($case.name):expected=$($case.expected.category):actual=$($actual.Category)" }
    if ($case.outcome -eq 'reject') {
        $rejected++
        if ($case.expected.diagnostic -ne $actual.Diagnostic) { throw "diagnostic:$($case.name):expected=$($case.expected.diagnostic):actual=$($actual.Diagnostic)" }
        if ($preRoot -ne $postRoot -or -not $case.expected.zeroMutation) { throw "rejected-mutation:$($case.name)" }
    } else {
        $accepted++
        if ($case.expected.existingEvidence -ne $actual.ExistingEvidence) { throw "existing-evidence:$($case.name)" }
        if ($case.expected.invocationFingerprint -ne $actual.InvocationFingerprint) { throw "invocation-fingerprint:$($case.name)" }
        if ($case.expected.observationFingerprint -ne $actual.ObservationFingerprint) { throw "observation-fingerprint:$($case.name)" }
        if ((ConvertTo-CompactJson $case.expected.executionTrace) -ne (ConvertTo-CompactJson $actual.ExecutionTrace)) {
            throw "execution-trace:$($case.name):expected=$(ConvertTo-CompactJson $case.expected.executionTrace):actual=$(ConvertTo-CompactJson $actual.ExecutionTrace)"
        }
        if ((ConvertTo-CompactJson $case.expected.committedVersions) -ne (ConvertTo-CompactJson $actual.CommittedVersions)) { throw "committed-versions:$($case.name)" }
    }
}

if ($accepted -ne [int]$package.authority.accepted -or $rejected -ne [int]$package.authority.rejected) { throw 'vector-counts' }
[pscustomobject]@{ Result='PASS'; Accepted=$accepted; Rejected=$rejected; Total=$package.cases.Count; VectorSha256=(Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $root 'conformance-vectors-v1.json')).Hash.ToLowerInvariant() } | ConvertTo-Json
