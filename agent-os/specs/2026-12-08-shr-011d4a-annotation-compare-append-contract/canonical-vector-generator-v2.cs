using System.Buffers.Binary;
using System.Globalization;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    private const string MatrixFileName = "canonical-vector-manifest-v2.txt";
    private const string CompletedManifestFileName = "canonical-vector-manifest-v2.completed.txt";
    private const string MatrixSha256 = "0760512cd15f8629f3b01fa4de7445d3e9fdb0fc43d6582377f3ed2b28f71f0d";
    private const string GeneratorContract = "shr-011d4a-canonical-vector-generator-v2";

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length < 1)
            {
                throw new UsageException("Expected: generate <absent-output-directory> | verify <output-directory> | export-inputs <absent-output-file> | self-test");
            }

            string sourceDirectory = AppContext.BaseDirectory;
            string localMatrix = Path.Combine(sourceDirectory, MatrixFileName);
            if (!File.Exists(localMatrix))
            {
                sourceDirectory = Directory.GetCurrentDirectory();
                localMatrix = Path.Combine(sourceDirectory, MatrixFileName);
            }

            Matrix matrix = Matrix.Load(localMatrix, MatrixSha256);
            VectorBuilder builder = new(matrix);
            switch (args[0])
            {
                case "generate" when args.Length == 2:
                    PackageWriter.Generate(builder.Build(), args[1]);
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        state = "generated",
                        matrixSha256 = MatrixSha256,
                        accepted = matrix.Accepted.Count,
                        scenarios = matrix.Scenarios.Count,
                        rejected = matrix.Rejected.Count,
                        files = builder.ExpectedFileCount,
                    }));
                    return 0;

                case "verify" when args.Length == 2:
                    PackageWriter.Verify(builder.Build(), args[1]);
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        state = "verified",
                        matrixSha256 = MatrixSha256,
                        accepted = matrix.Accepted.Count,
                        scenarios = matrix.Scenarios.Count,
                        rejected = matrix.Rejected.Count,
                        files = builder.ExpectedFileCount,
                    }));
                    return 0;

                case "self-test" when args.Length == 1:
                    builder.Build();
                    builder.RunMutationSensitivity();
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        state = "self-test-pass",
                        matrixSha256 = MatrixSha256,
                        accepted = matrix.Accepted.Count,
                        scenarios = matrix.Scenarios.Count,
                        rejected = matrix.Rejected.Count,
                    }));
                    return 0;

                case "export-inputs" when args.Length == 2:
                    InputAuthorityExporter.Export(matrix, args[1]);
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        state = "input-authority-exported",
                        matrixSha256 = MatrixSha256,
                        accepted = matrix.Accepted.Count,
                        selectedRejected = InputAuthorityExporter.SelectedRejectionCount,
                        output = Path.GetFullPath(args[1]),
                    }));
                    return 0;

                default:
                    throw new UsageException("Expected: generate <absent-output-directory> | verify <output-directory> | export-inputs <absent-output-file> | self-test");
            }
        }
        catch (UsageException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }

    internal static string Contract => GeneratorContract;
    internal static string MatrixHash => MatrixSha256;
    internal static string CompletedManifest => CompletedManifestFileName;
}

