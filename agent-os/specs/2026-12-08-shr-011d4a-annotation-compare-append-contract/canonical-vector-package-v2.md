# SHR-011D4A canonical vector package v2 evidence

## State

**Independent Domain reproduction PASS; final immutable successor review pending.** Exact package bytes remain unchanged from `dd44fc1712bda09139c5f0df68ff5e5e15f3b17e`. The self-contained input-authority successor `66a91d7078c3289e30a74329ac92e0f82d601b5c` passed an independent Domain implementation that did not execute/import the generator or recover semantic input from the package. The signed result is [`canonical-vector-independent-domain-reproduction-v2.md`](canonical-vector-independent-domain-reproduction-v2.md). D4B/D4C/D4V repins and Development remain blocked until Product, UX/Security, and Architecture accept and publish the exact immutable successor.

## Authority and scope

- Published matrix authority base: `24d4b71250f2c1401d9af8557c34472d9cd88f6a`.
- Matrix-only manifest: [`canonical-vector-manifest-v2.txt`](canonical-vector-manifest-v2.txt), SHA-256 `0760512cd15f8629f3b01fa4de7445d3e9fdb0fc43d6582377f3ed2b28f71f0d`.
- Byte authority: [`canonical-vector-authority-v2.md`](canonical-vector-authority-v2.md), SHA-256 `e96be1f62fec6b6b9d830690a575da60dddb65b9130a4bff2974f3dd35312f38`.
- Self-contained fixture-input authority: [`canonical-vector-inputs-v2.json`](canonical-vector-inputs-v2.json), SHA-256 `7d1ee9ef2933c50f09cd05e1c5456802931e00e13a1a075c0b84a17e36617896`; `78` complete accepted inputs plus `17` selected exact rejection mutations, one per rejection family.
- Independent Domain reproduction record: [`canonical-vector-independent-domain-reproduction-v2.md`](canonical-vector-independent-domain-reproduction-v2.md), SHA-256 `847cebfee2597c7d492f9fafbc7cf71bd351e93e89a2f68b873806546b451396`.
- Package-free generator source: [`canonical-vector-generator-v2.cs`](canonical-vector-generator-v2.cs), SHA-256 `c9ac1abf15cc78435cf75631e1e13582f03446f0b93f0ed810f613eeb26ba06d`.
- Generator project: [`canonical-vector-generator-v2.csproj`](canonical-vector-generator-v2.csproj), SHA-256 `0c1e6ca28f0307dcab8882ddeca7c01133f2ae18c8947a3ce59845730a1fe0cf`.
- Generated package: [`canonical-vectors-v2/`](canonical-vectors-v2/), exactly `494` files / `579,989` bytes.
- Completed manifest: [`canonical-vector-manifest-v2.completed.txt`](canonical-vectors-v2/canonical-vector-manifest-v2.completed.txt), SHA-256 `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596`.
- Package descriptor: [`package.json`](canonical-vectors-v2/package.json), SHA-256 `a0211d2d9d8fb24b15e1b288e2ae9402078f7ef38f6c5e180ac86b1d12630d87`.
- Sorted inventory SHA-256: `6de6ce2cb1b748dab9f95a283e78cfceace12f720de756ab76869ec21c1136e0`, over UTF-8 rows `relative/path<TAB>length<TAB>lowercase-sha256<LF>` in ordinal path order.

The completed package accounts for `78` accepted fixtures and their `78` sidecars, `8` scenarios, `328` rejected fixtures, one completed manifest, and one package descriptor: `156 + 8 + 328 + 2 = 494` files. Matrix fixture-name uniqueness remains `78 + 8 + 328 = 414`.

## Exact generation and validation

Toolchain: SDK `10.0.301`, target framework `net10.0`, package-free project.

```powershell
dotnet build .\canonical-vector-generator-v2.csproj -c Release --nologo
dotnet run --project .\canonical-vector-generator-v2.csproj -c Release --no-build -- self-test
dotnet run --project .\canonical-vector-generator-v2.csproj -c Release --no-build -- export-inputs .\canonical-vector-inputs-v2.json
dotnet run --project .\canonical-vector-generator-v2.csproj -c Release --no-build -- generate .\canonical-vectors-v2
dotnet run --project .\canonical-vector-generator-v2.csproj -c Release --no-build -- verify .\canonical-vectors-v2
```

Results:

