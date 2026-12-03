# Roadmap: `sv run` (MVP)

**Parent roadmap**: [ROADMAP.md](../../ROADMAP.md) · Epic **E1**

Deliver the smallest useful proof that a developer can clone a repository, authenticate to Azure, and run the project with development credentials injected into a **child process only** - without manual export, `dotnet user-secrets set`, or copying values from local notes.

**Status legend**: planned · in-progress · done

## MVP success criterion

On a new development machine (Windows, WSL, Dev Container, or Codespace), after Solo Dev Vault is installed and Azure access is granted:

```text
git clone <repository>
cd <repository>
az login
sv run dotnet run
```

If that is substantially easier and safer than storing credentials in a note, the MVP succeeds.

## Expected workflow (conceptual)

```text
Repository configuration
        |
        v
   Solo Dev Vault CLI  --(Microsoft Entra identity)-->  Azure Key Vault
        |
        | required secret values (ephemeral)
        v
 Child process environment  -->  dotnet run
```

The application receives normal environment variables and does not depend on Key Vault at runtime.

## Initial use case

A repository may need `FREEAGENT_CLIENT_ID` and `FREEAGENT_CLIENT_SECRET` as environment variables. The committed manifest maps those names to Key Vault **secret names** (not values), for example `freeagent-sandbox-client-id` and `freeagent-sandbox-client-secret`.

Committed at the repository root as `solo-vault.json` (normative shape in [docs/reference/repository-manifest.md](../../docs/reference/repository-manifest.md) and [specs/001-repository-manifest/spec.md](../001-repository-manifest/spec.md)):

```json
{
  "vault": "mark-dev-secrets",
  "environment": {
    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
  }
}
```

The mapping is safe to commit because it contains no credential values.

## Threat posture (this epic)

Secret values must not appear in git, Solo Dev Vault configuration files, command-line arguments, shell history, normal application logs, Solo Dev Vault logs, exception messages, telemetry, temporary files, or diagnostic output.

`sv run` deliberately places required values into the **child process environment** only. That is controlled ephemeral exposure, not invisible storage. Slice **R4** must document this implication in its specify/plan work rather than treating environment variables as secure storage.

Authentication for local development should use the developer's Microsoft Entra identity (investigate DefaultAzureCredential, AzureCliCredential, or a deliberate combination). Do not introduce `SOLODEVVAULT_CLIENT_SECRET` so Solo Dev Vault can read other secrets. Authorisation follows Azure RBAC already granted to the signed-in user.

## Slices

| ID | Sub-feature | Intent | Scope boundary | Depends on | Status | Sub-spec |
|----|-------------|--------|----------------|------------|--------|----------|
| R1 | Repository manifest | Committed non-secret map from env var names to Key Vault secret names, plus which vault to use | In: parse and reject value-like content. Filename `solo-vault.json` and schema in the sub-spec. MVP: single vault per file. Deferred: multi-profile manifest layout ([R14](../cli-operations/roadmap.md)), resource tags | - | done | [spec](../001-repository-manifest/spec.md) |
| R2 | Read required secrets | Current Microsoft Entra identity reads only the named secrets under existing Azure RBAC | In: data plane read only. No Solo Dev Vault client secret; `AzureCliCredential` for reads (see ADR-0002). Deferred: list/set, access policies, vault create, managed identity for hosted apps | - | done | [spec](../002-read-required-secrets/spec.md) |
| R3 | Child process host | Run a command with injected env vars, leave parent shell unchanged, return child exit code | In: Windows and Linux (WSL, Dev Containers, Codespaces as Linux). Caller supplies secret values. Deferred: `sv env`, user-secrets | - | done | [spec](../003-child-process-host/spec.md) |
| R4 | `sv run` | Discover manifest, fetch required secrets, inject into child, exit with child code | In: happy path for the primary workflow. Diagnostics name vaults and secret names, never values. Document ephemeral env exposure. Deferred: every Epic E2 command | R1, R2, R3 | done | [spec](../004-sv-run/spec.md) |
| R5 | Install `sv` | `sv` available on a fresh Windows, WSL, Dev Container, or Codespace machine after install | In: distribution. Deferred: per-repo auto-install, Codespaces prebuilds | R4 | done | [spec](../005-install-sv/spec.md) |

R1, R2, and R3 have no roadmap dependency on each other. R2 follows R1 in the table for narrative order; sub-specs may proceed in parallel where practical.

## Explicit non-goals for this epic

Do not expand E1 to deliver: Blazor UI, `sv get`/`list`/`set`/`sync`/`env`, `sv doctor`, `sv init`, profiles, vault discovery, production app secret loading, non-Azure backends, or a persistent secrets database. Those belong in [../cli-operations/roadmap.md](../cli-operations/roadmap.md) or [outside the product roadmap](../../ROADMAP.md#outside-this-roadmap).