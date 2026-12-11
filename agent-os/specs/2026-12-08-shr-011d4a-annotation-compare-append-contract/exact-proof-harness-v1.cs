using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bruker.DataService.Storage;
using Bruker.DataService.Storage.LiteDb;
using Bruker.DataService.Storage.MongoDb;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Events;
using Reports.Fdrs.Contracts;

const int CandidateLimit = 511;
const int PageSize = 500;
const int D3FinalRows = 34;
const int D3SeedAppendRows = 34;
const string D3IndexIdentityDiagnostic = "d3-index-identity-mismatch-v1";
const long D3VersionBase = long.MaxValue - 64;
const long LocalMemoryLimitBytes = 80_530_636;
const long LocalAllocationLimitBytes = 24L * 1024 * 1024 * 1024;
const double LocalDeadlineMilliseconds = 24_000;
const long CoveredMemoryAcceptanceBytes = 8L * 1024 * 1024;
const long MirrorMemoryAcceptanceBytes = 80_530_636;
const long MirrorMemoryHardBytes = 96L * 1024 * 1024;
const long D3MemoryAcceptanceBytes = LocalMemoryLimitBytes;
const double CoveredDeadlineMilliseconds = 4_000;
const double MirrorDeadlineMilliseconds = 4_000;
const double D3DeadlineMilliseconds = LocalDeadlineMilliseconds;
const string CacheRunnerSha256 = "e5fed7618ad9e91f7a77d35f2c1dd1ca5740e332a7a60231f79535b7d4ab6bf4";
const string CacheConfigSha256 = "a6c8d878a5679b9ebcc95658466517af9cc3499ea8821a9ac6532723453006af";
const string Target = "target-000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000";
const string Machine = "m0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000";
const string Boundary = "d4_exact_boundary";
const string ProviderState = "d4_exact_provider_state";
const string ProviderSlots = "d4_exact_provider_slots";
const string TargetFence = "d4_exact_target_fence";
const string Samples = "d4_exact_samples";
const string Heads = "d4_exact_heads";
const string Manifests = "d4_exact_manifests";
const string RawRecords = "d4_exact_raw_records";
const string AppendReceipts = "d4_exact_append_receipts";
const string D3Evidence = "d4_exact_d3_evidence";
const string D3Pointer = "d4_exact_d3_pointer";
const string D3Ledger = "d4_exact_d3_ledger";
const string RequiredIntents = "d4_exact_required_intents";
const string Mirrors = "d4_exact_checkpoint_mirrors";
const string RetirementEvidence = "d4_exact_retirement_evidence";
const string RetirementReceipts = "d4_exact_retirement_receipts";
const string SampleEvictionReceipts = "d4_exact_sample_eviction_receipts";