internal static class InputAuthorityExporter
{
    private static readonly IReadOnlyDictionary<string, string> SelectedRejections = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["reject.key.append-operation.wrong-domain"] = "accept.key.append-operation",
        ["reject.boundary.partial-namespace"] = "accept.boundary.activation-generation-zero",
        ["reject.state.clock-backward-mutation"] = "accept.state.generation-ordinary",
        ["reject.slot.transfer-6"] = "accept.slot.transfer-5",
        ["reject.fence.retiring-missing-required-intent"] = "accept.fence.retiring",
        ["reject.head.generation-512"] = "accept.head.evicted-generation-511",
        ["reject.manifest.wrong-zero-chain"] = "accept.manifest.generation-1-zero-chain",
        ["reject.append-receipt.wrong-head"] = "accept.append-receipt.generation-511",
        ["reject.acceptance.generation-512"] = "accept.acceptance.ordinary-correction",
        ["reject.retirement-evidence.wrong-record-set-root"] = "accept.retirement-evidence.generation-511",
        ["reject.retirement-receipt.wrong-evidence"] = "accept.retirement-receipt.generation-511",
        ["reject.d4v-intent.wrong-discriminator"] = "accept.d4v-intent.generation-511",
        ["reject.d4v-required.wrong-genesis"] = "accept.d4v-required.generation-511",
        ["reject.d4v-covered.wrong-discriminator"] = "accept.d4v-covered.generation-511",
        ["reject.d4v-proven-not-committed.wrong-discriminator"] = "accept.d4v-proven-not-committed.generation-1",
        ["reject.d4v-mirror.proven-not-committed.missing-latest-evidence"] = "accept.d4v-mirror.proven-not-committed",
        ["reject.record-set-root.wrong-genesis"] = "accept.record-set-root.generation-1",
    };

    public static int SelectedRejectionCount => SelectedRejections.Count;

    public static void Export(Matrix matrix, string outputPath)
    {
        string absolute = Path.GetFullPath(outputPath);
        if (File.Exists(absolute) || Directory.Exists(absolute))
        {
            throw new InvalidDataException("Input-authority output path must be absent.");
        }

        AcceptedFactory accepted = new();
        JsonArray acceptedRows = [];
        SortedSet<string> utcValues = new(StringComparer.Ordinal);
        foreach (string name in matrix.Accepted)
        {
            byte[] bytes = accepted.Build(name);
            acceptedRows.Add(DescribeAccepted(name, bytes, accepted, utcValues));
        }

        JsonArray rejectedRows = [];
        foreach ((string name, string baseName) in SelectedRejections.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            RejectionFixture fixture = RejectionFactory.Build(name, accepted);
            RejectionResult proof = RejectionFactory.Prove(fixture, accepted);
            if (proof != fixture.Result)
            {
                throw new InvalidDataException($"Selected rejection proof changed for {name}.");
            }
            rejectedRows.Add(DescribeRejected(name, baseName, fixture, accepted.Build(baseName), utcValues));
        }

        JsonObject root = new()
        {
            ["contract"] = "shr-011d4a-canonical-vector-input-authority-v2",
            ["matrixSha256"] = Program.MatrixHash,
            ["purpose"] = "Self-contained semantic inputs for an independent implementation. The canonical generator and generated package are forbidden as byte-authority inputs during independent reproduction.",
            ["encoding"] = "published-cbe-v1+d4a-named-record-hash32",
            ["cbe"] = new JsonObject
            {
                ["maximumRecordBytes"] = Cbe.MaximumRecordBytes,
                ["integerEncoding"] = "minimal base-10 ASCII; zero is 0; no sign or leading zero except zero",
                ["utcEncoding"] = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                ["hashEncoding"] = "raw 32-byte SHA-256 payload under tag 09",
                ["recordEncoding"] = "ASCII discriminator + one NUL byte + u32be field count + ordered fields; each field is u32be ASCII name byte length + ASCII name + one-byte tag + u32be payload length + payload",
                ["selfFingerprint"] = "SHA-256 of the exact record encoding before appending ordered SelfFingerprint:hash32; append that raw digest as the final field and re-encode",
            },
            ["constants"] = DescribeConstants(accepted.Context),
            ["asciiHashLabels"] = new JsonArray(accepted.Context.ObservedLabels.OrderBy(x => x, StringComparer.Ordinal).Select(x => (JsonNode?)JsonValue.Create(x)).ToArray()),
            ["utcValues"] = new JsonArray(utcValues.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray()),
            ["acceptedCount"] = acceptedRows.Count,
            ["accepted"] = acceptedRows,
            ["selectedRejectionCount"] = rejectedRows.Count,
            ["selectedRejections"] = rejectedRows,
        };

        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(root, new JsonSerializerOptions { WriteIndented = true });
        using FileStream stream = new(absolute, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(json);
        stream.WriteByte((byte)'\n');
    }

    private static JsonObject DescribeConstants(FixtureContext context)
    {
        JsonObject labeledHashes = new();
        foreach ((string name, string label, byte[] value) in new[]
        {
            ("providerScope", "provider-scope.vector", context.ProviderScope),
            ("requestFingerprint", "request-fingerprint.vector", context.RequestFingerprint),
            ("draftFingerprint", "draft-fingerprint.vector", context.DraftFingerprint),
            ("recordFingerprint", "record-fingerprint.vector", context.RecordFingerprint),
            ("receiptFingerprint", "receipt-fingerprint.vector", context.ReceiptFingerprint),
            ("sampleEvictionReceiptFingerprint", "sample-eviction-receipt.vector", context.SampleEvictionReceiptFingerprint),
            ("noPossibleCommitProofFingerprint", "no-possible-commit-proof.vector", context.NoPossibleCommitProofFingerprint),
            ("authenticationBinding", "authentication-binding.vector", context.AuthenticationBinding),
        })
        {
            labeledHashes[name] = new JsonObject { ["asciiLabel"] = label, ["sha256"] = LowerHex(value) };
        }

        return new JsonObject
        {
            ["baseUtc"] = FixtureContext.BaseUtc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture),
            ["machineId"] = FixtureContext.MachineId,
            ["sampleEventId"] = FixtureContext.SampleEventId.ToString(CultureInfo.InvariantCulture),
            ["reservationId"] = FixtureContext.ReservationId,
            ["annotationId"] = FixtureContext.AnnotationId,
            ["priorAnnotationId"] = FixtureContext.PriorAnnotationId,
            ["d3OperationId"] = FixtureContext.D3OperationId,
            ["recordId"] = FixtureContext.RecordId,
            ["receiptId"] = FixtureContext.ReceiptId,
            ["authorityId"] = FixtureContext.AuthorityId,
            ["providerInstanceId"] = FixtureContext.ProviderInstanceId,
            ["policyRevision"] = FixtureContext.PolicyRevision,
            ["retirementReason"] = FixtureContext.RetirementReason,
            ["zeroChain"] = LowerHex(context.ZeroChain),
            ["virginHead"] = LowerHex(context.VirginHead),
            ["checkpointGenesis"] = LowerHex(context.CheckpointGenesis),
            ["cumulativeGenesis"] = LowerHex(context.CumulativeGenesis),
            ["recordSetGenesis"] = LowerHex(context.RecordSetGenesis),
            ["labeledHashes"] = labeledHashes,
        };
    }

    private static JsonObject DescribeAccepted(string name, byte[] bytes, AcceptedFactory accepted, ISet<string> utcValues)
    {
        JsonObject row = new()
        {
            ["name"] = name,
            ["length"] = bytes.Length,
            ["sha256"] = Hex.Hash(bytes),
        };
        if (name.StartsWith("accept.key.", StringComparison.Ordinal))
        {
            string text = Encoding.UTF8.GetString(bytes);
            row["family"] = "key";
            row["kind"] = "utf8-key-preimage";
            row["utf8Text"] = text;
            row["lines"] = new JsonArray(text.Split('\n').Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
            row["derivedKeySha256"] = Hex.Hash(bytes);
            return row;
        }
        if (name == "accept.boundary.activation-aggregate-preimage")
        {
            row["family"] = "boundary";
            row["kind"] = "activation-aggregate-preimage";
            row["domainAscii"] = "fdrs-annotation-activation-state-v1";
            row["separatorHex"] = "00";
            row["orderedHashLabels"] = new JsonArray(new[] { "activation.provider-state", "activation.slot-0", "activation.slot-1", "activation.slot-2", "activation.slot-3" }.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
            row["hashComponentEncoding"] = "tag 09 + u32be payload length 32 + raw SHA-256(ASCII label)";
            return row;
        }
        if (name == "accept.record-set-root.genesis")
        {
            row["family"] = "record-set-root";
            row["kind"] = "raw-ascii-genesis-preimage";
            row["asciiText"] = Encoding.ASCII.GetString(bytes);
            row["derivedGenesisSha256"] = Hex.Hash(bytes);
            return row;
        }

        DecodedRecord record = StrictDecoder.Parse(bytes);
        row["family"] = name == "accept.enum.numeric-token-table" ? "enum" : accepted.FamilyForAccepted(name);
        row["kind"] = "cbe-record";
        row["discriminator"] = record.Discriminator;
        row["fields"] = DescribeFields(record.Fields, utcValues);
        return row;
    }

    private static JsonObject DescribeRejected(string name, string baseName, RejectionFixture fixture, byte[] canonical, ISet<string> utcValues)
    {
        JsonObject mutation;
        if (fixture.Family == "key")
        {
            string[] before = Encoding.UTF8.GetString(canonical).Split('\n');
            string[] after = Encoding.UTF8.GetString(fixture.Bytes).Split('\n');
            JsonArray changes = [];
            for (int i = 0; i < Math.Max(before.Length, after.Length); i++)
            {
                string? from = i < before.Length ? before[i] : null;
                string? to = i < after.Length ? after[i] : null;
                if (!StringComparer.Ordinal.Equals(from, to)) changes.Add(new JsonObject { ["zeroBasedLine"] = i, ["from"] = from, ["to"] = to });
            }
            mutation = new JsonObject { ["type"] = "key-preimage-line-change", ["changes"] = changes };
        }
        else
        {
            DecodedRecord before = StrictDecoder.Parse(canonical);
            DecodedRecord after = StrictDecoder.Parse(fixture.Bytes);
            JsonArray changes = [];
            bool discriminatorChanged = false;
            bool selfFingerprintChanged = false;
            if (!StringComparer.Ordinal.Equals(before.Discriminator, after.Discriminator))
            {
                discriminatorChanged = true;
                changes.Add(new JsonObject { ["component"] = "discriminator", ["from"] = before.Discriminator, ["to"] = after.Discriminator });
            }
            int count = Math.Min(before.Fields.Count, after.Fields.Count);
            for (int i = 0; i < count; i++)
            {
                DecodedField from = before.Fields[i];
                DecodedField to = after.Fields[i];
                if (from.Name != to.Name || from.Kind != to.Kind || !from.Payload.AsSpan().SequenceEqual(to.Payload))
                {
                    if (from.Name == "SelfFingerprint") selfFingerprintChanged = true;
                    changes.Add(new JsonObject
                    {
                        ["component"] = "field",
                        ["zeroBasedField"] = i,
                        ["fieldName"] = from.Name,
                        ["from"] = DescribeValue(from.Kind, from.Payload, utcValues),
                        ["to"] = DescribeValue(to.Kind, to.Payload, utcValues),
                        ["rejectedPayloadOffset"] = to.PayloadOffset,
                        ["derived"] = from.Name == "SelfFingerprint",
                    });
                }
            }
            mutation = new JsonObject
            {
                ["type"] = discriminatorChanged && !selfFingerprintChanged
                    ? "record-discriminator-change-without-resigning"
                    : selfFingerprintChanged
                        ? "record-field-change-then-recompute-self-fingerprint"
                        : "record-field-change-without-self-fingerprint",
                ["changes"] = changes,
            };
        }

        return new JsonObject
        {
            ["name"] = name,
            ["family"] = fixture.Family,
            ["baseAccepted"] = baseName,
            ["mutation"] = mutation,
            ["expectedCategory"] = fixture.Result.Category,
            ["expectedZeroBasedOffset"] = fixture.Result.Offset,
            ["length"] = fixture.Bytes.Length,
            ["sha256"] = Hex.Hash(fixture.Bytes),
            ["categoryRule"] = "Apply the exact mutation to the base accepted semantic inputs, encode canonically, and require strict decoding or the family conformance invariant to reject at this category and zero-based offset.",
        };
    }

    private static JsonArray DescribeFields(IEnumerable<DecodedField> fields, ISet<string> utcValues)
    {
        JsonArray result = [];
        int ordinal = 0;
        foreach (DecodedField field in fields)
        {
            result.Add(new JsonObject
            {
                ["ordinal"] = ordinal++,
                ["name"] = field.Name,
                ["value"] = DescribeValue(field.Kind, field.Payload, utcValues),
            });
        }
        return result;
    }

    private static JsonObject DescribeValue(ValueKind kind, byte[] payload, ISet<string> utcValues)
    {
        string? canonical = kind switch
        {
            ValueKind.Text or ValueKind.Utc or ValueKind.Enum or ValueKind.Uuid or ValueKind.Integer => Encoding.UTF8.GetString(payload),
            ValueKind.Boolean => payload.Length == 1 && payload[0] == 1 ? "true" : "false",
            ValueKind.Null => null,
            ValueKind.Hash32 or ValueKind.List => LowerHex(payload),
            _ => throw new UnreachableException(),
        };
        if (kind == ValueKind.Utc && canonical is not null) utcValues.Add(canonical);
        return new JsonObject { ["kind"] = kind.ToString().ToLowerInvariant(), ["canonical"] = canonical };
    }

    private static string LowerHex(byte[] value) => Convert.ToHexString(value).ToLowerInvariant();
}

internal static class RejectionFactory
{
    private static readonly string[] StructuralSuffixes =
    [
        "wrong-discriminator", "one-bit-fingerprint", "missing-field", "reordered-field", "duplicate-field",
        "illegal-null", "wrong-tag-length", "noncanonical-value", "unknown-field", "invalid-utf8",
        "noncanonical-integer", "trailing-byte", "future-version", "row-16kib-plus-1", "noncanonical-id",
        "noncanonical-utc", "noncanonical-enum",
    ];

    public static RejectionFixture Build(string name, AcceptedFactory accepted)
    {
        if (name.StartsWith("reject.key.", StringComparison.Ordinal))
        {
            return BuildKey(name, accepted);
        }

        string family = Family(name);
        string acceptedName = BaseAccepted(family, name);
        byte[] canonical = accepted.Build(acceptedName);
        string? suffix = StructuralSuffixes.FirstOrDefault(x => name.EndsWith($".{x}", StringComparison.Ordinal));
        if (suffix is not null)
        {
            byte[] bytes = Mutations.Structural(family, canonical, suffix);
            RejectionResult result;
            try
            {
                StrictDecoder.Validate(family, bytes);
                result = ObserveSemantic(name, family, bytes, accepted);
            }
            catch (DecodeException ex)
            {
                result = new(ex.Category, ex.Offset);
            }
            return new(name, family, bytes, result);
        }

        byte[] semantic = Mutations.Semantic(family, canonical, name);
        RejectionResult expected = ObserveSemantic(name, family, semantic, accepted);
        return new(name, family, semantic, expected);
    }

    public static RejectionResult Prove(RejectionFixture fixture, AcceptedFactory accepted)
    {
        if (fixture.Family == "key")
        {
            return ProveKey(fixture, accepted);
        }

        try
        {
            StrictDecoder.Validate(fixture.Family, fixture.Bytes);
        }
        catch (DecodeException ex)
        {
            return new(ex.Category, ex.Offset);
        }

        return ObserveSemantic(fixture.Name, fixture.Family, fixture.Bytes, accepted);
    }

    private static RejectionResult ObserveSemantic(string name, string family, byte[] bytes, AcceptedFactory accepted)
    {
        try
        {
            ConformanceVerifier.ValidateRecord(family, bytes, accepted);
        }
        catch (DecodeException ex)
        {
            return new(ex.Category, ex.Offset);
        }

        throw new InvalidDataException($"Semantic rejection unexpectedly conformed to the independent authority: {name}");
    }

    private static RejectionFixture BuildKey(string name, AcceptedFactory accepted)
    {
        string baseName = name.StartsWith("reject.key.append-operation.", StringComparison.Ordinal) ? "accept.key.append-operation"
            : name.StartsWith("reject.key.retirement-operation.", StringComparison.Ordinal) ? "accept.key.retirement-operation"
            : name.StartsWith("reject.key.checkpoint-transition.", StringComparison.Ordinal) ? "accept.key.checkpoint-transition"
            : "accept.key.head-ordinary";
        byte[] canonical = accepted.Build(baseName);
        byte[] bytes = Mutations.Key(canonical, name);
        return new(name, "key", bytes, ConformanceVerifier.ProveRejectedKey(bytes, accepted));
    }

    private static RejectionResult ProveKey(RejectionFixture fixture, AcceptedFactory accepted)
    {
        return ConformanceVerifier.ProveRejectedKey(fixture.Bytes, accepted);
    }

    private static string Family(string name)
    {
        if (name.StartsWith("reject.append-receipt.", StringComparison.Ordinal)) return "append-receipt";
        if (name.StartsWith("reject.retirement-evidence.", StringComparison.Ordinal)) return "retirement-evidence";
        if (name.StartsWith("reject.retirement-receipt.", StringComparison.Ordinal)) return "retirement-receipt";
        if (name.StartsWith("reject.d4v-proven-not-committed.", StringComparison.Ordinal)) return "d4v-proven-not-committed";
        if (name.StartsWith("reject.d4v-required.", StringComparison.Ordinal)) return "d4v-required";
        if (name.StartsWith("reject.d4v-covered.", StringComparison.Ordinal)) return "d4v-covered";
        if (name.StartsWith("reject.d4v-intent.", StringComparison.Ordinal)) return "d4v-intent";
        if (name.StartsWith("reject.d4v-mirror.", StringComparison.Ordinal)) return "d4v-mirror";
        if (name.StartsWith("reject.d4v.", StringComparison.Ordinal)) return "d4v-required";
        if (name.StartsWith("reject.record-set-root.", StringComparison.Ordinal)) return "record-set-root";
        foreach (string family in new[] { "boundary", "state", "slot", "fence", "head", "manifest", "acceptance" })
        {
            if (name.StartsWith($"reject.{family}.", StringComparison.Ordinal)) return family;
        }
        throw new InvalidDataException($"Rejected fixture has no family: {name}");
    }

    private static string BaseAccepted(string family, string? rejectionName = null) => rejectionName switch
    {
        "reject.slot.reserved-has-reconciliation-field" => "accept.slot.reserved-ordinary",
        "reject.slot.transfer-6" or "reject.slot.transfer-after-deadline" or "reject.slot.stale-fence" => "accept.slot.transfer-5",
        "reject.fence.available-has-operation" => "accept.fence.available",
        "reject.fence.append-has-required-intent" => "accept.fence.append-reserved",
        "reject.fence.retiring-missing-required-intent" => "accept.fence.retiring",
        "reject.fence.retired-missing-receipt" => "accept.fence.retired",
        "reject.head.retained-has-retirement-field" => "accept.head.retained-generation-511",
        "reject.manifest.wrong-zero-chain" => "accept.manifest.generation-1-zero-chain",
        "reject.record-set-root.wrong-genesis" => "accept.record-set-root.generation-1",
        "reject.d4v-mirror.stale" or "reject.d4v-mirror.torn" => "accept.d4v-mirror.covered",
        _ => family switch
        {
        "boundary" => "accept.boundary.activation-generation-zero",
        "state" => "accept.state.generation-ordinary",
        "slot" => "accept.slot.bound-proof-1",
        "fence" => "accept.fence.retiring",
        "head" => "accept.head.evicted-generation-511",
        "manifest" => "accept.manifest.generation-ordinary",
        "append-receipt" => "accept.append-receipt.generation-511",
        "acceptance" => "accept.acceptance.ordinary-correction",
        "retirement-evidence" => "accept.retirement-evidence.generation-511",
        "retirement-receipt" => "accept.retirement-receipt.generation-511",
        "d4v-intent" => "accept.d4v-intent.generation-511",
        "d4v-required" => "accept.d4v-required.generation-511",
        "d4v-covered" => "accept.d4v-covered.generation-511",
        "d4v-proven-not-committed" => "accept.d4v-proven-not-committed.generation-1",
        "d4v-mirror" => "accept.d4v-mirror.proven-not-committed",
        "record-set-root" => "accept.record-set-root.generation-511",
            _ => throw new InvalidDataException($"Unknown base family: {family}"),
        },
    };

    private static int FirstDifference(byte[] expected, byte[] actual)
    {
        int common = Math.Min(expected.Length, actual.Length);
        for (int i = 0; i < common; i++) if (expected[i] != actual[i]) return i;
        return expected.Length == actual.Length ? -1 : common;
    }

}

internal static class Mutations
{
    public static byte[] Structural(string family, byte[] canonical, string suffix)
    {
        if (suffix == "row-16kib-plus-1")
        {
            byte[] prefix = Encoding.ASCII.GetBytes($"oversize-{family}\n");
            byte[] oversized = Enumerable.Repeat((byte)'x', Cbe.MaximumRecordBytes + 1).ToArray();
            prefix.CopyTo(oversized, 0);
            return oversized;
        }
        byte[] bytes = canonical.ToArray();
        DecodedRecord record = StrictDecoder.Parse(canonical);
        return suffix switch
        {
            "wrong-discriminator" => MutateAt(bytes, 0, (byte)(bytes[0] ^ 1)),
            "one-bit-fingerprint" => MutateFingerprintBit(bytes, record, family),
            "missing-field" => Encode(record.Discriminator, record.Fields.Skip(1)),
            "reordered-field" => Encode(record.Discriminator, Swap(record.Fields, 0, 1)),
            "duplicate-field" => Encode(record.Discriminator, record.Fields.Select((x, i) => i == 1 ? x with { Name = record.Fields[0].Name } : x)),
            "illegal-null" => Reencode(record, family, 0, CbeValue.Null(), resign: true),
            "wrong-tag-length" => MutateAt(bytes, record.Fields[0].TagOffset, 0x0a),
            "noncanonical-value" => NoncanonicalValue(record, family),
            "unknown-field" => Encode(record.Discriminator, record.Fields.Select((x, i) => i == 0 ? x with { Name = "UnknownField" } : x)),
            "invalid-utf8" => MutateAt(bytes, record.Fields[0].NameOffset, 0xff),
            "noncanonical-integer" => Reencode(record, family, record.Fields.ToList().FindIndex(x => x.Kind == ValueKind.Integer), new(ValueKind.Integer, Encoding.ASCII.GetBytes("01")), resign: false),
            "trailing-byte" => [.. bytes, 0x00],
            "future-version" => FutureVersion(record, family),
            "noncanonical-id" => NoncanonicalKind(record, family, ValueKind.Text, new(ValueKind.Text, Encoding.UTF8.GetBytes("Invalid_Id"))),
            "noncanonical-utc" => NoncanonicalKind(record, family, ValueKind.Utc, new(ValueKind.Utc, Encoding.ASCII.GetBytes("2026-12-11T12:00:00+00:00"))),
            "noncanonical-enum" => NoncanonicalKind(record, family, ValueKind.Enum, new(ValueKind.Enum, Encoding.ASCII.GetBytes("InvalidEnum"))),
            _ => throw new InvalidDataException($"Unknown structural mutation: {suffix}"),
        };
    }

    public static byte[] Semantic(string family, byte[] canonical, string name)
    {
        DecodedRecord record = StrictDecoder.Parse(canonical);
        CbeValue Hash(string label) => CbeValue.Hash(Hex.HashBytes($"negative.{label}"));
        DateTimeOffset baseUtc = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

        return name switch
        {
            "reject.boundary.partial-namespace" => Reencode(record, family, true, ("ProviderScopeFingerprint", Hash(name))),
            "reject.boundary.mutable-state-substitution" => Reencode(record, family, true, ("ActivationStateFingerprint", Hash(name))),
            "reject.state.int64max-next-generation" => Reencode(record, family, true, ("CasGeneration", CbeValue.Integer(long.MaxValue))),
            "reject.state.clock-backward-mutation" => Reencode(record, family, true, ("LastObservedLeaseUtc", CbeValue.Utc(baseUtc.AddTicks(-1)))),
            "reject.slot.reserved-has-reconciliation-field" => Reencode(record, family, true, ("D3OperationId", CbeValue.Text("d3-operation-vector"))),
            "reject.slot.bound-missing-reconciliation-field" => Reencode(record, family, true, ("D3OperationId", CbeValue.Null())),
            "reject.slot.proof-count-7" => Reencode(record, family, true, ("ReconciliationProofCount", CbeValue.Integer(7))),
            "reject.slot.transfer-6" => Reencode(record, family, true, ("FencingGeneration", CbeValue.Integer(7)), ("ReconciliationProofCount", CbeValue.Integer(7))),
            "reject.slot.transfer-after-deadline" => Reencode(record, family, true, ("ReconciliationDeadlineUtc", CbeValue.Utc(baseUtc.AddTicks(-1)))),
            "reject.slot.stale-fence" => Reencode(record, family, true, ("FencingGeneration", CbeValue.Integer(0))),
            "reject.fence.available-has-operation" => Reencode(record, family, true, ("OperationKey", Hash(name))),
            "reject.fence.append-has-required-intent" => Reencode(record, family, true, ("RequiredIntentFingerprint", Hash(name))),
            "reject.fence.retiring-missing-required-intent" => Reencode(record, family, true, ("RequiredIntentFingerprint", CbeValue.Null())),
            "reject.fence.retired-missing-receipt" => Reencode(record, family, true, ("CommittedRetirementReceiptFingerprint", CbeValue.Null())),
            "reject.head.generation-512" => Reencode(record, family, true, ("Generation", CbeValue.Integer(512)), ("Count", CbeValue.Integer(512))),
            "reject.head.evicted-missing-retirement-evidence-key" => Reencode(record, family, true, ("RetirementEvidenceKey", CbeValue.Null())),
            "reject.head.evicted-missing-retirement-evidence-fingerprint" => Reencode(record, family, true, ("RetirementEvidenceFingerprint", CbeValue.Null())),
            "reject.head.evicted-missing-utc" => Reencode(record, family, true, ("EvictedUtc", CbeValue.Null())),
            "reject.head.evicted-missing-final-record-fingerprint" => Reencode(record, family, true, ("FinalTargetRecordFingerprint", CbeValue.Null())),
            "reject.head.evicted-missing-last-append-fingerprint" => Reencode(record, family, true, ("LastAppendHeadFingerprint", CbeValue.Null())),
            "reject.head.retained-has-retirement-field" => Reencode(record, family, true, ("RetirementEvidenceKey", Hash(name))),
            "reject.manifest.generation-512" => Reencode(record, family, false, ("Generation", CbeValue.Integer(512))),
            "reject.manifest.wrong-zero-chain" => Reencode(record, family, false, ("PreviousChainFingerprint", Hash(name))),
            "reject.manifest.wrong-predecessor" => Reencode(record, family, false, ("PredecessorAnnotationId", CbeValue.Uuid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"))),
            "reject.manifest.wrong-chain" => Reencode(record, family, false, ("ResultingChainFingerprint", Hash(name))),
            "reject.append-receipt.wrong-head" => Reencode(record, family, true, ("NewHeadFingerprint", Hash(name))),
            "reject.append-receipt.wrong-manifest" => Reencode(record, family, true, ("ManifestFingerprint", Hash(name))),
            "reject.append-receipt.wrong-acceptance" => Reencode(record, family, true, ("AcceptanceEvidenceFingerprint", Hash(name))),
            "reject.acceptance.generation-512" => Reencode(record, family, false, ("CommittedGeneration", CbeValue.Integer(512))),
            "reject.acceptance.evicted-current-head-substituted" => Reencode(record, family, false, ("PriorHeadFingerprint", Hash(name))),
            "reject.retirement-evidence.wrong-record-set-root" => Reencode(record, family, true, ("OrderedRecordSetRoot", Hash(name))),
            "reject.retirement-evidence.wrong-policy" => Reencode(record, family, true, ("PolicyRevision", CbeValue.Text("policy.vector.v2"))),
            "reject.retirement-evidence.wrong-required-intent" => Reencode(record, family, true, ("RequiredIntentFingerprint", Hash(name))),
            "reject.retirement-receipt.wrong-evidence" => Reencode(record, family, true, ("RetirementEvidenceFingerprint", Hash(name))),
            "reject.retirement-receipt.wrong-evicted-head" => Reencode(record, family, true, ("EvictedHeadFingerprint", Hash(name))),
            "reject.retirement-receipt.wrong-sample-receipt" => Reencode(record, family, true, ("SampleEvictionReceiptFingerprint", Hash(name))),
            "reject.retirement-receipt.wrong-required-intent" => Reencode(record, family, true, ("RequiredIntentFingerprint", Hash(name))),
            "reject.d4v.gap" => Reencode(record, family, true, ("CheckpointGeneration", CbeValue.Integer(3))),
            "reject.d4v.ordinal-reuse" => Reencode(record, family, true, ("RetirementOrdinal", CbeValue.Integer(0))),
            "reject.d4v.generation-rollback" => Reencode(record, family, true, ("CheckpointGeneration", CbeValue.Integer(0))),
            "reject.d4v.cross-scope" => Reencode(record, family, true, ("ProviderScopeFingerprint", Hash(name))),
            "reject.d4v.authentication" => Reencode(record, family, true, ("AuthenticationBinding", Hash(name))),
            "reject.d4v.contradictory-status" => Reencode(record, family, true, ("Status", CbeValue.Enum("covered"))),
            "reject.d4v-required.wrong-genesis" => Reencode(record, family, true, ("PreviousCheckpointFingerprint", Hash(name))),
            "reject.d4v-mirror.stale" => Reencode(record, family, true, ("CheckpointGeneration", CbeValue.Integer(1))),
            "reject.d4v-mirror.torn" => Reencode(record, family, true, ("CheckpointFingerprint", Hash(name))),
            "reject.d4v-mirror.proven-not-committed.missing-latest-evidence" => Reencode(record, family, true, ("LatestEvidenceFingerprint", CbeValue.Null())),
            "reject.d4v-mirror.proven-not-committed.nonnull-latest-receipt" => Reencode(record, family, true, ("LatestReceiptFingerprint", Hash(name))),
            "reject.d4v-mirror.proven-not-committed.proof-in-latest-receipt" => Reencode(record, family, true, ("LatestEvidenceFingerprint", CbeValue.Null()), ("LatestReceiptFingerprint", CbeValue.Hash(Hex.HashBytes("no-possible-commit-proof.vector")))),
            "reject.d4v-mirror.proven-not-committed.evidence-substitution" => Reencode(record, family, true, ("LatestEvidenceFingerprint", Hash(name))),
            "reject.d4v-mirror.proven-not-committed.intent-substitution" => Reencode(record, family, true, ("LatestIntentFingerprint", Hash(name))),
            "reject.record-set-root.wrong-genesis" => Reencode(record, family, false, ("PreviousRoot", Hash(name))),
            "reject.record-set-root.wrong-previous-root" => Reencode(record, family, false, ("PreviousRoot", Hash(name))),
            "reject.record-set-root.generation-gap" => Reencode(record, family, false, ("Generation", CbeValue.Integer(512))),
            "reject.record-set-root.entry-order" => Reencode(record, family, false, ("RecordId", CbeValue.Text("record-out-of-order"))),
            _ => throw new InvalidDataException($"Unhandled semantic mutation: {name}"),
        };
    }

    public static byte[] Key(byte[] canonical, string name)
    {
        string text = Encoding.UTF8.GetString(canonical);
        string[] lines = text.Split('\n');
        string changed = name switch
        {
            "reject.key.uppercase" => ReplaceLine(lines, 1, UppercaseFirst(lines[1])),
            "reject.key.whitespace" => ReplaceLine(lines, 1, lines[1] + " "),
            "reject.key.noncanonical-decimal" => ReplaceLine(lines, 2, "0" + lines[2]),
            "reject.key.hash32-rendered-text" => text + "\n" + new string('0', 64),
            "reject.key.append-operation.wrong-domain" => ReplaceLine(lines, 0, "wrong-" + lines[0]),
            "reject.key.append-operation.reordered-input" => ReorderInputs(lines),
            "reject.key.append-operation.uppercase-head" => ReplaceLine(lines, 1, UppercaseFirstHex(lines[1])),
            "reject.key.append-operation.uppercase-d3-operation-id" => ReplaceLine(lines, 2, UppercaseFirst(lines[2])),
            "reject.key.append-operation.uppercase-request-fingerprint" => ReplaceLine(lines, 3, UppercaseFirstHex(lines[3])),
            "reject.key.append-operation.whitespace" => ReplaceLine(lines, 2, lines[2] + " "),
            "reject.key.retirement-operation.intent-fingerprint-substituted" => ReplaceLine(lines, 3, new string('f', 64)),
            "reject.key.retirement-operation.required-intent-key-uppercase" => ReplaceLine(lines, 3, UppercaseFirstHex(lines[3])),
            "reject.key.retirement-operation.reordered-input" => ReorderInputs(lines),
            "reject.key.checkpoint-transition.uppercase-provider-scope" => ReplaceLine(lines, 1, UppercaseFirstHex(lines[1])),
            "reject.key.checkpoint-transition.whitespace" => ReplaceLine(lines, 1, lines[1] + " "),
            "reject.key.checkpoint-transition.noncanonical-continuity-epoch" => ReplaceLine(lines, 2, "0" + lines[2]),
            "reject.key.checkpoint-transition.noncanonical-generation" => ReplaceLine(lines, 3, "0" + lines[3]),
            "reject.key.checkpoint-transition.reordered-input" => ReorderInputs(lines),
            _ => throw new InvalidDataException($"Unhandled key mutation: {name}"),
        };
        return Encoding.UTF8.GetBytes(changed);
    }

    public static CbeValue DifferentCanonicalValue(CbeValue value) => value.Kind switch
    {
        ValueKind.Text => CbeValue.Text(Encoding.UTF8.GetString(value.Payload) + "-changed"),
        ValueKind.Utc => CbeValue.Utc(DateTimeOffset.ParseExact(Encoding.ASCII.GetString(value.Payload), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture).AddTicks(1)),
        ValueKind.Enum => CbeValue.Enum(Encoding.ASCII.GetString(value.Payload) == "required" ? "covered" : "required"),
        ValueKind.Uuid => CbeValue.Uuid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"),
        ValueKind.Integer => CbeValue.Integer(long.Parse(Encoding.ASCII.GetString(value.Payload), CultureInfo.InvariantCulture) + 1),
        ValueKind.Boolean => CbeValue.Boolean(value.Payload[0] == 0),
        ValueKind.Null => CbeValue.Text("present"),
        ValueKind.Hash32 => CbeValue.Hash(SHA256.HashData(value.Payload)),
        ValueKind.List => new(ValueKind.List, [0, 0, 0, 0]),
        _ => throw new UnreachableException(),
    };

    private static byte[] NoncanonicalValue(DecodedRecord record, string family)
    {
        int index = record.Fields.ToList().FindIndex(x => x.Kind == ValueKind.Integer);
        return Reencode(record, family, index, new(ValueKind.Integer, Encoding.ASCII.GetBytes("+1")), resign: false);
    }

    private static byte[] NoncanonicalKind(DecodedRecord record, string family, ValueKind kind, CbeValue value)
    {
        int index = record.Fields.ToList().FindIndex(x => x.Kind == kind);
        if (index < 0) throw new InvalidDataException($"Family {family} has no {kind} field for required negative.");
        return Reencode(record, family, index, value, resign: false);
    }

    private static byte[] FutureVersion(DecodedRecord record, string family)
    {
        int contractVersion = record.Fields.ToList().FindIndex(x => x.Name == "ContractVersion");
        if (contractVersion >= 0)
        {
            return Reencode(record, family, contractVersion, CbeValue.Integer(2), resign: true);
        }

        if (!record.Discriminator.EndsWith("-v1", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Family {family} has no version-bearing field or discriminator.");
        }

        string futureDiscriminator = record.Discriminator[..^2] + "v2";
        return new CbeRecord(futureDiscriminator, record.Fields.Select(ToField).ToArray()).Encode();
    }

    private static byte[] Reencode(DecodedRecord record, string family, bool resign, params (string Name, CbeValue Value)[] changes)
    {
        List<CbeField> fields = record.Fields.Select(ToField).ToList();
        foreach ((string name, CbeValue value) in changes)
        {
            int index = fields.FindIndex(x => x.Name == name);
            if (index < 0) throw new InvalidDataException($"Family {family} has no field named {name}.");
            fields[index] = fields[index] with { Value = value };
        }

        int self = fields.FindIndex(x => x.Name == "SelfFingerprint");
        if (resign && self >= 0)
        {
            fields.RemoveAt(self);
            return new CbeRecord(record.Discriminator, fields).WithSelfFingerprint().Encode();
        }

        return new CbeRecord(record.Discriminator, fields).Encode();
    }

    private static byte[] Reencode(DecodedRecord record, string family, int index, CbeValue value, bool resign)
    {
        if (index < 0) throw new InvalidDataException($"Family {family} has no mutation field.");
        List<CbeField> fields = record.Fields.Select(ToField).ToList();
        fields[index] = fields[index] with { Value = value };
        int self = fields.FindIndex(x => x.Name == "SelfFingerprint");
        if (resign && self >= 0)
        {
            fields.RemoveAt(self);
            return new CbeRecord(record.Discriminator, fields).WithSelfFingerprint().Encode();
        }
        return new CbeRecord(record.Discriminator, fields).Encode();
    }

    private static byte[] Encode(string discriminator, IEnumerable<DecodedField> fields) => new CbeRecord(discriminator, fields.Select(ToField).ToArray()).Encode();
    private static IEnumerable<DecodedField> Swap(IReadOnlyList<DecodedField> fields, int a, int b)
    {
        DecodedField[] result = fields.ToArray();
        (result[a], result[b]) = (result[b], result[a]);
        return result;
    }

    private static byte[] MutateAt(byte[] bytes, int offset, byte value)
    {
        byte[] result = bytes.ToArray();
        result[offset] = value;
        return result;
    }

    private static byte[] MutateFingerprintBit(byte[] bytes, DecodedRecord record, string family)
    {
        DecodedField? target = record.Fields.LastOrDefault(x => x.Name == "SelfFingerprint")
            ?? record.Fields.LastOrDefault(x => x.Kind == ValueKind.Hash32);
        if (target is null) throw new InvalidDataException($"Family {family} has no fingerprint field.");
        return MutateAt(bytes, target.PayloadOffset, (byte)(bytes[target.PayloadOffset] ^ 1));
    }

    private static string? TargetField(string name, DecodedRecord record)
    {
        Dictionary<string, string> mapping = new(StringComparer.Ordinal)
        {
            ["generation-512"] = record.Fields.Any(x => x.Name == "Generation") ? "Generation" : "CommittedGeneration",
            ["wrong-zero-chain"] = "PreviousChainFingerprint",
            ["wrong-predecessor"] = "PredecessorAnnotationId",
            ["wrong-chain"] = "ResultingChainFingerprint",
            ["wrong-head"] = record.Fields.Any(x => x.Name == "NewHeadFingerprint") ? "NewHeadFingerprint" : "HeadKey",
            ["wrong-manifest"] = "ManifestFingerprint",
            ["wrong-acceptance"] = "AcceptanceEvidenceFingerprint",
            ["wrong-record-set-root"] = "OrderedRecordSetRoot",
            ["wrong-policy"] = "PolicyRevision",
            ["wrong-required-intent"] = "RequiredIntentFingerprint",
            ["wrong-evidence"] = "RetirementEvidenceFingerprint",
            ["wrong-evicted-head"] = "EvictedHeadFingerprint",
            ["wrong-sample-receipt"] = "SampleEvictionReceiptFingerprint",
            ["wrong-genesis"] = record.Fields.Any(x => x.Name == "PreviousCheckpointFingerprint") ? "PreviousCheckpointFingerprint" : "PreviousRoot",
            ["wrong-previous-root"] = "PreviousRoot",
            ["generation-gap"] = "Generation",
            ["entry-order"] = "RecordId",
            ["authentication"] = "AuthenticationBinding",
            ["cross-scope"] = "ProviderScopeFingerprint",
        };
        foreach ((string token, string field) in mapping) if (name.Contains(token, StringComparison.Ordinal) && record.Fields.Any(x => x.Name == field)) return field;
        return null;
    }

    private static string UppercaseFirstHex(string text)
    {
        char[] chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= 'a' and <= 'f') { chars[i] = char.ToUpperInvariant(chars[i]); return new string(chars); }
        }
        return text + "A";
    }

    private static string UppercaseFirst(string text)
    {
        char[] chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (char.IsAsciiLetterLower(chars[i]))
            {
                chars[i] = char.ToUpperInvariant(chars[i]);
                return new string(chars);
            }
        }

        throw new InvalidDataException("Key preimage contains no lowercase character to uppercase.");
    }

    private static string ReplaceLine(string[] source, int index, string value)
    {
        if (index < 0 || index >= source.Length) throw new InvalidDataException("Key mutation line index is out of range.");
        string[] changed = source.ToArray();
        changed[index] = value;
        return string.Join('\n', changed);
    }

    private static string ReorderInputs(string[] source)
    {
        if (source.Length < 3) throw new InvalidDataException("Key preimage has too few inputs to reorder.");
        string[] changed = source.ToArray();
        (changed[1], changed[^1]) = (changed[^1], changed[1]);
        return string.Join('\n', changed);
    }

    private static CbeField ToField(DecodedField field) => new(field.Name, new CbeValue(field.Kind, field.Payload));
}

internal sealed record PackageFile(string RelativePath, byte[] Bytes);
internal sealed record RejectionResult(string Category, int Offset);
internal sealed record RejectionFixture(string Name, string Family, byte[] Bytes, RejectionResult Result);
internal sealed record PackageModel(IReadOnlyList<PackageFile> Files);

internal sealed class VectorBuilder
{
    private readonly Matrix matrix;
    private readonly AcceptedFactory accepted = new();
    private readonly List<(string Name, string Family, byte[] Bytes)> acceptedRecords = [];

    public VectorBuilder(Matrix matrix) => this.matrix = matrix;

    public int ExpectedFileCount => (matrix.Accepted.Count * 2) + matrix.Scenarios.Count + matrix.Rejected.Count + 2;

    public PackageModel Build()
    {
        acceptedRecords.Clear();
        List<PackageFile> files = [];
        List<string> completed =
        [
            $"contract={Program.Contract}",
            $"matrix-sha256={Program.MatrixHash}",
            "encoding=published-cbe-v1+d4a-named-record-hash32",
            "accepted=78",
            "scenarios=8",
            "rejected=328",
            "unique-fixtures=414",
        ];

        foreach (string name in matrix.Accepted)
        {
            byte[] bytes = accepted.Build(name);
            ValidateAccepted(name, bytes);
            string binaryPath = $"accepted/{name}.bin";
            string sidecarPath = $"accepted/{name}.bin.sha256";
            string sha = Hex.Hash(bytes);
            files.Add(new(binaryPath, bytes));
            files.Add(new(sidecarPath, Encoding.ASCII.GetBytes($"{sha}  {name}.bin\n")));
            completed.Add($"accept|{name}|{binaryPath}|{sha}|{bytes.Length.ToString(CultureInfo.InvariantCulture)}");
        }

        foreach (string name in matrix.Scenarios)
        {
            byte[] bytes = ScenarioFactory.Build(name, accepted);
            using JsonDocument document = JsonDocument.Parse(bytes);
            string path = $"scenarios/{name}.json";
            string sha = Hex.Hash(bytes);
            files.Add(new(path, bytes));
            completed.Add($"scenario|{name}|{path}|{sha}|{bytes.Length.ToString(CultureInfo.InvariantCulture)}");
        }

        foreach (string name in matrix.Rejected)
        {
            try
            {
                RejectionFixture fixture = RejectionFactory.Build(name, accepted);
                RejectionResult result = RejectionFactory.Prove(fixture, accepted);
                if (result != fixture.Result)
                {
                    throw new InvalidDataException($"Rejection proof changed: expected {fixture.Result}, observed {result}.");
                }
                string path = $"rejected/{name}.bin";
                string sha = Hex.Hash(fixture.Bytes);
                files.Add(new(path, fixture.Bytes));
                completed.Add($"reject|{name}|{path}|{sha}|{fixture.Bytes.Length.ToString(CultureInfo.InvariantCulture)}|{result.Offset.ToString(CultureInfo.InvariantCulture)}|{result.Category}");
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"Rejected fixture failed to materialize/prove: {name}", ex);
            }
        }

        completed.Add(string.Empty);
        byte[] completedBytes = Encoding.UTF8.GetBytes(string.Join("\n", completed));
        files.Add(new(Program.CompletedManifest, completedBytes));
        JsonObject package = new()
        {
            ["contract"] = Program.Contract,
            ["matrixSha256"] = Program.MatrixHash,
            ["completedManifestSha256"] = Hex.Hash(completedBytes),
            ["accepted"] = matrix.Accepted.Count,
            ["scenarios"] = matrix.Scenarios.Count,
            ["rejected"] = matrix.Rejected.Count,
            ["uniqueFixtures"] = 414,
            ["fileCount"] = ExpectedFileCount,
        };
        files.Add(new("package.json", ScenarioFactory.Serialize(package)));

        if (files.Count != ExpectedFileCount || files.Select(x => x.RelativePath).Distinct(StringComparer.Ordinal).Count() != files.Count)
        {
            throw new InvalidDataException("Package file count or path uniqueness failed.");
        }

        return new(files.OrderBy(x => x.RelativePath, StringComparer.Ordinal).ToArray());
    }

    public void RunMutationSensitivity()
    {
        if (acceptedRecords.Count == 0) Build();
        foreach ((string name, string family, byte[] bytes) in acceptedRecords)
        {
            DecodedRecord record = StrictDecoder.Parse(bytes);
            if (!Schemas.All.TryGetValue(family, out RecordSchema? schema)) continue;
            for (int index = 0; index < record.Fields.Count; index++)
            {
                if (record.Fields[index].Name == "SelfFingerprint") continue;
                List<CbeField> fields = record.Fields.Select(ToField).ToList();
                CbeField original = fields[index];
                fields[index] = original with { Value = Mutations.DifferentCanonicalValue(original.Value) };
                byte[] mutatedPreimage = Cbe.EncodeRecord(record.Discriminator, fields.Where(x => x.Name != "SelfFingerprint").ToArray());
                byte[] originalPreimage = Cbe.EncodeRecord(record.Discriminator, record.Fields.Where(x => x.Name != "SelfFingerprint").Select(ToField).ToArray());
                if (CryptographicOperations.FixedTimeEquals(SHA256.HashData(mutatedPreimage), SHA256.HashData(originalPreimage)))
                    throw new InvalidDataException($"Field mutation did not change owning fingerprint/root: {name}/{original.Name}");
            }
        }
    }

    private void ValidateAccepted(string name, byte[] bytes)
    {
        if (name.StartsWith("accept.key.", StringComparison.Ordinal))
        {
            ConformanceVerifier.ValidateKey(name, bytes, accepted);
            return;
        }

        if (name == "accept.boundary.activation-aggregate-preimage" || name == "accept.enum.numeric-token-table" || name == "accept.record-set-root.genesis")
        {
            if (bytes.Length == 0 || bytes.Length > Cbe.MaximumRecordBytes) throw new InvalidDataException($"Accepted fixture length is invalid: {name}");
            if (name == "accept.enum.numeric-token-table") StrictDecoder.Parse(bytes);
            return;
        }

        string family = accepted.FamilyForAccepted(name);
        ConformanceVerifier.ValidateRecord(family, bytes, accepted);
        acceptedRecords.Add((name, family, bytes));
    }

    private static CbeField ToField(DecodedField field) => new(field.Name, new CbeValue(field.Kind, field.Payload));
}

