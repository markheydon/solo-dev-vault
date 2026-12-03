# Quickstart: Repository Manifest

Validate slice R1 locally. The behaviour under test is specified in [spec.md](spec.md) and [contracts/](contracts/).

## Prerequisites

- Repository root as the working directory.
- .NET SDK from `global.json` (10.0 band, `rollForward` latest patch).
- No Azure login and no Key Vault. The check does not use the network.

## What "done" looks like

1. A valid root file is accepted and returns the vault name and mappings in file order. Use the canonical object in [contracts/repository-manifest.md](contracts/repository-manifest.md).
2. A directory with no `solo-vault.json` is absence, not a rejection. See [contracts/library.md](contracts/library.md).
3. The invalid cases in the spec are rejected: vault URL, connection string or other punctuated secret text, over-long name, extra property, empty map, case-only environment variable names, and case-only secret names.
4. For each rejection, the diagnostic `Message` and `EnvironmentVariableNames` do not contain the rejected sentinel. Rules and locations match [contracts/diagnostics.md](contracts/diagnostics.md).

## Run

From the repository root, after the slice is implemented:

```bash
dotnet test SoloDevVault.slnx -c Release --filter "FullyQualifiedName~SoloDevVault.Tests.Manifest"
```

The filter limits the run to the manifest fixtures. The full Release suite remains the merge gate in `AGENTS.md`. Release build treats warnings as errors.

Expected outcome: the manifest tests pass without credentials. Accepted fixtures report `mark-dev-secrets` and both FreeAgent mappings when that is the input. Rejected fixtures report one rule and one location, and a search of the diagnostic for the planted sentinel fails.

## Review check

Open the committed `solo-vault.json` example used in the test or in the docs reference. Confirm every field is either `vault` or one environment name mapped to one secret name. No secret values, URLs, or second vault appear.

This guide does not install `sv` and does not run a child process. Those are later roadmap slices.