string? mongoConnection = Value("--mongo=");
string caseName = Value("--case=") ?? "retire";
string mode = Value("--mode=") ?? "combined";
string cachePosture = Value("--cache-posture=") ?? "exploratory";
string? cacheProof = Value("--cache-proof-sha256=");
string? cacheProofFile = Value("--cache-proof-file=");
string? d4vLog = Value("--d4v-log=");
int count = int.Parse(Value("--count=") ?? "511", System.Globalization.CultureInfo.InvariantCulture);
int repetition = int.Parse(Value("--repetition=") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
int sampleMilliseconds = int.Parse(Value("--sample-ms=") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
string provider = mongoConnection is null ? "litedb" : "mongodb";
var partition = new StoragePartitionKey("provider-scope-d4a-exact-proof");
var generationCache = new Dictionary<int, GenerationFixture>();
var allRows = new StorageQuery([], [new("$id")], CandidateLimit + 2);

StorageCollectionDefinition[] schema =
[
    new(Boundary, 1, []), new(ProviderState, 1, []), new(ProviderSlots, 1, []),
    new(TargetFence, 1, []), new(Samples, 1, []), new(Heads, 1, []),
    new(Manifests, 1, [new("target-generation", ["target", "generation"], false)]),
    new(RawRecords, 1, [new("target-generation", ["target", "generation"], false)]),
    new(AppendReceipts, 1, [new("target-generation", ["target", "generation"], false)]),
    new(D3Evidence, 1, [new("target-ordinal", ["target", "ordinal"], false)]),
    new(D3Pointer, 1, []), new(D3Ledger, 1, []),
    new(RequiredIntents, 1, []), new(Mirrors, 1, []), new(RetirementEvidence, 1, []),
    new(RetirementReceipts, 1, []), new(SampleEvictionReceipts, 1, []),
];

ValidateRuntimePins();

if (args.Contains("--describe", StringComparer.Ordinal))
{
    string description = DescribeFixture();
    string? describeOutput = Value("--describe-output=");
    if (describeOutput is null)
        Console.Write(description);
    else
    {
        string fullOutputPath = Path.GetFullPath(describeOutput);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath)!);
        File.WriteAllText(fullOutputPath, description, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
    return;
}
if (args.Contains("--calibrate", StringComparer.Ordinal))
{
    CalibrateJobHighWater();
    return;
}
if (args.Contains("--calibrate-reuse", StringComparer.Ordinal))
{
    await CalibrateManagedReuseAsync();
    return;
}

using NativeJob job = NativeJob.CreateAndAssignCurrentProcess();

string? suppliedPath = Value("--db-path=");
string? suppliedDatabase = Value("--database=");
string path = suppliedPath ?? Path.Combine(Path.GetTempPath(), $"d4a-exact-{count}-{repetition}-{Guid.NewGuid():N}.db");
string database = suppliedDatabase ?? $"d4a_exact_{count}_{repetition}_{Guid.NewGuid():N}";
string d4vPath = d4vLog ?? Path.Combine(Path.GetTempPath(), $"d4a-exact-d4v-{count}-{repetition}-{Guid.NewGuid():N}.log");
MongoCommandCounters mongoCommands = new();
MongoClient? client = mongoConnection is null ? null : new MongoClient(MongoSettings(mongoConnection, mongoCommands));
string? expectedInitialStateSha256 = null;
string immutableSeedRootSha256 = ExpectedSeedLogicalSha256(count);
CacheProof? validatedProof = null;
FileEvidence? liteBefore = null;
ITransactionalDocumentStore? store = null;

if (mode == "measure")
{
    Require(cachePosture is "warm" or "local-restart-verified", $"cache posture {cachePosture}");
    Require(cacheProof is { Length: 64 } && cacheProof.All(Uri.IsHexDigit), "cache proof SHA-256");
    Require(cacheProofFile is not null && File.Exists(cacheProofFile), "cache proof file");
    byte[] proofBytes = File.ReadAllBytes(cacheProofFile!);
    Require(Convert.ToHexString(SHA256.HashData(proofBytes)).Equals(cacheProof, StringComparison.OrdinalIgnoreCase), "cache proof file hash");
    validatedProof = ValidateCacheProof(proofBytes, cachePosture, provider, caseName, count, repetition);
    expectedInitialStateSha256 = validatedProof.LogicalStateSha256;
    if (IsRetirementCase())
    {
        Require(d4vLog is not null && File.Exists(d4vPath), "D4V Required log");
        Require(ReadFileEvidence(d4vPath).Sha256 == validatedProof.D4vLogSha256, "cache proof D4V Required-log binding");
    }
    if (client is null)
        liteBefore = cachePosture == "local-restart-verified"
            ? new FileEvidence(validatedProof.AttachmentLength, validatedProof.AttachmentSha256)
            : ReadFileEvidence(path);
}

try
{
    store = CreateStore(path, database);
    Require((await store.ValidateCapabilitiesAsync()).IsSuccess, "capabilities");
    Require((await store.EnsureSchemaAsync(schema)).IsSuccess, "schema");
    if (mode is "setup" or "combined")
    {
        FixtureTotals setupTotals = await SeedAsync(store, count);
        StateEvidence setupEvidence = await InspectSeedStateAsync(store, count);
        expectedInitialStateSha256 = setupEvidence.LogicalStateSha256;
        if (IsRetirementCase()) InitializeD4vLog(d4vPath, setupEvidence.RequiredPayload, setupEvidence.MirrorPayload);
        if (args.Contains("--verify-d3-index-drift", StringComparer.Ordinal))
        {
            Require(caseName == "append" && count == CandidateLimit - 1 && mode == "combined",
                "D3 index-drift probe requires combined append-510 fixture");
            D3IndexDriftProbeResult probe = await VerifyD3IndexDriftZeroWriteAsync(store);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                provider,
                case_name = caseName,
                count,
                repetition,
                mode,
                integrity_probe = "d3-index-drift-zero-write",
                result = "blocked-before-write",
                category = probe.Category.ToString(),
                diagnostic = probe.DiagnosticCode,
                terminalization_writes = 0,
                terminalization_deletes = 0,
                logical_state_sha256 = probe.LogicalStateSha256,
            }));
            return;
        }
        if (mode == "setup")
        {
            Console.WriteLine(JsonSerializer.Serialize(new { provider, case_name = caseName, count, repetition, mode, seeded_documents = setupTotals.Documents, seeded_payload_bytes = setupTotals.PayloadBytes, logical_state_sha256 = setupEvidence.LogicalStateSha256, expected_logical_state_sha256 = immutableSeedRootSha256, d4v_required_log_sha256 = IsRetirementCase() ? ReadFileEvidence(d4vPath).Sha256 : new string('0', 64) }));
            return;
        }
    }
    else if (mode == "prepare")
    {
        StateEvidence prepared = await InspectSeedStateAsync(store, count);
        Console.WriteLine(JsonSerializer.Serialize(new { provider, case_name = caseName, count, repetition, mode, logical_state_sha256 = prepared.LogicalStateSha256 }));
        return;
    }
    else if (mode != "measure") throw new InvalidOperationException($"unknown mode {mode}");
    FixtureTotals totals = ExpectedFixtureTotals(count);
    liteBefore ??= client is null ? ReadFileEvidence(path) : null;

    ForceCompactGc();
    Process process = Process.GetCurrentProcess();
    process.Refresh();
    long baselineManaged = GC.GetTotalMemory(false);
    long baselinePrivate = process.PrivateMemorySize64;
    long baselineWorking = process.WorkingSet64;
    long allocatedBefore = GC.GetTotalAllocatedBytes(false);
    var nativeLedger = new NativeOwnershipLedger();
    long peakManaged = baselineManaged;
    long peakPrivate = baselinePrivate;
    long peakWorking = baselineWorking;
    using var sampleCts = new CancellationTokenSource();
    Task managedSampler = Task.Run(() =>
    {
        Thread.CurrentThread.Priority = ThreadPriority.Highest;
        while (!sampleCts.IsCancellationRequested)
        {
            UpdatePeak(ref peakManaged, GC.GetTotalMemory(false));
            Thread.SpinWait(32);
        }
    });
    Task osSampler = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                sampleCts.Token.ThrowIfCancellationRequested();
                process.Refresh();
                UpdatePeak(ref peakPrivate, process.PrivateMemorySize64);
                UpdatePeak(ref peakWorking, process.WorkingSet64);
                await Task.Delay(sampleMilliseconds, sampleCts.Token);
            }
        }
        catch (OperationCanceledException) { }
    });

    Counters counters = new();
    ProviderCounters providerCounters = new();
    byte[]? committedRequired = null;
    byte[]? committedEvidence = null;
    byte[]? committedReceipt = null;
    byte[]? committedMirror = null;
    if (IsRetirementCase())
    {
        IReadOnlyList<byte[]> frames = ReadD4vFrames(d4vPath);
        byte[] predecessorFrame = PredecessorFramePayload(MirrorPredecessorPayload());
        byte[] requiredFrame = RequiredFramePayload(RequiredIntentPayload(count), MirrorPredecessorPayload(), predecessorFrame);
        Require(frames.Count == 2 && frames[0].AsSpan().SequenceEqual(predecessorFrame) && frames[1].AsSpan().SequenceEqual(requiredFrame), "externally durable Required before local commit");
    }
    mongoCommands.ResetAndEnable();
    var timer = Stopwatch.StartNew();
    StorageResult<StorageCommit<int>> result = await store.ExecuteAsync(
        new StorageTransactionRequest<int>(partition, $"retire-{count}-{repetition}", async (tx, token) =>
        {
            tx = new CountingStorageTransaction(tx, providerCounters);
            StorageDocument boundary = await Get(tx, Boundary, "active", counters, token);
            StorageDocument state = await Get(tx, ProviderState, "state", counters, token);
            StorageDocument fence = await Get(tx, TargetFence, Target, counters, token);
            StorageDocument sample = await Get(tx, Samples, Target, counters, token);
            StorageDocument head = await Get(tx, Heads, Target, counters, token);
            StorageDocument? required = IsRetirementCase() ? await Get(tx, RequiredIntents, Target, counters, token) : null;
            StorageDocument? mirror = IsRetirementCase() ? await Get(tx, Mirrors, "provider", counters, token) : null;
            Require(boundary.Payload.Span.SequenceEqual(BoundaryPayload()), "canonical boundary");
            Require(state.Payload.Span.SequenceEqual(ProviderStatePayload()), "canonical provider state");
            Require(fence.Payload.Span.SequenceEqual(AvailableFencePayload(count)), "canonical available fence");
            Require(sample.Payload.Span.SequenceEqual(RetainedSamplePayload()), "canonical retained sample");
            Require(head.Payload.Span.SequenceEqual(RetainedHeadPayload(count)), "canonical retained head");
            if (required is not null) Require(required.Payload.Span.SequenceEqual(RequiredIntentPayload(count)), "canonical Required intent");
            if (mirror is not null) Require(mirror.Payload.Span.SequenceEqual(MirrorPredecessorPayload()), "canonical predecessor mirror");
            for (int ordinal = 0; ordinal < 4; ordinal++)
            {
                StorageDocument slot = await Get(tx, ProviderSlots, $"slot/{ordinal}", counters, token);
                Require(slot.Payload.Span.SequenceEqual(ProviderSlotPayload(ordinal, ordinal == 3 && HasBoundSlot(), count)), $"canonical slot {ordinal}");
            }

            if (caseName == "limit")
            {
                Require(count == CandidateLimit, "limit fixture must be legal 511");
                throw new StorageOperationException(StorageResultCategory.Unavailable, "annotation-chain-limit-v1");
            }

            List<StorageDocument> manifests = await QueryGeneration(tx, Manifests, CandidateLimit + 1, counters, token);
            if (caseName == "corrupt")
            {
                Require(manifests.Count == CandidateLimit + 1, "corrupt fixture must persist generation 512");
                throw new StorageOperationException(StorageResultCategory.Corruption, "annotation-chain-integrity-v1");
            }
            if (manifests.Count > CandidateLimit)
                throw new StorageOperationException(StorageResultCategory.Unavailable, "annotation-chain-limit-v1");

            List<StorageDocument> raw = await QueryGeneration(tx, RawRecords, CandidateLimit, counters, token);
            List<StorageDocument> receipts = await QueryGeneration(tx, AppendReceipts, CandidateLimit, counters, token);
            List<StorageDocument> d3 = await QueryOrdinal(tx, D3Evidence, D3FinalRows, counters, token);
            StorageDocument pointer = await Get(tx, D3Pointer, "state", counters, token);
            StorageDocument ledger = await Get(tx, D3Ledger, "current", counters, token);
            Require(raw.Count == count && receipts.Count == count && manifests.Count == count && d3.Count == SeedD3Ordinals().Count(), "fixture cardinality");
            Require(pointer.Id == "state" && pointer.IndexedFields.Count == 0, "canonical D3 pointer identity/index map");
            Require(ledger.Id == "current" && ledger.IndexedFields.Count == 0, "canonical D3 ledger identity/index map");
            Require(pointer.Payload.Span.SequenceEqual(D3PointerPayload()), "canonical D3 pointer");
            Require(ledger.Payload.Span.SequenceEqual(D3LedgerPayload()), "canonical D3 ledger");
            foreach (StorageDocument document in d3)
            {
                Require(document.IndexedFields.Count == 2 && document.IndexedFields.ContainsKey("ordinal"),
                    "canonical D3 indexed-field map");
                StorageScalar indexedOrdinal = document.IndexedFields["ordinal"];
                int ordinal = checked((int)(long)indexedOrdinal.Value);
                RequireExactD3Document(document, ordinal, SeedD3State(), "local-call");
            }
            for (int generation = 1; generation <= count; generation++)
            {
                Require(manifests[generation - 1].Payload.Span.SequenceEqual(ManifestPayload(generation)), $"canonical manifest {generation}");
                Require(raw[generation - 1].Payload.Span.SequenceEqual(RawRecordPayload(generation)), $"canonical raw {generation}");
                Require(receipts[generation - 1].Payload.Span.SequenceEqual(Generation(generation).Receipt), $"canonical receipt {generation}");
            }

            if (caseName == "append")
            {
                Require(count == CandidateLimit - 1, "append fixture must be legal 510");
                byte[] newRaw = RawRecordPayload(CandidateLimit);
                byte[] newManifest = ManifestPayload(CandidateLimit);
                byte[] newReceipt = AppendReceiptPayload(CandidateLimit, newRaw, newManifest);
                await tx.InsertAsync(RawRecords, Doc($"raw-{CandidateLimit:D4}", newRaw, CandidateLimit), token); counters.Writes++;
                await tx.InsertAsync(Manifests, Doc($"manifest-{CandidateLimit:D4}", newManifest, CandidateLimit), token); counters.Writes++;
                await tx.InsertAsync(AppendReceipts, Doc($"receipt-{CandidateLimit:D4}", newReceipt, CandidateLimit), token); counters.Writes++;
                Require(await tx.ReplaceAsync(Heads, head with { Payload = RetainedHeadPayload(CandidateLimit) }, head.Version, token), "replace append head"); counters.Writes++;
                return CandidateLimit;
            }

            Require(required is not null && mirror is not null, "retirement Required/mirror");
            for (int i = 0; i < count; i++)
            {
                int generation = i + 1;
                Require(manifests[i].Payload.Span.SequenceEqual(ManifestPayload(generation)), $"canonical manifest {generation}");
                Require(raw[i].Payload.Span.SequenceEqual(RawRecordPayload(generation)), $"canonical raw {generation}");
                Require(receipts[i].Payload.Span.SequenceEqual(AppendReceiptPayload(generation, RawRecordPayload(generation), ManifestPayload(generation))), $"canonical receipt {generation}");
                FdrsReadResult decoded = FdrsJsonCodec.Deserialize(raw[i].Payload.Span);
                Require(decoded.Record?.Payload is EventAnnotationAddedPayload, "raw record decode");
            }
            byte[] recordSetRoot = ExpectedRecordSetRoot(count);

            foreach (StorageDocument document in raw)
            {
                Require(await tx.DeleteAsync(RawRecords, document.Id, document.Version, token), "delete raw");
                counters.Deletes++;
            }

            byte[] evidencePayload = RetirementEvidencePayload(count, recordSetRoot, head.Payload.Span);
            byte[] evictedHead = EvictedHeadPayload(count, head.Payload.Span);
            byte[] samplePayload = Candidate("fdrs-sample-evicted-v1", 1, Target, Machine, count, FixedUtc(), Hash32(sample.Payload.Span), Hash32(evidencePayload));
            byte[] sampleReceipt = Candidate("fdrs-sample-eviction-receipt-v1", 1, Target, Hash32(samplePayload), FixedUtc());
            byte[] retirementReceipt = RetirementReceiptPayload(count, Hash32(evidencePayload), Hash32(evictedHead), Hash32(sampleReceipt));
            byte[] statePayload = Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_854_000_000L, FixedUtc(), Hash32(state.Payload.Span), Hash32(retirementReceipt));
            byte[] fencePayload = Candidate("fdrs-annotation-target-fence-v1", 1, Target, "retired", RetirementIntentId(count), Hash32(required!.Payload.Span), Hash32(retirementReceipt), FixedUtc());

            await tx.InsertAsync(RetirementEvidence, StorageDocument.Create(Target, evidencePayload), token); counters.Writes++;
            Require(await tx.ReplaceAsync(Heads, head with { Payload = evictedHead }, head.Version, token), "replace head"); counters.Writes++;
            Require(await tx.ReplaceAsync(Samples, sample with { Payload = samplePayload }, sample.Version, token), "replace sample"); counters.Writes++;
            await tx.InsertAsync(SampleEvictionReceipts, StorageDocument.Create(Target, sampleReceipt), token); counters.Writes++;
            await tx.InsertAsync(RetirementReceipts, StorageDocument.Create(Target, retirementReceipt), token); counters.Writes++;
            Require(await tx.ReplaceAsync(ProviderState, state with { Payload = statePayload }, state.Version, token), "replace state"); counters.Writes++;
            Require(await tx.ReplaceAsync(TargetFence, fence with { Payload = fencePayload }, fence.Version, token), "replace fence"); counters.Writes++;
            committedRequired = required.Payload.ToArray();
            committedEvidence = evidencePayload;
            committedReceipt = retirementReceipt;
            committedMirror = mirror!.Payload.ToArray();
            return count;
        }));
    timer.Stop();
    mongoCommands.Disable();
    sampleCts.Cancel();
    await Task.WhenAll(managedSampler, osSampler);

    if (caseName is "append" or "retire") Require(result.IsSuccess, $"local result {result.Category}/{result.DiagnosticCode}");
    if (caseName == "limit") Require(!result.IsSuccess && result.Category == StorageResultCategory.Unavailable && result.DiagnosticCode == "annotation-chain-limit-v1", $"limit result {result.Category}/{result.DiagnosticCode}");
    if (caseName == "corrupt") Require(!result.IsSuccess && result.Category == StorageResultCategory.Corruption && result.DiagnosticCode == "annotation-chain-integrity-v1", $"integrity result {result.Category}/{result.DiagnosticCode}");

    long allocated = GC.GetTotalAllocatedBytes(false) - allocatedBefore;
    long managedDelta = Math.Max(0, peakManaged - baselineManaged);
    long privateDelta = Math.Max(0, peakPrivate - baselinePrivate);
    long workingDelta = Math.Max(0, peakWorking - baselineWorking);
    long peakJobCommit = checked((long)job.PeakProcessMemoryUsed);
    long jobCommitDelta = Math.Max(0, peakJobCommit - baselinePrivate);
    process.Refresh();
    long peakWorkingHighWaterDelta = Math.Max(0, process.PeakWorkingSet64 - baselineWorking);
    long authoritative = Math.Max(Math.Max(Math.Max(jobCommitDelta, peakWorkingHighWaterDelta), managedDelta), nativeLedger.PeakBytes);
    PhaseResult coveredPhase = EmptyPhaseResult();
    PhaseResult mirrorPhase = EmptyPhaseResult();
    PhaseResult d3Phase = EmptyPhaseResult();
    if (caseName == "retire" && result.IsSuccess)
    {
        Require(committedRequired is not null && committedEvidence is not null && committedReceipt is not null && committedMirror is not null, "retirement commit artifacts");
        CoveredResult covered = await FinalizeCoveredAsync(count, d4vPath, committedRequired!, committedEvidence!, committedReceipt!, committedMirror!);
        coveredPhase = covered.Phase;
        mirrorPhase = await FinalizeMirrorAsync(store, count, d4vPath, covered.Payload);
    }
    else if (caseName == "append" && result.IsSuccess)
        d3Phase = await FinalizeD3AcceptedAsync(store);
    FinalState finalState = await InspectAsync(store, count);
    await store.DisposeAsync();
    store = null;
    FileEvidence? liteAfter = client is null ? ReadFileEvidence(path) : null;
    if (client is null && caseName is ("limit" or "corrupt"))
        Require(liteBefore is not null && liteAfter is not null && liteBefore == liteAfter, "closed-file LiteDB zero-mutation evidence");
    if (caseName == "retire")
    {
        Require(result.IsSuccess && result.Value!.Value == count, $"commit result {result.Category}/{result.DiagnosticCode}");
        Require(finalState.RawRows == 0 && finalState.Evidence && finalState.RetirementReceipt && finalState.SampleReceipt && finalState.MirrorTransition, "committed final state");
    }
    else if (caseName == "append")
    {
        Require(result.IsSuccess && result.Value!.Value == CandidateLimit, $"append result {result.Category}/{result.DiagnosticCode}");
        Require(finalState.RawRows == CandidateLimit && !finalState.Evidence && !finalState.RetirementReceipt && !finalState.SampleReceipt && !finalState.MirrorTransition, "append final state");
    }
    else if (caseName == "limit")
    {
        Require(!result.IsSuccess && result.DiagnosticCode == "annotation-chain-limit-v1", $"limit result {result.Category}/{result.DiagnosticCode}");
        Require(finalState.RawRows == CandidateLimit && !finalState.Evidence, "limit final state");
        Require(counters.Writes == 0 && counters.Deletes == 0, "limit mutation counters");
    }
    else if (caseName == "corrupt")
    {
        Require(!result.IsSuccess && result.Category == StorageResultCategory.Corruption, $"integrity result {result.Category}/{result.DiagnosticCode}");
        Require(finalState.RawRows == CandidateLimit + 1 && !finalState.Evidence, "corrupt final state");
        Require(counters.Writes == 0 && counters.Deletes == 0, "limit mutation counters");
    }
    else throw new InvalidOperationException($"unknown case {caseName}");
    Require(counters.Queries == providerCounters.Queries && counters.PointReads == providerCounters.PointReads &&
        counters.Writes == providerCounters.Writes && counters.Deletes == providerCounters.Deletes,
        "provider wrapper/manual counter disagreement");
    Require(authoritative <= LocalMemoryLimitBytes, $"local authoritative memory {authoritative}");
    Require(timer.Elapsed.TotalMilliseconds <= LocalDeadlineMilliseconds, $"local deadline {timer.Elapsed.TotalMilliseconds:F3}ms");
    Require(allocated <= LocalAllocationLimitBytes, $"local cumulative allocation {allocated}");
    (int maxQueries, int maxReads, int expectedWrites, int expectedDeletes, long maxTransactionBytes) = caseName switch
    {
        "append" => (7, 11, 4, 0, 16L * 1024 * 1024),
        "limit" => (0, 9, 0, 0, 1L * 1024 * 1024),
        "corrupt" => (2, 9, 0, 0, 8L * 1024 * 1024),
        "retire" => (7, 13, 7, count, 16L * 1024 * 1024),
        _ => throw new InvalidOperationException($"unknown case {caseName}"),
    };
    Require(counters.Queries <= maxQueries && counters.PointReads <= maxReads, $"query/read ceilings actual={counters.Queries}/{counters.PointReads} max={maxQueries}/{maxReads}");
    Require(counters.Writes == expectedWrites && counters.Deletes == expectedDeletes, "write/delete ceilings");
    Require(providerCounters.LogicalBytes <= maxTransactionBytes, "provider transaction-byte ceiling");
    Require(nativeLedger.CurrentBytes == 0, "native ownership ledger leak");
    if (provider == "mongodb") mongoCommands.ValidateNoHiddenRetry();

    string productCategory = caseName switch
    {
        "limit" => "LimitExceeded",
        "corrupt" => "DataIntegrityBlocked",
        _ => "Success",
    };
    string retryDisposition = caseName is "limit" or "corrupt" ? "DoNotRetry" : "None";

    var output = new
    {
        provider, case_name = caseName, count, repetition, mode, normative = mode == "measure", cache_posture = cachePosture,
        harness_assembly_sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(System.Reflection.Assembly.GetExecutingAssembly().Location))).ToLowerInvariant(),
        category = result.Category.ToString(), diagnostic = result.DiagnosticCode,
        product_category = productCategory, retry_disposition = retryDisposition,
        elapsed_ms = Math.Round(timer.Elapsed.TotalMilliseconds, 3),
        authoritative_memory_bytes = authoritative,
        peak_managed_delta_bytes = managedDelta,
        peak_private_delta_bytes = privateDelta,
        peak_working_delta_bytes = workingDelta,
        peak_job_commit_bytes = peakJobCommit,
        job_commit_delta_bytes = jobCommitDelta,
        peak_working_highwater_delta_bytes = peakWorkingHighWaterDelta,
        allocated_bytes = allocated,
        native_owned_peak_bytes = nativeLedger.PeakBytes,
        native_owned_final_bytes = nativeLedger.CurrentBytes,
        counters.Queries, counters.PointReads, counters.Writes, counters.Deletes,
        provider_transaction_bytes = providerCounters.LogicalBytes,
        mongo_command_count = mongoCommands.Count,
        mongo_command_bytes = mongoCommands.Bytes,
        mongo_command_classes = mongoCommands.Classification,
        mongodb_deployment_class = validatedProof?.MongoDeploymentClass ?? "exploratory-not-attested",
        mongodb_deployment_sha256 = validatedProof?.MongoDeploymentSha256 ?? new string('0', 64),
        mongodb_server_version = validatedProof?.MongoServerVersion ?? "exploratory-not-attested",
        mongodb_topology_sha256 = validatedProof?.MongoTopologySha256 ?? new string('0', 64),
        seeded_payload_bytes = totals.PayloadBytes,
        seeded_documents = totals.Documents,
        final_raw_rows = finalState.RawRows,
        final_evidence = finalState.Evidence,
        final_retirement_receipt = finalState.RetirementReceipt,
        final_sample_receipt = finalState.SampleReceipt,
        final_mirror_transition = finalState.MirrorTransition,
        final_logical_state_sha256 = finalState.LogicalStateSha256,
        lite_file_before_length = liteBefore?.Length,
        lite_file_before_sha256 = liteBefore?.Sha256,
        lite_file_after_length = liteAfter?.Length,
        lite_file_after_sha256 = liteAfter?.Sha256,
        covered_elapsed_ms = coveredPhase.ElapsedMilliseconds,
        covered_memory_bytes = coveredPhase.MemoryBytes,
        covered_verified = coveredPhase.Verified,
        mirror_elapsed_ms = mirrorPhase.ElapsedMilliseconds,
        mirror_memory_bytes = mirrorPhase.MemoryBytes,
        mirror_managed_live_delta_bytes = mirrorPhase.ManagedLiveDeltaBytes,
        mirror_private_delta_bytes = mirrorPhase.PrivateDeltaBytes,
        mirror_working_set_delta_bytes = mirrorPhase.WorkingSetDeltaBytes,
        mirror_job_commit_peak_bytes = mirrorPhase.JobCommitPeakBytes,
        mirror_job_commit_delta_bytes = mirrorPhase.JobCommitDeltaBytes,
        mirror_native_owned_peak_bytes = mirrorPhase.NativeOwnedPeakBytes,
        mirror_configured_hard_limit_delta_bytes = mirrorPhase.ConfiguredHardLimitDeltaBytes,
        mirror_configured_process_memory_limit_bytes = mirrorPhase.ConfiguredProcessMemoryLimitBytes,
        mirror_job_hard_limit_verified = mirrorPhase.JobHardLimitVerified,
        mirror_litedb_file_entry_length = mirrorPhase.LiteDbFileEntryLength,
        mirror_litedb_file_exit_length = mirrorPhase.LiteDbFileExitLength,
        mirror_queries = mirrorPhase.Queries,
        mirror_point_reads = mirrorPhase.PointReads,
        mirror_writes = mirrorPhase.Writes,
        mirror_deletes = mirrorPhase.Deletes,
        mirror_logical_bytes = mirrorPhase.LogicalBytes,
        mirror_verified = mirrorPhase.Verified,
        d3_elapsed_ms = d3Phase.ElapsedMilliseconds,
        d3_memory_bytes = d3Phase.MemoryBytes,
        d3_verified = d3Phase.Verified,
        protocol_candidate = mode == "measure" ? "unpublished-successor" : "exploratory-non-normative",
    };
    Console.WriteLine(JsonSerializer.Serialize(output));
}
finally
{
    if (store is not null) await store.DisposeAsync();
    if (mode == "combined" && suppliedDatabase is null && client is not null) await client.DropDatabaseAsync(database);
    if (mode == "combined" && suppliedPath is null && File.Exists(path)) File.Delete(path);
    if (mode == "combined" && d4vLog is null && File.Exists(d4vPath)) File.Delete(d4vPath);
}

