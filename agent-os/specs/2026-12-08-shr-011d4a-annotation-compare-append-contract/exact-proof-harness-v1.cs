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

const int CandidateLimit = 512;
const int PageSize = 500;
const int D3Rows = 34;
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
int count = int.Parse(Value("--count=") ?? "512", System.Globalization.CultureInfo.InvariantCulture);
int repetition = int.Parse(Value("--repetition=") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
int sampleMilliseconds = int.Parse(Value("--sample-ms=") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
string provider = mongoConnection is null ? "litedb" : "mongodb";
var partition = new StoragePartitionKey("provider-scope-d4a-exact-proof");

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
    DescribeFixture();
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
MongoCommandCounters mongoCommands = new();
MongoClient? client = mongoConnection is null ? null : new MongoClient(MongoSettings(mongoConnection, mongoCommands));

try
{
    await using ITransactionalDocumentStore store = CreateStore(path, database);
    Require((await store.ValidateCapabilitiesAsync()).IsSuccess, "capabilities");
    Require((await store.EnsureSchemaAsync(schema)).IsSuccess, "schema");
    if (mode is "setup" or "combined")
    {
        FixtureTotals setupTotals = await SeedAsync(store, count);
        if (mode == "setup")
        {
            Console.WriteLine(JsonSerializer.Serialize(new { provider, case_name = caseName, count, repetition, mode, seeded_documents = setupTotals.Documents, seeded_payload_bytes = setupTotals.PayloadBytes }));
            return;
        }
    }
    else if (mode != "measure") throw new InvalidOperationException($"unknown mode {mode}");
    if (mode == "measure")
    {
        Require(cachePosture is "warm" or "cold-controlled-vm-snapshot", $"cache posture {cachePosture}");
        Require(cacheProof is { Length: 64 } && cacheProof.All(Uri.IsHexDigit), "cache proof SHA-256");
    }

    FixtureTotals totals = ExpectedFixtureTotals(count);

    ForceCompactGc();
    Process process = Process.GetCurrentProcess();
    process.Refresh();
    long baselineManaged = GC.GetTotalMemory(false);
    long baselinePrivate = process.PrivateMemorySize64;
    long baselineWorking = process.WorkingSet64;
    long allocatedBefore = GC.GetTotalAllocatedBytes(false);
    long peakManaged = baselineManaged;
    long peakPrivate = baselinePrivate;
    long peakWorking = baselineWorking;
    using var sampleCts = new CancellationTokenSource();
    Task sampler = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                sampleCts.Token.ThrowIfCancellationRequested();
                process.Refresh();
                peakManaged = Math.Max(peakManaged, GC.GetTotalMemory(false));
                peakPrivate = Math.Max(peakPrivate, process.PrivateMemorySize64);
                peakWorking = Math.Max(peakWorking, process.WorkingSet64);
                await Task.Delay(sampleMilliseconds, sampleCts.Token);
            }
        }
        catch (OperationCanceledException) { }
    });

    Counters counters = new();
    ProviderCounters providerCounters = new();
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
            StorageDocument required = await Get(tx, RequiredIntents, Target, counters, token);
            StorageDocument mirror = await Get(tx, Mirrors, "provider", counters, token);
            for (int ordinal = 0; ordinal < 4; ordinal++)
                _ = await Get(tx, ProviderSlots, $"slot/{ordinal}", counters, token);

            if (caseName == "limit")
            {
                Require(count == CandidateLimit, "limit fixture must be legal 512");
                throw new StorageOperationException(StorageResultCategory.Unavailable, "annotation-chain-limit-v1");
            }

            List<StorageDocument> manifests = await QueryGeneration(tx, Manifests, CandidateLimit + 1, counters, token);
            if (caseName == "corrupt")
            {
                Require(manifests.Count == CandidateLimit + 1, "corrupt fixture must persist generation 513");
                throw new StorageOperationException(StorageResultCategory.Corruption, "annotation-chain-integrity-v1");
            }
            if (manifests.Count > CandidateLimit)
                throw new StorageOperationException(StorageResultCategory.Unavailable, "annotation-chain-limit-v1");

            List<StorageDocument> raw = await QueryGeneration(tx, RawRecords, CandidateLimit, counters, token);
            List<StorageDocument> receipts = await QueryGeneration(tx, AppendReceipts, CandidateLimit, counters, token);
            List<StorageDocument> d3 = await QueryOrdinal(tx, D3Evidence, D3Rows, counters, token);
            _ = await Get(tx, D3Pointer, "state", counters, token);
            _ = await Get(tx, D3Ledger, "current", counters, token);
            Require(raw.Count == count && receipts.Count == count && manifests.Count == count && d3.Count == D3Rows, "fixture cardinality");

            if (caseName == "append")
            {
                Require(count == CandidateLimit - 1, "append fixture must be legal 511");
                byte[] newRaw = RawRecordPayload(CandidateLimit);
                byte[] newManifest = ManifestPayload(CandidateLimit);
                byte[] newReceipt = AppendReceiptPayload(CandidateLimit, newRaw, newManifest);
                await tx.InsertAsync(RawRecords, Doc($"raw-{CandidateLimit:D4}", newRaw, CandidateLimit), token); counters.Writes++;
                await tx.InsertAsync(Manifests, Doc($"manifest-{CandidateLimit:D4}", newManifest, CandidateLimit), token); counters.Writes++;
                await tx.InsertAsync(AppendReceipts, Doc($"receipt-{CandidateLimit:D4}", newReceipt, CandidateLimit), token); counters.Writes++;
                Require(await tx.ReplaceAsync(Heads, head with { Payload = RetainedHeadPayload(CandidateLimit) }, head.Version, token), "replace append head"); counters.Writes++;
                return CandidateLimit;
            }

            using IncrementalHash root = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            Hash(root, boundary.Payload.Span); Hash(root, state.Payload.Span); Hash(root, fence.Payload.Span);
            Hash(root, sample.Payload.Span); Hash(root, head.Payload.Span); Hash(root, required.Payload.Span); Hash(root, mirror.Payload.Span);
            for (int i = 0; i < count; i++)
            {
                Hash(root, manifests[i].Payload.Span);
                FdrsReadResult decoded = FdrsJsonCodec.Deserialize(raw[i].Payload.Span);
                Require(decoded.Record?.Payload is EventAnnotationAddedPayload, "raw record decode");
                Hash(root, raw[i].Payload.Span);
                Hash(root, receipts[i].Payload.Span);
            }
            foreach (StorageDocument document in d3) Hash(root, document.Payload.Span);
            byte[] recordSetRoot = root.GetHashAndReset();

            foreach (StorageDocument document in raw)
            {
                Require(await tx.DeleteAsync(RawRecords, document.Id, document.Version, token), "delete raw");
                counters.Deletes++;
            }

            byte[] evidencePayload = RetirementEvidencePayload(count, recordSetRoot);
            byte[] evictedHead = EvictedHeadPayload(count, head.Payload.Span);
            byte[] samplePayload = Candidate("fdrs-sample-evicted-v1", 1, Target, Machine, count, FixedUtc(), Hash32(sample.Payload.Span), Hash32(evidencePayload));
            byte[] sampleReceipt = Candidate("fdrs-sample-eviction-receipt-v1", 1, Target, Hash32(samplePayload), FixedUtc());
            byte[] retirementReceipt = RetirementReceiptPayload(count, Hash32(evidencePayload), Hash32(evictedHead), Hash32(sampleReceipt));
            byte[] statePayload = Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_854_000_000L, FixedUtc(), Hash32(state.Payload.Span));
            byte[] fencePayload = Candidate("fdrs-annotation-target-fence-v1", 1, Target, "retired", Hash32(retirementReceipt), FixedUtc());

            await tx.InsertAsync(RetirementEvidence, StorageDocument.Create(Target, evidencePayload), token); counters.Writes++;
            Require(await tx.ReplaceAsync(Heads, head with { Payload = evictedHead }, head.Version, token), "replace head"); counters.Writes++;
            Require(await tx.ReplaceAsync(Samples, sample with { Payload = samplePayload }, sample.Version, token), "replace sample"); counters.Writes++;
            await tx.InsertAsync(SampleEvictionReceipts, StorageDocument.Create(Target, sampleReceipt), token); counters.Writes++;
            await tx.InsertAsync(RetirementReceipts, StorageDocument.Create(Target, retirementReceipt), token); counters.Writes++;
            Require(await tx.ReplaceAsync(ProviderState, state with { Payload = statePayload }, state.Version, token), "replace state"); counters.Writes++;
            Require(await tx.ReplaceAsync(TargetFence, fence with { Payload = fencePayload }, fence.Version, token), "replace fence"); counters.Writes++;
            return count;
        }));
    timer.Stop();
    mongoCommands.Disable();
    sampleCts.Cancel();
    await sampler;

    long allocated = GC.GetTotalAllocatedBytes(false) - allocatedBefore;
    long managedDelta = Math.Max(0, peakManaged - baselineManaged);
    long privateDelta = Math.Max(0, peakPrivate - baselinePrivate);
    long workingDelta = Math.Max(0, peakWorking - baselineWorking);
    long peakJobCommit = checked((long)job.PeakProcessMemoryUsed);
    long jobCommitDelta = Math.Max(0, peakJobCommit - baselinePrivate);
    process.Refresh();
    long peakWorkingHighWaterDelta = Math.Max(0, process.PeakWorkingSet64 - baselineWorking);
    long authoritative = Math.Max(Math.Max(jobCommitDelta, peakWorkingHighWaterDelta), managedDelta);
    PhaseResult coveredPhase = new(0, 0, true);
    PhaseResult mirrorPhase = new(0, 0, true);
    PhaseResult d3Phase = new(0, 0, true);
    if (caseName == "retire" && result.IsSuccess)
    {
        CoveredResult covered = await FinalizeCoveredAsync(count);
        coveredPhase = covered.Phase;
        mirrorPhase = await FinalizeMirrorAsync(store, count, covered.Payload);
    }
    else if (caseName == "append" && result.IsSuccess)
        d3Phase = await FinalizeD3AcceptedAsync(store);
    FinalState finalState = await InspectAsync(store, count);
    if (caseName == "retire")
    {
        Require(result.IsSuccess && result.Value!.Value == count, $"commit result {result.Category}/{result.DiagnosticCode}");
        Require(finalState == new FinalState(0, true, true, true, true), "committed final state");
    }
    else if (caseName == "append")
    {
        Require(result.IsSuccess && result.Value!.Value == CandidateLimit, $"append result {result.Category}/{result.DiagnosticCode}");
        Require(finalState == new FinalState(CandidateLimit, false, false, false, false), "append final state");
    }
    else if (caseName == "limit")
    {
        Require(!result.IsSuccess && result.DiagnosticCode == "annotation-chain-limit-v1", $"limit result {result.Category}/{result.DiagnosticCode}");
        Require(finalState == new FinalState(CandidateLimit, false, false, false, false), "limit final state");
        Require(counters.Writes == 0 && counters.Deletes == 0, "limit mutation counters");
    }
    else if (caseName == "corrupt")
    {
        Require(!result.IsSuccess && result.Category == StorageResultCategory.Corruption, $"integrity result {result.Category}/{result.DiagnosticCode}");
        Require(finalState == new FinalState(CandidateLimit + 1, false, false, false, false), "corrupt final state");
        Require(counters.Writes == 0 && counters.Deletes == 0, "limit mutation counters");
    }
    else throw new InvalidOperationException($"unknown case {caseName}");
    Require(counters.Queries == providerCounters.Queries && counters.PointReads == providerCounters.PointReads &&
        counters.Writes == providerCounters.Writes && counters.Deletes == providerCounters.Deletes,
        "provider wrapper/manual counter disagreement");

    var output = new
    {
        provider, case_name = caseName, count, repetition, cache_posture = cachePosture,
        category = result.Category.ToString(), diagnostic = result.DiagnosticCode,
        elapsed_ms = Math.Round(timer.Elapsed.TotalMilliseconds, 3),
        authoritative_memory_bytes = authoritative,
        peak_managed_delta_bytes = managedDelta,
        peak_private_delta_bytes = privateDelta,
        peak_working_delta_bytes = workingDelta,
        peak_job_commit_bytes = peakJobCommit,
        job_commit_delta_bytes = jobCommitDelta,
        peak_working_highwater_delta_bytes = peakWorkingHighWaterDelta,
        allocated_bytes = allocated,
        counters.Queries, counters.PointReads, counters.Writes, counters.Deletes,
        provider_transaction_bytes = providerCounters.LogicalBytes,
        mongo_command_count = mongoCommands.Count,
        mongo_command_bytes = mongoCommands.Bytes,
        seeded_payload_bytes = totals.PayloadBytes,
        seeded_documents = totals.Documents,
        final_raw_rows = finalState.RawRows,
        final_evidence = finalState.Evidence,
        final_retirement_receipt = finalState.RetirementReceipt,
        final_sample_receipt = finalState.SampleReceipt,
        final_mirror_transition = finalState.MirrorTransition,
        covered_elapsed_ms = coveredPhase.ElapsedMilliseconds,
        covered_memory_bytes = coveredPhase.MemoryBytes,
        covered_verified = coveredPhase.Verified,
        mirror_elapsed_ms = mirrorPhase.ElapsedMilliseconds,
        mirror_memory_bytes = mirrorPhase.MemoryBytes,
        mirror_verified = mirrorPhase.Verified,
        d3_elapsed_ms = d3Phase.ElapsedMilliseconds,
        d3_memory_bytes = d3Phase.MemoryBytes,
        d3_verified = d3Phase.Verified,
        protocol_candidate = "unpublished-successor",
    };
    Console.WriteLine(JsonSerializer.Serialize(output));
}
finally
{
    if (mode == "combined" && suppliedDatabase is null && client is not null) await client.DropDatabaseAsync(database);
    if (mode == "combined" && suppliedPath is null && File.Exists(path)) File.Delete(path);
}

