# SHR-011D4R — Annotation Content Retirement Contract

## State

**Contract-first planning candidate; not development-ready.** The project owner selected retention posture B as the current product direction on 2026-12-08. A named Product/Data Governance/Security authority must still ratify that direction in a controlled artifact, and Domain, UX/Security, and Architecture must accept the exact retirement contract before implementation. No raw-content deletion, canonical-vector generation, provider change, merge, or push is authorized by the provisional selection.

Base Common.Reports remains `a000f3e7e044826ab42b64b170fe7b4c4059eea7`; exact Common.DataService dependency remains `e67bd8e0fb3e042c020c4ec865dfa0f8bdb290e5` until Architecture reviews a later published pin.

## Outcome

Retire normalized raw `event-annotation-added` text atomically when its retained sample leaves operational retention, while preserving enough canonical evidence to prove the accepted annotation chain, authorized retirement, D3 terminal state, and absence of tampering without retaining reconstructable annotation content.

## Why this is a predecessor

Published FDRS v1 defines annotation records as immutable and keeps superseded content available to authorized audit projections. Posture B changes that shared contract. It cannot be hidden inside D4 compare-and-append provider code or implemented as an unreviewed delete. SHR-011D4R publishes the retirement semantics first; SHR-011D4A then freezes compare-and-append bytes/vectors against that publication, and SHR-011D4B implements both.

## Candidate canonical model for triad review

1. Raw annotation records remain immutable and available only while the target sample is retained. Corrections remain append-only; no in-place redaction, blank-string replacement, encryption fallback, or content mutation is legal.
2. Add provider-neutral `AnnotationContentRetirementV1` evidence in Common.Reports. Its deterministic key is derived from the target head key. Its ordered typed fields are contract version, head key, target MachineId, positive SampleEventId, generation/count, retained-head fingerprint, final chain fingerprint, ordered raw-record-set root, controlled retirement reason, controlled retention-policy revision, retired UTC, and self-fingerprint. The self-fingerprint is last and excluded from its own preimage. It contains no annotation text, ciphertext, content prefix, display value, user/session identity, path, or provider detail.
3. The ordered raw-record-set root is SHA-256 over a domain-separated CBE-v1 aggregate of the head key and, in ascending generation order, each generation, committed record ID, and committed record fingerprint already bound by the accepted manifest. It proves which immutable raw records were retired without making their content recoverable from retirement evidence.
4. Extend the D4 head's legal `Evicted` shape with exact retirement-evidence key/fingerprint binding. The retirement evidence binds the prior retained-head fingerprint and never binds the later Evicted-head fingerprint, avoiding a cycle. The Evicted head binds the retirement evidence and existing last-append retained-head fingerprint. A Retained head forbids retirement fields.
5. One serializable target-eviction transaction must: re-attest the complete bounded D4 chain and every raw annotation record; compute/insert retirement evidence; delete every raw `event-annotation-added` record for the target; replace the D4 head from Retained to Evicted with the retirement binding; and perform the authoritative logical sample-eviction mutation. Failure, cancellation, conflict, over-bound evidence, or ambiguous commit writes none or resolves through an exact durable retirement receipt. No interval may expose an Evicted target with recoverable raw annotation content or a Retained target with retired content.
6. Append receipts, D4 manifests, head/control evidence, content/draft/record fingerprints, D3 operations/attempts, and the retirement evidence remain immutable. They must contain no reconstructable raw annotation text. Generic sample-record cleanup may later remove non-D4 operational rows but cannot remove these proof rows.
7. While the target is retained, authorized projections may return the current or historical annotation content according to the published authorization contract. After legal retirement, D1 omits the evicted target and an authorized audit projection returns a typed `ContentRetired` disposition with no content. Missing raw content for a Retained target is corruption; present raw content for a legally retired target is a retention violation; missing/invalid retirement evidence is integrity failure.
8. D3 Accepted and stale-terminal operations remain terminal and quiescence-compatible because they attest append-time fingerprints, not later raw-content presence. Retirement neither reopens nor replaces a D3 operation and never fabricates a new acceptance result.

## Open authority and feasibility gates

