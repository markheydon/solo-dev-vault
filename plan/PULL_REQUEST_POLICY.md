# Pull request policy

Canonical taxonomy: [`solo-dev-board/plan/LABEL_STRATEGY.md`](https://github.com/markheydon/solo-dev-board/blob/main/plan/LABEL_STRATEGY.md). This repo uses the same `type/*`, `status/*`, and `priority/*` labels documented in [LABEL_STRATEGY.md](LABEL_STRATEGY.md).

---

## Title

```text
[<Type>] <Imperative summary> (#<issue>)
```

- `<Type>`: `Story`, `Chore`, `Bug`, `Test`, `Documentation`, `Enabler`, or `Feature`.
- UK English, imperative verb (`Add`, `Fix`, `Document`).
- Append `(#N)` when a tracking issue exists.

Examples:

```text
[Story] Implement repository manifest parsing (R1) (#1)
[Documentation] Align CONTRIBUTING with Solo Dev Vault workflow (#2)
```

Do not use Conventional Commits prefixes (`feat:`, `fix:`) or raw label names in titles.

---

## Body

Complete [`.github/PULL_REQUEST_TEMPLATE.md`](../.github/PULL_REQUEST_TEMPLATE.md). Use `Closes #N` when merging should close the issue.

---

## Labels (pull requests)

| Group | Required | Rule |
|-------|----------|------|
| `type/*` | Yes | Match title / linked issue |
| `priority/*` | Yes | Copy from issue; default `priority/medium` |
| `status/*` | Yes | `status/in-review` while open |

`size/*` is optional.

Dependabot PRs: `type/chore`, `priority/medium`, `status/todo` (see [dependabot.yml](../.github/dependabot.yml)).

---

## Metadata

| Field | Policy |
|-------|--------|
| Base branch | `main` |
| Draft | Ready for review when CI gates pass |
| Assignee | `markheydon` |
| Milestone | Required when work belongs to an epic (see table below) |
| Secrets | Never commit API keys or credentials |

### Milestones (epics)

GitHub milestones mirror [ROADMAP.md](../ROADMAP.md) epics **E1** and **E2**. Set the milestone on every pull request that delivers slice or epic work, even when no tracking issue exists yet.

| Milestone | Epic | Scope |
|-----------|------|--------|
| `E1: sv run (MVP)` | E1 | [specs/sv-run-mvp/](specs/sv-run-mvp/) and global slices **R1–R5** |
| `E2: CLI operations` | E2 | [specs/cli-operations/](specs/cli-operations/) and global slices **R6–R14** |

Infer the epic from the feature spec directory, slice ID in the title, or branch work. Infrastructure-only changes with no epic scope may leave milestone unset.

CLI example after opening a PR:

```bash
gh pr edit --milestone "E1: sv run (MVP)"
```

---

## Agent checklist

1. Branch is not `main`.
2. Title matches policy.
3. Template completed.
4. Labels applied (`type/*`, `priority/*`, `status/in-review`).
5. Milestone set when the change maps to epic E1 or E2.
6. `bash scripts/verify-no-em-dash.sh`, `dotnet format` / build / test pass for `SoloDevVault.slnx` (Release).
