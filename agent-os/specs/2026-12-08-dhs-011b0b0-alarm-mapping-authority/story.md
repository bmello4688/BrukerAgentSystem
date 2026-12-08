# DHS-011B0B0 — Signed Alarm Mapping Authority

## State

**Blocked on Bruker alarm/domain owner artifact.** No production mapper may be implemented from display text, legacy report objects, or inferred classifier meaning.

## Outcome

Publish the controlled versioned mapping authority that identifies the exact non-display source key/type and maps each supported condition to an encoded alarm code plus `Low | Medium | High`.

## Required signed artifact

The owner-approved artifact must name:

1. Artifact identity/version, accountable owner, approval reference/date, authorized storage location, and change-control rule.
2. Exact authoritative non-display input type/key, owning product project/version, and the accepted completion-boundary acknowledgement that supplies it.
3. Encoded output code and strength for every supported key; strength is either fixed in the table or sourced from a separately named approved closed enum.
4. Unsupported, unknown, deprecated, malformed, contradictory, missing, and syntactically valid future-version dispositions.
5. Multi-reason order, duplicate collapse/rejection, culture-independent canonicalization, and atomic completion behavior.
6. Disclosure classification. Repository fixtures use synthetic controlled keys; protected substance/customer/classifier evidence remains only in its authorized company location.

## Normative disposition

| Input condition | Exact outcome | Guidance |
|---|---|---|
| Supported key/version | Approved encoded code and strength | Continue |
| Non-alarm completion | Available empty ordered list | Continue |
| Unknown encoded source key | `IntegrityBlocked / UnknownSourceCode / DoNotRetry` | `ContactSupport` |
| Malformed/contradictory known-v1 evidence | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` | `ContactSupport` |
| Syntactically valid future version | `IntegrityBlocked / UnsupportedSourceVersion / DoNotRetry` | `ContactSupport` |
| Missing required alarm evidence | `IntegrityBlocked / DiscontinuousSource / DoNotRetry` | `ContactSupport` |

Every failure is zero-advance and excludes protected details from operator/log/metric/exception surfaces.

## Exit gate

- Signed table and canonical vector manifest exist and Architecture/Domain/UX-Security accept their identifiers and storage/disclosure handling.
- 0B remains blocked until this gate is published.

**Size:** approval gate, not Feature Engineering implementation. **SME:** Bruker alarm/domain owner. **Hardware:** none.
