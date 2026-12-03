# Roadmap: CLI operations (post-MVP)

**Parent roadmap**: [ROADMAP.md](../../ROADMAP.md) · Epic **E2**

Design and implement secondary Solo Dev Vault CLI capabilities after [Epic E1](../sv-run-mvp/roadmap.md) provides a working `sv run` foundation. These commands improve discoverability and occasional human access; they must not become the default way developers run applications day to day.

**Status legend**: planned · in-progress · done

## Relationship to the MVP

Epic E1 proves:

```text
az login
sv run dotnet run
```

Epic E2 adds optional workflows. Prefer **`sv run`** over `sv sync`, `sv env`, or printing secrets unless there is a concrete reason. Each slice below has a distinct threat posture (display value, write value, persist locally, export to parent shell, control-plane discovery, diagnostics without values).

## Product priority (suggested specify order after E1)

Table IDs are stable and are **not** reordered. When planning post-MVP work, prefer this sequence:

1. R12 `sv doctor`
2. R8 `sv set`
3. R7 `sv list`
4. R13 `sv init`
5. R14 profiles (`--profile` on `sv run` and related commands)
6. R11 vault discovery
7. R6 `sv get`, then R9 `sv sync`, then R10 `sv env`

`sv get` remains in scope for cases where a human genuinely needs a value, but it sits below `sv run`, `sv doctor`, and write/list workflows. The product goal is Key Vault → child process without humans handling secret values; printing a secret is an exception, not a headline command.

## Foundation dependencies

| Slice | Minimum E1 dependency | Notes |
|-------|----------------------|-------|
| R6, R7, R8, R11, R12 | R2 (read / Azure integration) | R8 also needs Key Vault write as the signed-in user |
| R9, R10, R14 | R1 and R2 | Manifest resolution plus secret fetch |
| R12 | R1 and R2 | Manifest validation and existence checks per mapping |
| R13 | R1 | Writes manifest schema defined in R1 |
| R14 | R1 and R4 | Profile selection on the `sv run` path |

Complete E1 slice dependencies in each row's `Depends on` column before specifying that E2 slice.

## Cautions (by command)

| Command | Risk to manage |
|---------|----------------|
| `sv get` | Displaying secrets must not become normal workflow |
| `sv set` | Value must not land in argv or shell history |
| `sv sync` | Creates another persistent copy of values (secondary to `sv run`) |
| `sv env` | Credentials remain in the parent shell after eval |
| `sv list` / vault discovery | Metadata only by default; no secret values |
| `sv doctor` | Diagnostics name vaults and secret names only; never display values |
| `sv init` | Prompts map names only; must not collect or write secret values |
| Profiles | Labels such as `sandbox` or `development` do not grant access; Azure RBAC is the security boundary |

## Slices

| ID | Sub-feature | Intent | Scope boundary | Depends on | Status | Sub-spec |
|----|-------------|--------|----------------|------------|--------|----------|
| R6 | `sv get` | Show one secret when human access genuinely needs the value | In: explicit opt-in; not the normal workflow. Deferred: clipboard UX, audit export | R2 | planned | - |
| R7 | `sv list` | List secret names and metadata for a vault context | In: never values by default. Deferred: search, categories | R2 | planned | - |
| R8 | `sv set` | Create or update a secret without value in argv or shell history | In: data-plane write as the signed-in user. Deferred: rotation, RBAC provisioning | R2 | planned | - |
| R9 | `sv sync` | Optionally populate .NET user-secrets from Key Vault | In: persistent local copy (secondary to `sv run`). Deferred: non-.NET secret stores | R1, R2 | planned | - |
| R10 | `sv env` | Optional export into current shell (e.g. `eval "$(sv env)"`) | In: credentials remain in shell; not preferred workflow. Deferred: recommending as default | R1, R2 | planned | - |
| R11 | Vault discovery | List Key Vaults visible to current identity (e.g. via resource tags such as SoloDevVault markers - tag names TBD) | In: control plane discovery; no secret values. Deferred: creating vaults, applying tags, UI | R2 | planned | - |
| R12 | `sv doctor` | Readiness check: auth, manifest, vault access, secret existence per mapping; no values | In: distinguish Solo Dev Vault vs auth vs RBAC vs missing secret. Deferred: fixing issues automatically | R1, R2 | planned | - |
| R13 | `sv init` | Interactive creation of a safe non-secret repository manifest | In: prompt for vault, env var names, Key Vault secret names; never prompt for values. Deferred: vault pick from R11 | R1 | planned | - |
| R14 | Profiles | Select environment context (e.g. `sv run --profile sandbox dotnet run`) | In: ordinary labels (`sandbox`, `development`, `test`); not a privileged `production` keyword. Deferred: schema for multi-profile manifest (see R1) | R1, R4 | planned | - |

Potential UX labels from product notes (not final): `sv doctor`, `sv init`, `sv run --profile <name> <cmd>`, `sv list`, `sv set <secret-name>`, `sv sync`, `sv get <secret-name>`, and `sv vault list` as a longer-term discovery command built on R11.

Illustrative `sv doctor` output (no values):

```text
$ sv doctor
✓ Azure authentication available
✓ Manifest valid
✓ Vault 'mark-dev-secrets' accessible
✓ FREEAGENT_CLIENT_ID → secret exists
✓ FREEAGENT_CLIENT_SECRET → secret exists

Ready to run.
```

Illustrative `sv init` flow (names only):

```text
Detected repository: FreeAgent.Client

Vault:
> mark-dev-secrets

Environment variable:
> FREEAGENT_CLIENT_ID

Key Vault secret:
> freeagent-sandbox-client-id
```

## Azure architecture note

Users may maintain separate vaults per environment. Slice **R14** is the roadmap mechanism for selecting which vault/profile to use (for example `sv run --profile sandbox`). Profile names are not a security boundary: developers should not automatically receive production access because they can run Solo Dev Vault. **Azure RBAC** remains authoritative. Secret values remain in Key Vault; these CLI commands are interfaces over Azure, not another store.

## Explicit deferrals

Do not fold into E2 without a new roadmap entry: Blazor UI, secret sharing, automatic rotation, multi-cloud backends, cloud-hosted Solo Dev Vault API, or elaborate provisioning. See [../../ROADMAP.md#outside-this-roadmap](../../ROADMAP.md#outside-this-roadmap).