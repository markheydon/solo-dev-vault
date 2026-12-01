# Conventions

**Project:** Solo Vault  
**Last updated:** 2026-12-01

When in doubt, follow this file. Significant architecture changes need an ADR.

---

## Project structure

Current scaffold (Epic E1 specify work may replace this with Cli/Core/Azure or a simpler split):

```text
src/
└── SoloVault/

tests/
└── SoloVault.Tests/
```

Add folders as slices land. Update this section when layout changes.

---

## Target framework

- Default **`net10.0`** (.NET 10 LTS) on new projects; pin the SDK band in `global.json` with `rollForward: latestPatch`.
- Multi-target older runtimes only when a shipped package needs it - add an ADR.

---

## C# patterns

- **Async/await** for I/O; propagate `CancellationToken` on public async APIs.
- **Nullable reference types** enabled (`Directory.Build.props`).
- **Treat warnings as errors** in all projects.
- **XML documentation** on public API members.
- **Secrets:** never log, serialize, or include secret values in exception messages, telemetry, or user-facing diagnostics. Name vaults and secret **names** only unless explicitly designing a command that displays a value (Epic E2, with caution).

---

## Testing

- **xUnit v3** with Microsoft.Testing.Platform.
- **NSubstitute** when mocks are required.
- **Built-in `Assert` only** - no FluentAssertions, Shouldly, Moq, NUnit, or MSTest.
- Test classes: `[ClassName]Tests`. Test methods: `Method_State_Expected`.
- CLI and Azure integration must be testable without real Azure credentials in the default test suite.

---

## Documentation

- UK English in docs and comments.
- Do not use the em dash (Unicode U+2014) in product-scope markdown (`src/`, `tests/`, `docs/`, `adr/`, `specs/`, `plan/`, and related root markdown). Use spaced ASCII hyphen ` - ` in prose; use a single `-` for empty UI placeholders. Run [`scripts/verify-no-em-dash.sh`](scripts/verify-no-em-dash.sh) before large doc edits. To drop the CI check, delete [`.github/workflows/no-em-dash.yml`](.github/workflows/no-em-dash.yml).
- User-facing depth in [`docs/`](docs/index.md) (product and stack); contributor context stays in this file, `GOALS.md`, `SCOPE.md`, and `AGENTS.md`.