string? Value(string prefix) => args.SingleOrDefault(x => x.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];

ITransactionalDocumentStore CreateStore(string litePath, string mongoDatabase) => client is null
    ? new LiteDbTransactionalDocumentStore($"Filename={litePath};Connection=shared")
    : new MongoDbTransactionalDocumentStore(client, mongoDatabase);

MongoClientSettings MongoSettings(string connectionString, MongoCommandCounters counters)
{
    MongoClientSettings settings = MongoClientSettings.FromConnectionString(connectionString);
    settings.ClusterConfigurator = builder => builder.Subscribe<CommandStartedEvent>(counters.Observe);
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
        await Insert(Boundary, StorageDocument.Create("active", Candidate("fdrs-annotation-boundary-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("activation")), Hash32(Encoding.ASCII.GetBytes("boundary")))));
        await Insert(ProviderState, StorageDocument.Create("state", Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_853_000_000L, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("state")))));
        for (int i = 0; i < 4; i++) await Insert(ProviderSlots, StorageDocument.Create($"slot/{i}", ProviderSlotPayload(i, i == 3)));
        await Insert(TargetFence, StorageDocument.Create(Target, Candidate("fdrs-annotation-target-fence-v1", 1, Target, "available", DeterministicGuid(rows), Hash32(Encoding.ASCII.GetBytes("required")), FixedUtc())));
        await Insert(Samples, StorageDocument.Create(Target, Candidate("fdrs-sample-retained-v1", 1, Machine, long.MaxValue - 1000, Target, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("sample")))));
        await Insert(Heads, StorageDocument.Create(Target, RetainedHeadPayload(rows)));
        await Insert(RequiredIntents, StorageDocument.Create(Target, Candidate("fdrs-retirement-intent-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), Hash32(Encoding.ASCII.GetBytes("provider-scope")), new string('e', 128), long.MaxValue - 1000, DeterministicGuid(rows + 1000), Hash32(Encoding.ASCII.GetBytes("head")), new string('p', 128), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), Hash32(Encoding.ASCII.GetBytes("auth")))));
        await Insert(Mirrors, StorageDocument.Create("provider", Candidate("fdrs-checkpoint-mirror-seed-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("mirror")))));

        for (int generation = 1; generation <= rows; generation++)
        {
            byte[] raw = RawRecordPayload(generation);
            byte[] manifest = ManifestPayload(generation);
            byte[] receipt = AppendReceiptPayload(generation, raw, manifest);
            await Insert(RawRecords, Doc($"raw-{generation:D4}", raw, generation));
            await Insert(Manifests, Doc($"manifest-{generation:D4}", manifest, generation));
            await Insert(AppendReceipts, Doc($"receipt-{generation:D4}", receipt, generation));
        }
        for (int ordinal = 0; ordinal < D3Rows; ordinal++)
        {
            string d3State = caseName == "append" && ordinal == 0 ? "pending" : "accepted";
            await Insert(D3Evidence, StorageDocument.Create($"d3-{ordinal:D2}", D3Payload(ordinal, d3State), [new("target", StorageScalar.From(Target)), new("ordinal", StorageScalar.From((long)ordinal))]));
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

async Task<FinalState> InspectAsync(ITransactionalDocumentStore store, int rows)
{
    StorageResult<StorageCommit<FinalState>> inspect = await store.ExecuteAsync(new StorageTransactionRequest<FinalState>(partition, $"inspect-{rows}", async (tx, token) =>
    {
        List<StorageDocument> raw = await QueryGeneration(tx, RawRecords, CandidateLimit + 2, new Counters(), token);
        StorageDocument? evidence = await tx.GetAsync(RetirementEvidence, Target, token);
        StorageDocument? receipt = await tx.GetAsync(RetirementReceipts, Target, token);
        StorageDocument? sampleReceipt = await tx.GetAsync(SampleEvictionReceipts, Target, token);
        StorageDocument mirror = await tx.GetAsync(Mirrors, "provider", token) ?? throw new InvalidOperationException("mirror missing");
        bool transitioned = mirror.Payload.Span.StartsWith(Encoding.ASCII.GetBytes("fdrs-retirement-checkpoint-mirror-v1\0"));
        return new FinalState(raw.Count, evidence is not null, receipt is not null, sampleReceipt is not null, transitioned);
    }));
    Require(inspect.IsSuccess, $"inspect {inspect.Category}/{inspect.DiagnosticCode}");
    return inspect.Value!.Value;
}

FixtureTotals ExpectedFixtureTotals(int rows)
{
    int documents = 13 + D3Rows + (3 * rows);
    long bytes =
        Candidate("fdrs-annotation-boundary-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("activation")), Hash32(Encoding.ASCII.GetBytes("boundary"))).Length +
        Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_853_000_000L, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("state"))).Length +
        Enumerable.Range(0, 4).Sum(i => ProviderSlotPayload(i, i == 3).Length) +
        Candidate("fdrs-annotation-target-fence-v1", 1, Target, "available", DeterministicGuid(rows), Hash32(Encoding.ASCII.GetBytes("required")), FixedUtc()).Length +
        Candidate("fdrs-sample-retained-v1", 1, Machine, long.MaxValue - 1000, Target, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("sample"))).Length +
        RetainedHeadPayload(rows).Length +
        Candidate("fdrs-retirement-intent-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), Hash32(Encoding.ASCII.GetBytes("provider-scope")), new string('e', 128), long.MaxValue - 1000, DeterministicGuid(rows + 1000), Hash32(Encoding.ASCII.GetBytes("head")), new string('p', 128), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), Hash32(Encoding.ASCII.GetBytes("auth"))).Length +
        Candidate("fdrs-checkpoint-mirror-seed-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("mirror"))).Length +
        Enumerable.Range(0, D3Rows).Sum(i => D3Payload(i, caseName == "append" && i == 0 ? "pending" : "accepted").Length) +
        D3PointerPayload().Length + D3LedgerPayload().Length;
    for (int generation = 1; generation <= rows; generation++)
    {
        byte[] raw = RawRecordPayload(generation);
        byte[] manifest = ManifestPayload(generation);
        bytes += raw.Length + manifest.Length + AppendReceiptPayload(generation, raw, manifest).Length;
    }
    return new FixtureTotals(documents, bytes);
}

async Task<CoveredResult> FinalizeCoveredAsync(int rows)
{
    var timer = Stopwatch.StartNew();
    Process process = Process.GetCurrentProcess();
    process.Refresh();
    long baseline = process.PrivateMemorySize64;

    byte[] covered = CoveredPayload(rows);
    Require(covered.Length <= 4096, "covered envelope bound");

    await Task.Yield();
    timer.Stop();
    process.Refresh();
    return new CoveredResult(covered,
        new PhaseResult(Math.Round(timer.Elapsed.TotalMilliseconds, 3), Math.Max(0, process.PrivateMemorySize64 - baseline), true));
}

async Task<PhaseResult> FinalizeMirrorAsync(ITransactionalDocumentStore store, int rows, byte[] covered)
{
    var timer = Stopwatch.StartNew();
    Process process = Process.GetCurrentProcess();
    process.Refresh();
    long baseline = process.PrivateMemorySize64;
    StorageResult<StorageCommit<bool>> result = await store.ExecuteAsync(
        new StorageTransactionRequest<bool>(partition, $"mirror-covered-{rows}", async (tx, token) =>
        {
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

    timer.Stop();
    process.Refresh();
    Require(result.IsSuccess && result.Value!.Value, $"covered mirror result {result.Category}/{result.DiagnosticCode}");
    return new PhaseResult(Math.Round(timer.Elapsed.TotalMilliseconds, 3), Math.Max(0, process.PrivateMemorySize64 - baseline), true);
}

async Task<PhaseResult> FinalizeD3AcceptedAsync(ITransactionalDocumentStore store)
{
    var timer = Stopwatch.StartNew();
    Process process = Process.GetCurrentProcess();
    process.Refresh();
    long baseline = process.PrivateMemorySize64;
    StorageResult<StorageCommit<bool>> result = await store.ExecuteAsync(
        new StorageTransactionRequest<bool>(partition, "d3-finalize-accepted", async (tx, token) =>
        {
            string id = "d3-00";
            StorageDocument pending = await tx.GetAsync(D3Evidence, id, token)
                ?? throw new InvalidOperationException("pending D3 evidence missing");
            Require(pending.Payload.Span.IndexOf(Encoding.UTF8.GetBytes("pending")) >= 0, "D3 evidence must be pending");
            return await tx.ReplaceAsync(D3Evidence, pending with { Payload = D3Payload(0, "accepted") }, pending.Version, token);
        }));
    timer.Stop();
    process.Refresh();
    Require(result.IsSuccess && result.Value!.Value, $"D3 finalize result {result.Category}/{result.DiagnosticCode}");
    return new PhaseResult(Math.Round(timer.Elapsed.TotalMilliseconds, 3), Math.Max(0, process.PrivateMemorySize64 - baseline), true);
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

byte[] ManifestPayload(int generation) => Candidate("fdrs-annotation-manifest-v1", 1, Hash32(Encoding.ASCII.GetBytes("head-key")), generation, DeterministicGuid(generation), generation == 1 ? null : DeterministicGuid(generation - 1), new string('r', 128), new string('q', 128), Hash32(Encoding.ASCII.GetBytes($"draft-{generation}")), Hash32(Encoding.ASCII.GetBytes($"record-{generation}")), FixedUtc().AddTicks(generation), Hash32(Encoding.ASCII.GetBytes($"previous-{generation}")), Hash32(Encoding.ASCII.GetBytes($"result-{generation}")));
byte[] AppendReceiptPayload(int generation, byte[] raw, byte[] manifest) => Candidate("fdrs-annotation-append-receipt-v1", 1, new string('q', 128), Machine, "event-annotation-added", Hash32(raw), DeterministicVersion7Guid(generation), new string('o', 128), Hash32(manifest), Hash32(raw), FixedUtc().AddTicks(generation));
byte[] D3Payload(int ordinal, string state = "accepted") => ordinal switch
{
    0 => Candidate("report-source-operation-header-v1", 1, new string('o', 128), state, 32, Hash32(Encoding.ASCII.GetBytes("draft")), Hash32(Encoding.ASCII.GetBytes("header")), FixedUtc(), long.MaxValue),
    <= 32 => Candidate("report-source-operation-attempt-v1", 1, new string('o', 128), ordinal, state, Hash32(Encoding.ASCII.GetBytes($"attempt-{ordinal}")), new string('r', 128), Hash32(Encoding.ASCII.GetBytes($"acceptance-{ordinal}")), FixedUtc().AddTicks(ordinal), long.MaxValue - ordinal),
    _ => Candidate("report-source-operation-quiescence-v1", 1, new string('o', 128), "resolved", 0, Hash32(Encoding.ASCII.GetBytes("ledger")), Hash32(Encoding.ASCII.GetBytes("epoch")), FixedUtc().AddTicks(ordinal), long.MaxValue - ordinal),
};
byte[] D3PointerPayload() => Candidate("report-source-control-pointer-v1", 1, Machine, long.MaxValue - 500,
    Hash32(Encoding.ASCII.GetBytes("ledger")), Hash32(Encoding.ASCII.GetBytes("checkpoint")),
    Hash32(Encoding.ASCII.GetBytes("history")), FixedUtc());
byte[] D3LedgerPayload() => Candidate("report-source-control-ledger-v1", 1, Machine, long.MaxValue - 500,
    34, Hash32(Encoding.ASCII.GetBytes("mutation-set")), Hash32(Encoding.ASCII.GetBytes("previous-ledger")),
    Hash32(Encoding.ASCII.GetBytes("ledger-self")), FixedUtc());
byte[] RetainedHeadPayload(int generation) => Candidate("fdrs-annotation-head-v1", 1, Machine, long.MaxValue - 1000, generation, generation, DeterministicGuid(generation), new string('r', 128), new string('q', 128), Hash32(Encoding.ASCII.GetBytes("final-chain")), "retained", null, null, null, Hash32(Encoding.ASCII.GetBytes("head-self")));
byte[] EvictedHeadPayload(int generation, ReadOnlySpan<byte> retainedHead) => Candidate("fdrs-annotation-head-v1", 1, Machine, long.MaxValue - 1000, generation, generation, DeterministicGuid(generation), new string('r', 128), new string('q', 128), Hash32(Encoding.ASCII.GetBytes("final-chain")), "evicted", FixedUtc(), Hash32(Encoding.ASCII.GetBytes("target-record")), Hash32(retainedHead), Hash32(Encoding.ASCII.GetBytes("evicted-self")));
byte[] RetirementEvidencePayload(int generation, byte[] root) => Candidate("fdrs-annotation-content-retirement-v1", 1, Hash32(Encoding.ASCII.GetBytes("head-key")), Machine, long.MaxValue - 1000, generation, generation, Hash32(Encoding.ASCII.GetBytes("retained-head")), Hash32(Encoding.ASCII.GetBytes("final-chain")), new HashValue(root), new string('x', 128), new string('p', 128), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("retirement-evidence")));
byte[] RetirementReceiptPayload(int generation, HashValue evidence, HashValue evictedHead, HashValue sampleReceipt) => Candidate("fdrs-annotation-content-retirement-receipt-v1", 1, DeterministicGuid(generation + 2000), Hash32(Encoding.ASCII.GetBytes("retained-head")), new string('p', 128), Hash32(Encoding.ASCII.GetBytes("evidence-key")), evidence, evictedHead, new string('z', 128), sampleReceipt, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("retirement-receipt")));
byte[] ProviderSlotPayload(int ordinal, bool bound) => bound
    ? Candidate("fdrs-annotation-provider-slot-v1", 1, (byte)ordinal, "bound", 9_223_372_036_853_000_000L,
        new string('r', 128), new string('m', 128), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("request")),
        FixedUtc(), FixedUtc().AddMinutes(5), new string('o', 128), FixedUtc(), FixedUtc().AddMinutes(30), (byte)6,
        Hash32(Encoding.ASCII.GetBytes($"slot-{ordinal}")))
    : Candidate("fdrs-annotation-provider-slot-v1", 1, (byte)ordinal, "empty", 9_223_372_036_853_000_000L,
        null, null, null, null, null, null, null, null, null, (byte)0, Hash32(Encoding.ASCII.GetBytes($"slot-{ordinal}")));
byte[] CoveredPayload(int rows) => Candidate(
    "fdrs-retirement-checkpoint-covered-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")),
    Hash32(Encoding.ASCII.GetBytes("provider-scope")), long.MaxValue - 999, DeterministicGuid(rows + 1000),
    Hash32(Encoding.ASCII.GetBytes("required")), Hash32(Encoding.ASCII.GetBytes("retirement-evidence")),
    Hash32(Encoding.ASCII.GetBytes("retirement-receipt")), Hash32(Encoding.ASCII.GetBytes("checkpoint")),
    Hash32(Encoding.ASCII.GetBytes("root")), long.MaxValue - 999, Hash32(Encoding.ASCII.GetBytes("auth")));
byte[] CoveredMirrorPayload(byte[] covered, ReadOnlySpan<byte> required, ReadOnlySpan<byte> evidence,
    ReadOnlySpan<byte> receipt, ReadOnlySpan<byte> predecessor) => Candidate(
    "fdrs-retirement-checkpoint-mirror-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")),
    long.MaxValue - 999, Hash32(covered), Hash32(required), Hash32(evidence), Hash32(receipt),
    long.MaxValue - 999, Hash32(predecessor));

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

void DescribeFixture()
{
    Console.Out.NewLine = "\n";
    byte[] raw1 = RawRecordPayload(1);
    byte[] raw512 = RawRecordPayload(512);
    byte[] manifest1 = ManifestPayload(1);
    byte[] manifest512 = ManifestPayload(512);
    byte[] receipt1 = AppendReceiptPayload(1, raw1, manifest1);
    byte[] receipt512 = AppendReceiptPayload(512, raw512, manifest512);
    byte[] retainedHead = RetainedHeadPayload(512);
    byte[] recordRoot = SHA256.HashData(Encoding.ASCII.GetBytes("fixture-record-set-root"));
    byte[] retirementEvidence = RetirementEvidencePayload(512, recordRoot);
    byte[] evictedHead = EvictedHeadPayload(512, retainedHead);
    byte[] sampleReceipt = Candidate("fdrs-sample-eviction-receipt-v1", 1, Target, Hash32(Encoding.ASCII.GetBytes("sample")), FixedUtc());
    byte[] retirementReceipt = RetirementReceiptPayload(512, Hash32(retirementEvidence), Hash32(evictedHead), Hash32(sampleReceipt));
    var families = new Dictionary<string, object>
    {
        ["boundary"] = new { count = 1, bytes = Candidate("fdrs-annotation-boundary-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("activation")), Hash32(Encoding.ASCII.GetBytes("boundary"))).Length },
        ["provider_state"] = new { count = 1, bytes = Candidate("fdrs-annotation-provider-state-v1", 1, Hash32(Encoding.ASCII.GetBytes("provider-scope")), 9_223_372_036_853_000_000L, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("state"))).Length },
        ["provider_slots"] = new { count = 4, empty_count = 3, empty_bytes = ProviderSlotPayload(0, false).Length, bound_count = 1, bound_bytes = ProviderSlotPayload(3, true).Length },
        ["target_fence"] = new { count = 1, bytes = Candidate("fdrs-annotation-target-fence-v1", 1, Target, "available", DeterministicGuid(512), Hash32(Encoding.ASCII.GetBytes("required")), FixedUtc()).Length },
        ["sample"] = new { count = 1, bytes = Candidate("fdrs-sample-retained-v1", 1, Machine, long.MaxValue - 1000, Target, FixedUtc(), Hash32(Encoding.ASCII.GetBytes("sample"))).Length },
        ["retained_head"] = new { count = 1, bytes = retainedHead.Length },
        ["manifest"] = new { count = 512, generation_1_bytes = manifest1.Length, generation_512_bytes = manifest512.Length },
        ["raw_record"] = new { count = 512, generation_1_bytes = raw1.Length, generation_512_bytes = raw512.Length },
        ["append_receipt"] = new { count = 512, generation_1_bytes = receipt1.Length, generation_512_bytes = receipt512.Length },
        ["d3_evidence"] = new { count = D3Rows, operation_header_count = 1, operation_header_bytes = D3Payload(0).Length, attempt_count = 32, attempt_1_bytes = D3Payload(1).Length, attempt_32_bytes = D3Payload(32).Length, quiescence_count = 1, quiescence_bytes = D3Payload(33).Length },
        ["d3_pointer"] = new { count = 1, bytes = D3PointerPayload().Length },
        ["d3_current_ledger"] = new { count = 1, bytes = D3LedgerPayload().Length },
        ["required_intent"] = new { count = 1, bytes = Candidate("fdrs-retirement-intent-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), Hash32(Encoding.ASCII.GetBytes("provider-scope")), new string('e', 128), long.MaxValue - 1000, DeterministicGuid(1512), Hash32(Encoding.ASCII.GetBytes("head")), new string('p', 128), FixedUtc(), Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), Hash32(Encoding.ASCII.GetBytes("auth"))).Length },
        ["checkpoint_mirror_predecessor"] = new { count = 1, bytes = Candidate("fdrs-checkpoint-mirror-seed-v1", 1, Hash32(Encoding.ASCII.GetBytes("authority")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("checkpoint")), Hash32(Encoding.ASCII.GetBytes("root")), long.MaxValue - 1000, Hash32(Encoding.ASCII.GetBytes("mirror"))).Length },
        ["retirement_evidence"] = new { count = 1, bytes = retirementEvidence.Length },
        ["evicted_head"] = new { count = 1, bytes = evictedHead.Length },
        ["sample_eviction_receipt"] = new { count = 1, bytes = sampleReceipt.Length },
        ["retirement_receipt"] = new { count = 1, bytes = retirementReceipt.Length },
        ["covered_attestation"] = new { count = 1, bytes = CoveredPayload(512).Length },
        ["covered_mirror"] = new { count = 1, bytes = CoveredMirrorPayload(CoveredPayload(512), Encoding.ASCII.GetBytes("required"), retirementEvidence, retirementReceipt, Encoding.ASCII.GetBytes("predecessor")).Length },
    };
    string json = JsonSerializer.Serialize(new { contract = "d4a-exact-proof-fixture-v1", families }, new JsonSerializerOptions { WriteIndented = true });
    Console.Write(json.Replace("\r\n", "\n", StringComparison.Ordinal));
    Console.Write('\n');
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
    using var cts = new CancellationTokenSource();
    Task sampler = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                cts.Token.ThrowIfCancellationRequested();
                peak = Math.Max(peak, GC.GetTotalMemory(false));
                await Task.Delay(1, cts.Token);
            }
        }
        catch (OperationCanceledException) { }
    });
    byte[] reused = GC.AllocateUninitializedArray<byte>(64 * 1024 * 1024, pinned: false);
    for (int index = 0; index < reused.Length; index += 4096) reused[index] = 0x5a;
    await Task.Delay(25);
    GC.KeepAlive(reused);
    cts.Cancel();
    await sampler;
    long delta = peak - baseline;
    Require(delta >= 60L * 1024 * 1024, $"managed reuse calibration delta={delta}");
    Console.WriteLine(JsonSerializer.Serialize(new { calibration = "managed-precommitted-reuse-64mib", baseline_managed_bytes = baseline, peak_managed_bytes = peak, delta_bytes = delta }));
}

void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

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
    private int enabled;
    private long count;
    private long bytes;
    public long Count => Interlocked.Read(ref count);
    public long Bytes => Interlocked.Read(ref bytes);
    public void ResetAndEnable() { Interlocked.Exchange(ref count, 0); Interlocked.Exchange(ref bytes, 0); Volatile.Write(ref enabled, 1); }
    public void Disable() => Volatile.Write(ref enabled, 0);
    public void Observe(CommandStartedEvent value)
    {
        if (Volatile.Read(ref enabled) == 0) return;
        Interlocked.Increment(ref count);
        Interlocked.Add(ref bytes, value.Command.ToBson().Length);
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
sealed record FinalState(int RawRows, bool Evidence, bool RetirementReceipt, bool SampleReceipt, bool MirrorTransition);
sealed record PhaseResult(double ElapsedMilliseconds, long MemoryBytes, bool Verified);
sealed record CoveredResult(byte[] Payload, PhaseResult Phase);
sealed record HashValue(byte[] Bytes);

sealed class NativeJob : IDisposable
{
    private readonly nint handle;
    private NativeJob(nint handle) => this.handle = handle;

    public static NativeJob CreateAndAssignCurrentProcess()
    {
        nint handle = CreateJobObjectW(0, null);
        if (handle == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "CreateJobObject failed");
        if (!AssignProcessToJobObject(handle, GetCurrentProcess()))
        {
            int error = Marshal.GetLastWin32Error(); CloseHandle(handle);
            throw new System.ComponentModel.Win32Exception(error, "AssignProcessToJobObject failed");
        }
        return new NativeJob(handle);
    }

    public ulong PeakProcessMemoryUsed
    {
        get
        {
            int size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
            nint buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (!QueryInformationJobObject(handle, 9, buffer, (uint)size, out _))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "QueryInformationJobObject failed");
                return (ulong)Marshal.PtrToStructure<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>(buffer).PeakProcessMemoryUsed;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }

    public void Dispose() => CloseHandle(handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(nint job, nint process);
    [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(nint job, int informationClass, nint information, uint length, out uint returnLength);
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
}
