<!--
Sync Impact Report
- Version change: (unratified template) → 1.0.0
- Modified principles: N/A (initial ratification from template placeholders)
- Added sections: Core Principles (5), Additional Constraints, Development Workflow, Governance
- Removed sections: none
- Follow-up TODOs: none
-->
# Solo Dev Vault Constitution

## Core Principles

### I. Secrets Safety (NON-NEGOTIABLE)

Secret values MUST NOT appear in git, logs, serialised output, exception messages, telemetry, or
user-facing diagnostics unless an explicitly scoped command is designed to display a value (Epic E2
and later, with deliberate safeguards). Repository manifests MUST contain only non-secret metadata
(vault selection, secret **names**, environment variable names). **`sv run`** MUST inject secrets
only into the child process environment; the parent shell MUST remain unchanged. Child exit codes
MUST be preserved.

**Rationale:** The product exists so developers can run commands with credentials without copying
secrets into notes, shells, or the repository. Any leak path undermines trust and scope.

### II. Azure Key Vault and Entra Identity

v1 authentication MUST use the developer's Microsoft Entra identity (`az login` or equivalent).
The design MUST NOT depend on a repository-wide bootstrap client secret (no
`SOLODEVVAULT_CLIENT_SECRET` pattern). Secret material MUST be read from Azure Key Vault under
existing Azure RBAC. Multi-cloud or hosted Solo Dev Vault API backends are out of scope for v1 unless
scope is formally changed.

**Rationale:** Aligns with goals G1 and G2: frictionless local runs with platform-native identity
and vault storage.

### III. Tests Runnable Without Live Azure (NON-NEGOTIABLE)

The default test suite MUST pass without real Azure credentials or network access to Key Vault.
Unit tests MUST use substitutes (for example NSubstitute) at boundaries; optional integration
tests MAY require Azure but MUST NOT block CI or the standard contributor loop. Tests MUST use
xUnit v3 with Microsoft Testing Platform and built-in assertions only, per repository conventions.

**Rationale:** Goal G4 keeps contribution and agent workflows fast and safe; credential-dependent
default suites exclude most contributors.

### IV. Scope and Architecture Discipline

Features MUST respect [SCOPE.md](../../SCOPE.md) and the active epic in [ROADMAP.md](../../ROADMAP.md).
Work outside scope requires an explicit scope change, not incremental drift. Significant architecture
or public API changes MUST be recorded in `adr/` before or with the implementing change. Complexity
MUST be justified against the smallest change that meets the spec; YAGNI applies.

**Rationale:** Solo Dev Vault v1 is intentionally narrow (`sv run` and manifest-driven dev workflows).
Uncontrolled expansion dilutes delivery and security review.

### V. Engineering Quality Gates

All projects MUST target `net10.0` unless an ADR documents otherwise. Warnings MUST be treated as
errors. Public API members MUST have XML documentation. Documentation and comments MUST use UK
English; product-scope markdown MUST NOT use the Unicode em dash (U+2014). Before merge, changes
MUST pass `scripts/verify-no-em-dash.sh`, `dotnet format --verify-no-changes`, Release build, and
the full test suite unless a documented exception applies.

**Rationale:** Consistent quality bars keep agent and human contributors aligned and match CI
enforcement.

## Additional Constraints

- **Stack:** .NET 10 SDK band pinned in `global.json`; central package management via
  `Directory.Packages.props`. Do not add or remove NuGet packages without explicit approval recorded
  in contributor guidance.
- **Security:** Never commit API keys, client secrets, or tokens. Pull requests MUST be reviewed by
  a human before merge.
- **Product boundaries:** Not a password manager, production runtime loader for Azure-hosted apps,
  multi-cloud backend, or Blazor UI in v1 (see GOALS and SCOPE).
- **Spec Kit features:** Feature specifications under `specs/` MUST remain consistent with this
  constitution; contradictions are resolved by amending the constitution or revising the spec.

## Development Workflow

- **Feature work:** Use Spec Kit (`/speckit-specify` → plan → tasks → implement) for epic-sized
  product work. Implementation MUST follow [CONVENTIONS.md](../../CONVENTIONS.md) and
  [AGENTS.md](../../AGENTS.md).
- **Pull requests:** Follow [plan/PULL_REQUEST_POLICY.md](../../plan/PULL_REQUEST_POLICY.md) title,
  label, and checklist rules. Agent-authored PRs require human review.
- **Dependencies:** NuGet version changes MUST update central versions appropriately and re-run the
  full test suite after upgrades when dependency work is authorised.

## Governance

This constitution defines non-negotiable quality and product gates for Spec Kit planning and
implementation. It supersedes informal habit when they conflict. Amendments MUST be made via
`/speckit-constitution` (or a documented human process that updates
`.specify/memory/constitution.md` with the same review bar), with version and dates updated per
semantic versioning: MAJOR for incompatible principle changes, MINOR for new principles or
material expansions, PATCH for clarifications only. Pull request and spec reviews MUST check
compliance with applicable principles; unjustified complexity MUST be challenged. Day-to-day
development guidance lives in [AGENTS.md](../../AGENTS.md) and [CONVENTIONS.md](../../CONVENTIONS.md);
those files MUST NOT weaken constitution principles without a constitution amendment.

**Version**: 1.0.0 | **Ratified**: 2026-12-01 | **Last Amended**: 2026-12-01