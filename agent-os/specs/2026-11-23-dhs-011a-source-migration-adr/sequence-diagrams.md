# DHS-011A sequence diagrams

## Normal post-cutover producer and query

```mermaid
sequenceDiagram
    participant Product as DHS authoritative boundary
    participant Edge as DHS D3 profile/producer
    participant Control as IReportSourceControlStoreV1
    participant FDRS as IFdrsRepository
    participant Query as IFdrsReportSourceQuery
    participant Reports as Report orchestrator
    Product->>Edge: controlled fact + stable invocation context
    Edge->>Control: create/read deterministic operation
    Control-->>Edge: Pending or existing terminal evidence
    Edge->>FDRS: append/start/complete with same correlation
    FDRS-->>Edge: accepted record/event identity
    Edge->>Control: resolve accepted receipt
    Reports->>Query: authorized D1 request + page request
    Query->>Control: acquire D3 lease bound to history fingerprint
    Query->>FDRS: immutable bounded source-view reads
    FDRS-->>Query: canonical records
    Query-->>Reports: one legal D1 page/result
    Query->>Control: release lease
```

## Generation-1 forward-only cutover

```mermaid
sequenceDiagram
    participant Release as Release owner
    participant Reports as Report facade
    participant Product as DHS product
    participant Control as D3 control store
    participant FDRS as FDRS
    Release->>Reports: disable queries and drain leases
    Release->>Product: quiesce sample/session producers
    Release->>Control: prove complete quiescence and bindings
    Control->>FDRS: inspect complete bounded control evidence
    FDRS-->>Control: zero import and compatible source evidence
    Release->>Control: Initial / ForwardOnlyCutover transition
    Control-->>Release: accepted generation 1 + T0 + history fingerprint
    Release->>Product: enable writers
    Release->>Reports: enable post-T0 queries after reconciliation
    Note over Reports,Control: coverage before T0 -> Unavailable / HistoryUnavailable / DoNotRetry
```

## Restart and ambiguous operation recovery

```mermaid
sequenceDiagram
    participant Product as DHS product
    participant Edge as DHS producer
    participant Control as D3 control store
    participant FDRS as FDRS
    Product->>Edge: controlled fact
    Edge->>Control: create deterministic Pending operation
    Edge->>FDRS: commit with same correlation/fingerprint
    FDRS--xEdge: response lost / process stops
    Product->>Edge: process restart with readiness disabled
    Edge->>Control: read Pending operation and complete history
    Edge->>FDRS: resolve exact acceptance using CancellationToken.None
    alt commit proven accepted
        FDRS-->>Edge: original record/event identity
        Edge->>Control: resolve original operation Accepted
    else absence proven
        Edge->>Control: resolve ProvenNotAccepted; retry same identity if profile permits
    else neither can be proven
        Edge-->>Product: SourceUnavailable; writers/queries remain disabled
    end
```

## Safe rollback

```mermaid
sequenceDiagram
    participant Release as Release owner
    participant Reports as Report facade
    participant Control as D3 control store
    participant Product as DHS application
    alt before generation 1 and zero writes
        Release->>Product: revert reviewed composition package
    else after T0
        Release->>Reports: disable queries and drain leases
        Release->>Control: prove compatible target + quiescence + zero current-generation writes
        alt proof passes
            Release->>Control: append compatible Rollback generation
            Release->>Product: deploy compatible accepted package
        else proof fails
            Release->>Product: retain producers; keep queries disabled
        end
        Note over Reports,Control: no legacy read, deletion, T0 rewrite, or profile substitution
    end
```

## Fail-closed query path

```mermaid
sequenceDiagram
    participant Reports as Report facade
    participant Query as IFdrsReportSourceQuery
    participant Control as D3 lease/history
    participant FDRS as FDRS
    Reports->>Query: authorized bounded D1 request
    Query->>Control: validate active generation/history and acquire lease
    Query->>FDRS: snapshot-consistent candidates
    FDRS-->>Query: identity/gap/machine/version defect
    Query->>Control: release lease
    Query-->>Reports: exact legal D1 failure; null page
    Reports-->>Reports: audit stable category only
```