internal static class ScenarioFactory
{
    public static byte[] Build(string name, AcceptedFactory accepted)
    {
        FixtureContext context = accepted.Context;
        JsonObject root = new()
        {
            ["contract"] = "shr-011d4a-scenario-v2",
            ["name"] = name,
            ["maximumGeneration"] = 511,
            ["attemptedOverflowGeneration"] = 512,
            ["headKey"] = Convert.ToHexString(context.HeadKey).ToLowerInvariant(),
        };
        switch (name)
        {
            case "scenario.limit.legal-511-attempt-512":
                root["outcome"] = "limit-exceeded";
                root["retryDisposition"] = "do-not-retry";
                root["mutationCount"] = 0;
                root["newIdentity"] = null;
                root["supportRaiseable"] = false;
                break;
            case "scenario.integrity.persisted-512":
                root["outcome"] = "corruption";
                root["retryDisposition"] = "do-not-retry";
                root["mutationCount"] = 0;
                break;
            case "scenario.projection.retained":
                root["targetState"] = "retained";
                root["contentAvailable"] = true;
                break;
            case "scenario.projection.evicted-content-retired":
                root["targetState"] = "evicted";
                root["contentAvailable"] = false;
                root["retirementCovered"] = true;
                break;
            case "scenario.replay.append-exact":
                root["replay"] = "append-exact";
                root["result"] = "success";
                break;
            case "scenario.replay.retirement-exact":
                root["replay"] = "retirement-exact";
                root["result"] = "already-retired";
                break;
            case "scenario.restore.current":
                root["restore"] = "current";
                root["result"] = "success";
                break;
            case "scenario.restore.required-same-intent-recovery":
                root["restore"] = "required-same-intent-recovery";
                root["newIdentity"] = false;
                root["result"] = "success";
                break;
            default:
                throw new InvalidDataException($"Unknown scenario: {name}");
        }
        return Serialize(root);
    }