string? Value(string prefix) => args.SingleOrDefault(x => x.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];

CacheProof ValidateCacheProof(byte[] bytes, string posture, string expectedProvider, string expectedCase, int expectedCount, int expectedRepetition)
{
    using JsonDocument document = JsonDocument.Parse(bytes);
    JsonElement root = document.RootElement;
    string Read(string name) => root.GetProperty(name).GetString() ?? throw new InvalidOperationException($"cache proof {name}");
    int ReadInt(string name) => root.GetProperty(name).GetInt32();
    Require(Read("contract") == "d4a-cache-proof-v1", "cache proof contract");
    Require(Read("cache_posture") == posture && Read("provider") == expectedProvider && Read("case_name") == expectedCase, "cache proof identity");
    Require(ReadInt("count") == expectedCount && ReadInt("repetition") == expectedRepetition, "cache proof run coordinates");
    string logical = Read("logical_state_sha256"); Require(IsSha256(logical), "cache proof logical state");
    string attachment = Read("attachment_sha256"); Require(IsSha256(attachment), "cache proof attachment");
    long attachmentLength = root.GetProperty("attachment_length").GetInt64(); Require(attachmentLength > 0, "cache proof attachment length");
    Require(Read("database_identity_sha256").Equals(DatabaseIdentitySha256(), StringComparison.OrdinalIgnoreCase), "cache proof database identity");
    string d4vSha256 = Read("d4v_log_sha256"); Require(IsSha256(d4vSha256), "cache proof D4V log hash");
    string restartHandoff = Read("restart_handoff_proof_sha256"); Require(IsSha256(restartHandoff), "cache proof restart handoff");
    string restoreProof = Read("restore_proof_sha256"); Require(IsSha256(restoreProof), "cache proof restore evidence");
    Require(IsSha256(Read("config_sha256")), "cache proof config hash");
    Require(Read("config_sha256").Equals(CacheConfigSha256, StringComparison.OrdinalIgnoreCase), "cache proof reviewed config hash");
    Require(Read("runner_sha256").Equals(CacheRunnerSha256, StringComparison.OrdinalIgnoreCase), "cache proof reviewed runner hash");
    string mongoDeploymentClass = Read("mongodb_deployment_class");
    string mongoDeploymentSha256 = Read("mongodb_deployment_sha256");
    string mongoServerVersion = Read("mongodb_server_version");
    string mongoTopologySha256 = Read("mongodb_topology_sha256");
    if (expectedProvider == "mongodb")
    {
        Require(mongoDeploymentClass == "windows-local-service-single-node-replica-set", "cache proof MongoDB deployment class");
        Require(IsSha256(mongoDeploymentSha256) && mongoDeploymentSha256 != new string('0', 64), "cache proof MongoDB local-service identity");
        Require(mongoServerVersion.Length > 0 && mongoServerVersion != "UNASSIGNED" && mongoServerVersion != "not-applicable", "cache proof MongoDB server version");
        Require(IsSha256(mongoTopologySha256) && mongoTopologySha256 != new string('0', 64), "cache proof MongoDB live topology identity");
    }
    else
    {
        Require(mongoDeploymentClass == "not-applicable" && mongoDeploymentSha256 == new string('0', 64) && mongoServerVersion == "not-applicable" && mongoTopologySha256 == new string('0', 64), "LiteDB MongoDB deployment sentinels");
    }
    if (posture == "local-restart-verified")
    {
        Require(Read("restart_authority_id").Length is > 0 and <= 128 && Read("restart_authority_id") != "warm-not-applicable", "cache proof restart authority ID");
        Require(ReadInt("restart_sequence") > 0, "cache proof restart sequence");
        Require(restoreProof != new string('0', 64), "cache proof local restore evidence");
    }
    else
    {
        Require(Read("restart_authority_id") == "warm-not-applicable" && ReadInt("restart_sequence") == 0, "warm restart sentinels");
        Require(restoreProof == new string('0', 64), "warm restore sentinel");
    }
    return new CacheProof(logical.ToLowerInvariant(), attachment.ToLowerInvariant(), attachmentLength, d4vSha256.ToLowerInvariant(), mongoDeploymentClass, mongoDeploymentSha256.ToLowerInvariant(), mongoServerVersion, mongoTopologySha256.ToLowerInvariant());
}
bool IsSha256(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);
string DatabaseIdentitySha256()
{
    string identity = client is null ? $"litedb:{Path.GetFullPath(path)}" : $"mongodb:{database}";
    return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant();
}

ITransactionalDocumentStore CreateStore(string litePath, string mongoDatabase) => client is null
    ? new LiteDbTransactionalDocumentStore($"Filename={litePath};Connection=shared")
    : new MongoDbTransactionalDocumentStore(client, mongoDatabase);

MongoClientSettings MongoSettings(string connectionString, MongoCommandCounters counters)
{
    MongoClientSettings settings = MongoClientSettings.FromConnectionString(connectionString);
    settings.ClusterConfigurator = builder =>
    {
        builder.Subscribe<CommandStartedEvent>(counters.Observe);
        builder.Subscribe<CommandSucceededEvent>(counters.Observe);
        builder.Subscribe<CommandFailedEvent>(counters.Observe);
    };
    return settings;
}

async Task<FixtureTotals> SeedAsync(ITransactionalDocumentStore store, int rows)
{
    long bytes = 0;
    int documents = 0;
    StorageResult<StorageCommit<int>> result = await store.ExecuteAsync(new StorageTransactionRequest<int>(partition, $"seed-{rows}", async (tx, token) =>
    {
        async ValueTask Insert(string collection, StorageDocument document)
        {
            await tx.InsertAsync(collection, document, token); bytes += document.Payload.Length; documents++;
        }
        await Insert(Boundary, StorageDocument.Create("active", BoundaryPayload()));
        await Insert(ProviderState, StorageDocument.Create("state", ProviderStatePayload()));
        for (int i = 0; i < 4; i++) await Insert(ProviderSlots, StorageDocument.Create($"slot/{i}", ProviderSlotPayload(i, i == 3 && HasBoundSlot(), rows)));
        await Insert(TargetFence, StorageDocument.Create(Target, AvailableFencePayload(rows)));
        await Insert(Samples, StorageDocument.Create(Target, RetainedSamplePayload()));
        await Insert(Heads, StorageDocument.Create(Target, RetainedHeadPayload(rows)));
        if (IsRetirementCase())
        {
            await Insert(RequiredIntents, StorageDocument.Create(Target, RequiredIntentPayload(rows)));
            await Insert(Mirrors, StorageDocument.Create("provider", MirrorPredecessorPayload()));
        }

        for (int generation = 1; generation <= rows; generation++)
        {
            byte[] raw = RawRecordPayload(generation);
            byte[] manifest = ManifestPayload(generation);
            byte[] receipt = AppendReceiptPayload(generation, raw, manifest);
            await Insert(RawRecords, Doc($"raw-{generation:D4}", raw, generation));
            await Insert(Manifests, Doc($"manifest-{generation:D4}", manifest, generation));
            await Insert(AppendReceipts, Doc($"receipt-{generation:D4}", receipt, generation));
        }
        foreach (int ordinal in SeedD3Ordinals())
        {
            await Insert(D3Evidence, StorageDocument.Create($"d3-{ordinal:D2}", D3Payload(ordinal, SeedD3State()), [new("target", StorageScalar.From(Target)), new("ordinal", StorageScalar.From((long)ordinal))]));
        }
        await Insert(D3Pointer, StorageDocument.Create("state", D3PointerPayload()));
        await Insert(D3Ledger, StorageDocument.Create("current", D3LedgerPayload()));
        return documents;
    }));
    Require(result.IsSuccess, $"seed {result.Category}/{result.DiagnosticCode}");
    return new FixtureTotals(documents, bytes);
}

async Task<StorageDocument> Get(IStorageTransaction tx, string collection, string id, Counters counters, CancellationToken token)
{
    counters.PointReads++;
    return await tx.GetAsync(collection, id, token) ?? throw new InvalidOperationException($"missing {collection}/{id}");
}

async Task<List<StorageDocument>> QueryGeneration(IStorageTransaction tx, string collection, int stopAfter, Counters counters, CancellationToken token)
{
    var result = new List<StorageDocument>(); long cursor = 0;
    while (result.Count < stopAfter)
    {
        counters.Queries++;
        IReadOnlyList<StorageDocument> page = await tx.QueryAsync(collection, new StorageQuery(
            [new("target", StorageComparison.Equal, StorageScalar.From(Target)), new("generation", StorageComparison.GreaterThan, StorageScalar.From(cursor))],
            [new("generation"), new("$id")], PageSize), token);
        if (page.Count == 0) break;
        int take = Math.Min(page.Count, stopAfter - result.Count);
        result.AddRange(page.Take(take));
        cursor = (long)page[take - 1].IndexedFields["generation"].Value;
        if (take < page.Count || page.Count < PageSize) break;
    }
    return result;
}

async Task<List<StorageDocument>> QueryOrdinal(IStorageTransaction tx, string collection, int stopAfter, Counters counters, CancellationToken token)
{
    counters.Queries++;
    IReadOnlyList<StorageDocument> page = await tx.QueryAsync(collection, new StorageQuery(
        [new("target", StorageComparison.Equal, StorageScalar.From(Target))], [new("ordinal"), new("$id")], stopAfter), token);
    return page.ToList();
}

async Task<StateEvidence> InspectSeedStateAsync(ITransactionalDocumentStore store, int rows)
{
    StorageResult<StorageCommit<StateEvidence>> inspect = await store.ExecuteAsync(new StorageTransactionRequest<StateEvidence>(partition, $"inspect-seed-{rows}", async (tx, token) =>
    {
        await VerifySingleton(tx, Boundary, "active", BoundaryPayload(), token);
        await VerifySingleton(tx, ProviderState, "state", ProviderStatePayload(), token);
        for (int ordinal = 0; ordinal < 4; ordinal++) await VerifySingleton(tx, ProviderSlots, $"slot/{ordinal}", ProviderSlotPayload(ordinal, ordinal == 3 && HasBoundSlot(), rows), token);
        await VerifySingleton(tx, TargetFence, Target, AvailableFencePayload(rows), token);
        await VerifySingleton(tx, Samples, Target, RetainedSamplePayload(), token);
        await VerifySingleton(tx, Heads, Target, RetainedHeadPayload(rows), token);
        byte[] requiredPayload = [];
        byte[] mirrorPayload = [];
        if (IsRetirementCase())
        {
            StorageDocument required = await VerifySingleton(tx, RequiredIntents, Target, RequiredIntentPayload(rows), token);
            StorageDocument mirror = await VerifySingleton(tx, Mirrors, "provider", MirrorPredecessorPayload(), token);
            requiredPayload = required.Payload.ToArray();
            mirrorPayload = mirror.Payload.ToArray();
        }
        else
        {
            await VerifyEmpty(tx, RequiredIntents, token);
            await VerifyEmpty(tx, Mirrors, token);
        }
        await VerifyGenerationFamily(tx, RawRecords, rows, generation => RawRecordPayload(generation), token);
        await VerifyGenerationFamily(tx, Manifests, rows, generation => ManifestPayload(generation), token);
        await VerifyGenerationFamily(tx, AppendReceipts, rows, generation => Generation(generation).Receipt, token);
        await VerifyD3Family(tx, SeedD3State(), token);
        await VerifyEmpty(tx, RetirementEvidence, token); await VerifyEmpty(tx, RetirementReceipts, token); await VerifyEmpty(tx, SampleEvictionReceipts, token);
        string logical = await LogicalStateSha256Async(tx, token);
        VerifyCondition(logical == immutableSeedRootSha256, "verify-logical-fixture-root");
        return new StateEvidence(logical, requiredPayload, mirrorPayload);
    }));
    Require(inspect.IsSuccess, $"inspect {inspect.Category}/{inspect.DiagnosticCode}");
    return inspect.Value!.Value;
}

