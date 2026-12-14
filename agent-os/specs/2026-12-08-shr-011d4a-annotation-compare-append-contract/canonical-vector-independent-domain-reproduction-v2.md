# SHR-011D4A canonical vector v2 independent Domain reproduction

## Verdict

**PASS / Domain STRUCTURAL GO / Development NO-GO.**

- Reviewed authority SHA: `66a91d7078c3289e30a74329ac92e0f82d601b5c`
- Direct parent: `dd44fc1712bda09139c5f0df68ff5e5e15f3b17e`
- Reviewer: Domain Analyst
- Review timestamp: `2026-12-11 17:51 EST` (`America/New_York`, UTC-05:00)
- Input appendix SHA-256: `7d1ee9ef2933c50f09cd05e1c5456802931e00e13a1a075c0b84a17e36617896`
- Markdown authority SHA-256: `e96be1f62fec6b6b9d830690a575da60dddb65b9130a4bff2974f3dd35312f38`
- Matrix SHA-256: `0760512cd15f8629f3b01fa4de7445d3e9fdb0fc43d6582377f3ed2b28f71f0d`

The prior authority-rule-7 blocker is closed. The independent implementation consumed only:

1. [`canonical-vector-authority-v2.md`](canonical-vector-authority-v2.md);
2. [`canonical-vector-manifest-v2.txt`](canonical-vector-manifest-v2.txt); and
3. [`canonical-vector-inputs-v2.json`](canonical-vector-inputs-v2.json).

It did **not** execute, compile, import, reflect over, or copy code/constants from [`canonical-vector-generator-v2.cs`](canonical-vector-generator-v2.cs). It derived expected bytes, lengths, SHA-256 values, rejection categories, and offsets before reading [`canonical-vectors-v2/`](canonical-vectors-v2/) as the comparison target.

## Independent implementation

Toolchain: Microsoft Windows NT `10.0.22631.0`, CPython `3.11.3` standard library (`json`, `struct`, `hashlib`, `pathlib`), Git `2.33.0.windows.2`.

The reviewer independently implemented:

- named-record CBE framing;
- tags `01..09`;
- big-endian field counts and lengths;
- exact ASCII/UTF-8, null, and `hash32` encodings;
- ordered fields and self-fingerprint preimages;
- activation aggregate, key preimages, and record-set genesis; and
- all `17` selected rejection mutations and invariant anchors.

## Package comparison

- Package: **494 files / 579,989 bytes**
- Completed-manifest SHA-256: `69ea849188502099679d2d0a64e2a3864807fecc77fb23d6c4feb1c83561c596`
- Completed-manifest rows: **78 accepted + 8 scenarios + 328 rejected = 414**
- Independently encoded accepted fixtures: **78/78 exact**
- Independently encoded selected rejects: **17/17 exact**
- Accepted self-fingerprints: **all exact**
- Package byte comparisons: **95/95 exact**
- Manifest length/SHA comparisons: **95/95 exact**
- Selected rejection category/offset comparisons: **17/17 exact**

All `78` accepted fixture identities are fixed by the completed manifest and input appendix and were independently reproduced byte-for-byte. The selected rejection results were:

| Family | Fixture | Category | Offset |
|---|---|---|---:|
| acceptance | `reject.acceptance.generation-512` | `generation-range` | 788 |
| append-receipt | `reject.append-receipt.wrong-head` | `wrong-head` | 248 |
| boundary | `reject.boundary.partial-namespace` | `partial-namespace` | 90 |
| d4v-covered | `reject.d4v-covered.wrong-discriminator` | `wrong-discriminator` | 0 |
| d4v-intent | `reject.d4v-intent.wrong-discriminator` | `wrong-discriminator` | 0 |
| d4v-mirror | `reject.d4v-mirror.proven-not-committed.missing-latest-evidence` | `mirror-tuple` | 460 |
| d4v-proven-not-committed | `reject.d4v-proven-not-committed.wrong-discriminator` | `wrong-discriminator` | 0 |
| d4v-required | `reject.d4v-required.wrong-genesis` | `checkpoint-genesis` | 521 |
| fence | `reject.fence.retiring-missing-required-intent` | `fence-tuple` | 123 |
| head | `reject.head.generation-512` | `generation-range` | 176 |
| key | `reject.key.append-operation.wrong-domain` | `key-preimage` | 0 |
| manifest | `reject.manifest.wrong-zero-chain` | `wrong-zero-chain` | 477 |
| record-set-root | `reject.record-set-root.wrong-genesis` | `wrong-genesis` | 65 |
| retirement-evidence | `reject.retirement-evidence.wrong-record-set-root` | `wrong-record-set-root` | 370 |
| retirement-receipt | `reject.retirement-receipt.wrong-evidence` | `wrong-evidence` | 349 |
| slot | `reject.slot.transfer-6` | `slot-tuple` | 93 |
| state | `reject.state.clock-backward-mutation` | `clock-backward-mutation` | 181 |

## Boundary

This record closes the independent-reproduction requirement only. It does not authorize vector publication, downstream repins, provider or product implementation, posture-B activation, or Development. Final Product, UX/Security, and Architecture acceptance of the immutable successor remains required.

