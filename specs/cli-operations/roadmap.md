# Roadmap: CLI operations (post-MVP)

**Parent roadmap**: [ROADMAP.md](../../ROADMAP.md) · Epic **E2**

Design and implement secondary Solo Vault CLI capabilities after [Epic E1](../sv-run-mvp/roadmap.md) provides a working `sv run` foundation. These commands improve discoverability and occasional human access; they must not become the default way developers run applications day to day.

**Status legend**: planned · in-progress · done

## Relationship to the MVP

Epic E1 proves:

```text
az login
sv run dotnet run
```

Epic E2 adds optional workflows. Prefer **`sv run`** over `sv sync`, `sv env`, or printing secrets unless there is a concrete reason. Each slice below has a distinct threat posture (display value, write value, persist locally, export to parent shell, control-plane discovery).

## Foundation dependencies

| Slice | Minimum E1 dependency | Notes |
|-------|----------------------|-------|
| R6, R7, R8, R11 | R2 (read / Azure integration) | R8 also needs Key Vault write as the signed-in user |
| R9, R10 | R1 and R2 | Manifest resolution plus secret fetch |

Complete E1 slice dependencies in each row's `Depends on` column before specifying that E2 slice.

## Cautions (by command)

| Command | Risk to manage |
|---------|----------------|
| `sv get` | Displaying secrets must not become normal workflow |
| `sv set` | Value must not land in argv or shell history |
| `sv sync` | Creates another persistent copy of values (secondary to `sv run`) |
| `sv env` | Credentials remain in the parent shell after eval |
| `sv list` / vault discovery | Metadata only by default; no secret values |

## Slices

| ID | Sub-feature | Intent | Scope boundary | Depends on | Status | Sub-spec |
|----|-------------|--------|----------------|------------|--------|----------|
| R6 | `sv get` | Show one secret when human access genuinely needs the value | In: explicit opt-in; not the normal workflow. Deferred: clipboard UX, audit export | R2 | planned | - |
| R7 | `sv list` | List secret names and metadata for a vault context | In: never values by default. Deferred: search, categories | R2 | planned | - |
| R8 | `sv set` | Create or update a secret without value in argv or shell history | In: data-plane write as the signed-in user. Deferred: rotation, RBAC provisioning | R2 | planned | - |
| R9 | `sv sync` | Optionally populate .NET user-secrets from Key Vault | In: persistent local copy (secondary to `sv run`). Deferred: non-.NET secret stores | R1, R2 | planned | - |
| R10 | `sv env` | Optional export into current shell (e.g. `eval "$(sv env)"`) | In: credentials remain in shell; not preferred workflow. Deferred: recommending as default | R1, R2 | planned | - |
| R11 | Vault discovery | List Key Vaults visible to current identity (e.g. via resource tags such as SoloVault markers - tag names TBD) | In: control plane discovery; no secret values. Deferred: creating vaults, applying tags, UI | R2 | planned | - |

Potential UX labels from product notes (not final): `sv get <secret-name>`, `sv list`, `sv set <secret-name>`, `sv sync`, and `sv vault list` as a longer-term discovery command built on R11.

## Azure architecture note

Users may maintain separate vaults per environment (for example development vs production). Developers should not automatically receive production access because they can run Solo Vault. Secret values remain in Key Vault; these CLI commands are interfaces over Azure, not another store.

## Explicit deferrals

Do not fold into E2 without a new roadmap entry: Blazor UI, secret sharing, automatic rotation, multi-cloud backends, cloud-hosted Solo Vault API, or elaborate provisioning. See [../../ROADMAP.md#outside-this-roadmap](../../ROADMAP.md#outside-this-roadmap).