async Task<FinalState> InspectAsync(ITransactionalDocumentStore store, int rows)
{
    if (caseName is "limit" or "corrupt")
    {
        StateEvidence unchanged = await InspectSeedStateAsync(store, rows);
        Require(expectedInitialStateSha256 is not null && unchanged.LogicalStateSha256 == expectedInitialStateSha256, "byte-identical logical state");
        return new FinalState(rows, false, false, false, false, unchanged.LogicalStateSha256);
    }
    StorageResult<StorageCommit<FinalState>> inspect = await store.ExecuteAsync(new StorageTransactionRequest<FinalState>(partition, $"inspect-final-{rows}", async (tx, token) =>
    {
        await VerifySingleton(tx, Boundary, "active", BoundaryPayload(), token);
        for (int ordinal = 0; ordinal < 3; ordinal++) await VerifySingleton(tx, ProviderSlots, $"slot/{ordinal}", ProviderSlotPayload(ordinal, false, rows), token);
        if (caseName == "append")
        {
            await VerifySingleton(tx, ProviderState, "state", ProviderStatePayload(), token);
            await VerifySingleton(tx, ProviderSlots, "slot/3", ProviderSlotPayload(3, true, rows), token);
            await VerifySingleton(tx, TargetFence, Target, AvailableFencePayload(rows), token);
            await VerifySingleton(tx, Samples, Target, RetainedSamplePayload(), token);
            await VerifySingleton(tx, Heads, Target, RetainedHeadPayload(CandidateLimit), token);
            await VerifyEmpty(tx, RequiredIntents, token);
            await VerifyEmpty(tx, Mirrors, token);
            await VerifyGenerationFamily(tx, RawRecords, CandidateLimit, generation => RawRecordPayload(generation), token);
            await VerifyGenerationFamily(tx, Manifests, CandidateLimit, generation => ManifestPayload(generation), token);
            await VerifyGenerationFamily(tx, AppendReceipts, CandidateLimit, generation => Generation(generation).Receipt, token);
            await VerifyD3Family(tx, "accepted", token);
            await VerifyEmpty(tx, RetirementEvidence, token); await VerifyEmpty(tx, RetirementReceipts, token); await VerifyEmpty(tx, SampleEvictionReceipts, token);
            return new FinalState(CandidateLimit, false, false, false, false, await LogicalStateSha256Async(tx, token));
        }
        byte[] recordRoot = ExpectedRecordSetRoot(rows);
        byte[] retainedHead = RetainedHeadPayload(rows);
        byte[] evidence = RetirementEvidencePayload(rows, recordRoot, retainedHead);
        byte[] evictedHead = EvictedHeadPayload(rows, retainedHead);
        byte[] originalSample = RetainedSamplePayload();
        byte[] sample = Candidate("fdrs-sample-evicted-v1", 1, Target, Machine, rows, FixedUtc(), Hash32(originalSample), Hash32(evidence));
        byte[] sampleReceipt = Candidate("fdrs-sample-eviction-receipt-v1", 1, Target, Hash32(sample), FixedUtc());
        byte[] receipt = RetirementReceiptPayload(rows, Hash32(evidence), Hash32(evictedHead), Hash32(sampleReceipt));
        byte[] retiredState = Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_854_000_000L, FixedUtc(), Hash32(ProviderStatePayload()), Hash32(receipt));
        byte[] retiredFence = Candidate("fdrs-annotation-target-fence-v1", 1, Target, "retired", RetirementIntentId(rows), Hash32(RequiredIntentPayload(rows)), Hash32(receipt), FixedUtc());
        byte[] covered = CoveredPayload(rows, RequiredIntentPayload(rows), evidence, receipt, MirrorPredecessorPayload());
        byte[] nextMirror = CoveredMirrorPayload(covered, RequiredIntentPayload(rows), evidence, receipt, MirrorPredecessorPayload());
        await VerifySingleton(tx, ProviderState, "state", retiredState, token);
        await VerifySingleton(tx, ProviderSlots, "slot/3", ProviderSlotPayload(3, true, rows), token);
        await VerifySingleton(tx, TargetFence, Target, retiredFence, token);
        await VerifySingleton(tx, Samples, Target, sample, token);
        await VerifySingleton(tx, Heads, Target, evictedHead, token);
        await VerifySingleton(tx, RequiredIntents, Target, RequiredIntentPayload(rows), token);
        await VerifySingleton(tx, Mirrors, "provider", nextMirror, token);
        await VerifyGenerationFamily(tx, RawRecords, 0, generation => RawRecordPayload(generation), token);
        await VerifyGenerationFamily(tx, Manifests, rows, generation => ManifestPayload(generation), token);
        await VerifyGenerationFamily(tx, AppendReceipts, rows, generation => Generation(generation).Receipt, token);
        await VerifyD3Family(tx, rows == 0 ? "virgin" : "accepted", token);
        await VerifySingleton(tx, RetirementEvidence, Target, evidence, token);
        await VerifySingleton(tx, RetirementReceipts, Target, receipt, token);
        await VerifySingleton(tx, SampleEvictionReceipts, Target, sampleReceipt, token);
        return new FinalState(0, true, true, true, true, await LogicalStateSha256Async(tx, token));
    }));
    Require(inspect.IsSuccess, $"inspect {inspect.Category}/{inspect.DiagnosticCode}");
    return inspect.Value!.Value;
}

async Task<StorageDocument> VerifySingleton(IStorageTransaction tx, string collection, string id, byte[] expected, CancellationToken token)
{
    StorageDocument document = await tx.GetAsync(collection, id, token) ?? throw new StorageOperationException(StorageResultCategory.Corruption, $"verify-missing-{collection}-{id}");
    VerifyCondition(document.Id == id, $"verify-id-{collection}-{id}");
    VerifyCondition(document.IndexedFields.Count == 0, $"verify-index-map-empty-{collection}-{id}");
    VerifyCondition(document.Payload.Span.SequenceEqual(expected), $"verify-payload-{collection}-{id}-v{document.Version}-{document.Payload.Length}-{Convert.ToHexString(SHA256.HashData(document.Payload.Span))[..8]}-{expected.Length}-{Convert.ToHexString(SHA256.HashData(expected))[..8]}");
    return document;
}
async Task VerifyGenerationFamily(IStorageTransaction tx, string collection, int expectedCount, Func<int, byte[]> payload, CancellationToken token)
{
    IReadOnlyList<StorageDocument> documents = await tx.QueryAsync(collection, allRows, token);
    VerifyCondition(documents.Count == expectedCount, $"verify-count-{collection}-{documents.Count}-{expectedCount}");
    for (int generation = 1; generation <= expectedCount; generation++)
    {
        StorageDocument document = documents[generation - 1];
        VerifyCondition(document.Id.EndsWith(generation.ToString("D4", System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal), $"verify-order-{collection}-{generation}");
        VerifyCondition(document.Payload.Span.SequenceEqual(payload(generation)), $"verify-payload-{collection}-{generation}");
    }
}
async Task VerifyD3Family(IStorageTransaction tx, string state, CancellationToken token)
{
    IReadOnlyList<StorageDocument> documents = await tx.QueryAsync(D3Evidence, allRows, token);
    int[] expectedOrdinals = D3Ordinals(state).ToArray();
    VerifyCondition(documents.Count == expectedOrdinals.Length, "verify-count-d3");
    foreach (int ordinal in expectedOrdinals)
    {
        StorageDocument? document = documents.SingleOrDefault(value => value.Id == $"d3-{ordinal:D2}");
        VerifyCondition(document is not null, $"verify-id-d3-{ordinal}");
        RequireExactD3Document(document!, ordinal, state, "verify");
    }
    await VerifySingleton(tx, D3Ledger, "current", D3LedgerPayload(state), token);
    await VerifySingleton(tx, D3Pointer, "state", D3PointerPayload(state), token);
}
async Task VerifyEmpty(IStorageTransaction tx, string collection, CancellationToken token) =>
    VerifyCondition((await tx.QueryAsync(collection, allRows, token)).Count == 0, $"verify-empty-{collection}");
void VerifyCondition(bool condition, string code) { if (!condition) throw new StorageOperationException(StorageResultCategory.Corruption, code); }

async Task<string> LogicalStateSha256Async(IStorageTransaction tx, CancellationToken token)
{
    using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    foreach (StorageCollectionDefinition definition in schema.OrderBy(value => value.Name, StringComparer.Ordinal))
    {
        Hash(hash, Encoding.UTF8.GetBytes(definition.Name));
        IReadOnlyList<StorageDocument> documents = await tx.QueryAsync(definition.Name, allRows, token);
        foreach (StorageDocument document in documents.OrderBy(value => value.Id, StringComparer.Ordinal))
            AppendLogicalDocument(hash, document);
    }
    return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
}
string ExpectedSeedLogicalSha256(int rows)
{
    Dictionary<string, List<StorageDocument>> expected = schema.ToDictionary(value => value.Name, _ => new List<StorageDocument>(), StringComparer.Ordinal);
    expected[Boundary].Add(StorageDocument.Create("active", BoundaryPayload()));
    expected[ProviderState].Add(StorageDocument.Create("state", ProviderStatePayload()));
    for (int ordinal = 0; ordinal < 4; ordinal++) expected[ProviderSlots].Add(StorageDocument.Create($"slot/{ordinal}", ProviderSlotPayload(ordinal, ordinal == 3 && HasBoundSlot(), rows)));
    expected[TargetFence].Add(StorageDocument.Create(Target, AvailableFencePayload(rows)));
    expected[Samples].Add(StorageDocument.Create(Target, RetainedSamplePayload()));
    expected[Heads].Add(StorageDocument.Create(Target, RetainedHeadPayload(rows)));
    if (IsRetirementCase())
    {
        expected[RequiredIntents].Add(StorageDocument.Create(Target, RequiredIntentPayload(rows)));
        expected[Mirrors].Add(StorageDocument.Create("provider", MirrorPredecessorPayload()));
    }
    for (int generation = 1; generation <= rows; generation++)
    {
        expected[RawRecords].Add(Doc($"raw-{generation:D4}", RawRecordPayload(generation), generation));
        expected[Manifests].Add(Doc($"manifest-{generation:D4}", ManifestPayload(generation), generation));
        expected[AppendReceipts].Add(Doc($"receipt-{generation:D4}", Generation(generation).Receipt, generation));
    }
    foreach (int ordinal in SeedD3Ordinals())
        expected[D3Evidence].Add(StorageDocument.Create($"d3-{ordinal:D2}", D3Payload(ordinal, SeedD3State()), [new("target", StorageScalar.From(Target)), new("ordinal", StorageScalar.From((long)ordinal))]));
    expected[D3Pointer].Add(StorageDocument.Create("state", D3PointerPayload()));
    expected[D3Ledger].Add(StorageDocument.Create("current", D3LedgerPayload()));
    using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    foreach ((string collection, List<StorageDocument> documents) in expected.OrderBy(value => value.Key, StringComparer.Ordinal))
    {
        Hash(hash, Encoding.UTF8.GetBytes(collection));
        foreach (StorageDocument document in documents.OrderBy(value => value.Id, StringComparer.Ordinal)) AppendLogicalDocument(hash, document);
    }
    return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
}
void AppendLogicalDocument(IncrementalHash hash, StorageDocument document)
{
    Hash(hash, Encoding.UTF8.GetBytes(document.Id)); Hash(hash, document.Payload.Span);
    foreach ((string name, StorageScalar scalar) in document.IndexedFields.OrderBy(value => value.Key, StringComparer.Ordinal))
    {
        Hash(hash, Encoding.UTF8.GetBytes(name)); Hash(hash, ScalarCanonicalBytes(scalar));
    }
}
byte[] ScalarCanonicalBytes(StorageScalar scalar) => Encoding.UTF8.GetBytes($"{scalar.Kind}:{scalar.Value}");
FileEvidence ReadFileEvidence(string filePath)
{
    using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    return new FileEvidence(stream.Length, Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant());
}

FixtureTotals ExpectedFixtureTotals(int rows)
{
    int documents = 11 + (IsRetirementCase() ? 2 : 0) + SeedD3Ordinals().Count() + (3 * rows);
    long bytes =
        BoundaryPayload().Length + ProviderStatePayload().Length +
        Enumerable.Range(0, 4).Sum(i => ProviderSlotPayload(i, i == 3 && HasBoundSlot(), rows).Length) +
        AvailableFencePayload(rows).Length + RetainedSamplePayload().Length +
        RetainedHeadPayload(rows).Length +
        (IsRetirementCase() ? RequiredIntentPayload(rows).Length + MirrorPredecessorPayload().Length : 0) +
        SeedD3Ordinals().Sum(i => D3Payload(i, SeedD3State()).Length) +
        D3PointerPayload().Length + D3LedgerPayload().Length;
    for (int generation = 1; generation <= rows; generation++)
    {
        byte[] raw = RawRecordPayload(generation);
        byte[] manifest = ManifestPayload(generation);
        bytes += raw.Length + manifest.Length + AppendReceiptPayload(generation, raw, manifest).Length;
    }
    return new FixtureTotals(documents, bytes);
}

void InitializeD4vLog(string logPath, byte[] required, byte[] predecessor)
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(logPath))!);
    byte[] predecessorFrame = PredecessorFramePayload(predecessor);
    byte[] requiredFrame = RequiredFramePayload(required, predecessor, predecessorFrame);
    using var stream = new FileStream(logPath, FileMode.Create, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough);
    WriteFrame(stream, predecessorFrame);
    WriteFrame(stream, requiredFrame);
    stream.Flush(flushToDisk: true);
    Require(ReadD4vFrames(logPath) is { Count: 2 } frames &&
        frames[0].AsSpan().SequenceEqual(predecessorFrame) && frames[1].AsSpan().SequenceEqual(requiredFrame),
        "D4V predecessor/Required durability");
}

byte[] PredecessorFramePayload(ReadOnlySpan<byte> predecessor) => Candidate(
    "fdrs-retirement-checkpoint-predecessor-v1", 1, D4vAuthority(), D4vProviderScope(), D4vInstance(), D4vContinuityEpoch(),
    PredecessorCheckpointGeneration(), Hash32(predecessor), PredecessorCheckpoint(), PredecessorRoot(), PredecessorTransitionCount());

byte[] RequiredFramePayload(ReadOnlySpan<byte> required, ReadOnlySpan<byte> predecessor, ReadOnlySpan<byte> predecessorFrame)
{
    HashValue cumulativeRoot = RequiredCumulativeRoot(required);
    return Candidate("fdrs-retirement-checkpoint-required-v1", 1, D4vAuthority(), D4vProviderScope(), D4vInstance(),
        D4vContinuityEpoch(), RetirementOrdinal(), RetirementIntentId(count), Hash32(required), Hash32(predecessor),
        RequiredCheckpointGeneration(), Hash32(predecessorFrame), PredecessorRoot(), PredecessorTransitionCount(),
        cumulativeRoot, RequiredTransitionCount(),
        Hash32(Candidate("fdrs-required-frame-auth-v1", 1, RetirementOrdinal(), RequiredCheckpointGeneration(),
            Hash32(required), Hash32(predecessorFrame), cumulativeRoot, RequiredTransitionCount())));
}