1. **Fingerprint privacy:** existing manifests and acceptance evidence retain content/draft/record fingerprints. A short human annotation may be guessable through offline candidate hashing even when plaintext is deleted. Product/Data Governance/Security must explicitly decide whether those unkeyed fingerprints are acceptable after retirement. If not, D4R must revise the long-term evidence model; it cannot claim effective retirement merely by deleting the record document.
2. **Provider transaction bound:** one target may contain `1,024` annotation records. Architecture must prove that one serializable retirement transaction can validate and delete the maximum chain while inserting retirement evidence/receipt and replacing the head/event across LiteDB and live MongoDB within explicit operation, document-byte, decoded-byte, working-memory, and timeout bounds. If not, the mechanism or generation bound must change before contract acceptance; staged deletion that exposes a partial state is prohibited.
3. **Backup anti-resurrection:** the named authorities must select an enforceable checkpoint/restore rule as described below. A runbook statement without observable restore eligibility evidence is insufficient.
4. **Audit requirement:** the authority must confirm whether post-retirement audit needs only proof of authorized retirement or any recoverable content. Any requirement to reproduce content conflicts with posture B and returns to Product Owner decision.

## Backup and restore gate

Old backups may contain raw annotation text and can resurrect it after live-store retirement. Before Development-ready status, the named backup/restore and Product/Data Governance/Security authorities must publish one controlled rule that prevents resurrection. The accepted rule must cover backup retention/destruction, the latest authoritative retirement checkpoint or equivalent rollback guard, restore-source eligibility, re-attestation before readiness, and treatment of an otherwise consistent pre-retirement backup. Planning must not infer that ordinary complete restore is sufficient.

A restore that cannot prove it includes every retirement required by the authoritative checkpoint remains unavailable and support-required. It must not expose content, silently rerun retirement, or declare the missing retirement evidence to be an ordinary transient condition.

## Closed outcome direction

| Evidence | Outcome | Mutation |
|---|---|---|
| Retained target and complete legal chain at eviction | Content retirement succeeds; target becomes Evicted | One atomic retirement evidence/raw-record deletion/head/event transition |
| Exact committed retirement replay | Original retirement receipt/evidence | Zero additional mutation |
| Retained target with missing/changed raw annotation record | Integrity blocked | Zero mutation |
| Evicted target with valid retirement evidence and no raw content | Healthy retired state | Zero mutation |
| Evicted target with any recoverable raw annotation record | Retention violation; readiness blocked | Zero repair mutation |
| Missing/torn/contradictory retirement evidence | Integrity blocked | Zero mutation |
| Valid future retirement version | Unsupported | Zero mutation |
| Restore cannot prove latest required retirement checkpoint | Support-required unavailable | Zero mutation and no content projection |

Exact enum values, reason codes, receipt shape, retry dispositions, and canonical bytes remain triad work; no implementation may invent them.

## Validation

- `0/1/2`, `1,023/1,024`, first-append, and multi-correction retirement vectors with exact ordered roots.
- Retained-to-Evicted atomicity under append, cleanup, cancellation, conflict, process loss, and ambiguous acknowledgement.
- LiteDB/live-Mongo parity for raw-record deletion plus immutable proof retention.
- Retained missing-content, retired content-present, missing marker, wrong policy revision, wrong root, wrong target, future version, and one-bit tamper failures with zero repair mutation.
- D1 omission, authorized-audit `ContentRetired`, D3 Accepted/stale replay, transition/quiescence, and disclosure redaction after retirement.
- Backup created before/after retirement, prohibited stale restore, allowed latest restore, torn restore, checkpoint mismatch, and re-attestation before readiness.
- Proof that manifests, receipts, fingerprints, and retirement evidence do not contain recoverable raw annotation content.
- Offline-guessing analysis for short/common annotations and every retained content/draft/record fingerprint; Security explicitly accepts or changes the commitment model.
- Maximum `1,024`-record transaction feasibility and N/N+1 failure before mutation for both providers.

## Non-goals

- General FDRS erasure API, operator-initiated deletion, legal-hold policy, cryptographic key destruction, historical pre-D4 migration, UI behavior, Common.DataService API changes, or automatic repair.

**Priority:** P0. **Size:** 8 points for contract, canonical vectors, audit/restore semantics, and conformance design; split again if the accepted backup rule requires a new durable checkpoint service or cryptographic erasure. **Hardware:** none.