    public static byte[] Serialize(JsonNode node)
    {
        JsonSerializerOptions options = new() { WriteIndented = true };
        string json = node.ToJsonString(options).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
        return Encoding.UTF8.GetBytes(json);
    }
}

internal static class PackageWriter
{
    public static void Generate(PackageModel package, string output)
    {
        string root = Path.GetFullPath(output);
        if (Directory.Exists(root) || File.Exists(root)) throw new IOException("Output path must be absent.");
        Directory.CreateDirectory(root);
        try
        {
            foreach (PackageFile file in package.Files)
            {
                string path = ResolveChild(root, file.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using FileStream stream = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
                stream.Write(file.Bytes);
                stream.Flush(true);
            }
        }
        catch
        {
            throw new IOException($"Generation failed after create-new output admission; preserve for diagnosis: {root}");
        }
    }

    public static void Verify(PackageModel package, string output)
    {
        string root = Path.GetFullPath(output);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
        Dictionary<string, PackageFile> expected = package.Files.ToDictionary(x => Normalize(x.RelativePath), StringComparer.Ordinal);
        string[] actual = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => Normalize(Path.GetRelativePath(root, path)))
            .OrderBy(x => x, StringComparer.Ordinal).ToArray();
        string[] expectedPaths = expected.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!actual.SequenceEqual(expectedPaths, StringComparer.Ordinal)) throw new InvalidDataException("Package contains a missing or extra file.");
        foreach (string relative in expectedPaths)
        {
            byte[] bytes = File.ReadAllBytes(ResolveChild(root, relative));
            if (!bytes.AsSpan().SequenceEqual(expected[relative].Bytes)) throw new InvalidDataException($"Package byte mismatch: {relative}");
        }
    }

    private static string ResolveChild(string root, string relative)
    {
        string path = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        string prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new IOException("Package path escapes output root.");
        return path;
    }

    private static string Normalize(string path) => path.Replace('\\', '/');
}

internal sealed record DecodedField(string Name, ValueKind Kind, byte[] Payload, int NameOffset, int TagOffset, int PayloadOffset);
internal sealed record DecodedRecord(string Discriminator, IReadOnlyList<DecodedField> Fields, int FieldCountOffset);

internal sealed class DecodeException(string category, int offset, string message) : Exception(message)
{
    public string Category { get; } = category;
    public int Offset { get; } = offset;
}

internal static class StrictDecoder
{
    public static DecodedRecord Validate(string family, byte[] bytes)
    {
        if (!Schemas.All.TryGetValue(family, out RecordSchema? schema))
        {
            throw new InvalidDataException($"Unknown schema family: {family}");
        }

        DecodedRecord record = Parse(bytes);
        if (!record.Discriminator.Equals(schema.Discriminator, StringComparison.Ordinal))
        {
            if (schema.Discriminator.EndsWith("-v1", StringComparison.Ordinal)
                && record.Discriminator.Equals(schema.Discriminator[..^2] + "v2", StringComparison.Ordinal))
            {
                throw new DecodeException("future-version", 0, "Record discriminator carries an unsupported future version.");
            }

            throw new DecodeException("wrong-discriminator", 0, "Record discriminator does not match the family.");
        }

        if (record.Fields.Count != schema.Fields.Count)
        {
            throw new DecodeException("field-count", record.FieldCountOffset, "Field count does not match the family schema.");
        }

        for (int i = 0; i < schema.Fields.Count; i++)
        {
            FieldSchema expected = schema.Fields[i];
            DecodedField actual = record.Fields[i];
            if (!actual.Name.Equals(expected.Name, StringComparison.Ordinal))
            {
                bool duplicate = record.Fields.Take(i).Any(x => x.Name == actual.Name);
                throw new DecodeException(duplicate ? "duplicate-field" : schema.Fields.Any(x => x.Name == actual.Name) ? "field-order" : "unknown-field", actual.NameOffset, "Unexpected field name or order.");
            }

            if (actual.Kind == ValueKind.Null)
            {
                if (!expected.Optional)
                {
                    throw new DecodeException("illegal-null", actual.TagOffset, "Required field is null.");
                }

                continue;
            }

            if (actual.Kind != expected.Kind)
            {
                throw new DecodeException("wrong-tag", actual.TagOffset, "Value tag does not match the field schema.");
            }

            ValidateCanonical(actual);
        }

        int selfIndex = schema.Fields.ToList().FindIndex(x => x.Name == "SelfFingerprint");
        if (selfIndex >= 0)
        {
            DecodedField self = record.Fields[selfIndex];
            byte[] preimage = Cbe.EncodeRecord(record.Discriminator, record.Fields.Take(selfIndex).Select(ToField).ToArray());
            byte[] expected = SHA256.HashData(preimage);
            if (!CryptographicOperations.FixedTimeEquals(expected, self.Payload))
            {
                throw new DecodeException("fingerprint-mismatch", self.PayloadOffset, "SelfFingerprint does not match the canonical preimage.");
            }
        }

        ValidateSemantics(family, record);
        return record;
    }

    public static DecodedRecord Parse(byte[] bytes)
    {
        if (bytes.Length > Cbe.MaximumRecordBytes)
        {
            throw new DecodeException("row-too-large", Cbe.MaximumRecordBytes, "Record exceeds 16 KiB.");
        }

        int position = 0;
        int zero = Array.IndexOf(bytes, (byte)0);
        if (zero <= 0)
        {
            throw new DecodeException("wrong-discriminator", 0, "Missing discriminator terminator.");
        }

        string discriminator;
        try
        {
            discriminator = Encoding.ASCII.GetString(bytes, 0, zero);
        }
        catch (Exception ex)
        {
            throw new DecodeException("invalid-discriminator", 0, ex.Message);
        }

        position = zero + 1;
        int fieldCountOffset = position;
        uint count = ReadU32(bytes, ref position, "truncated-field-count");
        if (count > 256)
        {
            throw new DecodeException("field-count", fieldCountOffset, "Unreasonable field count.");
        }

        List<DecodedField> fields = [];
        for (uint i = 0; i < count; i++)
        {
            int nameLengthOffset = position;
            uint nameLength = ReadU32(bytes, ref position, "truncated-field-name");
            if (nameLength == 0 || nameLength > int.MaxValue || position + (int)nameLength > bytes.Length)
            {
                throw new DecodeException("invalid-field-name", nameLengthOffset, "Invalid field-name length.");
            }

            int nameOffset = position;
            string name;
            try
            {
                name = StrictUtf8.Decode(bytes.AsSpan(position, (int)nameLength));
            }
            catch (DecoderFallbackException)
            {
                throw new DecodeException("invalid-utf8", nameOffset, "Field name is not strict UTF-8.");
            }

            if (name.Any(c => c > 0x7f))
            {
                throw new DecodeException("invalid-field-name", nameOffset, "Field name is not ASCII.");
            }
            position += (int)nameLength;
            int tagOffset = position;
            if (position >= bytes.Length) throw new DecodeException("truncated-value", position, "Missing value tag.");
            byte tag = bytes[position++];
            ValueKind kind = tag switch
            {
                0x01 => ValueKind.Text,
                0x02 => ValueKind.Utc,
                0x03 => ValueKind.Enum,
                0x04 => ValueKind.Uuid,
                0x05 => ValueKind.Integer,
                0x06 => ValueKind.Boolean,
                0x07 => ValueKind.Null,
                0x08 => ValueKind.List,
                0x09 => ValueKind.Hash32,
                _ => throw new DecodeException("unknown-tag", tagOffset, "Unknown CBE tag."),
            };
            int lengthOffset = position;
            uint payloadLength = ReadU32(bytes, ref position, "truncated-value-length");
            if (payloadLength > int.MaxValue || position + (int)payloadLength > bytes.Length)
            {
                throw new DecodeException("wrong-length", lengthOffset, "Value length exceeds remaining bytes.");
            }

            int payloadOffset = position;
            byte[] payload = bytes.AsSpan(position, (int)payloadLength).ToArray();
            position += (int)payloadLength;
            fields.Add(new(name, kind, payload, nameOffset, tagOffset, payloadOffset));
        }

        if (position != bytes.Length)
        {
            throw new DecodeException("trailing-byte", position, "Decoder did not consume the entire record.");
        }

        return new(discriminator, fields, fieldCountOffset);
    }