async Task<PhaseResult> MeasurePhaseAsync(
    Func<Task<bool>> action,
    string name,
    double deadlineMilliseconds,
    long acceptanceMemoryBytes,
    long hardMemoryBytes = 0,
    Func<PhaseOperationEvidence>? evidence = null)
{
    ForceCompactGc();
    var nativeLedger = new NativeOwnershipLedger();
    Process process = Process.GetCurrentProcess(); process.Refresh();
    long baselineManaged = GC.GetTotalMemory(false), baselinePrivate = process.PrivateMemorySize64, baselineWorking = process.WorkingSet64;
    long configuredProcessMemoryLimit = hardMemoryBytes == 0 ? 0 : checked(baselinePrivate + hardMemoryBytes);
    using NativeJob phaseJob = NativeJob.CreateAndAssignCurrentProcess(configuredProcessMemoryLimit == 0 ? null : checked((ulong)configuredProcessMemoryLimit));
    bool hardLimitVerified = hardMemoryBytes == 0 ||
        phaseJob.ProcessMemoryLimitEnabled && phaseJob.ConfiguredProcessMemoryLimitBytes == checked((ulong)configuredProcessMemoryLimit);
    if (!hardLimitVerified)
        throw new InvalidOperationException($"{name} hard-memory boundary could not be installed and verified");
    long peakManaged = baselineManaged, peakPrivate = baselinePrivate, peakWorking = baselineWorking;
    using var cts = new CancellationTokenSource();
    Task managedSampler = Task.Run(() =>
    {
        Thread.CurrentThread.Priority = ThreadPriority.Highest;
        while (!cts.IsCancellationRequested)
        {
            UpdatePeak(ref peakManaged, GC.GetTotalMemory(false));
            Thread.SpinWait(32);
        }
    });
    Task osSampler = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                cts.Token.ThrowIfCancellationRequested(); process.Refresh();
                UpdatePeak(ref peakPrivate, process.PrivateMemorySize64);
                UpdatePeak(ref peakWorking, process.WorkingSet64);
                await Task.Delay(1, cts.Token);
            }
        }
        catch (OperationCanceledException) { }
    });
    var timer = Stopwatch.StartNew();
    bool verified = false;
    Exception? actionFailure = null;
    try { verified = await action(); }
    catch (Exception exception) { actionFailure = exception; }
    finally
    {
        timer.Stop();
        cts.Cancel();
        try { await Task.WhenAll(managedSampler, osSampler); }
        catch (Exception samplerFailure) { actionFailure ??= samplerFailure; }
        process.Refresh();
    }
    long managedDelta = Math.Max(0, peakManaged - baselineManaged);
    long privateDelta = Math.Max(0, peakPrivate - baselinePrivate);
    long workingDelta = Math.Max(0, peakWorking - baselineWorking);
    long jobCommitPeak = checked((long)phaseJob.PeakProcessMemoryUsed);
    long jobCommitDelta = Math.Max(0, jobCommitPeak - baselinePrivate);
    long memory = new[] { managedDelta, privateDelta, workingDelta, jobCommitDelta, nativeLedger.PeakBytes }.Max();
    PhaseOperationEvidence operation = evidence?.Invoke() ?? PhaseOperationEvidence.Empty;
    var phase = new PhaseResult(
        Math.Round(timer.Elapsed.TotalMilliseconds, 3), memory, managedDelta, privateDelta, workingDelta,
        jobCommitPeak, jobCommitDelta, nativeLedger.PeakBytes, hardMemoryBytes, configuredProcessMemoryLimit,
        hardLimitVerified, operation.LiteDbFileEntryLength, operation.LiteDbFileExitLength,
        operation.Queries, operation.PointReads, operation.Writes, operation.Deletes, operation.LogicalBytes,
        verified && actionFailure is null);

    string? diagnostic = actionFailure switch
    {
        OutOfMemoryException => "phase-memory-hard-limit-v1",
        not null => "phase-action-failure-v1",
        _ when !verified => "phase-verification-failure-v1",
        _ when timer.Elapsed.TotalMilliseconds > deadlineMilliseconds => "phase-deadline-limit-v1",
        _ when hardMemoryBytes > 0 && memory > hardMemoryBytes => "phase-memory-hard-limit-v1",
        _ when memory > acceptanceMemoryBytes => "phase-memory-acceptance-limit-v1",
        _ when nativeLedger.CurrentBytes != 0 => "phase-native-ledger-leak-v1",
        _ => null,
    };
    if (diagnostic is not null)
    {
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            record_type = "phase_failure",
            phase = name,
            failure_category = diagnostic == "phase-memory-hard-limit-v1" ? "hard-stop" : "proof-failure",
            diagnostic,
            exception = actionFailure?.GetType().Name,
            exception_message = actionFailure?.Message,
            elapsed_ms = phase.ElapsedMilliseconds,
            authoritative_memory_bytes = phase.MemoryBytes,
            acceptance_memory_bytes = acceptanceMemoryBytes,
            hard_memory_bytes = hardMemoryBytes,
            managed_live_delta_bytes = phase.ManagedLiveDeltaBytes,
            private_delta_bytes = phase.PrivateDeltaBytes,
            working_set_delta_bytes = phase.WorkingSetDeltaBytes,
            job_commit_peak_bytes = phase.JobCommitPeakBytes,
            job_commit_delta_bytes = phase.JobCommitDeltaBytes,
            native_owned_peak_bytes = phase.NativeOwnedPeakBytes,
            configured_process_memory_limit_bytes = phase.ConfiguredProcessMemoryLimitBytes,
            job_hard_limit_verified = phase.JobHardLimitVerified,
            litedb_file_entry_length = phase.LiteDbFileEntryLength,
            litedb_file_exit_length = phase.LiteDbFileExitLength,
            phase.Queries,
            phase.PointReads,
            phase.Writes,
            phase.Deletes,
            logical_bytes = phase.LogicalBytes,
        }));
        Console.Out.Flush();
        throw new InvalidOperationException($"{name} failed: {diagnostic}", actionFailure);
    }
    return phase with { Verified = true };
}

PhaseResult EmptyPhaseResult() => new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, null, null, 0, 0, 0, 0, 0, true);

void WriteFrame(Stream stream, byte[] payload)
{
    Span<byte> length = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(length, payload.Length);
    stream.Write(length); stream.Write(payload); stream.Write(SHA256.HashData(payload));
}
async Task WriteFrameAsync(Stream stream, byte[] payload)
{
    byte[] length = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(length, payload.Length);
    await stream.WriteAsync(length); await stream.WriteAsync(payload); await stream.WriteAsync(SHA256.HashData(payload));
}
IReadOnlyList<byte[]> ReadD4vFrames(string logPath)
{
    var frames = new List<byte[]>();
    using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    Span<byte> lengthBytes = stackalloc byte[4];
    while (stream.Position < stream.Length)
    {
        Require(stream.Read(lengthBytes) == 4, "D4V frame length");
        int length = BinaryPrimitives.ReadInt32BigEndian(lengthBytes);
        Require(length is > 0 and <= 4096, "D4V frame bound");
        byte[] payload = new byte[length]; stream.ReadExactly(payload);
        byte[] expected = new byte[32]; stream.ReadExactly(expected);
        Require(SHA256.HashData(payload).AsSpan().SequenceEqual(expected), "D4V frame hash");
        frames.Add(payload);
    }
    return frames;
}

async Task<CoveredResult> FinalizeCoveredAsync(int rows, string logPath, byte[] required, byte[] evidence, byte[] receipt, byte[] predecessor)
{
    byte[] covered = CoveredPayload(rows, required, evidence, receipt, predecessor);
    Require(covered.Length <= 4096, "covered envelope bound");
    PhaseResult phase = await MeasurePhaseAsync(async () =>
    {
        IReadOnlyList<byte[]> before = ReadD4vFrames(logPath);
        byte[] expectedPredecessor = PredecessorFramePayload(predecessor);
        byte[] expectedRequired = RequiredFramePayload(required, predecessor, expectedPredecessor);
        Require(before.Count == 2 && before[0].AsSpan().SequenceEqual(expectedPredecessor) && before[1].AsSpan().SequenceEqual(expectedRequired), "D4V predecessor/Required frames");
        await using (var stream = new FileStream(logPath, FileMode.Append, FileAccess.Write, FileShare.Read,
            4096, FileOptions.WriteThrough | FileOptions.Asynchronous))
        {
            await WriteFrameAsync(stream, covered);
            await stream.FlushAsync();
            stream.Flush(flushToDisk: true);
        }
        IReadOnlyList<byte[]> after = ReadD4vFrames(logPath);
        Require(after.Count == 3 && after[0].AsSpan().SequenceEqual(before[0]) && after[1].AsSpan().SequenceEqual(before[1]) && after[2].AsSpan().SequenceEqual(covered), "durable Covered append");
        return true;
    }, "Covered append", CoveredDeadlineMilliseconds, CoveredMemoryAcceptanceBytes);
    return new CoveredResult(covered, phase);
}

async Task<PhaseResult> FinalizeMirrorAsync(ITransactionalDocumentStore store, int rows, string logPath, byte[] covered)
{
    ProviderCounters phaseCounters = new();
    long? liteDbFileEntryLength = client is null ? new FileInfo(path).Length : null;
    return await MeasurePhaseAsync(async () =>
    {
        IReadOnlyList<byte[]> frames = ReadD4vFrames(logPath);
        Require(frames.Count == 3 && frames[2].AsSpan().SequenceEqual(covered), "verified external Covered frame");
        StorageResult<StorageCommit<bool>> result = await store.ExecuteAsync(
            new StorageTransactionRequest<bool>(partition, $"mirror-covered-{rows}", async (inner, token) =>
        {
            IStorageTransaction tx = new CountingStorageTransaction(inner, phaseCounters);
            StorageDocument required = await tx.GetAsync(RequiredIntents, Target, token)
                ?? throw new InvalidOperationException("required intent missing");
            StorageDocument evidence = await tx.GetAsync(RetirementEvidence, Target, token)
                ?? throw new InvalidOperationException("retirement evidence missing");
            StorageDocument receipt = await tx.GetAsync(RetirementReceipts, Target, token)
                ?? throw new InvalidOperationException("retirement receipt missing");
            StorageDocument mirror = await tx.GetAsync(Mirrors, "provider", token)
                ?? throw new InvalidOperationException("checkpoint mirror missing");

            byte[] nextMirror = CoveredMirrorPayload(covered, required.Payload.Span, evidence.Payload.Span, receipt.Payload.Span, mirror.Payload.Span);
            Require(nextMirror.Length <= 4096, "mirror envelope bound");
            return await tx.ReplaceAsync(Mirrors, mirror with { Payload = nextMirror }, mirror.Version, token);
        }));
        Require(result.IsSuccess && result.Value!.Value, $"covered mirror result {result.Category}/{result.DiagnosticCode}");
        Require(phaseCounters.Queries == 0 && phaseCounters.PointReads == 4 && phaseCounters.Writes == 1 && phaseCounters.Deletes == 0, "mirror operation ceilings");
        Require(phaseCounters.LogicalBytes <= 16 * 1024, "mirror transaction-byte ceiling");
        return true;
    }, "mirror update", MirrorDeadlineMilliseconds, MirrorMemoryAcceptanceBytes, MirrorMemoryHardBytes,
        () => new PhaseOperationEvidence(
            phaseCounters.Queries, phaseCounters.PointReads, phaseCounters.Writes, phaseCounters.Deletes,
            phaseCounters.LogicalBytes, liteDbFileEntryLength, client is null ? new FileInfo(path).Length : null));
}

async Task<PhaseResult> FinalizeD3AcceptedAsync(ITransactionalDocumentStore store, bool expectIndexDriftFailure = false)
{
    return await MeasurePhaseAsync(async () =>
    {
        ProviderCounters phaseCounters = new();
        StorageResult<StorageCommit<bool>> result = await store.ExecuteAsync(
            new StorageTransactionRequest<bool>(partition, "d3-finalize-accepted", async (inner, token) =>
        {
            IStorageTransaction tx = new CountingStorageTransaction(inner, phaseCounters);
            var pending = new StorageDocument[D3FinalRows];
            for (int ordinal = 0; ordinal < D3FinalRows; ordinal++)
            {
                pending[ordinal] = await tx.GetAsync(D3Evidence, $"d3-{ordinal:D2}", token)
                    ?? throw new InvalidOperationException($"pending D3 row {ordinal} missing");
                RequireExactD3Document(pending[ordinal], ordinal, "pending", "terminalize");
            }
            StorageDocument header = pending[0];
            StorageDocument currentAttempt = pending[32];
            StorageDocument quiescence = pending[33];
            StorageDocument ledger = await tx.GetAsync(D3Ledger, "current", token) ?? throw new InvalidOperationException("D3 ledger missing");
            StorageDocument pointer = await tx.GetAsync(D3Pointer, "state", token) ?? throw new InvalidOperationException("D3 pointer missing");
            Require(ledger.Id == "current" && ledger.IndexedFields.Count == 0, "D3 pending ledger identity/index map");
            Require(pointer.Id == "state" && pointer.IndexedFields.Count == 0, "D3 pending pointer identity/index map");
            Require(ledger.Payload.Span.SequenceEqual(D3LedgerPayload("pending")), "D3 pending ledger must attest the complete graph");
            Require(pointer.Payload.Span.SequenceEqual(D3PointerPayload("pending")), "D3 pending pointer must attest the complete graph");
            Require(await tx.ReplaceAsync(D3Evidence, currentAttempt with { Payload = D3Payload(32, "accepted") }, currentAttempt.Version, token), "D3 attempt 32 accepted");
            Require(await tx.ReplaceAsync(D3Evidence, header with { Payload = D3Payload(0, "accepted") }, header.Version, token), "D3 header accepted");
            Require(await tx.ReplaceAsync(D3Evidence, quiescence with { Payload = D3Payload(33, "accepted") }, quiescence.Version, token), "D3 quiescence accepted");
            Require(await tx.ReplaceAsync(D3Ledger, ledger with { Payload = D3LedgerPayload("accepted") }, ledger.Version, token), "D3 ledger accepted");
            Require(await tx.ReplaceAsync(D3Pointer, pointer with { Payload = D3PointerPayload("accepted") }, pointer.Version, token), "D3 pointer accepted");
            return true;
        }));
        if (expectIndexDriftFailure)
        {
            Require(!result.IsSuccess && result.Category == StorageResultCategory.Corruption &&
                result.DiagnosticCode == D3IndexIdentityDiagnostic,
                $"D3 index drift must fail as {StorageResultCategory.Corruption}/{D3IndexIdentityDiagnostic}; observed {result.Category}/{result.DiagnosticCode}");
            Require(phaseCounters.Writes == 0 && phaseCounters.Deletes == 0, "D3 index drift must fail before writes");
            return true;
        }
        Require(result.IsSuccess && result.Value!.Value, $"D3 finalize result {result.Category}/{result.DiagnosticCode}");
        Require(phaseCounters.Queries == 0 && phaseCounters.PointReads == 36 && phaseCounters.Writes == 5 && phaseCounters.Deletes == 0, "D3 terminalization operation ceilings");
        Require(phaseCounters.LogicalBytes <= 1024 * 1024, "D3 terminalization transaction-byte ceiling");
        return true;
    }, "D3 terminalization", D3DeadlineMilliseconds, D3MemoryAcceptanceBytes);
}

async Task<D3IndexDriftProbeResult> VerifyD3IndexDriftZeroWriteAsync(ITransactionalDocumentStore store)
{
    const int driftOrdinal = 17;
    StorageResult<StorageCommit<bool>> drift = await store.ExecuteAsync(
        new StorageTransactionRequest<bool>(partition, "d3-index-drift-fixture", async (tx, token) =>
    {
        StorageDocument document = await tx.GetAsync(D3Evidence, $"d3-{driftOrdinal:D2}", token)
            ?? throw new InvalidOperationException("D3 drift row missing");
        StorageDocument altered = document with
        {
            IndexedFields = new Dictionary<string, StorageScalar>(StringComparer.Ordinal)
            {
                ["target"] = StorageScalar.From(Target + "-drift"),
                ["ordinal"] = StorageScalar.From((long)driftOrdinal),
            },
        };
        return await tx.ReplaceAsync(D3Evidence, altered, document.Version, token);
    }));
    Require(drift.IsSuccess && drift.Value!.Value, "D3 index-drift fixture mutation");

    string before = await ReadLogicalStateSha256Async(store);
    await FinalizeD3AcceptedAsync(store, expectIndexDriftFailure: true);
    string after = await ReadLogicalStateSha256Async(store);
    Require(after == before, "D3 index drift terminalization must preserve byte-identical logical state");

    StorageResult<StorageCommit<bool>> inspect = await store.ExecuteAsync(
        new StorageTransactionRequest<bool>(partition, "d3-index-drift-inspect", async (tx, token) =>
    {
        StorageDocument document = await tx.GetAsync(D3Evidence, $"d3-{driftOrdinal:D2}", token)
            ?? throw new InvalidOperationException("D3 drift row missing after blocked terminalization");
        Require(document.Id == $"d3-{driftOrdinal:D2}" && document.Payload.Span.SequenceEqual(D3Payload(driftOrdinal, "pending")),
            "D3 drift row identity/payload preserved");
        Require(document.IndexedFields.Count == 2 &&
            document.IndexedFields.TryGetValue("target", out StorageScalar driftTarget) &&
            driftTarget.Equals(StorageScalar.From(Target + "-drift")) &&
            document.IndexedFields.TryGetValue("ordinal", out StorageScalar driftOrdinalValue) &&
            driftOrdinalValue.Equals(StorageScalar.From((long)driftOrdinal)),
            "D3 drift index map preserved after blocked terminalization");
        return true;
    }));
    Require(inspect.IsSuccess && inspect.Value!.Value, "D3 index-drift final inspection");
    return new D3IndexDriftProbeResult(StorageResultCategory.Corruption, D3IndexIdentityDiagnostic, after);
}

async Task<string> ReadLogicalStateSha256Async(ITransactionalDocumentStore store)
{
    StorageResult<StorageCommit<string>> state = await store.ExecuteAsync(
        new StorageTransactionRequest<string>(partition, "logical-state-sha256", async (tx, token) =>
            await LogicalStateSha256Async(tx, token)));
    Require(state.IsSuccess, $"logical state read {state.Category}/{state.DiagnosticCode}");
    return state.Value!.Value;
}

