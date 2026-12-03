# Architectural Decision Records

ADRs capture significant design decisions.

**Filename:** `adr-NNNN-[title-slug].md` (four-digit sequence).

**Authoring:** Use the `create-architectural-decision-record` skill in [`.agents/skills/`](../.agents/skills/).

## How agents should use this folder

1. Read this page **first** (status legend and index below).
2. Open a full ADR file only when the index row is **Binding** and the topic matches your task.
3. Do **not** implement guidance from **Historical only** or **Superseded** rows unless the task is explicitly archival or migration.

When you add an ADR or change its status, **update the index table on this page** in the same change.

## Status field

Every ADR must include a line immediately after the title block: `**Status:** <value>`.

Use **only** these values (amendments stay inline, for example `Accepted (amended YYYY-MM-DD: …)`):

| Status | Meaning | Agent note |
| --- | --- | --- |
| **Proposed** | Under review; not binding | Do not implement |
| **Accepted** | Binding decision (architecture, platform, product, process, CI, or feature rules) | Binding |
| **Superseded** | Replaced by a later ADR | See successor ADR only |
| **Withdrawn** | Abandoned before or without full implementation; no successor yet | Historical only - do not implement |
| **Rejected** | Formally considered and not chosen | Historical only - do not implement |
| **Deprecated** | Still visible in old code; must not extend | Do not extend - migrate off |

Approved binding decisions use **Accepted**. Amend with an inline status note (see example above), an addendum section, or **Status history**; do not silently rewrite the decision body.

## Index

| ADR | Title | Status | Agent note |
| --- | --- | --- | --- |
| [adr-0001-repository-manifest.md](adr-0001-repository-manifest.md) | In-process repository manifest parser | Accepted | Binding - public `SoloDevVault.Manifest` API, no Azure in R1 |
| [adr-0002-read-required-secrets.md](adr-0002-read-required-secrets.md) | Read required secrets (R2) | Accepted | Binding - public `SoloDevVault.Secrets`, `AzureCliCredential`, two Azure packages |
| [adr-0003-child-process-host.md](adr-0003-child-process-host.md) | Child process host (R3) | Accepted | Binding - public `SoloDevVault.ChildProcess`, direct `Process` start, no shell |
| [adr-0004-sv-run.md](adr-0004-sv-run.md) | sv run command (R4) | Accepted | Binding - `SoloDevVault.Cli` host, `SoloDevVault.Run.RunCommand` composer |
| [adr-0005-install-sv.md](adr-0005-install-sv.md) | Install `sv` (R5) | Accepted | Binding - user-local install, `SvEntry`, release assets, install scripts |