    private static void ValidateCanonical(DecodedField field)
    {
        switch (field.Kind)
        {
            case ValueKind.Text:
            {
                string text;
                try { text = StrictUtf8.Decode(field.Payload); }
                catch (DecoderFallbackException) { throw new DecodeException("invalid-utf8", field.PayloadOffset, "Text is not strict UTF-8."); }
                if (text.Normalize(NormalizationForm.FormC) != text || text.Length == 0 || text.Any(c => char.IsControl(c) || char.IsUpper(c) || c == '_'))
                    throw new DecodeException("noncanonical-id", field.PayloadOffset, "Controlled text is not canonical.");
                break;
            }
            case ValueKind.Utc:
            {
                string text = Encoding.ASCII.GetString(field.Payload);
                if (!DateTimeOffset.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out _) || text.Length != 28)
                    throw new DecodeException("noncanonical-utc", field.PayloadOffset, "UTC value is not canonical.");
                break;
            }
            case ValueKind.Enum:
            {
                string text = Encoding.ASCII.GetString(field.Payload);
                if (text.Length == 0 || text.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')) || text.StartsWith('-') || text.EndsWith('-') || text.Contains("--", StringComparison.Ordinal))
                    throw new DecodeException("noncanonical-enum", field.PayloadOffset, "Enum token is not lower-kebab canonical text.");
                break;
            }
            case ValueKind.Uuid:
            {
                string text = Encoding.ASCII.GetString(field.Payload);
                if (!Guid.TryParseExact(text, "D", out Guid parsed) || parsed == Guid.Empty || parsed.ToString("D", CultureInfo.InvariantCulture) != text)
                    throw new DecodeException("noncanonical-uuid", field.PayloadOffset, "UUID is not lowercase nonzero D format.");
                break;
            }
            case ValueKind.Integer:
            {
                string text = Encoding.ASCII.GetString(field.Payload);
                if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) || number.ToString(CultureInfo.InvariantCulture) != text)
                    throw new DecodeException("noncanonical-integer", field.PayloadOffset, "Integer is not shortest invariant decimal.");
                break;
            }
            case ValueKind.Boolean:
                if (field.Payload.Length != 1 || field.Payload[0] > 1) throw new DecodeException("noncanonical-boolean", field.PayloadOffset, "Boolean payload is invalid.");
                break;
            case ValueKind.Null:
                if (field.Payload.Length != 0) throw new DecodeException("wrong-length", field.PayloadOffset, "Null payload must be empty.");
                break;
            case ValueKind.Hash32:
                if (field.Payload.Length != 32) throw new DecodeException("wrong-length", field.PayloadOffset, "hash32 must contain exactly 32 bytes.");
                break;
            case ValueKind.List:
                if (field.Payload.Length < 4) throw new DecodeException("wrong-length", field.PayloadOffset, "List payload is truncated.");
                break;
        }
    }

    private static void ValidateSemantics(string family, DecodedRecord record)
    {
        long Int(string name) => long.Parse(Encoding.ASCII.GetString(record.Fields.Single(x => x.Name == name).Payload), CultureInfo.InvariantCulture);
        string Token(string name) => Encoding.UTF8.GetString(record.Fields.Single(x => x.Name == name).Payload);
        bool Present(string name) => record.Fields.Single(x => x.Name == name).Kind != ValueKind.Null;

        if (record.Fields.Any(x => x.Name == "ContractVersion") && Int("ContractVersion") != 1)
            throw new DecodeException("future-version", record.Fields.Single(x => x.Name == "ContractVersion").PayloadOffset, "ContractVersion must be 1.");

        switch (family)
        {
            case "state" when Int("CasGeneration") < 0:
                throw new DecodeException("generation-range", record.Fields.Single(x => x.Name == "CasGeneration").PayloadOffset, "Generation cannot be negative.");
            case "slot":
            {
                long ordinal = Int("Ordinal");
                long proof = Int("ReconciliationProofCount");
                long fencing = Int("FencingGeneration");
                string state = Token("State");
                if (ordinal is < 0 or > 3) throw new DecodeException("ordinal-range", record.Fields[1].PayloadOffset, "Slot ordinal is out of range.");
                string[] baseNames = ["ReservationId", "MachineId", "SampleEventId", "RequestDraftFingerprint", "AcquiredUtc", "ExpiresUtc"];
                string[] boundNames = ["D3OperationId", "FirstAcquiredUtc", "ReconciliationDeadlineUtc"];
                int basePresent = baseNames.Count(Present);
                int boundPresent = boundNames.Count(Present);
                bool baseTuple = basePresent == baseNames.Length;
                bool noBaseTuple = basePresent == 0;
                bool boundTuple = boundPresent == boundNames.Length;
                bool noBoundTuple = boundPresent == 0;
                bool valid = state == "empty" ? noBaseTuple && noBoundTuple && proof == 0 && fencing == 0
                    : state == "reserved" ? baseTuple && noBoundTuple && proof == 0 && fencing > 0
                    : state == "bound" && baseTuple && boundTuple && proof is >= 1 and <= 6 && fencing > 0;
                if (!valid) throw new DecodeException("slot-tuple", record.Fields[2].PayloadOffset, "Slot tuple does not match state.");
                if (baseTuple)
                {
                    DateTimeOffset acquired = DateTimeOffset.ParseExact(Token("AcquiredUtc"), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
                    DateTimeOffset expires = DateTimeOffset.ParseExact(Token("ExpiresUtc"), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
                    if (expires <= acquired) throw new DecodeException("slot-time", record.Fields.Single(x => x.Name == "ExpiresUtc").PayloadOffset, "Slot expiry must follow acquisition.");
                    if (boundTuple)
                    {
                        DateTimeOffset first = DateTimeOffset.ParseExact(Token("FirstAcquiredUtc"), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
                        DateTimeOffset deadline = DateTimeOffset.ParseExact(Token("ReconciliationDeadlineUtc"), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
                        if (first > acquired || expires > deadline || deadline <= first)
                            throw new DecodeException("slot-deadline", record.Fields.Single(x => x.Name == "ReconciliationDeadlineUtc").PayloadOffset, "Bound slot times exceed the reconciliation window.");
                    }
                }
                break;
            }
            case "fence":
            {
                string state = Token("State");
                bool operation = Present("OperationKey");
                bool request = Present("RequestFingerprint");
                bool intent = Present("RequiredIntentFingerprint");
                bool receipt = Present("CommittedRetirementReceiptFingerprint");
                bool acquired = Present("AcquiredUtc");
                bool valid = state == "available" ? !operation && !request && !intent && !receipt && !acquired
                    : state == "append-reserved" ? operation && request && !intent && !receipt && acquired
                    : state == "retiring" ? operation && request && intent && !receipt && acquired
                    : state == "retired" && operation && request && intent && receipt && acquired;
                if (!valid) throw new DecodeException("fence-tuple", record.Fields[2].PayloadOffset, "Fence tuple does not match state.");
                break;
            }
            case "head":
            {
                long generation = Int("Generation");
                long count = Int("Count");
                if (generation is < 1 or > 511 || count != generation) throw new DecodeException("generation-range", record.Fields[4].PayloadOffset, "Head generation/count are invalid.");
                string state = Token("TargetState");
                bool allRetirement = new[] { "RetirementEvidenceKey", "RetirementEvidenceFingerprint", "EvictedUtc", "FinalTargetRecordFingerprint", "LastAppendHeadFingerprint" }.All(Present);
                bool noneRetirement = new[] { "RetirementEvidenceKey", "RetirementEvidenceFingerprint", "EvictedUtc", "FinalTargetRecordFingerprint", "LastAppendHeadFingerprint" }.All(x => !Present(x));
                if (!(state == "retained" ? noneRetirement : state == "evicted" && allRetirement)) throw new DecodeException("head-tuple", record.Fields[11].PayloadOffset, "Head retirement fields do not match state.");
                break;
            }
            case "manifest":
                if (Int("Generation") is < 1 or > 511) throw new DecodeException("generation-range", record.Fields[2].PayloadOffset, "Manifest generation is invalid.");
                break;
            case "acceptance":
                if (Int("CommittedGeneration") is < 1 or > 511) throw new DecodeException("generation-range", record.Fields[^1].PayloadOffset, "Committed generation is invalid.");
                break;
            case "retirement-evidence":
                if (Int("Generation") is < 1 or > 511 || Int("Count") != Int("Generation")) throw new DecodeException("generation-range", record.Fields[4].PayloadOffset, "Retirement generation/count are invalid.");
                break;
            case "d4v-required":
            case "d4v-covered":
            case "d4v-proven-not-committed":
            {
                string expectedStatus = family switch
                {
                    "d4v-required" => "required",
                    "d4v-covered" => "covered",
                    _ => "proven-not-committed",
                };
                if (Token("Status") != expectedStatus)
                    throw new DecodeException("checkpoint-status", record.Fields.Single(x => x.Name == "Status").PayloadOffset, "Checkpoint status does not match its record family.");
                if (Int("RetirementOrdinal") < 1)
                    throw new DecodeException("checkpoint-ordinal", record.Fields.Single(x => x.Name == "RetirementOrdinal").PayloadOffset, "Retirement ordinal must be positive.");
                long previous = Int("PreviousCheckpointGeneration");
                long current = Int("CheckpointGeneration");
                long previousCount = Int("PreviousTransitionCount");
                long count = Int("TransitionCount");
                if (current != previous + 1 || count != previousCount + 1) throw new DecodeException("checkpoint-continuity", record.Fields.Single(x => x.Name == "CheckpointGeneration").PayloadOffset, "Checkpoint generation/count are not consecutive.");
                if (expectedStatus == "required")
                {
                    if (previous != 0 || current != 1 || previousCount != 0 || count != 1)
                        throw new DecodeException("checkpoint-continuity", record.Fields.Single(x => x.Name == "CheckpointGeneration").PayloadOffset, "Required checkpoint must be the genesis successor.");
                    byte[] expectedGenesis = Hex.Parse("f7660711d0772b0e8dc0d1fe16168deafd7ace16b459f55f78254c7b6fd05eb3");
                    byte[] actualGenesis = record.Fields.Single(x => x.Name == "PreviousCheckpointFingerprint").Payload;
                    if (!CryptographicOperations.FixedTimeEquals(expectedGenesis, actualGenesis))
                        throw new DecodeException("checkpoint-genesis", record.Fields.Single(x => x.Name == "PreviousCheckpointFingerprint").PayloadOffset, "Required checkpoint does not bind the reviewed genesis fingerprint.");
                }
                else if (previous != 1 || current != 2 || previousCount != 1 || count != 2)
                {
                    throw new DecodeException("checkpoint-continuity", record.Fields.Single(x => x.Name == "CheckpointGeneration").PayloadOffset, "Terminal checkpoint must immediately follow Required.");
                }
                break;
            }
            case "d4v-mirror":
            {
                bool ordinal = Present("LatestRetirementOrdinal");
                bool statusPresent = Present("LatestStatus");
                bool intent = Present("LatestIntentFingerprint");
                bool evidence = Present("LatestEvidenceFingerprint");
                bool receipt = Present("LatestReceiptFingerprint");
                if (Int("CheckpointGeneration") == 0)
                {
                    if (ordinal || statusPresent || intent || evidence || receipt) throw new DecodeException("mirror-tuple", record.Fields[5].PayloadOffset, "Predecessor mirror has latest fields.");
                }
                else
                {
                    string status = Token("LatestStatus");
                    bool valid = status == "required" ? ordinal && intent && !evidence && !receipt
                        : status == "covered" ? ordinal && intent && evidence && receipt
                        : status == "proven-not-committed" && ordinal && intent && evidence && !receipt;
                    if (!valid) throw new DecodeException("mirror-tuple", record.Fields.Single(x => x.Name == "LatestStatus").PayloadOffset, "Mirror fields do not match status.");
                    long expectedGeneration = status == "required" ? 1 : 2;
                    if (Int("CheckpointGeneration") != expectedGeneration || Int("TransitionCount") != expectedGeneration)
                        throw new DecodeException("mirror-continuity", record.Fields.Single(x => x.Name == "CheckpointGeneration").PayloadOffset, "Mirror generation/count do not match status.");
                }
                break;
            }
            case "record-set-root":
                if (Int("Generation") is < 1 or > 511) throw new DecodeException("generation-range", record.Fields[2].PayloadOffset, "Root generation is invalid.");
                break;
        }
    }

    private static uint ReadU32(byte[] bytes, ref int position, string category)
    {
        if (position + 4 > bytes.Length) throw new DecodeException(category, position, "Truncated u32.");
        uint value = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position, 4));
        position += 4;
        return value;
    }

    private static CbeField ToField(DecodedField field) => new(field.Name, new CbeValue(field.Kind, field.Payload));
}

internal static class ConformanceVerifier
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly string[] AcceptedKeyNames =
    [
        "accept.key.head-minimum", "accept.key.head-ordinary", "accept.key.head-maximum",
        "accept.key.manifest-generation-1", "accept.key.manifest-generation-510", "accept.key.manifest-generation-511",
        "accept.key.append-operation", "accept.key.retirement-evidence", "accept.key.retirement-operation",
        "accept.key.retirement-receipt", "accept.key.required-intent", "accept.key.checkpoint-transition",
        "accept.key.checkpoint-mirror",
    ];

    public static void ValidateKey(string name, byte[] bytes, AcceptedFactory accepted)
    {
        byte[] expected = accepted.Build(name);
        if (!CryptographicOperations.FixedTimeEquals(expected, bytes))
        {
            throw new DecodeException("key-preimage", FirstDifference(expected, bytes), "Key preimage is not the exact reviewed canonical preimage.");
        }
    }

    public static RejectionResult ProveRejectedKey(byte[] bytes, AcceptedFactory accepted)
    {
        if (AcceptedKeyNames.Any(name => bytes.AsSpan().SequenceEqual(accepted.Build(name))))
        {
            throw new InvalidDataException("Rejected key preimage is an accepted canonical key preimage.");
        }

        string text;
        try { text = StrictUtf8.GetString(bytes); }
        catch (DecoderFallbackException ex) { throw new DecodeException("key-preimage", 0, ex.Message); }
        string domain = text.Split('\n')[0];
        string normalizedDomain = domain.StartsWith("wrong-", StringComparison.Ordinal) ? domain[6..] : domain;
        string expectedName = normalizedDomain switch
        {
            "annotation-head-v1" => "accept.key.head-ordinary",
            "annotation-manifest-v1" => "accept.key.manifest-generation-511",
            "annotation-append-operation-v1" => "accept.key.append-operation",
            "annotation-retirement-evidence-v1" => "accept.key.retirement-evidence",
            "annotation-retirement-operation-v1" => "accept.key.retirement-operation",
            "annotation-retirement-receipt-v1" => "accept.key.retirement-receipt",
            "annotation-retirement-required-v1" => "accept.key.required-intent",
            "annotation-retirement-checkpoint-v1" => "accept.key.checkpoint-transition",
            "annotation-retirement-checkpoint-mirror-v1" => "accept.key.checkpoint-mirror",
            _ => throw new DecodeException("key-preimage", 0, "Key preimage domain is not recognized."),
        };
        byte[] expected = accepted.Build(expectedName);
        string expectedText = StrictUtf8.GetString(expected);
        string[] actualFields = text.Split('\n');
        string[] expectedFields = expectedText.Split('\n');
        if (actualFields.Length != expectedFields.Length)
        {
            int terminalOffset = Math.Min(bytes.Length, expected.Length);
            return new("key-preimage", terminalOffset);
        }

        int fieldOffset = 0;
        for (int index = 0; index < actualFields.Length; index++)
        {
            byte[] actualField = StrictUtf8.GetBytes(actualFields[index]);
            byte[] expectedField = StrictUtf8.GetBytes(expectedFields[index]);
            if (!actualField.AsSpan().SequenceEqual(expectedField))
            {
                int withinField = FirstDifference(expectedField, actualField);
                if (withinField < 0) throw new InvalidDataException("Rejected key field unexpectedly equals its canonical authority.");
                return new("key-preimage", fieldOffset + withinField);
            }

            fieldOffset += actualField.Length;
            if (index < actualFields.Length - 1) fieldOffset++;
        }

        throw new InvalidDataException("Rejected key preimage unexpectedly equals its canonical authority.");
    }

    public static void ValidateRecord(string family, byte[] bytes, AcceptedFactory accepted)
    {
        DecodedRecord record = StrictDecoder.Validate(family, bytes);
        FixtureContext context = accepted.Context;
        DecodedField Field(string name) => record.Fields.Single(x => x.Name == name);
        long Int(string name) => long.Parse(Encoding.ASCII.GetString(Field(name).Payload), CultureInfo.InvariantCulture);
        string Text(string name) => Encoding.UTF8.GetString(Field(name).Payload);
        bool HashEquals(string name, byte[] expected) => Field(name).Kind == ValueKind.Hash32 && CryptographicOperations.FixedTimeEquals(Field(name).Payload, expected);
        void RequireHash(string name, byte[] expected, string category)
        {
            if (!HashEquals(name, expected)) throw new DecodeException(category, Field(name).PayloadOffset, $"{name} does not match reviewed authority.");
        }
        DecodedRecord Canonical(string name) => StrictDecoder.Validate(family, accepted.Build(name));
        void RequireCanonicalField(DecodedRecord expected, string name, string category)
        {
            DecodedField actualField = Field(name);
            DecodedField expectedField = expected.Fields.Single(x => x.Name == name);
            if (actualField.Kind != expectedField.Kind || !actualField.Payload.AsSpan().SequenceEqual(expectedField.Payload))
                throw new DecodeException(category, actualField.PayloadOffset, $"{name} does not match its independently derived canonical value.");
        }
        void RequireAllOtherCanonical(DecodedRecord expected, params string[] excluded)
        {
            HashSet<string> skip = new(excluded.Append("SelfFingerprint"), StringComparer.Ordinal);
            foreach (DecodedField actualField in record.Fields.Where(x => !skip.Contains(x.Name)))
            {
                DecodedField expectedField = expected.Fields.Single(x => x.Name == actualField.Name);
                if (actualField.Kind != expectedField.Kind || !actualField.Payload.AsSpan().SequenceEqual(expectedField.Payload))
                    throw new DecodeException("binding-mismatch", actualField.PayloadOffset, $"{actualField.Name} does not match its canonical binding.");
            }
        }

        switch (family)
        {
            case "boundary":
            {
                RequireHash("ProviderScopeFingerprint", context.ProviderScope, "partial-namespace");
                byte[] zero = Canonical("accept.boundary.activation-generation-zero").Fields.Single(x => x.Name == "ActivationStateFingerprint").Payload;
                byte[] after = Canonical("accept.boundary.after-reserve-bind-release").Fields.Single(x => x.Name == "ActivationStateFingerprint").Payload;
                if (!HashEquals("ActivationStateFingerprint", zero) && !HashEquals("ActivationStateFingerprint", after))
                    throw new DecodeException("mutable-state-substitution", Field("ActivationStateFingerprint").PayloadOffset, "Activation state is not a reviewed immutable boundary state.");
                break;
            }
            case "state":
                if (Int("CasGeneration") == long.MaxValue) throw new DecodeException("int64max-next-generation", Field("CasGeneration").PayloadOffset, "No successor generation is representable.");
                if (DateTimeOffset.ParseExact(Text("LastObservedLeaseUtc"), "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal) < FixtureContext.BaseUtc)
                    throw new DecodeException("clock-backward-mutation", Field("LastObservedLeaseUtc").PayloadOffset, "Backward UTC observation must not mutate state.");
                break;
            case "slot":
                break;
            case "fence":
            {
                string state = Text("State");
                if (state == "append-reserved") RequireHash("OperationKey", context.AppendOperationKey, "fence-operation-binding");
                if (state is "retiring" or "retired")
                {
                    RequireHash("OperationKey", context.RetirementOperationKey, "fence-operation-binding");
                    RequireHash("RequiredIntentFingerprint", Fingerprint(accepted, "accept.d4v-intent.generation-511"), "fence-intent-binding");
                }
                if (state == "retired") RequireHash("CommittedRetirementReceiptFingerprint", Fingerprint(accepted, "accept.retirement-receipt.generation-511"), "fence-receipt-binding");
                if (state != "available") RequireHash("RequestFingerprint", context.RequestFingerprint, "fence-request-binding");
                break;
            }
            case "head":
                RequireHash("HeadKey", context.HeadKey, "head-key-binding");
                break;
            case "manifest":
            {
                long generation = Int("Generation");
                string expectedName = generation == 1 ? "accept.manifest.generation-1-zero-chain"
                    : generation == 510 ? "accept.manifest.generation-510"
                    : generation == 511 ? "accept.manifest.generation-511"
                    : "accept.manifest.generation-ordinary";
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "PredecessorAnnotationId", "wrong-predecessor");
                RequireCanonicalField(expected, "PreviousChainFingerprint", generation == 1 ? "wrong-zero-chain" : "wrong-chain");
                RequireCanonicalField(expected, "ResultingChainFingerprint", "wrong-chain");
                RequireAllOtherCanonical(expected, "PredecessorAnnotationId", "PreviousChainFingerprint", "ResultingChainFingerprint");
                break;
            }
            case "append-receipt":
            {
                string expectedName = Text("RecordId") == "record-1" ? "accept.append-receipt.generation-1" : "accept.append-receipt.generation-511";
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "NewHeadFingerprint", "wrong-head");
                RequireCanonicalField(expected, "ManifestFingerprint", "wrong-manifest");
                RequireCanonicalField(expected, "AcceptanceEvidenceFingerprint", "wrong-acceptance");
                RequireAllOtherCanonical(expected, "NewHeadFingerprint", "ManifestFingerprint", "AcceptanceEvidenceFingerprint");
                break;
            }
            case "acceptance":
            {
                long generation = Int("CommittedGeneration");
                string expectedName = generation switch
                {
                    1 => "accept.acceptance.minimum",
                    510 => "accept.acceptance.generation-510",
                    511 => "accept.acceptance.generation-511",
                    _ => "accept.acceptance.ordinary-correction",
                };
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "PriorHeadFingerprint", "evicted-current-head-substituted");
                RequireAllOtherCanonical(expected, "PriorHeadFingerprint");
                break;
            }
            case "retirement-evidence":
            {
                long generation = Int("Generation");
                string expectedName = $"accept.retirement-evidence.generation-{generation.ToString(CultureInfo.InvariantCulture)}";
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "OrderedRecordSetRoot", "wrong-record-set-root");
                RequireCanonicalField(expected, "PolicyRevision", "wrong-policy");
                RequireCanonicalField(expected, "RequiredIntentFingerprint", "wrong-required-intent");
                RequireAllOtherCanonical(expected, "OrderedRecordSetRoot", "PolicyRevision", "RequiredIntentFingerprint");
                break;
            }
            case "retirement-receipt":
            {
                bool generationOne = HashEquals("ExpectedRetainedHeadFingerprint", context.Label("head.retained.1"));
                DecodedRecord expected = Canonical(generationOne ? "accept.retirement-receipt.generation-1" : "accept.retirement-receipt.generation-511");
                RequireCanonicalField(expected, "RetirementEvidenceFingerprint", "wrong-evidence");
                RequireCanonicalField(expected, "EvictedHeadFingerprint", "wrong-evicted-head");
                RequireCanonicalField(expected, "SampleEvictionReceiptFingerprint", "wrong-sample-receipt");
                RequireCanonicalField(expected, "RequiredIntentFingerprint", "wrong-required-intent");
                RequireAllOtherCanonical(expected, "RetirementEvidenceFingerprint", "EvictedHeadFingerprint", "SampleEvictionReceiptFingerprint", "RequiredIntentFingerprint");
                break;
            }
            case "d4v-intent":
            {
                RequireHash("ProviderScopeFingerprint", context.ProviderScope, "cross-scope");
                RequireHash("AuthenticationBinding", context.AuthenticationBinding, "authentication");
                bool generationOne = HashEquals("ExpectedRetainedHeadFingerprint", context.Label("head.retained.1"));
                DecodedRecord expected = Canonical(generationOne ? "accept.d4v-intent.generation-1" : "accept.d4v-intent.generation-511");
                RequireAllOtherCanonical(expected, "ProviderScopeFingerprint", "AuthenticationBinding");
                break;
            }
            case "d4v-required":
            case "d4v-covered":
            case "d4v-proven-not-committed":
            {
                RequireHash("ProviderScopeFingerprint", context.ProviderScope, "cross-scope");
                RequireHash("AuthenticationBinding", context.AuthenticationBinding, "authentication");
                string prefix = family switch { "d4v-required" => "accept.d4v-required", "d4v-covered" => "accept.d4v-covered", _ => "accept.d4v-proven-not-committed" };
                string expectedName = family == "d4v-proven-not-committed" || HashEquals("RequiredIntentFingerprint", Fingerprint(accepted, "accept.d4v-intent.generation-1")) ? $"{prefix}.generation-1" : $"{prefix}.generation-511";
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "RequiredIntentFingerprint", "required-intent-binding");
                RequireCanonicalField(expected, "PreviousCheckpointFingerprint", "checkpoint-continuity");
                RequireCanonicalField(expected, "PreviousCumulativeRoot", "checkpoint-continuity");
                RequireCanonicalField(expected, "CumulativeRoot", "checkpoint-continuity");
                RequireAllOtherCanonical(expected, "ProviderScopeFingerprint", "AuthenticationBinding", "RequiredIntentFingerprint", "PreviousCheckpointFingerprint", "PreviousCumulativeRoot", "CumulativeRoot");
                break;
            }
            case "d4v-mirror":
            {
                string status = Field("LatestStatus").Kind == ValueKind.Null ? "predecessor" : Text("LatestStatus");
                DecodedRecord expected = Canonical($"accept.d4v-mirror.{status}");
                RequireCanonicalField(expected, "CheckpointGeneration", "mirror-continuity");
                RequireCanonicalField(expected, "TransitionCount", "mirror-continuity");
                RequireCanonicalField(expected, "CheckpointFingerprint", "torn");
                RequireCanonicalField(expected, "CumulativeRoot", "torn");
                RequireCanonicalField(expected, "LatestIntentFingerprint", "intent-substitution");
                RequireCanonicalField(expected, "LatestEvidenceFingerprint", "evidence-substitution");
                RequireCanonicalField(expected, "LatestReceiptFingerprint", "receipt-substitution");
                RequireAllOtherCanonical(expected, "CheckpointGeneration", "TransitionCount", "CheckpointFingerprint", "CumulativeRoot", "LatestIntentFingerprint", "LatestEvidenceFingerprint", "LatestReceiptFingerprint");
                break;
            }
            case "record-set-root":
            {
                long generation = Int("Generation");
                string expectedName = $"accept.record-set-root.generation-{generation.ToString(CultureInfo.InvariantCulture)}";
                DecodedRecord expected = Canonical(expectedName);
                RequireCanonicalField(expected, "PreviousRoot", generation == 1 ? "wrong-genesis" : "wrong-previous-root");
                RequireCanonicalField(expected, "RecordId", "entry-order");
                RequireCanonicalField(expected, "RecordFingerprint", "entry-order");
                RequireAllOtherCanonical(expected, "PreviousRoot", "RecordId", "RecordFingerprint");
                break;
            }
            default:
                throw new InvalidDataException($"No independent conformance authority exists for family {family}.");
        }
    }

    private static byte[] Fingerprint(AcceptedFactory accepted, string acceptedName)
    {
        DecodedRecord record = StrictDecoder.Parse(accepted.Build(acceptedName));
        return record.Fields.Single(x => x.Name == "SelfFingerprint").Payload;
    }

    private static int FirstDifference(byte[] expected, byte[] actual)
    {
        int common = Math.Min(expected.Length, actual.Length);
        for (int i = 0; i < common; i++) if (expected[i] != actual[i]) return i;
        return expected.Length == actual.Length ? -1 : common;
    }
}