void RequireExactD3Document(StorageDocument document, int ordinal, string state, string phase)
{
    Require(document.Id == $"d3-{ordinal:D2}", $"{phase} D3 row {ordinal} ID");
    Require(document.Payload.Span.SequenceEqual(D3Payload(ordinal, state)), $"{phase} D3 row {ordinal} payload");
    RequireD3IndexIdentity(document.IndexedFields.Count == 2);
    RequireD3IndexIdentity(document.IndexedFields.TryGetValue("target", out StorageScalar target) && target.Equals(StorageScalar.From(Target)));
    RequireD3IndexIdentity(document.IndexedFields.TryGetValue("ordinal", out StorageScalar indexedOrdinal) && indexedOrdinal.Equals(StorageScalar.From((long)ordinal)));
}

void RequireD3IndexIdentity(bool condition)
{
    if (!condition) throw new StorageOperationException(StorageResultCategory.Corruption, D3IndexIdentityDiagnostic);
}

StorageDocument Doc(string id, byte[] payload, int generation) => StorageDocument.Create(id, payload,
    [new("target", StorageScalar.From(Target)), new("generation", StorageScalar.From((long)generation))]);

byte[] RawRecordPayload(int generation)
{
    Guid annotationId = DeterministicGuid(generation);
    Guid recordId = DeterministicVersion7Guid(generation);
    var annotation = new EventAnnotation(annotationId, Machine, long.MaxValue - 1000, new string('u', 128), new string('s', 128), FixedUtc().AddTicks(generation), string.Concat(Enumerable.Repeat("\U0010FFFF", 512)), generation == 1 ? null : DeterministicGuid(generation - 1));
    var draft = new FdrsRecordDraft(Machine, annotation.CreatedUtc, new SourceComponent(new string('c', 128), new string('v', 64)), new EventAnnotationAddedPayload(annotation), new string('u', 128), new string('s', 128), "sha256:" + new string('f', 64));
    return FdrsJsonCodec.Serialize(FdrsPersistenceBoundary.CommitDraft(draft, recordId, annotation.CreatedUtc.AddTicks(1)));
}

GenerationFixture Generation(int generation)
{
    if (generation <= 0) throw new ArgumentOutOfRangeException(nameof(generation));
    if (generationCache.TryGetValue(generation, out GenerationFixture? cached)) return cached;
    byte[] raw = RawRecordPayload(generation);
    HashValue previousChain = generation == 1 ? ZeroChainSentinel() : Generation(generation - 1).ChainHash;
    HashValue rawHash = Hash32(raw);
    byte[] core = Candidate("fdrs-annotation-manifest-core-v1", 1, HeadKeyHash(), Target, generation,
        DeterministicGuid(generation), generation == 1 ? null : DeterministicGuid(generation - 1),
        DeterministicVersion7Guid(generation), OperationIdentity(generation), rawHash,
        FixedUtc().AddTicks(generation), previousChain);
    HashValue chain = Hash32(Candidate("fdrs-annotation-chain-step-v1", 1, previousChain, Hash32(core), rawHash));
    byte[] manifest = Candidate("fdrs-annotation-manifest-v1", 1, HeadKeyHash(), Target, generation,
        DeterministicGuid(generation), generation == 1 ? null : DeterministicGuid(generation - 1),
        DeterministicVersion7Guid(generation), OperationIdentity(generation), Hash32(core), rawHash,
        FixedUtc().AddTicks(generation), previousChain, chain);
    byte[] receipt = Candidate("fdrs-annotation-append-receipt-v1", 1, OperationIdentity(generation),
        Machine, Target, "event-annotation-added", rawHash, DeterministicVersion7Guid(generation),
        Hash32(manifest), rawHash, chain, FixedUtc().AddTicks(generation));
    var result = new GenerationFixture(generation, raw, manifest, receipt, chain);
    generationCache.Add(generation, result);
    return result;
}

byte[] ManifestPayload(int generation) => Generation(generation).Manifest;
byte[] AppendReceiptPayload(int generation, byte[] raw, byte[] manifest)
{
    GenerationFixture fixture = Generation(generation);
    Require(raw.AsSpan().SequenceEqual(fixture.Raw) && manifest.AsSpan().SequenceEqual(fixture.Manifest), $"generation {generation} receipt inputs");
    return fixture.Receipt;
}
byte[] D3Payload(int ordinal, string state = "accepted") => ordinal switch
{
    0 => Candidate("report-source-operation-header-v1", 1, D3OperationIdentity(), state, 32,
        D3RequestFingerprint(), state == "pending" ? null : D3AcceptanceFingerprint(), D3AttemptStartedUtc(1), D3PartitionVersion(ordinal, state)),
    < 32 => Candidate("report-source-operation-attempt-v1", 1, D3OperationIdentity(), ordinal, "proven-not-accepted",
        Hash32(Candidate("report-source-attempt-request-v1", 1, D3RequestFingerprint(), ordinal)),
        D3RequestIdentity(), null, "retry-same-identity", "retry-exhausted-v1",
        D3AttemptStartedUtc(ordinal), D3AttemptResolvedUtc(ordinal), D3PartitionVersion(ordinal, state)),
    32 => state == "pending"
        ? Candidate("report-source-operation-attempt-v1", 1, D3OperationIdentity(), ordinal, "pending",
            Hash32(Candidate("report-source-attempt-request-v1", 1, D3RequestFingerprint(), ordinal)),
            D3RequestIdentity(), null, null, null, D3AttemptStartedUtc(ordinal), null, D3PartitionVersion(ordinal, state))
        : Candidate("report-source-operation-attempt-v1", 1, D3OperationIdentity(), ordinal, "accepted",
            Hash32(Candidate("report-source-attempt-request-v1", 1, D3RequestFingerprint(), ordinal)),
            D3RequestIdentity(), D3AcceptanceFingerprint(), null, null,
            D3AttemptStartedUtc(ordinal), D3AttemptResolvedUtc(ordinal), D3PartitionVersion(ordinal, state)),
    _ => Candidate("report-source-operation-quiescence-v1", 1, D3OperationIdentity(),
        state == "pending" ? "pending" : "resolved", state == "pending" ? 1 : 0,
        D3MutationRoot(state), Hash32(Encoding.ASCII.GetBytes("epoch-d4a-proof")), D3StateUtc(state), D3PartitionVersion(ordinal, state)),
};
long D3PartitionVersion(int ordinal, string state) => ordinal switch
{
    0 or 32 or 33 => state == "pending" ? D3VersionBase + 63 : D3VersionBase + 64,
    >= 1 and < 32 => D3VersionBase + (ordinal * 2),
    _ => throw new ArgumentOutOfRangeException(nameof(ordinal)),
};
long D3CurrentPartitionVersion(string state) => state == "virgin" ? long.MaxValue - 500 : D3PartitionVersion(0, state);
DateTimeOffset D3AttemptStartedUtc(int ordinal) => FixedUtc().AddTicks((ordinal * 2) - 1);
DateTimeOffset D3AttemptResolvedUtc(int ordinal) => FixedUtc().AddTicks(ordinal * 2);
DateTimeOffset D3StateUtc(string state) => state == "virgin" ? FixedUtc() :
    state == "pending" ? D3AttemptStartedUtc(32) : D3AttemptResolvedUtc(32);
bool IsRetirementCase() => caseName == "retire";
string SeedD3State() => count == 0 ? "virgin" : caseName == "append" ? "pending" : "accepted";
IEnumerable<int> D3Ordinals(string state) => state switch
{
    "virgin" => [],
    "pending" => Enumerable.Range(0, D3FinalRows),
    _ => Enumerable.Range(0, D3FinalRows)
};
IEnumerable<int> SeedD3Ordinals() => D3Ordinals(SeedD3State());
byte[] D3PointerPayload(string? state = null) => Candidate("report-source-control-pointer-v1", 1, Machine,
    D3CurrentPartitionVersion(state ?? SeedD3State()),
    Hash32(D3LedgerPayload(state)), Hash32(Encoding.ASCII.GetBytes("checkpoint-d4a-proof")),
    D3MutationRoot(state ?? SeedD3State()), D3StateUtc(state ?? SeedD3State()));
byte[] D3LedgerPayload(string? state = null)
{
    string effectiveState = state ?? SeedD3State();
    HashValue root = D3MutationRoot(effectiveState);
    return Candidate("report-source-control-ledger-v1", 1, Machine, D3CurrentPartitionVersion(effectiveState),
        effectiveState == "virgin" ? 0 : effectiveState == "pending" ? D3SeedAppendRows : D3FinalRows,
        root, ZeroChainSentinel(), Hash32(Candidate("report-source-ledger-self-v1", 1, root)), D3StateUtc(effectiveState));
}
byte[] RetainedHeadPayload(int generation)
{
    GenerationFixture? current = generation == 0 ? null : Generation(generation);
    return Candidate("fdrs-annotation-head-v1", 1, HeadKeyHash(), Machine, Target, long.MaxValue - 1000,
        generation, current is null ? null : DeterministicGuid(generation),
        current is null ? null : DeterministicVersion7Guid(generation),
        current is null ? null : OperationIdentity(generation),
        current is null ? ZeroBytesHash() : Hash32(current.Receipt), current?.ChainHash ?? ZeroChainSentinel(),
        "retained", null, null, null,
        current is null ? VirginHeadSentinel() : Hash32(Candidate("fdrs-annotation-head-self-v1", 1, generation, current.ChainHash)));
}
byte[] EvictedHeadPayload(int generation, ReadOnlySpan<byte> retainedHead) => Candidate("fdrs-annotation-head-v1", 1,
    HeadKeyHash(), Machine, Target, long.MaxValue - 1000, generation,
    generation == 0 ? null : DeterministicGuid(generation), generation == 0 ? null : DeterministicVersion7Guid(generation),
    generation == 0 ? null : OperationIdentity(generation), generation == 0 ? ZeroBytesHash() : Hash32(Generation(generation).Receipt),
    generation == 0 ? ZeroChainSentinel() : Generation(generation).ChainHash, "evicted", FixedUtc(),
    Hash32(Candidate("fdrs-target-record-v1", 1, Target, Machine)), Hash32(retainedHead),
    Hash32(Candidate("fdrs-annotation-evicted-head-self-v1", 1, Hash32(retainedHead), generation)));
byte[] RetirementEvidencePayload(int generation, byte[] root, ReadOnlySpan<byte> retainedHead) => Candidate(
    "fdrs-annotation-content-retirement-v1", 1, HeadKeyHash(), Machine, Target, long.MaxValue - 1000,
    generation, Hash32(retainedHead), generation == 0 ? ZeroChainSentinel() : Generation(generation).ChainHash,
    new HashValue(root), ActiveRequestIdentity(), ActiveOperationIdentity(), FixedUtc(),
    Hash32(Candidate("fdrs-retirement-evidence-self-v1", 1, Hash32(retainedHead), new HashValue(root))));
byte[] RetirementReceiptPayload(int generation, HashValue evidence, HashValue evictedHead, HashValue sampleReceipt) => Candidate(
    "fdrs-annotation-content-retirement-receipt-v1", 1, RetirementIntentId(generation),
    Hash32(RetainedHeadPayload(generation)), ActiveOperationIdentity(), Target, evidence, evictedHead,
    Hash32(Candidate("fdrs-retirement-evidence-key-v1", 1, Target)), sampleReceipt, FixedUtc(),
    Hash32(Candidate("fdrs-retirement-receipt-self-v1", 1, evidence, evictedHead, sampleReceipt)));
byte[] ProviderSlotPayload(int ordinal, bool bound, int rows) => bound
    ? Candidate("fdrs-annotation-provider-slot-v1", 1, (byte)ordinal, "bound", 9_223_372_036_853_000_000L,
        ActiveRequestIdentity(), Machine, Target, ActiveRequestFingerprint(), FixedUtc(), FixedUtc().AddMinutes(5),
        ActiveOperationIdentity(), FixedUtc(), FixedUtc().AddMinutes(30), (byte)6,
        Hash32(Candidate("fdrs-provider-slot-self-v1", 1, ordinal, rows, ActiveRequestFingerprint())))
    : Candidate("fdrs-annotation-provider-slot-v1", 1, (byte)ordinal, "empty", 9_223_372_036_853_000_000L,
        null, null, null, null, null, null, null, null, null, (byte)0, Hash32(Encoding.ASCII.GetBytes($"slot-{ordinal}")));
byte[] CoveredPayload(int rows, ReadOnlySpan<byte> required, ReadOnlySpan<byte> evidence, ReadOnlySpan<byte> receipt, ReadOnlySpan<byte> predecessor) => Candidate(
    "fdrs-retirement-checkpoint-covered-v1", 1, D4vAuthority(), D4vProviderScope(), D4vInstance(), D4vContinuityEpoch(),
    RetirementOrdinal(), RetirementIntentId(rows), Hash32(required), Hash32(evidence), Hash32(receipt),
    CoveredCheckpointGeneration(), Hash32(RequiredFramePayload(required, predecessor, PredecessorFramePayload(predecessor))),
    RequiredCumulativeRoot(required), RequiredTransitionCount(), CoveredCumulativeRoot(required, evidence, receipt),
    CoveredTransitionCount(), Hash32(Candidate("fdrs-covered-auth-v1", 1, RetirementOrdinal(),
        CoveredCheckpointGeneration(), Hash32(required), Hash32(evidence), Hash32(receipt),
        CoveredCumulativeRoot(required, evidence, receipt), CoveredTransitionCount())));
byte[] CoveredMirrorPayload(byte[] covered, ReadOnlySpan<byte> required, ReadOnlySpan<byte> evidence,
    ReadOnlySpan<byte> receipt, ReadOnlySpan<byte> predecessor) => Candidate(
    "fdrs-retirement-checkpoint-mirror-v1", 1, D4vAuthority(), D4vProviderScope(), D4vInstance(), D4vContinuityEpoch(),
    CoveredCheckpointGeneration(), Hash32(covered), Hash32(required), Hash32(evidence), Hash32(receipt),
    CoveredCumulativeRoot(required, evidence, receipt), CoveredTransitionCount(), Hash32(predecessor));

