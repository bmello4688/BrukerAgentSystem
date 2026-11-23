# DHS-011A sequence diagrams

## Normal post-cutover write and query

```mermaid
sequenceDiagram
    participant Product as DHS authoritative boundary
    participant Producer as Dhs.FdrsIntegration producer
    participant FDRS as IFdrsRepository
    participant Query as IFdrsReportSourceQuery
    participant Reports as Report orchestrator
    Product->>Producer: controlled fact + immutable invocation context
    Producer->>FDRS: append/start/complete with correlation
    FDRS-->>Producer: accepted receipt/record
    Reports->>Query: authorized request + page contract
    Query->>FDRS: snapshot-consistent bounded reads
    FDRS-->>Query: canonical records
    Query-->>Reports: typed page or zero-value failure
```

## Forward-only cutover

```mermaid
sequenceDiagram
    participant Release as Release owner
    participant Reports as Report facade
    participant Product as DHS product
    participant Producer as Dhs.FdrsIntegration
    participant FDRS as FDRS
    Release->>Reports: disable and quiesce reads
    Release->>Product: require no active sample
    Release->>Producer: validate machine/zone/version/session/alarm mapper
    Producer->>FDRS: initialize and reconcile receipts
    Producer->>FDRS: append configuration activation at T0
    FDRS-->>Producer: accepted
    Release->>Producer: enable writers
    Release->>Reports: enable ranges beginning at/after T0
    Note over Reports,FDRS: pre-T0 request -> HistoryUnavailable
```

## Restart and ambiguous commit resolution

```mermaid
sequenceDiagram
    participant Product as DHS product
    participant Producer as Dhs.FdrsIntegration
    participant FDRS as FDRS + receipts
    Product->>Producer: controlled fact
    Producer->>FDRS: commit with deterministic correlation
    FDRS--xProducer: response lost / process stops
    Product->>Producer: restart
    Producer->>FDRS: initialize + resolve receipt without caller cancellation
    alt receipt committed
        FDRS-->>Producer: original record
    else active sample interrupted
        Producer->>FDRS: recover same SampleEventId as Failure
    else unresolved/collision
        FDRS-->>Producer: fail closed
    end
```

## Safe rollback

```mermaid
sequenceDiagram
    participant Release as Release owner
    participant Reports as Report facade
    participant Producer as FDRS producer
    participant Product as DHS application
    alt before T0
        Release->>Product: revert composition change
    else after T0
        Release->>Reports: disable queries
        Release->>Product: deploy compatible rollback
        Note over Product,Producer: producer must remain active
        Note over Reports: legacy reads stay prohibited
    end
```

## Failure path

```mermaid
sequenceDiagram
    participant Reports as Report facade
    participant Query as IFdrsReportSourceQuery
    participant FDRS as FDRS
    Reports->>Query: authorized bounded request
    Query->>FDRS: snapshot query
    FDRS-->>Query: corrupt identity / gap / machine mismatch
    Query-->>Reports: typed failure; no page/value
    Reports-->>Reports: audit safe category; remove protected source state
```