internal sealed class AcceptedFactory
{
    private readonly FixtureContext context = new();
    private readonly Dictionary<string, byte[]> cache = new(StringComparer.Ordinal);

    public FixtureContext Context => context;

    public byte[] Build(string name)
    {
        if (cache.TryGetValue(name, out byte[]? existing))
        {
            return existing.ToArray();
        }

        byte[] value = name switch
        {
            "accept.boundary.activation-aggregate-preimage" => BuildActivationAggregate(),
            "accept.enum.numeric-token-table" => BuildEnumTable(),
            "accept.record-set-root.genesis" => Encoding.ASCII.GetBytes("fdrs-retirement-record-set-root-genesis-v1"),
            _ when name.StartsWith("accept.key.", StringComparison.Ordinal) => BuildKey(name),
            _ when name.StartsWith("accept.record-set-root.generation-", StringComparison.Ordinal) => BuildRecordSetRoot(ParseGeneration(name)),
            _ => BuildRecordFixture(name),
        };
        cache.Add(name, value.ToArray());
        return value;
    }

    public string FamilyForAccepted(string name)
    {
        if (name.StartsWith("accept.append-receipt.", StringComparison.Ordinal)) return "append-receipt";
        if (name.StartsWith("accept.retirement-evidence.", StringComparison.Ordinal)) return "retirement-evidence";
        if (name.StartsWith("accept.retirement-receipt.", StringComparison.Ordinal)) return "retirement-receipt";
        if (name.StartsWith("accept.d4v-proven-not-committed.", StringComparison.Ordinal)) return "d4v-proven-not-committed";
        if (name.StartsWith("accept.d4v-required.", StringComparison.Ordinal)) return "d4v-required";
        if (name.StartsWith("accept.d4v-covered.", StringComparison.Ordinal)) return "d4v-covered";
        if (name.StartsWith("accept.d4v-intent.", StringComparison.Ordinal)) return "d4v-intent";
        if (name.StartsWith("accept.d4v-mirror.", StringComparison.Ordinal)) return "d4v-mirror";
        if (name.StartsWith("accept.record-set-root.generation-", StringComparison.Ordinal)) return "record-set-root";
        foreach (string family in new[] { "boundary", "state", "slot", "fence", "head", "manifest", "acceptance" })
        {
            if (name.StartsWith($"accept.{family}.", StringComparison.Ordinal)) return family;
        }

        throw new InvalidDataException($"Accepted fixture has no record family: {name}");
    }

    private byte[] BuildRecordFixture(string name)
    {
        string family = FamilyForAccepted(name);
        long generation = name.Contains("generation-511", StringComparison.Ordinal) ? 511
            : name.Contains("generation-510", StringComparison.Ordinal) ? 510
            : name.Contains("generation-1", StringComparison.Ordinal) || name.EndsWith(".minimum", StringComparison.Ordinal) || name.Contains("virgin", StringComparison.Ordinal) ? 1
            : 42;

        return family switch
        {
            "boundary" => Boundary(name),
            "state" => State(name),
            "slot" => Slot(name),
            "fence" => Fence(name),
            "head" => Head(name, generation),
            "manifest" => Manifest(name, generation),
            "append-receipt" => AppendReceipt(name, generation),
            "acceptance" => Acceptance(name, generation),
            "retirement-evidence" => RetirementEvidence(generation),
            "retirement-receipt" => RetirementReceipt(generation),
            "d4v-intent" => D4vIntent(generation),
            "d4v-required" => D4vTransition("required", generation).Record.Encode(),
            "d4v-covered" => D4vTransition("covered", generation).Record.Encode(),
            "d4v-proven-not-committed" => D4vTransition("proven-not-committed", generation).Record.Encode(),
            "d4v-mirror" => D4vMirror(name),
            _ => throw new UnreachableException(),
        };
    }

    private byte[] Boundary(string name)
    {
        byte[] activation = name.Contains("after-reserve", StringComparison.Ordinal)
            ? context.Label("activation-state.after-reserve-bind-release")
            : context.Label("activation-state.generation-zero");
        return WithSelf("boundary", [
            I("ContractVersion", 1), H("ProviderScopeFingerprint", context.ProviderScope),
            U("ActivatedUtc", FixtureContext.BaseUtc), H("ActivationStateFingerprint", activation),
        ]).Encode();
    }

    private byte[] State(string name)
    {
        long generation = name switch
        {
            "accept.state.generation-0" => 0,
            "accept.state.generation-1" => 1,
            "accept.state.generation-int64max-minus-1" => long.MaxValue - 1,
            _ => 42,
        };
        DateTimeOffset utc = name.Contains("clock-forward", StringComparison.Ordinal) ? FixtureContext.BaseUtc.AddTicks(1)
            : FixtureContext.BaseUtc;
        return WithSelf("state", [I("ContractVersion", 1), H("ProviderScopeFingerprint", context.ProviderScope), I("CasGeneration", generation), U("LastObservedLeaseUtc", utc)]).Encode();
    }

    private byte[] Slot(string name)
    {
        int ordinal = name.StartsWith("accept.slot.empty-", StringComparison.Ordinal) ? int.Parse(name[^1..], CultureInfo.InvariantCulture) : 0;
        string state = name.Contains("empty", StringComparison.Ordinal) ? "empty" : name.Contains("reserved", StringComparison.Ordinal) ? "reserved" : "bound";
        bool hasBase = state is "reserved" or "bound";
        bool hasBound = state == "bound";
        bool minimum = name == "accept.slot.reserved-minimum";
        int transfer = name.StartsWith("accept.slot.transfer-", StringComparison.Ordinal)
            ? int.Parse(name[(name.LastIndexOf('-') + 1)..], CultureInfo.InvariantCulture)
            : 0;
        long proof = name.Contains("proof-6", StringComparison.Ordinal) ? 6 : transfer > 0 ? transfer + 1 : hasBound ? 1 : 0;
        long fencingGeneration = !hasBase ? 0 : minimum ? 1 : transfer > 0 ? 42 + transfer : 42;
        DateTimeOffset acquired = FixtureContext.BaseUtc.AddMinutes(transfer);
        DateTimeOffset deadline = FixtureContext.BaseUtc.AddMinutes(30);
        DateTimeOffset expires = minimum ? FixtureContext.BaseUtc.AddTicks(1)
            : transfer > 0 ? acquired.AddMinutes(5)
            : hasBound && name.Contains("deadline", StringComparison.Ordinal) ? deadline
            : hasBound ? FixtureContext.BaseUtc.AddMinutes(5)
            : FixtureContext.BaseUtc.AddHours(2);
        return WithSelf("slot", [
            I("ContractVersion", 1), I("Ordinal", ordinal), E("State", state), I("FencingGeneration", fencingGeneration),
            OUuid("ReservationId", hasBase ? FixtureContext.ReservationId : null), OText("MachineId", hasBase ? minimum ? "m" : FixtureContext.MachineId : null),
            OInt("SampleEventId", hasBase ? minimum ? 1 : FixtureContext.SampleEventId : null), OHash("RequestDraftFingerprint", hasBase ? context.DraftFingerprint : null),
            OUtc("AcquiredUtc", hasBase ? acquired : null), OUtc("ExpiresUtc", hasBase ? expires : null),
            OText("D3OperationId", hasBound ? FixtureContext.D3OperationId : null), OUtc("FirstAcquiredUtc", hasBound ? FixtureContext.BaseUtc : null),
            OUtc("ReconciliationDeadlineUtc", hasBound ? deadline : null), I("ReconciliationProofCount", proof),
        ]).Encode();
    }

    private byte[] Fence(string name)
    {
        string state = name.EndsWith("available", StringComparison.Ordinal) ? "available"
            : name.EndsWith("append-reserved", StringComparison.Ordinal) ? "append-reserved"
            : name.EndsWith("retiring", StringComparison.Ordinal) ? "retiring" : "retired";
        bool append = state == "append-reserved";
        bool retirement = state is "retiring" or "retired";
        return WithSelf("fence", [
            I("ContractVersion", 1), H("HeadKey", context.HeadKey), E("State", state), I("FencingGeneration", state == "available" ? 0 : 1),
            OHash("OperationKey", append ? context.AppendOperationKey : retirement ? context.RetirementOperationKey : null),
            OHash("RequestFingerprint", state == "available" ? null : context.RequestFingerprint),
            OHash("RequiredIntentFingerprint", retirement ? IntentFingerprint(511) : null), H("ExpectedHeadFingerprint", context.Label("head.retained.511")),
            OHash("CommittedRetirementReceiptFingerprint", state == "retired" ? ReceiptFingerprintFor(511) : null),
            OUtc("AcquiredUtc", state == "available" ? null : FixtureContext.BaseUtc),
        ]).Encode();
    }

    private byte[] Head(string name, long generation)
    {
        bool evicted = name.Contains("evicted", StringComparison.Ordinal);
        return WithSelf("head", [
            I("ContractVersion", 1), H("HeadKey", context.HeadKey), T("MachineId", FixtureContext.MachineId), I("SampleEventId", FixtureContext.SampleEventId),
            I("Generation", generation), I("Count", generation), G("CurrentAnnotationId", FixtureContext.AnnotationId), T("CurrentRecordId", FixtureContext.RecordId),
            T("CurrentReceiptId", FixtureContext.ReceiptId), H("CurrentReceiptFingerprint", context.ReceiptFingerprint), H("FinalChainFingerprint", ChainFingerprint(generation)),
            E("TargetState", evicted ? "evicted" : "retained"), OHash("RetirementEvidenceKey", evicted ? context.RetirementEvidenceKey : null),
            OHash("RetirementEvidenceFingerprint", evicted ? EvidenceFingerprintFor(generation) : null), OUtc("EvictedUtc", evicted ? FixtureContext.BaseUtc.AddHours(3) : null),
            OHash("FinalTargetRecordFingerprint", evicted ? context.RecordFingerprint : null), OHash("LastAppendHeadFingerprint", evicted ? context.Label("head.retained.511") : null),
        ]).Encode();
    }

    private byte[] Manifest(string name, long generation)
    {
        byte[] previous = generation == 1 ? context.ZeroChain : ChainFingerprint(generation - 1);
        return new CbeRecord(Schemas.All["manifest"].Discriminator, [
            I("ContractVersion", 1), H("HeadKey", context.HeadKey), I("Generation", generation), G("AnnotationId", FixtureContext.AnnotationId),
            OUuid("PredecessorAnnotationId", generation == 1 ? null : FixtureContext.PriorAnnotationId), T("CommittedRecordId", RecordId(generation)),
            T("AppendReceiptId", ReceiptId(generation)), H("DraftFingerprint", context.DraftFingerprint), H("RecordFingerprint", RecordFingerprint(generation)),
            U("OccurredUtc", FixtureContext.BaseUtc.AddTicks(generation)), H("PreviousChainFingerprint", previous), H("ResultingChainFingerprint", ChainFingerprint(generation)),
        ]).Encode();
    }

    private byte[] AppendReceipt(string name, long generation)
    {
        byte[] prior = generation == 1 ? context.VirginHead : context.Label($"head.retained.{generation - 1}");
        return WithSelf("append-receipt", [
            I("ContractVersion", 1), T("D3OperationId", FixtureContext.D3OperationId), H("HeadKey", context.HeadKey), H("ExpectedPriorHeadFingerprint", prior),
            H("NewHeadFingerprint", context.Label($"head.retained.{generation}")), H("ManifestKey", ManifestKey(generation)), H("ManifestFingerprint", SHA256.HashData(Manifest("accept.manifest.generation-ordinary", generation))),
            T("RecordId", RecordId(generation)), H("RecordFingerprint", RecordFingerprint(generation)), H("AcceptanceEvidenceFingerprint", context.Label($"acceptance.{generation}")),
            U("CommittedUtc", FixtureContext.BaseUtc.AddTicks(generation)),
        ]).Encode();
    }

    private byte[] Acceptance(string name, long generation)
    {
        if (name.EndsWith("ordinary-correction", StringComparison.Ordinal)) generation = 42;
        if (name.EndsWith("maximum-controlled-values", StringComparison.Ordinal)) generation = 511;
        byte[] prior = generation == 1 ? context.VirginHead : context.Label($"head.retained.{generation - 1}");
        return new CbeRecord(Schemas.All["acceptance"].Discriminator, [
            I("ContractVersion", 1), H("ProviderScopeFingerprint", context.ProviderScope), G("ReservationId", FixtureContext.ReservationId), I("FencingGeneration", 1),
            T("D3OperationId", FixtureContext.D3OperationId), H("D3DraftFingerprint", context.DraftFingerprint), H("HeadKey", context.HeadKey), H("PriorHeadFingerprint", prior),
            H("NewHeadFingerprint", context.Label($"head.retained.{generation}")), H("ManifestKey", ManifestKey(generation)), H("ManifestFingerprint", SHA256.HashData(Manifest("accept.manifest.generation-ordinary", generation))),
            T("RecordId", RecordId(generation)), H("RecordFingerprint", RecordFingerprint(generation)), T("ReceiptId", ReceiptId(generation)), H("ReceiptFingerprint", context.ReceiptFingerprint),
            I("CommittedGeneration", generation),
        ]).Encode();
    }

    private byte[] RetirementEvidence(long generation)
    {
        byte[] intent = IntentFingerprint(generation);
        return WithSelf("retirement-evidence", [
            I("ContractVersion", 1), H("HeadKey", context.HeadKey), T("MachineId", FixtureContext.MachineId), I("SampleEventId", FixtureContext.SampleEventId),
            I("Generation", generation), I("Count", generation), H("PriorRetainedHeadFingerprint", context.Label($"head.retained.{generation}")),
            H("FinalChainFingerprint", ChainFingerprint(generation)), H("OrderedRecordSetRoot", RecordSetRoot(generation).Root), T("RetirementReason", FixtureContext.RetirementReason),
            T("PolicyRevision", FixtureContext.PolicyRevision), H("RequiredIntentKey", context.RequiredIntentKey), H("RequiredIntentFingerprint", intent),
            U("RetiredUtc", FixtureContext.BaseUtc.AddHours(2)),
        ]).Encode();
    }

    private byte[] RetirementReceipt(long generation)
    {
        return WithSelf("retirement-receipt", [
            I("ContractVersion", 1), H("RetirementOperationKey", context.RetirementOperationKey), H("ExpectedRetainedHeadFingerprint", context.Label($"head.retained.{generation}")),
            T("PolicyRevision", FixtureContext.PolicyRevision), H("RetirementEvidenceKey", context.RetirementEvidenceKey), H("RetirementEvidenceFingerprint", EvidenceFingerprintFor(generation)),
            H("EvictedHeadFingerprint", context.Label($"head.evicted.{generation}")), T("SampleEvictionReceiptId", "sample-eviction-receipt.vector"),
            H("SampleEvictionReceiptFingerprint", context.SampleEvictionReceiptFingerprint), H("RequiredIntentFingerprint", IntentFingerprint(generation)),
            U("CommittedUtc", FixtureContext.BaseUtc.AddHours(3)),
        ]).Encode();
    }

    private byte[] D4vIntent(long generation) => IntentRecord(generation).Encode();

    private CbeRecord IntentRecord(long generation) => WithSelf("d4v-intent", [
        I("ContractVersion", 1), T("AuthorityId", FixtureContext.AuthorityId), H("ProviderScopeFingerprint", context.ProviderScope), T("ProviderInstanceId", FixtureContext.ProviderInstanceId),
        I("ContinuityEpoch", 1), I("RetirementOrdinal", 1), H("RetirementOperationKey", context.RetirementOperationKey),
        H("ExpectedRetainedHeadFingerprint", context.Label($"head.retained.{generation}")), T("PolicyRevision", FixtureContext.PolicyRevision),
        U("IssuedUtc", FixtureContext.BaseUtc), H("AuthenticationBinding", context.AuthenticationBinding),
    ]);