HashValue HeadKeyHash() => Hash32(Encoding.ASCII.GetBytes($"{Machine}/{Target}"));
HashValue ZeroBytesHash() => new(new byte[32]);
HashValue ZeroChainSentinel() => new(Convert.FromHexString("057c4a66e4b7b746c37716c87eae9e117414cca2d017b49abe2d770bef8d17e5"));
HashValue VirginHeadSentinel() => new(Convert.FromHexString("e5a607b0f2851f99a2e124f3cc08a35e2813034b938c67f4b0eb725cad667f79"));
byte[] BoundaryPayload() => Candidate("fdrs-annotation-boundary-v1", 1,
    Hash32(Encoding.ASCII.GetBytes("provider-scope")), FixedUtc(),
    Hash32(Candidate("fdrs-activation-v1", 1, Machine)),
    Hash32(Candidate("fdrs-boundary-self-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), Machine)));
byte[] ProviderStatePayload() => Candidate("fdrs-annotation-provider-state-v1", 1,
    Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_853_000_000L, FixedUtc(),
    Hash32(Candidate("fdrs-provider-state-self-v1", 1, Hash32(BoundaryPayload()))));
byte[] AvailableFencePayload(int rows) => IsRetirementCase()
    ? Candidate("fdrs-annotation-target-fence-v1", 1, Target, "available", RetirementIntentId(rows),
        Hash32(RequiredIntentPayload(rows)), Hash32(RetainedHeadPayload(rows)), FixedUtc())
    : Candidate("fdrs-annotation-target-fence-v1", 1, Target, "available", ActiveRequestIdentity(),
        ActiveRequestFingerprint(), Hash32(RetainedHeadPayload(rows)), FixedUtc());
byte[] RetainedSamplePayload() => Candidate("fdrs-sample-retained-v1", 1, Machine, long.MaxValue - 1000,
    Target, FixedUtc(), Hash32(Candidate("fdrs-sample-self-v1", 1, Machine, Target)));
byte[] RequiredIntentPayload(int rows) => Candidate("fdrs-retirement-intent-v1", 1,
    D4vAuthority(), D4vProviderScope(), D4vInstance(), D4vContinuityEpoch(), RetirementOrdinal(),
    ActiveRequestIdentity(), Target, long.MaxValue - 1000, RetirementIntentId(rows),
    Hash32(RetainedHeadPayload(rows)), ActiveOperationIdentity(), ActiveRequestFingerprintWithoutHead(),
    Hash32(Encoding.ASCII.GetBytes("posture-b-policy-v1")), FixedUtc(), PredecessorCheckpoint(), PredecessorRoot(),
    Hash32(Candidate("fdrs-required-auth-v1", 1, RetirementOrdinal(), RetirementIntentId(rows),
        Hash32(RetainedHeadPayload(rows)), PredecessorCheckpoint(), PredecessorRoot())));
byte[] MirrorPredecessorPayload() => Candidate("fdrs-checkpoint-mirror-seed-v1", 1,
    D4vAuthority(), D4vProviderScope(), D4vInstance(), D4vContinuityEpoch(), PredecessorCheckpointGeneration(),
    PredecessorCheckpoint(), PredecessorRoot(), PredecessorTransitionCount(),
    Hash32(Candidate("fdrs-mirror-predecessor-self-v1", 1, PredecessorCheckpointGeneration(),
        PredecessorCheckpoint(), PredecessorRoot(), PredecessorTransitionCount())));
HashValue D4vAuthority() => Hash32(Encoding.ASCII.GetBytes("authority"));
HashValue D4vProviderScope() => Hash32(Encoding.ASCII.GetBytes("provider-scope"));
HashValue D4vInstance() => Hash32(Encoding.ASCII.GetBytes("provider-instance-d4a-proof"));
long D4vContinuityEpoch() => 1;
long RetirementOrdinal() => 1;
long PredecessorCheckpointGeneration() => 0;
long RequiredCheckpointGeneration() => 1;
long CoveredCheckpointGeneration() => 2;
long PredecessorTransitionCount() => 0;
long RequiredTransitionCount() => 1;
long CoveredTransitionCount() => 2;
HashValue RequiredCumulativeRoot(ReadOnlySpan<byte> required) => Hash32(Candidate(
    "fdrs-retirement-intent-chain-entry-v1", 1, PredecessorRoot(), PredecessorTransitionCount(),
    RetirementOrdinal(), "required", Hash32(required)));
HashValue CoveredCumulativeRoot(ReadOnlySpan<byte> required, ReadOnlySpan<byte> evidence, ReadOnlySpan<byte> receipt) => Hash32(Candidate(
    "fdrs-retirement-intent-chain-entry-v1", 1, RequiredCumulativeRoot(required), RequiredTransitionCount(),
    RetirementOrdinal(), "covered", Hash32(required), Hash32(evidence), Hash32(receipt)));
HashValue PredecessorCheckpoint() => Hash32(Encoding.ASCII.GetBytes("checkpoint-d4a-predecessor"));
HashValue PredecessorRoot() => Hash32(Encoding.ASCII.GetBytes("root-d4a-predecessor"));
string OperationIdentity(int generation) => FixedWidth($"operation-{generation:D4}-", 'o');
string ActiveOperationIdentity() => caseName == "append" ? OperationIdentity(CandidateLimit) : FixedWidth($"{caseName}-operation-{count:D4}-", 'o');
string ActiveRequestIdentity() => FixedWidth($"{caseName}-request-{count:D4}-", 'r');
Guid RetirementIntentId(int rows) => DeterministicGuid(rows + 1000);
HashValue ActiveRequestFingerprintWithoutHead() => Hash32(Candidate("fdrs-active-request-core-v1", 1, caseName,
    Target, Machine, count, ActiveRequestIdentity(), ActiveOperationIdentity()));
HashValue ActiveRequestFingerprint() => Hash32(Candidate("fdrs-active-request-v1", 1,
    ActiveRequestFingerprintWithoutHead(), Hash32(RetainedHeadPayload(count))));
bool HasBoundSlot() => caseName is "append" or "retire";
int D3Generation() => caseName == "append" ? CandidateLimit : Math.Max(1, Math.Min(count, CandidateLimit));
string D3OperationIdentity() => OperationIdentity(D3Generation());
string D3RequestIdentity() => FixedWidth($"d3-request-{D3Generation():D4}-", 'd');
HashValue D3RequestFingerprint() => Hash32(Candidate("report-source-d3-request-v1", 1, Target, Machine,
    D3Generation(), D3RequestIdentity(), Hash32(RetainedHeadPayload(Math.Min(count, CandidateLimit)))));
HashValue D3AcceptanceFingerprint() => caseName == "append"
    ? Hash32(Generation(CandidateLimit).Receipt)
    : Hash32(Candidate("report-source-historical-acceptance-v1", 1, D3RequestFingerprint(), D3OperationIdentity()));
HashValue D3MutationRoot(string state)
{
    if (state == "virgin") return VirginHeadSentinel();
    using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    Hash(hash, D3PayloadWithoutQuiescence(0, state));
    int attempts = 32;
    for (int ordinal = 1; ordinal <= attempts; ordinal++) Hash(hash, D3PayloadWithoutQuiescence(ordinal, state));
    return new HashValue(hash.GetHashAndReset());
}
byte[] D3PayloadWithoutQuiescence(int ordinal, string state) => ordinal == 0
    ? D3Payload(0, state)
    : D3Payload(ordinal, state);
string FixedWidth(string prefix, char fill) => prefix.Length <= 128 ? prefix + new string(fill, 128 - prefix.Length) : throw new InvalidOperationException("fixed ID prefix");

byte[] ExpectedRecordSetRoot(int rows)
{
    using IncrementalHash root = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    Hash(root, Candidate("fdrs-retirement-record-set-head-key-v1", 1, HeadKeyHash()));
    for (int generation = 1; generation <= rows; generation++)
        Hash(root, Candidate("fdrs-retirement-record-set-entry-v1", 1, generation,
            DeterministicVersion7Guid(generation), Hash32(RawRecordPayload(generation))));
    return root.GetHashAndReset();
}

byte[] Candidate(string discriminator, params object?[] fields)
{
    using var stream = new MemoryStream();
    stream.Write(Encoding.ASCII.GetBytes(discriminator)); stream.WriteByte(0);
    foreach (object? field in fields) Frame(stream, field);
    return stream.ToArray();
}

void Frame(Stream stream, object? value)
{
    byte tag; byte[] payload;
    switch (value)
    {
        case null: tag = 7; payload = []; break;
        case string text: tag = 1; payload = Encoding.UTF8.GetBytes(text.Normalize(NormalizationForm.FormC)); break;
        case byte number: tag = 10; payload = [number]; break;
        case int number: tag = 10; payload = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(payload, number); break;
        case long number: tag = 5; payload = new byte[8]; BinaryPrimitives.WriteInt64BigEndian(payload, number); break;
        case Guid guid: tag = 4; payload = new byte[16]; guid.TryWriteBytes(payload, bigEndian: true, out _); break;
        case DateTimeOffset utc: tag = 2; payload = Encoding.ASCII.GetBytes(utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", System.Globalization.CultureInfo.InvariantCulture)); break;
        case HashValue hash: tag = 9; payload = hash.Bytes; break;
        default: throw new InvalidOperationException($"unsupported candidate field {value.GetType().Name}");
    }
    stream.WriteByte(tag); Span<byte> length = stackalloc byte[4]; BinaryPrimitives.WriteUInt32BigEndian(length, (uint)payload.Length); stream.Write(length); stream.Write(payload);
}

HashValue Hash32(ReadOnlySpan<byte> bytes) => new(SHA256.HashData(bytes));
void Hash(IncrementalHash hash, ReadOnlySpan<byte> bytes) { Span<byte> length = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length); hash.AppendData(length); hash.AppendData(bytes); }
DateTimeOffset FixedUtc() => new(2026, 12, 8, 22, 0, 0, TimeSpan.Zero);

Guid DeterministicGuid(int value)
{
    byte[] bytes = SHA256.HashData(Encoding.ASCII.GetBytes($"annotation-{value}"))[..16];
    bytes[6] = (byte)((bytes[6] & 0x0f) | 0x40); bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
    return new Guid(bytes, bigEndian: true);
}

Guid DeterministicVersion7Guid(int value)
{
    byte[] bytes = SHA256.HashData(Encoding.ASCII.GetBytes($"record-{value}"))[..16];
    bytes[6] = (byte)((bytes[6] & 0x0f) | 0x70); bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
    return new Guid(bytes, bigEndian: true);
}

void ForceCompactGc()
{
    for (int i = 0; i < 2; i++)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
    }
}
void UpdatePeak(ref long peak, long value)
{
    long observed;
    while (value > (observed = Volatile.Read(ref peak)) && Interlocked.CompareExchange(ref peak, value, observed) != observed) { }
}

string DescribeFixture()
{
    string requestedCase = caseName;
    int requestedCount = count;
    caseName = "retire";
    count = CandidateLimit;
    byte[] raw1 = RawRecordPayload(1);
    byte[] rawCandidate = RawRecordPayload(CandidateLimit);
    byte[] manifest1 = ManifestPayload(1);
    byte[] manifestCandidate = ManifestPayload(CandidateLimit);
    byte[] receipt1 = AppendReceiptPayload(1, raw1, manifest1);
    byte[] receiptCandidate = AppendReceiptPayload(CandidateLimit, rawCandidate, manifestCandidate);
    byte[] retainedHead = RetainedHeadPayload(CandidateLimit);
    byte[] recordRoot = ExpectedRecordSetRoot(CandidateLimit);
    byte[] retirementEvidence = RetirementEvidencePayload(CandidateLimit, recordRoot, retainedHead);
    byte[] evictedHead = EvictedHeadPayload(CandidateLimit, retainedHead);
    byte[] sample = Candidate("fdrs-sample-evicted-v1", 1, Target, Machine, CandidateLimit, FixedUtc(), Hash32(RetainedSamplePayload()), Hash32(retirementEvidence));
    byte[] sampleReceipt = Candidate("fdrs-sample-eviction-receipt-v1", 1, Target, Hash32(sample), FixedUtc());
    byte[] retirementReceipt = RetirementReceiptPayload(CandidateLimit, Hash32(retirementEvidence), Hash32(evictedHead), Hash32(sampleReceipt));
    byte[] required = RequiredIntentPayload(CandidateLimit);
    byte[] predecessor = MirrorPredecessorPayload();
    byte[] predecessorFrame = PredecessorFramePayload(predecessor);
    byte[] requiredFrame = RequiredFramePayload(required, predecessor, predecessorFrame);
    byte[] covered = CoveredPayload(CandidateLimit, required, retirementEvidence, retirementReceipt, predecessor);
    var families = new Dictionary<string, object>
    {
        ["boundary"] = new { count = 1, bytes = BoundaryPayload().Length },
        ["provider_state"] = new { count = 1, bytes = ProviderStatePayload().Length },
        ["provider_slots"] = new { count = 4, empty_count = 3, empty_bytes = ProviderSlotPayload(0, false, CandidateLimit).Length, empty_slot_3_sha256 = Convert.ToHexString(SHA256.HashData(ProviderSlotPayload(3, false, CandidateLimit))).ToLowerInvariant(), bound_count = 1, bound_bytes = ProviderSlotPayload(3, true, CandidateLimit).Length, bound_slot_3_sha256 = Convert.ToHexString(SHA256.HashData(ProviderSlotPayload(3, true, CandidateLimit))).ToLowerInvariant(), bound_slot_3_at_510_sha256 = Convert.ToHexString(SHA256.HashData(ProviderSlotPayload(3, true, CandidateLimit - 1))).ToLowerInvariant() },
        ["target_fence"] = new { count = 1, bytes = AvailableFencePayload(CandidateLimit).Length },
        ["sample"] = new { count = 1, bytes = RetainedSamplePayload().Length },
        ["retained_head"] = new { count = 1, bytes = retainedHead.Length, generation_510_sha256 = Convert.ToHexString(SHA256.HashData(RetainedHeadPayload(CandidateLimit - 1))).ToLowerInvariant(), generation_511_sha256 = Convert.ToHexString(SHA256.HashData(RetainedHeadPayload(CandidateLimit))).ToLowerInvariant() },
        ["manifest"] = new { count = CandidateLimit, generation_1_bytes = manifest1.Length, generation_511_bytes = manifestCandidate.Length },
        ["raw_record"] = new { count = CandidateLimit, generation_1_bytes = raw1.Length, generation_511_bytes = rawCandidate.Length },
        ["append_receipt"] = new { count = CandidateLimit, generation_1_bytes = receipt1.Length, generation_511_bytes = receiptCandidate.Length },
        ["d3_evidence"] = new { final_count = D3FinalRows, append_seed_count = D3SeedAppendRows, virgin_count = 0, operation_header_count = 1, pending_header_bytes = D3Payload(0, "pending").Length, accepted_header_bytes = D3Payload(0, "accepted").Length, historical_attempt_count = 31, proven_not_accepted_attempt_1_bytes = D3Payload(1, "pending").Length, current_attempt_count = 1, pending_attempt_32_bytes = D3Payload(32, "pending").Length, accepted_attempt_32_bytes = D3Payload(32, "accepted").Length, quiescence_count = 1, pending_quiescence_bytes = D3Payload(33, "pending").Length, accepted_quiescence_bytes = D3Payload(33, "accepted").Length },
        ["d3_integrity_probe"] = new { indexed_fields = new[] { "target", "ordinal" }, exact_index_count = 2, negative_case = "target-index-drift", expected_result = "blocked-before-write", expected_category = StorageResultCategory.Corruption.ToString(), expected_diagnostic = D3IndexIdentityDiagnostic, expected_writes = 0, expected_state = "byte-identical" },
        ["d3_pointer"] = new { count = 1, virgin_bytes = D3PointerPayload("virgin").Length, pending_bytes = D3PointerPayload("pending").Length, accepted_bytes = D3PointerPayload("accepted").Length },
        ["d3_current_ledger"] = new { count = 1, virgin_bytes = D3LedgerPayload("virgin").Length, pending_bytes = D3LedgerPayload("pending").Length, accepted_bytes = D3LedgerPayload("accepted").Length },
        ["sentinels"] = new { zero_chain_sha256 = Convert.ToHexString(ZeroChainSentinel().Bytes).ToLowerInvariant(), virgin_head_sha256 = Convert.ToHexString(VirginHeadSentinel().Bytes).ToLowerInvariant(), empty_bytes_sha256 = Convert.ToHexString(ZeroBytesHash().Bytes).ToLowerInvariant() },
        ["required_intent"] = new { count = 1, bytes = required.Length },
        ["checkpoint_mirror_predecessor"] = new { count = 1, bytes = predecessor.Length },
        ["checkpoint_predecessor_frame"] = new { count = 1, bytes = predecessorFrame.Length, sha256 = Convert.ToHexString(SHA256.HashData(predecessorFrame)).ToLowerInvariant() },
        ["checkpoint_required_frame"] = new { count = 1, bytes = requiredFrame.Length, sha256 = Convert.ToHexString(SHA256.HashData(requiredFrame)).ToLowerInvariant() },
        ["retirement_evidence"] = new { count = 1, bytes = retirementEvidence.Length },
        ["evicted_head"] = new { count = 1, bytes = evictedHead.Length },
        ["sample_eviction_receipt"] = new { count = 1, bytes = sampleReceipt.Length },
        ["retirement_receipt"] = new { count = 1, bytes = retirementReceipt.Length },
        ["covered_attestation"] = new { count = 1, bytes = covered.Length },
        ["covered_mirror"] = new { count = 1, bytes = CoveredMirrorPayload(covered, required, retirementEvidence, retirementReceipt, predecessor).Length },
    };
    var cases = new List<object>();
    foreach ((string name, int rows) in new[] { ("append", 510), ("limit", 511), ("corrupt", 512), ("retire", 0), ("retire", 1), ("retire", 2), ("retire", 510), ("retire", 511) })
    {
        caseName = name;
        count = rows;
        FixtureTotals totals = ExpectedFixtureTotals(rows);
        string seedD3State = SeedD3State();
        cases.Add(new { case_name = name, count = rows, documents = totals.Documents, payload_bytes = totals.PayloadBytes,
            d3_seed_state = seedD3State, d3_seed_rows = SeedD3Ordinals().Count(), external_required_frames = IsRetirementCase() ? 2 : 0,
            logical_state_sha256 = ExpectedSeedLogicalSha256(rows) });
    }
    caseName = requestedCase;
    count = requestedCount;
    string json = JsonSerializer.Serialize(new { contract = "d4a-exact-proof-fixture-v1", families, cases }, new JsonSerializerOptions { WriteIndented = true });
    return json.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
}

void CalibrateJobHighWater()
{
    using NativeJob calibration = NativeJob.CreateAndAssignCurrentProcess();
    ForceCompactGc();
    Process process = Process.GetCurrentProcess(); process.Refresh();
    long baselinePrivate = process.PrivateMemorySize64;
    ulong before = calibration.PeakProcessMemoryUsed;
    byte[] pulse = GC.AllocateUninitializedArray<byte>(64 * 1024 * 1024, pinned: false);
    for (int index = 0; index < pulse.Length; index += 4096) pulse[index] = 0x5a;
    GC.KeepAlive(pulse);
    ulong after = calibration.PeakProcessMemoryUsed;
    long delta = checked((long)after) - baselinePrivate;
    Require(after >= before && delta >= 60L * 1024 * 1024, $"job high-water calibration delta={delta}");
    Console.WriteLine(JsonSerializer.Serialize(new { calibration = "job-peak-64mib-touch", baseline_private_bytes = baselinePrivate, peak_before_bytes = before, peak_after_bytes = after, delta_bytes = delta }));
}

async Task CalibrateManagedReuseAsync()
{
    byte[] arena = GC.AllocateUninitializedArray<byte>(64 * 1024 * 1024, pinned: false);
    for (int index = 0; index < arena.Length; index += 4096) arena[index] = 0x3c;
    arena = null!;
    GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
    GC.WaitForPendingFinalizers();
    long baseline = GC.GetTotalMemory(false);
    long peak = baseline;
    int sampleCount = 0;
    using var cts = new CancellationTokenSource();
    Task sampler = Task.Run(() =>
    {
        Thread.CurrentThread.Priority = ThreadPriority.Highest;
        while (!cts.IsCancellationRequested)
        {
            UpdatePeak(ref peak, GC.GetTotalMemory(false));
            Interlocked.Increment(ref sampleCount);
            Thread.SpinWait(32);
        }
    });
    Require(SpinWait.SpinUntil(() => Volatile.Read(ref sampleCount) > 0, TimeSpan.FromSeconds(2)), "managed sampler start");
    byte[] reused = GC.AllocateUninitializedArray<byte>(64 * 1024 * 1024, pinned: false);
    for (int index = 0; index < reused.Length; index += 4096) reused[index] = 0x5a;
    GC.KeepAlive(reused);
    reused = null!;
    cts.Cancel();
    await sampler;
    long delta = peak - baseline;
    Require(delta >= 60L * 1024 * 1024, $"managed reuse calibration delta={delta}");
    Console.WriteLine(JsonSerializer.Serialize(new { calibration = "managed-precommitted-reuse-immediate-release-64mib", baseline_managed_bytes = baseline, peak_managed_bytes = peak, delta_bytes = delta }));
}

void Require(bool condition, string message) { if (!condition) throw new StorageOperationException(StorageResultCategory.Corruption, message); }

void ValidateRuntimePins()
{
    const string runtimeCommit = "f2c8152eed158e72950025393fde498c90a57a6b";
    string productVersion = FileVersionInfo.GetVersionInfo(typeof(object).Assembly.Location).ProductVersion ?? string.Empty;
    Require(Environment.Version == new Version(9, 0, 17), $"effective runtime {Environment.Version}");
    Require(productVersion == $"9.0.17+{runtimeCommit}", $"corelib product version {productVersion}");
    Require(RuntimeInformation.FrameworkDescription == ".NET 9.0.17", $"framework {RuntimeInformation.FrameworkDescription}");
    Require(RuntimeInformation.ProcessArchitecture == Architecture.X64, $"architecture {RuntimeInformation.ProcessArchitecture}");
}

sealed class Counters { public int Queries; public int PointReads; public int Writes; public int Deletes; }
sealed class ProviderCounters { public int Queries; public int PointReads; public int Writes; public int Deletes; public long LogicalBytes; }
sealed class MongoCommandCounters
{
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
        { "find", "aggregate", "getMore", "listIndexes", "insert", "update", "delete", "commitTransaction", "abortTransaction", "killCursors" };
    private int enabled;
    private long count;
    private long bytes;
    private long failed;
    private long unclassified;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> classes = new(StringComparer.Ordinal);
    public long Count => Interlocked.Read(ref count);
    public long Bytes => Interlocked.Read(ref bytes);
    public IReadOnlyDictionary<string, long> Classification => classes.OrderBy(value => value.Key, StringComparer.Ordinal).ToDictionary(value => value.Key, value => value.Value, StringComparer.Ordinal);
    public void ResetAndEnable() { Interlocked.Exchange(ref count, 0); Interlocked.Exchange(ref bytes, 0); Interlocked.Exchange(ref failed, 0); Interlocked.Exchange(ref unclassified, 0); classes.Clear(); Volatile.Write(ref enabled, 1); }
    public void Disable() => Volatile.Write(ref enabled, 0);
    public void Observe(CommandStartedEvent value)
    {
        if (Volatile.Read(ref enabled) == 0) return;
        Interlocked.Increment(ref count);
        Interlocked.Add(ref bytes, value.Command.ToBson().Length);
        string classification = Allowed.Contains(value.CommandName) ? value.CommandName : $"unclassified:{value.CommandName}";
        classes.AddOrUpdate(classification, 1, (_, current) => current + 1);
        if (!Allowed.Contains(value.CommandName)) Interlocked.Increment(ref unclassified);
    }
    public void Observe(CommandSucceededEvent value) { }
    public void Observe(CommandFailedEvent value) { if (Volatile.Read(ref enabled) != 0) Interlocked.Increment(ref failed); }
    public void ValidateNoHiddenRetry()
    {
        if (Interlocked.Read(ref failed) != 0) throw new InvalidOperationException("Mongo command failure/retry");
        if (Interlocked.Read(ref unclassified) != 0) throw new InvalidOperationException($"Mongo unclassified commands: {string.Join(',', classes.Keys.Where(key => key.StartsWith("unclassified:", StringComparison.Ordinal)).OrderBy(key => key, StringComparer.Ordinal))}");
        if (classes.TryGetValue("commitTransaction", out long commits) && commits > 1) throw new InvalidOperationException("Mongo commit retry");
        if (classes.TryGetValue("abortTransaction", out long aborts) && aborts > 1) throw new InvalidOperationException("Mongo abort retry");
    }
}
sealed class CountingStorageTransaction(IStorageTransaction inner, ProviderCounters counters) : IStorageTransaction
{
    public long PartitionVersion => inner.PartitionVersion;
    public async ValueTask<StorageDocument?> GetAsync(string collection, string id, CancellationToken cancellationToken = default)
    {
        counters.PointReads++;
        StorageDocument? value = await inner.GetAsync(collection, id, cancellationToken);
        if (value is not null) counters.LogicalBytes += DocumentBytes(value);
        return value;
    }
    public async ValueTask<IReadOnlyList<StorageDocument>> QueryAsync(string collection, StorageQuery query, CancellationToken cancellationToken = default)
    {
        counters.Queries++;
        IReadOnlyList<StorageDocument> values = await inner.QueryAsync(collection, query, cancellationToken);
        counters.LogicalBytes += values.Sum(DocumentBytes);
        return values;
    }
    public ValueTask InsertAsync(string collection, StorageDocument document, CancellationToken cancellationToken = default)
    {
        counters.Writes++;
        counters.LogicalBytes += DocumentBytes(document);
        return inner.InsertAsync(collection, document, cancellationToken);
    }
    public ValueTask<bool> ReplaceAsync(string collection, StorageDocument document, long expectedVersion, CancellationToken cancellationToken = default)
    {
        counters.Writes++;
        counters.LogicalBytes += DocumentBytes(document);
        return inner.ReplaceAsync(collection, document, expectedVersion, cancellationToken);
    }
    public ValueTask<bool> DeleteAsync(string collection, string id, long? expectedVersion = null, CancellationToken cancellationToken = default)
    {
        counters.Deletes++;
        counters.LogicalBytes += Encoding.UTF8.GetByteCount(id) + sizeof(long);
        return inner.DeleteAsync(collection, id, expectedVersion, cancellationToken);
    }
    private static long DocumentBytes(StorageDocument document) =>
        Encoding.UTF8.GetByteCount(document.Id) + document.Payload.Length +
        document.IndexedFields.Sum(pair => Encoding.UTF8.GetByteCount(pair.Key) + ScalarBytes(pair.Value));
    private static int ScalarBytes(StorageScalar scalar) => scalar.Kind switch
    {
        StorageScalarKind.String => Encoding.UTF8.GetByteCount((string)scalar.Value),
        StorageScalarKind.Int64 or StorageScalarKind.Double or StorageScalarKind.UtcDateTime => 8,
        StorageScalarKind.Boolean => 1,
        StorageScalarKind.Guid => 16,
        _ => throw new InvalidOperationException("unknown scalar kind"),
    };
}
sealed record FixtureTotals(int Documents, long PayloadBytes);
sealed record GenerationFixture(int Generation, byte[] Raw, byte[] Manifest, byte[] Receipt, HashValue ChainHash);
sealed record StateEvidence(string LogicalStateSha256, byte[] RequiredPayload, byte[] MirrorPayload);
sealed record CacheProof(string LogicalStateSha256, string AttachmentSha256, long AttachmentLength, string D4vLogSha256, string MongoDeploymentClass, string MongoDeploymentSha256, string MongoServerVersion, string MongoTopologySha256);
sealed record FileEvidence(long Length, string Sha256);
sealed record FinalState(int RawRows, bool Evidence, bool RetirementReceipt, bool SampleReceipt, bool MirrorTransition, string LogicalStateSha256);
sealed record PhaseOperationEvidence(
    int Queries,
    int PointReads,
    int Writes,
    int Deletes,
    long LogicalBytes,
    long? LiteDbFileEntryLength,
    long? LiteDbFileExitLength)
{
    public static PhaseOperationEvidence Empty { get; } = new(0, 0, 0, 0, 0, null, null);
}
sealed record PhaseResult(
    double ElapsedMilliseconds,
    long MemoryBytes,
    long ManagedLiveDeltaBytes,
    long PrivateDeltaBytes,
    long WorkingSetDeltaBytes,
    long JobCommitPeakBytes,
    long JobCommitDeltaBytes,
    long NativeOwnedPeakBytes,
    long ConfiguredHardLimitDeltaBytes,
    long ConfiguredProcessMemoryLimitBytes,
    bool JobHardLimitVerified,
    long? LiteDbFileEntryLength,
    long? LiteDbFileExitLength,
    int Queries,
    int PointReads,
    int Writes,
    int Deletes,
    long LogicalBytes,
    bool Verified);
sealed record D3IndexDriftProbeResult(StorageResultCategory Category, string DiagnosticCode, string LogicalStateSha256);
sealed record CoveredResult(byte[] Payload, PhaseResult Phase);
sealed record HashValue(byte[] Bytes);

sealed class NativeOwnershipLedger
{
    private long current;
    private long peak;
    public long CurrentBytes => Interlocked.Read(ref current);
    public long PeakBytes => Interlocked.Read(ref peak);
    public IDisposable Claim(long bytes)
    {
        if (bytes < 0) throw new ArgumentOutOfRangeException(nameof(bytes));
        long value = Interlocked.Add(ref current, bytes);
        long observed;
        while (value > (observed = Interlocked.Read(ref peak)) && Interlocked.CompareExchange(ref peak, value, observed) != observed) { }
        return new Release(this, bytes);
    }
    private sealed class Release(NativeOwnershipLedger owner, long bytes) : IDisposable
    {
        private int disposed;
        public void Dispose() { if (Interlocked.Exchange(ref disposed, 1) == 0) Interlocked.Add(ref owner.current, -bytes); }
    }
}

sealed class NativeJob : IDisposable
{
    private readonly nint handle;
    private NativeJob(nint handle) => this.handle = handle;

    public static NativeJob CreateAndAssignCurrentProcess(ulong? processMemoryLimitBytes = null)
    {
        nint handle = CreateJobObjectW(0, null);
        if (handle == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "CreateJobObject failed");
        if (processMemoryLimitBytes is not null)
        {
            var limits = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
            {
                BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION { LimitFlags = JobObjectLimitProcessMemory },
                ProcessMemoryLimit = checked((nuint)processMemoryLimitBytes.Value),
            };
            int size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
            nint buffer = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(limits, buffer, false);
                if (!SetInformationJobObject(handle, 9, buffer, (uint)size))
                {
                    int error = Marshal.GetLastWin32Error(); CloseHandle(handle);
                    throw new System.ComponentModel.Win32Exception(error, "SetInformationJobObject process-memory limit failed");
                }
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        if (!AssignProcessToJobObject(handle, GetCurrentProcess()))
        {
            int error = Marshal.GetLastWin32Error(); CloseHandle(handle);
            throw new System.ComponentModel.Win32Exception(error, "AssignProcessToJobObject failed");
        }
        return new NativeJob(handle);
    }

    private JOBOBJECT_EXTENDED_LIMIT_INFORMATION Limits
    {
        get
        {
            int size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
            nint buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (!QueryInformationJobObject(handle, 9, buffer, (uint)size, out _))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "QueryInformationJobObject failed");
                return Marshal.PtrToStructure<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>(buffer);
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }

    public bool ProcessMemoryLimitEnabled => (Limits.BasicLimitInformation.LimitFlags & JobObjectLimitProcessMemory) != 0;
    public ulong ConfiguredProcessMemoryLimitBytes => (ulong)Limits.ProcessMemoryLimit;

    public ulong PeakProcessMemoryUsed
    {
        get => (ulong)Limits.PeakProcessMemoryUsed;
    }

    public void Dispose() => CloseHandle(handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(nint job, nint process);
    [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(nint job, int informationClass, nint information, uint length, out uint returnLength);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(nint job, int informationClass, nint information, uint length);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }
    private const uint JobObjectLimitProcessMemory = 0x00000100;
}
