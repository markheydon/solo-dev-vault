# Research: `sv run`

Decisions for [spec.md](spec.md). The command joins the accepted manifest reader, the required-secret reader, and the child-process host. It does not replace their contracts.

## CLI host

**Decision:** Add a console project `src/SoloDevVault.Cli` with assembly name `sv` that references the existing `SoloDevVault` class library. Keep manifest, secret, and process types in that library. Add `SoloDevVault.Run.RunCommand` in the library as the only composer. The console `Main` constructs the three existing public types, calls `RunCommand`, and returns its exit code.

**Rationale:** ADR-0001 deferred a host boundary until this slice. The library must stay a class library so the current tests keep referencing it. The executable name developers type is `sv`, which a separate project can set without renaming `SoloDevVault.dll`. The composer stays in the library because secret-read tests already substitute the internal gateway there, and the default suite must not sign in to Azure.

**Alternatives considered:**

- A `Main` inside `SoloDevVault.csproj`. Rejected. The product name would be `SoloDevVault` unless the library assembly were renamed, and the test project would reference an executable it does not need to host.
- `System.CommandLine` or another parser package. Rejected. This slice accepts no options, and the constitution does not allow a new package without explicit approval. The verb and the program name are positional.
- A second test project that only launches `sv`. Rejected. The composer tests in `SoloDevVault.Tests` can supply a substitute gateway, a temporary manifest, and a real child. The console `Main` stays a construction site with no branch of its own.

## Argument rules

**Decision:** `Main` receives the words after the executable. The first word must be exactly `run` (ordinal). The next word is the program name. Each later word is one argument, in order. There is no option syntax, no help flag, and no shell parsing.

Fixed results before any file, sign-in, or vault call:

| Invocation | Exit | Stderr |
| --- | --- | --- |
| No words, or the first word is not `run` | 1 | `The command is sv run.` |
| `run` with no program, or a program that is empty or whitespace only | 1 | `The program is missing.` |
| The program word begins with `-` | 1 | `This command does not accept options.` |

A word such as `sv --help` is the unknown-command sentence, because the options rule applies to the first word after `run`. `run --help` is the options sentence.

**Rationale:** The spec defines `sv run` and says other Solo Dev Vault commands are outside this slice. A single fixed sentence covers every invocation that is not this command, without starting a program or contacting a vault. The missing-program and options sentences use the wording the spec requires. Whitespace-only program names match the child host's missing-program rule, and that check stays before the manifest so a blank name never causes a secret read.

**Alternatives considered:**

- Case-insensitive `run`. Rejected. The spec writes the verb in lower case, and an exact match avoids treating `RUN` as a second spelling of the command.
- Printing usage that lists future commands. Rejected. Those commands are out of scope, and a long usage block is a new surface.

## Manifest, secrets, and the child

**Decision:** After the invocation checks, call `RepositoryManifestReader.ReadAsync` with `Directory.GetCurrentDirectory()` only. `Absent` prints `There is no manifest in the current directory.` A rejection prints `ManifestDiagnostic.Message` and nothing else. An accepted manifest calls `RequiredSecretReader.ReadAsync` with the vault name and the secret names in mapping order, including a repeated secret name. The reader already fetches each distinct name once and returns one value per requested position. On success, zip each mapping's environment variable name with the value in that position and call `ChildProcessHost.RunAsync`. Do not set the process working directory and do not call `Environment.SetEnvironmentVariable`.

**Rationale:** R1 looks only at `solo-vault.json` in the directory it is given. Passing the process current directory, and leaving the child working directory unset, keeps the child in that directory without changing the parent. R2 already stops on the first secret failure, returns no values, and repeats one fetched value for a repeated name. R3 already applies assignments on the child block, inherits streams, preserves the parent environment, and refuses a Windows `.cmd` or `.bat` name. Reimplementing those rules in the composer would drift from the slices this command is required to use.

**Alternatives considered:**