    private TransitionData D4vTransition(string status, long generation)
    {
        byte[] intent = IntentFingerprint(generation);
        TransitionData? required = status == "required" ? null : D4vTransition("required", generation);
        long checkpointGeneration = status == "required" ? 1 : 2;
        long transitionCount = checkpointGeneration;
        byte[] previousFingerprint = status == "required" ? context.CheckpointGenesis : required!.Record.Fields[^1].Value.Payload;
        byte[] previousRoot = status == "required" ? context.CumulativeGenesis : required!.CumulativeRoot;
        List<CbeField> body =
        [
            I("ContractVersion", 1), E("Status", status), T("AuthorityId", FixtureContext.AuthorityId), H("ProviderScopeFingerprint", context.ProviderScope),
            T("ProviderInstanceId", FixtureContext.ProviderInstanceId), I("ContinuityEpoch", 1), I("RetirementOrdinal", 1), H("RetirementOperationKey", context.RetirementOperationKey),
            H("RequiredIntentFingerprint", intent),
        ];
        if (status == "covered")
        {
            body.Add(H("RetirementEvidenceFingerprint", EvidenceFingerprintFor(generation)));
            body.Add(H("RetirementReceiptFingerprint", ReceiptFingerprintFor(generation)));
        }
        else if (status == "proven-not-committed")
        {
            body.Add(H("NoPossibleCommitProofFingerprint", context.NoPossibleCommitProofFingerprint));
        }

        body.AddRange([
            I("PreviousCheckpointGeneration", checkpointGeneration - 1), I("CheckpointGeneration", checkpointGeneration),
            H("PreviousCheckpointFingerprint", previousFingerprint), H("PreviousCumulativeRoot", previousRoot),
            I("PreviousTransitionCount", transitionCount - 1), I("TransitionCount", transitionCount),
        ]);
        byte[] bodyFingerprint = SHA256.HashData(new CbeRecord("fdrs-retirement-checkpoint-transition-body-v1", body).Encode());
        byte[] cumulative = SHA256.HashData(new CbeRecord("fdrs-retirement-checkpoint-cumulative-root-step-v1", [
            H("PreviousCumulativeRoot", previousRoot), I("CheckpointGeneration", checkpointGeneration), E("Status", status),
            H("TransitionBodyFingerprint", bodyFingerprint), I("TransitionCount", transitionCount),
        ]).Encode());

        List<CbeField> transition = body.Take(body.Count - 6).ToList();
        transition.AddRange([
            I("PreviousCheckpointGeneration", checkpointGeneration - 1), I("CheckpointGeneration", checkpointGeneration),
            H("PreviousCheckpointFingerprint", previousFingerprint), H("PreviousCumulativeRoot", previousRoot),
            I("PreviousTransitionCount", transitionCount - 1), H("CumulativeRoot", cumulative), I("TransitionCount", transitionCount),
            H("AuthenticationBinding", context.AuthenticationBinding),
        ]);
        CbeRecord record = WithSelf(status switch
        {
            "required" => "d4v-required",
            "covered" => "d4v-covered",
            "proven-not-committed" => "d4v-proven-not-committed",
            _ => throw new UnreachableException(),
        }, transition);
        return new(record, cumulative);
    }

    private byte[] D4vMirror(string name)
    {
        string status = name.EndsWith("predecessor", StringComparison.Ordinal) ? "predecessor"
            : name.EndsWith("required", StringComparison.Ordinal) ? "required"
            : name.EndsWith("covered", StringComparison.Ordinal) ? "covered" : "proven-not-committed";
        TransitionData? transition = status == "predecessor" ? null : D4vTransition(status, 511);
        byte[] checkpoint = transition?.Record.Fields[^1].Value.Payload ?? context.CheckpointGenesis;
        byte[] cumulative = transition?.CumulativeRoot ?? context.CumulativeGenesis;
        return WithSelf("d4v-mirror", [
            I("ContractVersion", 1), T("AuthorityId", FixtureContext.AuthorityId), H("ProviderScopeFingerprint", context.ProviderScope), T("ProviderInstanceId", FixtureContext.ProviderInstanceId),
            I("ContinuityEpoch", 1), I("CheckpointGeneration", status == "predecessor" ? 0 : status == "required" ? 1 : 2), H("CheckpointFingerprint", checkpoint),
            H("CumulativeRoot", cumulative), I("TransitionCount", status == "predecessor" ? 0 : status == "required" ? 1 : 2),
            OInt("LatestRetirementOrdinal", status == "predecessor" ? null : 1), OEnum("LatestStatus", status == "predecessor" ? null : status),
            OHash("LatestIntentFingerprint", status == "predecessor" ? null : IntentFingerprint(511)),
            OHash("LatestEvidenceFingerprint", status == "covered" ? EvidenceFingerprintFor(511) : status == "proven-not-committed" ? context.NoPossibleCommitProofFingerprint : null),
            OHash("LatestReceiptFingerprint", status == "covered" ? ReceiptFingerprintFor(511) : null),
        ]).Encode();
    }

    private byte[] BuildActivationAggregate()
    {
        using MemoryStream stream = new();
        stream.Write(Encoding.ASCII.GetBytes("fdrs-annotation-activation-state-v1"));
        stream.WriteByte(0);
        foreach (string label in new[] { "provider-state", "slot-0", "slot-1", "slot-2", "slot-3" })
        {
            CbeValue hash = CbeValue.Hash(context.Label($"activation.{label}"));
            stream.WriteByte(hash.Tag);
            Cbe.WriteU32(stream, (uint)hash.Payload.Length);
            stream.Write(hash.Payload);
        }

        return stream.ToArray();
    }

    private byte[] BuildEnumTable() => new CbeRecord("fdrs-annotation-enum-table-v1", [
        T("ProviderSlotStateV1", "0:empty,1:reserved,2:bound"),
        T("AnnotationTargetFenceStateV1", "0:available,1:append-reserved,2:retiring,3:retired"),
        T("AnnotationTargetStateV1", "1:retained,2:evicted"),
        T("RetirementCheckpointStatusV1", "1:required,2:covered,3:proven-not-committed"),
        T("AnnotationRetirementOutcomeV1", "1:accepted,2:busy,3:conflict,4:commit-unconfirmed,5:storage-unavailable,6:integrity-blocked,7:unsupported,8:already-retired"),
        T("FdrsFailureCategory", "10:unsupported,11:limit-exceeded"),
        T("D3Additions", "2:stale-annotation-head,3:start-new-identity-after-refresh"),
    ]).Encode();

    private byte[] BuildKey(string name) => name switch
    {
        "accept.key.head-minimum" => FixtureContext.HeadKeyPreimage("m", 1),
        "accept.key.head-ordinary" => FixtureContext.HeadKeyPreimage(FixtureContext.MachineId, FixtureContext.SampleEventId),
        "accept.key.head-maximum" => FixtureContext.HeadKeyPreimage(new string('z', 64), long.MaxValue),
        "accept.key.manifest-generation-1" => FixtureContext.ManifestKeyPreimage(context.HeadKey, 1),
        "accept.key.manifest-generation-510" => FixtureContext.ManifestKeyPreimage(context.HeadKey, 510),
        "accept.key.manifest-generation-511" => FixtureContext.ManifestKeyPreimage(context.HeadKey, 511),
        "accept.key.append-operation" => FixtureContext.AppendOperationKeyPreimage(context.HeadKey, FixtureContext.D3OperationId, context.RequestFingerprint),
        "accept.key.retirement-evidence" => FixtureContext.RetirementEvidenceKeyPreimage(context.HeadKey, context.RetirementOperationKey),
        "accept.key.retirement-operation" => FixtureContext.RetirementOperationKeyPreimage(context.HeadKey, FixtureContext.PolicyRevision, context.RequiredIntentKey),
        "accept.key.retirement-receipt" => FixtureContext.RetirementReceiptKeyPreimage(context.RetirementOperationKey),
        "accept.key.required-intent" => FixtureContext.RequiredIntentKeyPreimage(context.ProviderScope, 1, 1),
        "accept.key.checkpoint-transition" => FixtureContext.CheckpointTransitionKeyPreimage(context.ProviderScope, 1, 1),
        "accept.key.checkpoint-mirror" => FixtureContext.CheckpointMirrorKeyPreimage(context.ProviderScope, FixtureContext.ProviderInstanceId, 1),
        _ => throw new InvalidDataException($"Unknown key fixture: {name}"),
    };

    private byte[] BuildRecordSetRoot(long generation) => RecordSetRoot(generation).Step;

    public RootData RecordSetRoot(long generation)
    {
        byte[] previous = context.RecordSetGenesis;
        byte[] step = [];
        for (long current = 1; current <= generation; current++)
        {
            step = new CbeRecord(Schemas.All["record-set-root"].Discriminator, [
                H("PreviousRoot", previous), H("HeadKey", context.HeadKey), I("Generation", current),
                T("RecordId", RecordId(current)), H("RecordFingerprint", RecordFingerprint(current)),
            ]).Encode();
            if (step.Length > Cbe.MaximumRecordBytes) throw new InvalidDataException("Record-set-root step exceeded CBE ceiling.");
            previous = SHA256.HashData(step);
        }

        return new(step, previous);
    }

    private byte[] IntentFingerprint(long generation) => IntentRecord(generation).Fields[^1].Value.Payload;
    private byte[] EvidenceFingerprintFor(long generation) => WithSelf("retirement-evidence", DecodeWithoutSelf(RetirementEvidence(generation))).Fields[^1].Value.Payload;
    private byte[] ReceiptFingerprintFor(long generation) => WithSelf("retirement-receipt", DecodeWithoutSelf(RetirementReceipt(generation))).Fields[^1].Value.Payload;

    private static IReadOnlyList<CbeField> DecodeWithoutSelf(byte[] encoded)
    {
        DecodedRecord record = StrictDecoder.Parse(encoded);
        return record.Fields.Take(record.Fields.Count - 1).Select(x => new CbeField(x.Name, new CbeValue(x.Kind, x.Payload))).ToArray();
    }

    private byte[] ManifestKey(long generation) => SHA256.HashData(FixtureContext.ManifestKeyPreimage(context.HeadKey, generation));
    private byte[] ChainFingerprint(long generation) => context.Label($"chain.{generation}");
    private byte[] RecordFingerprint(long generation) => context.Label($"record.{generation}");
    private static string RecordId(long generation) => $"record-{generation.ToString(CultureInfo.InvariantCulture)}";
    private static string ReceiptId(long generation) => $"receipt-{generation.ToString(CultureInfo.InvariantCulture)}";

    private static long ParseGeneration(string name) => long.Parse(name[(name.LastIndexOf('-') + 1)..], CultureInfo.InvariantCulture);
    private static CbeRecord WithSelf(string family, IEnumerable<CbeField> fields) => new CbeRecord(Schemas.All[family].Discriminator, fields.ToArray()).WithSelfFingerprint();
    private static CbeField T(string name, string value) => new(name, CbeValue.Text(value));
    private static CbeField I(string name, long value) => new(name, CbeValue.Integer(value));
    private static CbeField E(string name, string value) => new(name, CbeValue.Enum(value));
    private static CbeField G(string name, string value) => new(name, CbeValue.Uuid(value));
    private static CbeField U(string name, DateTimeOffset value) => new(name, CbeValue.Utc(value));
    private static CbeField H(string name, byte[] value) => new(name, CbeValue.Hash(value));
    private static CbeField OText(string name, string? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Text(value));
    private static CbeField OUuid(string name, string? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Uuid(value));
    private static CbeField OInt(string name, long? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Integer(value.Value));
    private static CbeField OUtc(string name, DateTimeOffset? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Utc(value.Value));
    private static CbeField OHash(string name, byte[]? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Hash(value));
    private static CbeField OEnum(string name, string? value) => new(name, value is null ? CbeValue.Null() : CbeValue.Enum(value));

    private sealed record TransitionData(CbeRecord Record, byte[] CumulativeRoot);
    public sealed record RootData(byte[] Step, byte[] Root);
}

internal sealed class FixtureContext
{
    private readonly HashSet<string> observedLabels = new(StringComparer.Ordinal);

    public static readonly DateTimeOffset BaseUtc = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    public const string MachineId = "machine.vector";
    public const long SampleEventId = 42;
    public const string ReservationId = "11111111-1111-4111-8111-111111111111";
    public const string AnnotationId = "22222222-2222-4222-8222-222222222222";
    public const string PriorAnnotationId = "33333333-3333-4333-8333-333333333333";
    public const string D3OperationId = "d3-operation-vector";
    public const string RecordId = "record-vector";
    public const string ReceiptId = "receipt-vector";
    public const string AuthorityId = "authority.vector";
    public const string ProviderInstanceId = "provider.vector";
    public const string PolicyRevision = "policy.vector.v1";
    public const string RetirementReason = "retirement.vector";

    public byte[] ProviderScope { get; } = Hex.HashBytes("provider-scope.vector");
    public byte[] ZeroChain { get; } = Hex.Parse("057c4a66e4b7b746c37716c87eae9e117414cca2d017b49abe2d770bef8d17e5");
    public byte[] VirginHead { get; } = Hex.Parse("e5a607b0f2851f99a2e124f3cc08a35e2813034b938c67f4b0eb725cad667f79");
    public byte[] CheckpointGenesis { get; } = Hex.Parse("f7660711d0772b0e8dc0d1fe16168deafd7ace16b459f55f78254c7b6fd05eb3");
    public byte[] CumulativeGenesis { get; } = Hex.Parse("44faea51d3c561179c8a6ff4bcc4994bc3917826a79c62522403ad5c802aeebb");
    public byte[] RecordSetGenesis { get; } = Hex.Parse("adc696df6ab9b50c9189a61889623c46d32ec8aacb8e9b72f070d7186180a3b7");
    public byte[] RequestFingerprint { get; } = Hex.HashBytes("request-fingerprint.vector");
    public byte[] DraftFingerprint { get; } = Hex.HashBytes("draft-fingerprint.vector");
    public byte[] RecordFingerprint { get; } = Hex.HashBytes("record-fingerprint.vector");
    public byte[] ReceiptFingerprint { get; } = Hex.HashBytes("receipt-fingerprint.vector");
    public byte[] SampleEvictionReceiptFingerprint { get; } = Hex.HashBytes("sample-eviction-receipt.vector");
    public byte[] NoPossibleCommitProofFingerprint { get; } = Hex.HashBytes("no-possible-commit-proof.vector");
    public byte[] AuthenticationBinding { get; } = Hex.HashBytes("authentication-binding.vector");
    public byte[] HeadKey { get; }
    public byte[] RequiredIntentKey { get; }
    public byte[] AppendOperationKey { get; }
    public byte[] RetirementOperationKey { get; }
    public byte[] RetirementEvidenceKey { get; }
    public byte[] RetirementReceiptKey { get; }
    public IReadOnlyCollection<string> ObservedLabels => observedLabels;

    public FixtureContext()
    {
        HeadKey = SHA256.HashData(HeadKeyPreimage(MachineId, SampleEventId));
        RequiredIntentKey = SHA256.HashData(RequiredIntentKeyPreimage(ProviderScope, 1, 1));
        AppendOperationKey = SHA256.HashData(AppendOperationKeyPreimage(HeadKey, D3OperationId, RequestFingerprint));
        RetirementOperationKey = SHA256.HashData(RetirementOperationKeyPreimage(HeadKey, PolicyRevision, RequiredIntentKey));
        RetirementEvidenceKey = SHA256.HashData(RetirementEvidenceKeyPreimage(HeadKey, RetirementOperationKey));
        RetirementReceiptKey = SHA256.HashData(RetirementReceiptKeyPreimage(RetirementOperationKey));
    }

    public static byte[] HeadKeyPreimage(string machineId, long sampleEventId) =>
        Encoding.UTF8.GetBytes($"annotation-head-v1\n{machineId}\n{sampleEventId.ToString(CultureInfo.InvariantCulture)}");

    public static byte[] ManifestKeyPreimage(byte[] headKey, long generation) =>
        Encoding.UTF8.GetBytes($"annotation-manifest-v1\n{Convert.ToHexString(headKey).ToLowerInvariant()}\n{generation.ToString(CultureInfo.InvariantCulture)}");

    public static byte[] AppendOperationKeyPreimage(byte[] headKey, string d3OperationId, byte[] requestFingerprint) =>
        Encoding.UTF8.GetBytes($"annotation-append-operation-v1\n{Convert.ToHexString(headKey).ToLowerInvariant()}\n{d3OperationId}\n{Convert.ToHexString(requestFingerprint).ToLowerInvariant()}");

    public static byte[] RetirementOperationKeyPreimage(byte[] headKey, string policyRevision, byte[] requiredIntentKey) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-operation-v1\n{Convert.ToHexString(headKey).ToLowerInvariant()}\n{policyRevision}\n{Convert.ToHexString(requiredIntentKey).ToLowerInvariant()}");

    public static byte[] RetirementEvidenceKeyPreimage(byte[] headKey, byte[] retirementOperationKey) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-evidence-v1\n{Convert.ToHexString(headKey).ToLowerInvariant()}\n{Convert.ToHexString(retirementOperationKey).ToLowerInvariant()}");

    public static byte[] RetirementReceiptKeyPreimage(byte[] retirementOperationKey) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-receipt-v1\n{Convert.ToHexString(retirementOperationKey).ToLowerInvariant()}");

    public static byte[] RequiredIntentKeyPreimage(byte[] providerScope, long epoch, long ordinal) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-required-v1\n{Convert.ToHexString(providerScope).ToLowerInvariant()}\n{epoch.ToString(CultureInfo.InvariantCulture)}\n{ordinal.ToString(CultureInfo.InvariantCulture)}");

    public static byte[] CheckpointTransitionKeyPreimage(byte[] providerScope, long epoch, long generation) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-checkpoint-v1\n{Convert.ToHexString(providerScope).ToLowerInvariant()}\n{epoch.ToString(CultureInfo.InvariantCulture)}\n{generation.ToString(CultureInfo.InvariantCulture)}");

