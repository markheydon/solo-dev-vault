---
title: "ADR-0001: In-process repository manifest parser"
status: "Accepted"
date: "2026-12-01"
authors: "Solo Dev Vault maintainers"
tags: ["architecture", "manifest", "r1"]
---

# ADR-0001: In-process repository manifest parser

**Status:** Accepted

## Context

Slice R1 needs a committed `solo-vault.json` at the repository root that maps environment variable names to Key Vault secret names without holding secret values. Callers must learn whether a manifest is absent, accepted, or rejected using fixed diagnostics that never echo rejected text. The check must not contact Azure. This is the first public API surface of the `SoloDevVault` class library.

## Decision

- Implement manifest reading and validation in the existing `SoloDevVault` project under the public namespace `SoloDevVault.Manifest`.
- Expose an immutable accepted model (`RepositoryManifest`, `EnvironmentMapping`) and a non-throwing outcome type (`ManifestOutcome` with `Absent`, `Accepted`, or `Rejected`).
- Provide `RepositoryManifestReader` with `Parse(ReadOnlySpan<byte>)` and `ReadAsync(string repositoryRoot, CancellationToken)`.
- Parse JSON with `System.Text.Json.Utf8JsonReader` only. Do not add NuGet packages or Azure SDK references for this slice.
- Treat a missing root file as `Absent`. Treat supplied empty, unreadable, oversized, or invalid content as `Rejected` with a `ManifestDiagnostic`.
- Record normative field rules in the feature specification and contracts; published reference docs mirror that contract.

## Consequences

### Positive

- **POS-001**: Tests and future CLI hosts can validate manifests without credentials or network access.
- **POS-002**: A single assembly keeps the R1 scope minimal and aligns with constitution proportionality.
- **POS-003**: Result-based validation avoids leaking framework exception messages into diagnostics.

### Negative

- **NEG-001**: A later CLI or Core split may move types; migration cost is deferred until a real host boundary exists.
- **NEG-002**: Custom JSON walking is more code than `JsonDocument` deserialize, but it is required for duplicate keys and safe diagnostics.

## Alternatives Considered

### `JsonDocument` with duplicate-property enforcement

- **ALT-001**: **Description**: Parse with `JsonDocument.Parse` and reject on duplicate keys via `AllowDuplicateProperties = false`.
- **ALT-002**: **Rejection Reason**: Framework duplicate-key exceptions embed property names, which violates the diagnostic leakage rules.

### Separate `SoloDevVault.Core` assembly

- **ALT-003**: **Description**: Split parser into a core library for future CLI references.
- **ALT-004**: **Rejection Reason**: R1 has no second host; one project is sufficient until slice R4 defines a host boundary.

## Implementation Notes

- **IMP-001**: Public types live under `src/SoloDevVault/Manifest/`; tests under `tests/SoloDevVault.Tests/Manifest/`.
- **IMP-002**: Remove scaffold `Placeholder` types when manifest tests pass.
- **IMP-003**: Success is measured by manifest test filter and full Release merge gates.

## References

- **REF-001**: [specs/001-repository-manifest/spec.md](../specs/001-repository-manifest/spec.md)
- **REF-002**: [specs/001-repository-manifest/contracts/](../specs/001-repository-manifest/contracts/)