- Release build: PASS, `0` warnings / `0` errors.
- Generator self-test: PASS for matrix SHA `0760512c…`, `78` accepted, `8` scenarios, and `328` rejected fixtures.
- Create-once generation: PASS into a previously absent directory.
- Read-only verification: PASS across every path and byte; missing or extra files fail closed.
- Field-mutation sensitivity: PASS for every immutable field in every accepted named record.
- Every accepted key/record is checked by the package-free strict decoder and an independent semantic/conformance verifier, without production/provider assemblies.
- Every rejection is regenerated and re-proven at the completed-manifest category and zero-based offset. Structural negatives must fail strict decoding; key and cross-record semantic negatives that strict-decode must fail the independent conformance verifier. That verifier receives only the family, emitted bytes, and immutable authority—not the fixture name—and derives category/offset from the violated field invariant rather than a raw first-byte difference.
- The record-set-root final step remains fixed at `252` bytes; every named record remains at or below `16,384` bytes, while each family-specific oversized negative is exactly `16,385` bytes.

## Deterministic same-generator reproduction

A second invocation generated into a different previously absent directory and ran read-only verification there. Sorted inventories matched on all `494` relative paths, lengths, and SHA-256 values. The reproduced completed-manifest SHA-256 was the exact `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596`; the inventory SHA-256 was the exact `6de6ce2cb1b748dab9f95a283e78cfceace12f720de756ab76869ec21c1136e0`. This proves deterministic generator output only; it is not the authority rule-7 independent implementation/reviewer reproduction.

## Independent authority-only reproduction gate

The new input appendix removes every generator-private fixture input: it enumerates exact UUIDs/controlled IDs, all ASCII hash labels and fixed hashes, every canonical UTC value, complete ordered typed values for all `78` accepted fixtures, and exact mutations/category/offset expectations for `17` selected rejects covering every rejection family. The appendix explicitly prohibits using the generator or package as semantic input.

A Product-owned disposable PowerShell spike first validated appendix feasibility. Domain then independently repeated the authority-only reproduction against exact `66a91d7078c3289e30a74329ac92e0f82d601b5c` using CPython standard-library code written without generator/package semantic input. The reviewer reproduced all `78` accepted fixtures and `17` selected rejects byte-for-byte, including exact rejection category and zero-based offset. [`canonical-vector-independent-domain-reproduction-v2.md`](canonical-vector-independent-domain-reproduction-v2.md) binds the reviewer method, isolation conditions, exact hashes, counts, and results.

Negative stress also passed:

1. A second `generate` call against the existing candidate package failed with `Output path must be absent` and left file count and completed-manifest SHA byte-identical.
2. Adding one unexpected file to the isolated reproduction caused `verify` to fail with `Package contains a missing or extra file`.
3. Removing only that test file restored read-only verification.

## Fixture audit

- All `328` rejected names materialize non-canonical bytes and fail executed decoder/conformance proof; no rejected byte equals an accepted byte. The only repeated rejected byte sequence is the deliberate alias pair `reject.d4v-required.future-version` and `reject.d4v.future-version`, which names the same Required-family future-version defect at two matrix levels.
- Family-specific `16 KiB + 1` negatives are byte-distinct.
- ProvenNotCommitted mirror negatives independently mutate missing evidence, illegal receipt, proof-in-receipt, proof substitution, and intent substitution.
- Slot transfer fixtures encode proofs `2..6`, monotonically advanced fencing generations, immutable first-acquired/deadline authority, and bounded expiries; transfer `6`, proof `7`, after-deadline, and stale-fence negatives are distinct.
- The exact future-version representation is frozen in the byte authority: `ContractVersion=2` where that field exists, and record-set-root discriminator `-v2` where it intentionally does not.
- Accepted byte aliases are limited to deliberately equivalent boundaries: state ordinary/clock-equal/backward-clock-zero-mutation, reserved ordinary/explicit bound-fields-null, acceptance minimum/virgin-first, and acceptance generation-511/maximum-controlled generation. The backward-clock accepted fixture is unchanged state; only the rejected backward-clock mutation carries earlier UTC bytes.

## Acceptance boundary

This packet does not authorize production code, a deployment checkpoint authority, D4V credentials/transport, posture-B activation, vector repins, or Development. Package bytes, completed manifest, descriptor, and inventory are unchanged from `dd44fc1`; this successor changes only authority completeness, generator export support, evidence, and status. Any byte, offset, category, generator, package path, input-authority, or dependency change requires a new exact immutable review target.