    public static byte[] CheckpointMirrorKeyPreimage(byte[] providerScope, string providerInstanceId, long epoch) =>
        Encoding.UTF8.GetBytes($"annotation-retirement-checkpoint-mirror-v1\n{Convert.ToHexString(providerScope).ToLowerInvariant()}\n{providerInstanceId}\n{epoch.ToString(CultureInfo.InvariantCulture)}");

    public byte[] Label(string label)
    {
        observedLabels.Add(label);
        return Hex.HashBytes(label);
    }
}

internal sealed record RecordSchema(string Family, string Discriminator, IReadOnlyList<FieldSchema> Fields);
internal sealed record FieldSchema(string Name, ValueKind Kind, bool Optional = false);
internal readonly record struct FieldDef(string Name, ValueKind Kind, bool Optional = false)
{
    public static implicit operator FieldDef((string Name, ValueKind Kind) value) => new(value.Name, value.Kind, false);
    public static implicit operator FieldDef((string Name, ValueKind Kind, bool Optional) value) => new(value.Name, value.Kind, value.Optional);
}

internal static class Schemas
{
    public static readonly IReadOnlyDictionary<string, RecordSchema> All = Build();

    private static Dictionary<string, RecordSchema> Build()
    {
        Dictionary<string, RecordSchema> value = new(StringComparer.Ordinal);
        Add("boundary", "fdrs-annotation-boundary-v1", ("ContractVersion", ValueKind.Integer), ("ProviderScopeFingerprint", ValueKind.Hash32), ("ActivatedUtc", ValueKind.Utc), ("ActivationStateFingerprint", ValueKind.Hash32), ("SelfFingerprint", ValueKind.Hash32));
        Add("state", "fdrs-annotation-provider-state-v1", ("ContractVersion", ValueKind.Integer), ("ProviderScopeFingerprint", ValueKind.Hash32), ("CasGeneration", ValueKind.Integer), ("LastObservedLeaseUtc", ValueKind.Utc), ("SelfFingerprint", ValueKind.Hash32));
        Add("slot", "fdrs-annotation-provider-slot-v1", ("ContractVersion", ValueKind.Integer), ("Ordinal", ValueKind.Integer), ("State", ValueKind.Enum), ("FencingGeneration", ValueKind.Integer), ("ReservationId", ValueKind.Uuid, true), ("MachineId", ValueKind.Text, true), ("SampleEventId", ValueKind.Integer, true), ("RequestDraftFingerprint", ValueKind.Hash32, true), ("AcquiredUtc", ValueKind.Utc, true), ("ExpiresUtc", ValueKind.Utc, true), ("D3OperationId", ValueKind.Text, true), ("FirstAcquiredUtc", ValueKind.Utc, true), ("ReconciliationDeadlineUtc", ValueKind.Utc, true), ("ReconciliationProofCount", ValueKind.Integer), ("SelfFingerprint", ValueKind.Hash32));
        Add("fence", "fdrs-annotation-target-fence-v1", ("ContractVersion", ValueKind.Integer), ("HeadKey", ValueKind.Hash32), ("State", ValueKind.Enum), ("FencingGeneration", ValueKind.Integer), ("OperationKey", ValueKind.Hash32, true), ("RequestFingerprint", ValueKind.Hash32, true), ("RequiredIntentFingerprint", ValueKind.Hash32, true), ("ExpectedHeadFingerprint", ValueKind.Hash32), ("CommittedRetirementReceiptFingerprint", ValueKind.Hash32, true), ("AcquiredUtc", ValueKind.Utc, true), ("SelfFingerprint", ValueKind.Hash32));
        Add("head", "fdrs-annotation-head-v1", ("ContractVersion", ValueKind.Integer), ("HeadKey", ValueKind.Hash32), ("MachineId", ValueKind.Text), ("SampleEventId", ValueKind.Integer), ("Generation", ValueKind.Integer), ("Count", ValueKind.Integer), ("CurrentAnnotationId", ValueKind.Uuid), ("CurrentRecordId", ValueKind.Text), ("CurrentReceiptId", ValueKind.Text), ("CurrentReceiptFingerprint", ValueKind.Hash32), ("FinalChainFingerprint", ValueKind.Hash32), ("TargetState", ValueKind.Enum), ("RetirementEvidenceKey", ValueKind.Hash32, true), ("RetirementEvidenceFingerprint", ValueKind.Hash32, true), ("EvictedUtc", ValueKind.Utc, true), ("FinalTargetRecordFingerprint", ValueKind.Hash32, true), ("LastAppendHeadFingerprint", ValueKind.Hash32, true), ("SelfFingerprint", ValueKind.Hash32));
        Add("manifest", "fdrs-annotation-manifest-v1", ("ContractVersion", ValueKind.Integer), ("HeadKey", ValueKind.Hash32), ("Generation", ValueKind.Integer), ("AnnotationId", ValueKind.Uuid), ("PredecessorAnnotationId", ValueKind.Uuid, true), ("CommittedRecordId", ValueKind.Text), ("AppendReceiptId", ValueKind.Text), ("DraftFingerprint", ValueKind.Hash32), ("RecordFingerprint", ValueKind.Hash32), ("OccurredUtc", ValueKind.Utc), ("PreviousChainFingerprint", ValueKind.Hash32), ("ResultingChainFingerprint", ValueKind.Hash32));
        Add("append-receipt", "fdrs-annotation-append-receipt-v1", ("ContractVersion", ValueKind.Integer), ("D3OperationId", ValueKind.Text), ("HeadKey", ValueKind.Hash32), ("ExpectedPriorHeadFingerprint", ValueKind.Hash32), ("NewHeadFingerprint", ValueKind.Hash32), ("ManifestKey", ValueKind.Hash32), ("ManifestFingerprint", ValueKind.Hash32), ("RecordId", ValueKind.Text), ("RecordFingerprint", ValueKind.Hash32), ("AcceptanceEvidenceFingerprint", ValueKind.Hash32), ("CommittedUtc", ValueKind.Utc), ("SelfFingerprint", ValueKind.Hash32));
        Add("acceptance", "fdrs-annotation-acceptance-v1", ("ContractVersion", ValueKind.Integer), ("ProviderScopeFingerprint", ValueKind.Hash32), ("ReservationId", ValueKind.Uuid), ("FencingGeneration", ValueKind.Integer), ("D3OperationId", ValueKind.Text), ("D3DraftFingerprint", ValueKind.Hash32), ("HeadKey", ValueKind.Hash32), ("PriorHeadFingerprint", ValueKind.Hash32), ("NewHeadFingerprint", ValueKind.Hash32), ("ManifestKey", ValueKind.Hash32), ("ManifestFingerprint", ValueKind.Hash32), ("RecordId", ValueKind.Text), ("RecordFingerprint", ValueKind.Hash32), ("ReceiptId", ValueKind.Text), ("ReceiptFingerprint", ValueKind.Hash32), ("CommittedGeneration", ValueKind.Integer));
        Add("retirement-evidence", "fdrs-annotation-content-retirement-v1", ("ContractVersion", ValueKind.Integer), ("HeadKey", ValueKind.Hash32), ("MachineId", ValueKind.Text), ("SampleEventId", ValueKind.Integer), ("Generation", ValueKind.Integer), ("Count", ValueKind.Integer), ("PriorRetainedHeadFingerprint", ValueKind.Hash32), ("FinalChainFingerprint", ValueKind.Hash32), ("OrderedRecordSetRoot", ValueKind.Hash32), ("RetirementReason", ValueKind.Text), ("PolicyRevision", ValueKind.Text), ("RequiredIntentKey", ValueKind.Hash32), ("RequiredIntentFingerprint", ValueKind.Hash32), ("RetiredUtc", ValueKind.Utc), ("SelfFingerprint", ValueKind.Hash32));
        Add("retirement-receipt", "fdrs-annotation-content-retirement-receipt-v1", ("ContractVersion", ValueKind.Integer), ("RetirementOperationKey", ValueKind.Hash32), ("ExpectedRetainedHeadFingerprint", ValueKind.Hash32), ("PolicyRevision", ValueKind.Text), ("RetirementEvidenceKey", ValueKind.Hash32), ("RetirementEvidenceFingerprint", ValueKind.Hash32), ("EvictedHeadFingerprint", ValueKind.Hash32), ("SampleEvictionReceiptId", ValueKind.Text), ("SampleEvictionReceiptFingerprint", ValueKind.Hash32), ("RequiredIntentFingerprint", ValueKind.Hash32), ("CommittedUtc", ValueKind.Utc), ("SelfFingerprint", ValueKind.Hash32));
        Add("d4v-intent", "fdrs-retirement-intent-v1", ("ContractVersion", ValueKind.Integer), ("AuthorityId", ValueKind.Text), ("ProviderScopeFingerprint", ValueKind.Hash32), ("ProviderInstanceId", ValueKind.Text), ("ContinuityEpoch", ValueKind.Integer), ("RetirementOrdinal", ValueKind.Integer), ("RetirementOperationKey", ValueKind.Hash32), ("ExpectedRetainedHeadFingerprint", ValueKind.Hash32), ("PolicyRevision", ValueKind.Text), ("IssuedUtc", ValueKind.Utc), ("AuthenticationBinding", ValueKind.Hash32), ("SelfFingerprint", ValueKind.Hash32));
        Add("d4v-required", "fdrs-retirement-checkpoint-required-v1", TransitionFields("required"));
        Add("d4v-covered", "fdrs-retirement-checkpoint-covered-v1", TransitionFields("covered"));
        Add("d4v-proven-not-committed", "fdrs-retirement-checkpoint-proven-not-committed-v1", TransitionFields("proven-not-committed"));
        Add("d4v-mirror", "fdrs-retirement-checkpoint-mirror-v1", ("ContractVersion", ValueKind.Integer), ("AuthorityId", ValueKind.Text), ("ProviderScopeFingerprint", ValueKind.Hash32), ("ProviderInstanceId", ValueKind.Text), ("ContinuityEpoch", ValueKind.Integer), ("CheckpointGeneration", ValueKind.Integer), ("CheckpointFingerprint", ValueKind.Hash32), ("CumulativeRoot", ValueKind.Hash32), ("TransitionCount", ValueKind.Integer), ("LatestRetirementOrdinal", ValueKind.Integer, true), ("LatestStatus", ValueKind.Enum, true), ("LatestIntentFingerprint", ValueKind.Hash32, true), ("LatestEvidenceFingerprint", ValueKind.Hash32, true), ("LatestReceiptFingerprint", ValueKind.Hash32, true), ("SelfFingerprint", ValueKind.Hash32));
        Add("record-set-root", "fdrs-retirement-record-set-root-step-v1", ("PreviousRoot", ValueKind.Hash32), ("HeadKey", ValueKind.Hash32), ("Generation", ValueKind.Integer), ("RecordId", ValueKind.Text), ("RecordFingerprint", ValueKind.Hash32));
        return value;

        void Add(string family, string discriminator, params FieldDef[] fields) =>
            value.Add(family, new(family, discriminator, fields.Select(x => new FieldSchema(x.Name, x.Kind, x.Optional)).ToArray()));

        FieldDef[] TransitionFields(string status)
        {
            List<FieldDef> fields =
            [
                new("ContractVersion", ValueKind.Integer), new("Status", ValueKind.Enum), new("AuthorityId", ValueKind.Text),
                new("ProviderScopeFingerprint", ValueKind.Hash32), new("ProviderInstanceId", ValueKind.Text),
                new("ContinuityEpoch", ValueKind.Integer), new("RetirementOrdinal", ValueKind.Integer),
                new("RetirementOperationKey", ValueKind.Hash32), new("RequiredIntentFingerprint", ValueKind.Hash32),
            ];
            if (status == "covered")
            {
                fields.Add(new("RetirementEvidenceFingerprint", ValueKind.Hash32));
                fields.Add(new("RetirementReceiptFingerprint", ValueKind.Hash32));
            }
            else if (status == "proven-not-committed")
            {
                fields.Add(new("NoPossibleCommitProofFingerprint", ValueKind.Hash32));
            }

            fields.AddRange([
                new("PreviousCheckpointGeneration", ValueKind.Integer), new("CheckpointGeneration", ValueKind.Integer),
                new("PreviousCheckpointFingerprint", ValueKind.Hash32), new("PreviousCumulativeRoot", ValueKind.Hash32),
                new("PreviousTransitionCount", ValueKind.Integer), new("CumulativeRoot", ValueKind.Hash32),
                new("TransitionCount", ValueKind.Integer), new("AuthenticationBinding", ValueKind.Hash32),
                new("SelfFingerprint", ValueKind.Hash32),
            ]);
            return fields.ToArray();
        }
    }
}

internal sealed class UsageException(string message) : Exception(message);

internal sealed record Matrix(
    IReadOnlyList<string> Accepted,
    IReadOnlyList<string> Scenarios,
    IReadOnlyList<string> Rejected)
{
    public static Matrix Load(string path, string expectedSha)
    {
        byte[] bytes = File.ReadAllBytes(path);
        string actual = Hex.Hash(bytes);
        if (!actual.Equals(expectedSha, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Matrix SHA mismatch: {actual}");
        }

        string[] lines = File.ReadAllLines(path);
        List<string> accepted = lines.Where(x => x.StartsWith("accept.", StringComparison.Ordinal)).ToList();
        List<string> scenarios = lines.Where(x => x.StartsWith("scenario.", StringComparison.Ordinal)).ToList();
        List<string> rejected = lines.Where(x => x.StartsWith("reject.", StringComparison.Ordinal)).ToList();
        List<string> all = accepted.Concat(scenarios).Concat(rejected).ToList();
        if (accepted.Count != 78 || scenarios.Count != 8 || rejected.Count != 328 || all.Count != 414 || all.Distinct(StringComparer.Ordinal).Count() != 414)
        {
            throw new InvalidDataException("Matrix name counts or uniqueness do not match the reviewed authority.");
        }

        return new(accepted, scenarios, rejected);
    }
}

internal static class Hex
{
    public static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    public static byte[] HashBytes(string label) => SHA256.HashData(Encoding.ASCII.GetBytes(label));

    public static byte[] Parse(string value)
    {
        if (value.Length != 64 || value.Any(c => !char.IsAsciiHexDigit(c) || char.IsUpper(c)))
        {
            throw new InvalidDataException("Expected lowercase 64-character hexadecimal SHA-256 value.");
        }

        return Convert.FromHexString(value);
    }
}

internal enum ValueKind
{
    Text,
    Utc,
    Enum,
    Uuid,
    Integer,
    Boolean,
    Null,
    List,
    Hash32,
}

internal sealed record CbeValue(ValueKind Kind, byte[] Payload)
{
    public byte Tag => Kind switch
    {
        ValueKind.Text => 0x01,
        ValueKind.Utc => 0x02,
        ValueKind.Enum => 0x03,
        ValueKind.Uuid => 0x04,
        ValueKind.Integer => 0x05,
        ValueKind.Boolean => 0x06,
        ValueKind.Null => 0x07,
        ValueKind.List => 0x08,
        ValueKind.Hash32 => 0x09,
        _ => throw new UnreachableException(),
    };

    public static CbeValue Text(string value) => new(ValueKind.Text, StrictUtf8.Encode(value.Normalize(NormalizationForm.FormC)));
    public static CbeValue Id(string value) => Text(value);
    public static CbeValue Utc(DateTimeOffset value) => new(ValueKind.Utc, Encoding.ASCII.GetBytes(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture)));
    public static CbeValue Enum(string value) => new(ValueKind.Enum, Encoding.ASCII.GetBytes(value));
    public static CbeValue Uuid(string value) => new(ValueKind.Uuid, Encoding.ASCII.GetBytes(value));
    public static CbeValue Integer(long value) => new(ValueKind.Integer, Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
    public static CbeValue Boolean(bool value) => new(ValueKind.Boolean, [value ? (byte)1 : (byte)0]);
    public static CbeValue Null() => new(ValueKind.Null, []);
    public static CbeValue Hash(byte[] value) => new(ValueKind.Hash32, value.ToArray());
}

internal sealed record CbeField(string Name, CbeValue Value);

internal sealed record CbeRecord(string Discriminator, IReadOnlyList<CbeField> Fields)
{
    public byte[] Encode() => Cbe.EncodeRecord(Discriminator, Fields);

    public CbeRecord WithSelfFingerprint()
    {
        if (Fields.Any(x => x.Name == "SelfFingerprint"))
        {
            throw new InvalidOperationException("SelfFingerprint already exists.");
        }

        byte[] fingerprint = SHA256.HashData(Encode());
        return this with { Fields = Fields.Concat([new CbeField("SelfFingerprint", CbeValue.Hash(fingerprint))]).ToArray() };
    }
}

internal static class Cbe
{
    public const int MaximumRecordBytes = 16_384;

    public static byte[] EncodeRecord(string discriminator, IReadOnlyList<CbeField> fields)
    {
        using MemoryStream stream = new();
        byte[] domain = Encoding.ASCII.GetBytes(discriminator);
        stream.Write(domain);
        stream.WriteByte(0);
        WriteU32(stream, checked((uint)fields.Count));
        foreach (CbeField field in fields)
        {
            byte[] name = Encoding.ASCII.GetBytes(field.Name);
            WriteU32(stream, checked((uint)name.Length));
            stream.Write(name);
            stream.WriteByte(field.Value.Tag);
            WriteU32(stream, checked((uint)field.Value.Payload.Length));
            stream.Write(field.Value.Payload);
        }

        return stream.ToArray();
    }

    public static void WriteU32(Stream stream, uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }
}

internal static class StrictUtf8
{
    private static readonly UTF8Encoding EncodingInstance = new(false, true);

    public static byte[] Encode(string value) => EncodingInstance.GetBytes(value);
    public static string Decode(ReadOnlySpan<byte> value) => EncodingInstance.GetString(value);
}
