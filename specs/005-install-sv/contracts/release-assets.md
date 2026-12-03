# Contract: Release assets

Files attached to a GitHub Release of `markheydon/solo-dev-vault`. The install script consumes them as [install.md](install.md) describes.

## When a release is built

The existing tag workflow (`.github/workflows/release.yml`) runs on `v*.*.*`.

| Tag | GitHub prerelease flag | Install script selects it |
| --- | --- | --- |
| `vMAJOR.MINOR.PATCH` with no hyphenated letter suffix | false | Yes, when it is GitHub’s latest finished release |
| Tag matching `-[a-zA-Z]`, including `v1.2.3-preview.1` | true | No |
| Draft | unpublished | No |

The workflow still builds assets for a prerelease tag so the tag’s release page is complete. `releases/latest/download` does not serve those assets.

If the release for that tag already exists, the workflow does not create a second release. It uploads any asset that is not already stored.

## Publish

From `ubuntu-latest`, for each of `linux-x64`, `linux-arm64`, `win-x64`, and `win-arm64`:

```text
dotnet publish src/SoloDevVault.Cli/SoloDevVault.Cli.csproj -c Release -r <rid> --self-contained true
```

MSBuild properties on that command, not in the project file used by ordinary builds:

| Property | Value |
| --- | --- |
| `PublishSingleFile` | `true` |
| `IncludeNativeLibrariesForSelfExtract` | `true` |
| `DebugType` | `none` |
| `Version` | `MAJOR.MINOR.PATCH` from the tag |
| `InformationalVersion` | The tag without the leading `v` |

The uploaded file is the single app host: `sv` for a Linux identifier and `sv.exe` for a Windows identifier, renamed to the asset names below. Do not upload the `.pdb`, `.xml`, or the rest of the publish directory.

## Asset names

| Runtime identifier | Asset name |
| --- | --- |
| `linux-x64` | `sv-linux-x64` |
| `linux-arm64` | `sv-linux-arm64` |
| `win-x64` | `sv-win-x64.exe` |
| `win-arm64` | `sv-win-arm64.exe` |

## SHA256SUMS

One release asset named `SHA256SUMS`. UTF-8, one line per asset, no extra files:

```text
<64 lowercase hex digits><two spaces><asset name>
```

The digest is SHA-256 of the asset bytes. The workflow generates the file with `sha256sum` after all four publishes.

## URLs the install script uses

When fixture mode is off:

```text
https://github.com/markheydon/solo-dev-vault/releases/latest/download/SHA256SUMS
https://github.com/markheydon/solo-dev-vault/releases/latest/download/<asset name>
```

A failure to retrieve either URL is a release that cannot be obtained. The script does not try a prerelease URL.

## What the workflow does not do

- Publish a NuGet package or a `dotnet tool`.
- Install `sv` into the runner image used by pull requests.
- Change the pull-request verify, docs, or test jobs.
- Put secret material in release notes or asset names.
