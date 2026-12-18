# D4A renewed storage/topology proof invalidation — 2026-12-18

## Verdict

**INVALIDATED.** The selected D4A/D4B topology cannot prove virgin provider state while authoritative FDRS annotation evidence remains only in machine partitions and provider-partition shadow/projection remains prohibited.

This result blocks renewed D4A proof publication, final D4B provider implementation/acceptance, deployment-authority issuance, D4V/D4C downstream work, and product activation. It does not invalidate the published D4T/D4U product-neutral transaction mechanism, the published D4B codec/vector implementation, or the permanent chain maximum `511`.

## Exact inputs

- Common.DataService D4U: `da0dfb077e8df6d7872c7e2b09307af781faafe6`.
- Common.Reports D4B capability/codec: `90439e8fa4ec07cbff9c2d5f9f5168094e9708a5`.
- Descriptor fingerprint: `a4ec96069d9f849a5d84d03f0f1a4473ff6c60598a45add05eb5791dde5891dd`.
- LiteDB registered capability fingerprint: `3ece31ee1ba0a5a6ddaef69e26760ae1e10cac990cb098659f0201d3d0230d6a`.
- MongoDB registered capability fingerprint: `2202b8bcdc2e084065362eebfc2db3c73a8757c8685575046da52d84e48cf6d5`.
- .NET SDK: `10.0.301`; target framework: `net9.0`.
- MongoDB: `9.0.9`, disposable localhost-only single-node replica set. The installed Windows service remained stopped and untouched.

## Question

Does the published provider-only sealed admission capability detect authoritative annotation evidence stored in a machine partition after either a legacy machine-only append or an upgraded provider+machine append?

The selected authority requires all of the following:

1. existing FDRS records and documents remain authoritative in machine partitions;
2. upgraded generic append declares provider+machine, advances both guards, and writes the existing machine bundle atomically;
3. activation declares only the provider partition and invokes the fixed four-seek capability;
4. provider-partition shadow/projection is prohibited.

## Runnable procedure

The throwaway spike used the published production implementations and performed the same sequence independently on LiteDB and MongoDB:

1. create the four descriptor collections and seal the exact published descriptor;
2. write matching `event-annotation-added` evidence only to `machine/a` through a legacy single-partition transaction;
3. invoke sealed admission with only `provider/a` declared;
4. execute an upgraded provider+machine transaction that advances both guards and writes another matching record only to `machine/a`;
5. invoke sealed admission again at the fresh provider guard;
6. as a discriminating control, write the same evidence into `provider/a` and invoke admission again.

Both spike projects built with `0` warnings and `0` errors. Source hashes for the exact throwaway run were:

- LiteDB program: `d964714833a3417f4111c6aabcaf8a95f4c4aabbd25e353e8c159d79d5c69a73`.
- MongoDB program: `b3acac5b722391bc2fa506b9fa835605a840158d0235605353894e704591e050`.
- LiteDB project: `48e35307b25d15b1762936aa5a57ce9b6b74a66f33fecbd3333565977ae28327`.
- MongoDB project: `86e37db5ab398986a7da8fc4f863b5a25af70a68365ea1ae15c807464dd58f96`.

## Results

| Provider | Legacy machine evidence | Upgraded machine evidence | Provider-shadow control | Verdict |
|---|---:|---:|---:|---|
| LiteDB | not observed | not observed | observed | INVALIDATED |
| MongoDB 9.0.9 | not observed | not observed | observed | INVALIDATED |

The upgraded transaction successfully committed both partition versions. Guard participation therefore does not make machine-partition documents visible to a provider-only admission query. The provider-shadow control proves the descriptor predicates and stored evidence are otherwise valid; routing, not predicate content, causes the false virgin observation.

## Safety consequence

Under the selected topology, a provider can contain authoritative annotation evidence in one or more machine partitions while activation receives `ExistingEvidence=false`. Advancing the provider guard on upgraded append serializes writers but cannot repair this visibility gap. A later writer-exclusion authority cannot make an earlier provider-only read observe machine data.

Publishing a renewed D4A proof on this topology would therefore permit a false virgin-state result. No resource-bound, memory, deadline, retry, or credential-cutover proof can cure that semantic contradiction.

## Required renewed decision

Return to Product, Domain, UX/Security, and Architecture selection. Any successor must change at least one currently frozen premise and receive exact-SHA review before proof execution resumes. Examples requiring renewed authority include a bounded provider-wide evidence index/projection with an atomic maintenance and migration contract, a bounded admission mechanism that can inspect declared machine partitions without becoming a disclosure oracle, or a revised activation precondition/topology. This record does not select among them.

Until a successor is accepted and published:

- renewed D4A proof is NO-GO;
- final D4B implementation beyond the published capability/codec is NO-GO;
- provider shadow/projection remains prohibited rather than inferred as an emergency workaround;
- no proof-only artifact or synthetic authority may authorize activation.