- A `workingDirectory` argument on the composer. Rejected. The spec uses the process current directory for both the manifest and the child. A second path could make those diverge, or would require `SetCurrentDirectory`, which changes the parent.
- Printing `ManifestDiagnostic.Rule` and `Location` enum names beside the message. Rejected. The R1 contract says the message is the only user-facing text. Those sentences already name the broken rule and the site (`vault`, `environment`, the manifest, or the legal environment variable names). The composer does not add file bytes or enum names.
- Reading parent directories when the current directory has no file. Rejected. The spec says a parent file is not used.

## Time limit and an interrupted vault wait

**Decision:** Pass `CancellationToken.None` from `Main`. Do not register `Console.CancelKeyPress`. Do not create a 30 second timeout. If a caller cancels the token passed to `ExecuteAsync`, let `OperationCanceledException` propagate. Do not catch it, do not map it to exit code 1, and do not start the program.

**Rationale:** FR-016 says a slow vault is not a failure. FR-017 says a stop during the vault wait is the machine's interrupt status. A managed cancel handler would turn that stop into exit code 1. Secret reads already throw `OperationCanceledException` without a secret value when the token is cancelled. The console host does not cancel, so a terminal stop ends the process without a Solo Dev Vault message.

**Alternatives considered:**

- `CancelAfter(TimeSpan.FromSeconds(30))`. Rejected. The 30 second figure is a prompt-run target in SC-001, not a deadline.
- Catching the cancellation and returning 1. Rejected. That rewrites the interrupt the spec says to leave alone.

## Exit status, streams, and exposure text

**Decision:** A completed command that does not start the program returns 1 and writes one line to the error writer. When the child starts, the composer writes nothing and returns the child's exit status, including 0 and 1. A child start failure returns 1 and writes the host's start message, which names the program and is not described as an exit status. Standard input, output, and error stay inherited. No Solo Dev Vault file, log, or telemetry sink is added.

The product description for this command is a new reference page, `docs/reference/sv-run.md`. It must state that values are placed only in the program's environment for the life of that program, that anyone who can inspect that environment can read them, that this is deliberate short-lived exposure rather than secure or invisible storage, that the shell is unchanged, and that Solo Dev Vault does not keep the values after the program exits. `docs/explanation/product.md` stays aligned with that statement. Install remains slice R5; the page describes the command, not a fresh-machine installer.

**Rationale:** FR-007, FR-009, FR-013, and FR-015 fix the streams, the two meanings of exit code 1, and the wording a developer must be able to find. The child host already inherits streams and returns `Exited` or `Failed`. The composer only maps those outcomes. The existing product paragraph says the child environment is ephemeral exposure and not secure storage; it does not yet carry the full FR-013 statement as the description of this command.

**Alternatives considered:**

- Leaving the exposure note only in the feature spec. Rejected. FR-013 and SC-005 require the product description of the command.
- Treating every exit code 1 as a Solo Dev Vault failure. Rejected. A program that starts and exits 1 must pass that status through, with no Solo Dev Vault line.

## Tests and packages

**Decision:** Extend `tests/SoloDevVault.Tests` only. Composer tests use the internal secret-reader constructor and a substitute gateway, a temporary `solo-vault.json`, and `/bin/sh` on Linux. They assert order: an invocation or manifest failure performs no gateway call and starts no child. No new NuGet package. With the implementing change, add `adr/adr-0004-sv-run.md` for the console host and the composer.

**Rationale:** Constitution III requires the default suite to pass without Azure. The gateway seam from R2 is the offline boundary. Real children from R3 prove exit codes and an unchanged parent. A package is unnecessary because argument checks are a few branches and Azure types stay behind the existing reader.

**Alternatives considered:**

- An optional integration test that calls a live vault in the default suite. Rejected. Live confirmation stays in the quickstart and is not a contributor gate.
- `InternalsVisibleTo` for the console project. Rejected. `Main` uses public constructors only.
