---
title: Product model
parent: Explanation
nav_order: 1
---

# Product model

Solo Dev Vault is an open-source **developer secrets workflow** built around **Azure Key Vault** and **Microsoft Entra ID**. It is not a password manager and does not store secret values in its own database. Values stay in Key Vault; repositories may commit only **non-secret** configuration that maps environment variable names to Key Vault secret names and names the vault to use.

Behaviour below is what v1 aims to deliver. Command-line reference pages describe the normative contracts.

## Problem

Developers need client IDs, client secrets, API keys, and tokens while working across repositories, machines, WSL, Dev Containers, and Codespaces. Getting credentials into the environment should be nearly frictionless without storing them in source control, notes, local text files, or repeated copy and paste.

## Core principles

- Secret **values** live in Azure Key Vault only.
- Authentication uses Microsoft Entra ID where possible; do not require a bootstrap secret to read other secrets.
- Prefer Azure **RBAC** over legacy Key Vault access policies for new vaults.
- Repository configuration may list required secrets but must never contain values.
- Applications under `sv run` receive ordinary environment variables and need no Key Vault dependency at runtime.
- Limit exposure to the shortest practical lifetime.
- Keep v1 small; a future Blazor UI may share core services but is not v1.

## Repository manifest

A repo might need `FREEAGENT_CLIENT_ID` and `FREEAGENT_CLIENT_SECRET` as environment variables. The committed file `solo-vault.json` at the repository root maps those environment variable names to Key Vault **secret names**, not values:

```json
{
  "vault": "mark-dev-secrets",
  "environment": {
    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
  }
}
```

The mapping is safe to commit. See [Repository manifest](../reference/repository-manifest.md). The `SoloDevVault.Manifest` library validates a manifest without Azure credentials. `SoloDevVault.Secrets` reads named secrets from Key Vault with `az login` ([Required secret reader](../reference/required-secrets.md)). `SoloDevVault.ChildProcess` runs one program with environment assignments visible to the child only ([Child process host](../reference/child-process-host.md)). `sv run` composes those pieces ([sv run](../reference/sv-run.md)).

## Primary workflow: `sv run`

The v1 workflow runs a child command with secrets injected into **that process only**, for example:

```text
git clone <repository>
cd <repository>
az login
sv run dotnet run
```

Conceptually:

```text
Repository configuration
        |
        v
   Solo Dev Vault CLI  --(Microsoft Entra identity)-->  Azure Key Vault
        |
        | required secret values (ephemeral)
        v
 Child process environment  -->  your command
```

The CLI discovers configuration in the current directory, authenticates with the developer's Azure CLI sign-in, fetches only required secrets, attaches them to the child environment for that program's lifetime, does **not** persistently modify the parent shell, and exits with the child's exit code. That child environment is deliberate short-lived exposure, not secure or invisible storage; see [sv run](../reference/sv-run.md#exposure-fr-013).

## Secondary workflows (after v1)

These are product directions, not shipped commands:

| Command / feature | Purpose | Caution |
| --- | --- | --- |
| `sv doctor` | Readiness check (auth, manifest, vault, secret existence); no values displayed | Especially useful on a new laptop, Dev Container, or Codespace |
| `sv set` | Create or update a secret | Value must not go in argv or shell history |
| `sv list` | Names and metadata only | No values by default |
| `sv init` | Interactive creation of a safe committed manifest | Must not prompt for or write secret values |
| Profiles (`--profile`) | Select context (e.g. `sv run --profile sandbox dotnet run`) | Profile names do not grant access; Azure RBAC is the boundary |
| Vault discovery | List Key Vaults visible to the identity (e.g. via tags, names TBD) | Control plane only; no secret values |
| `sv get` | Show one secret when a human genuinely needs the value | Lower priority; must not become normal workflow |
| `sv sync` | Populate .NET user-secrets | Persistent copy; secondary to `sv run` |
| `sv env` | Export into the current shell | Credentials remain in the shell |

## Azure architecture

- Start with Key Vault as the only backend.
- Separate vaults per environment (for example development versus production) are normal; one giant vault is not assumed. Future **profiles** are the intended way to select which vault or context to use; profile names such as `sandbox` or `development` are ordinary labels, not a privileged `production` keyword.
- Developers should **not** automatically receive production access because they can run Solo Dev Vault or choose a profile name.
- Control plane operations (discovery, management) and data plane reads (secret values) must be treated separately in permissions and threat modelling.

Production applications in Azure should use platform mechanisms and managed identities, not `sv run`. Solo Dev Vault targets **local and development** secret friction.

## Security and threat model

Secret values must not appear in:

- Git repositories or Solo Dev Vault configuration files
- Command-line arguments or shell history
- Normal application logs, Solo Dev Vault logs, exception messages, or telemetry
- Temporary files or casual diagnostic output

`sv run` deliberately places values in the **child process environment**. That is controlled ephemeral exposure, not secure storage. The implementation must document this honestly rather than treating environment variables as invisible.

Authentication should not introduce `SOLODEVVAULT_CLIENT_SECRET` merely so Solo Dev Vault can read other secrets. Authorisation follows Azure RBAC already granted to the signed-in user.

Report vulnerabilities per [SECURITY.md](https://github.com/markheydon/solo-dev-vault/blob/main/SECURITY.md).

## Explicit non-goals (v1)

- General password manager, browser extensions, encrypted local database, master-password infrastructure, custom cryptography
- Cloud-hosted Solo Dev Vault API or multi-user SaaS
- Blazor UI in v1
- Secret sharing or automatic rotation
- HashiCorp Vault, AWS Secrets Manager, or GCP Secret Manager backends
- Elaborate Azure provisioning

## Success criterion

On a new dev machine, after install and Azure access:

```text
git clone ...
cd <repo>
az login
sv run dotnet run
```

If that is substantially easier and safer than keeping credentials in a note, v1 succeeds.

## Where to read next

- [Getting started](../tutorial/getting-started.md) - install and first run
- [Repository manifest](../reference/repository-manifest.md) and [sv run](../reference/sv-run.md) - contracts
- [Technology stack](tech-stack.md) - Azure and .NET dependencies