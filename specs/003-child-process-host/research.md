# Research: Child Process Host

Phase 0 for [spec.md](spec.md). Every technical choice below is resolved. There is no remaining NEEDS CLARIFICATION item.

Evidence used on 2026-12-02: .NET 10 runtime `10.0.15` (`System.Diagnostics.Process`), PDB-backed source at commit `8e0f8ed2312954727f8919d7d1c2f78b483b4ee7`. The relevant files are `Process.cs`, `Process.Win32.cs`, `Process.Windows.cs`, `Process.Unix.cs`, `ProcessStartInfo.cs`, `ProcessStartInfo.Win32.cs`, and `ProcessStartInfo.Unix.cs`.

## Process start without a shell

**Decision:** Start the child with `ProcessStartInfo` and `Process.WaitForExitAsync()`. Set `UseShellExecute` to false. Put each caller argument into `ArgumentList`. Leave `Arguments` empty. Do not prefix `cmd.exe`, `/bin/sh`, or any other shell.

**Rationale:** On this runtime, `UseShellExecute` defaults to false (`ProcessStartInfo.Win32.cs` and `ProcessStartInfo.Unix.cs`, both `public bool UseShellExecute { get; set; }`). Windows `StartCore` then calls `StartWithCreateProcess`. Unix `StartCore` calls `ResolvePath` and `ForkAndExecProcess`. `ArgumentList` is copied as separate arguments: Windows quotes each one in the command line, and Unix places each one in `argv`. The `Arguments` string is a different path, and on Unix it is parsed by `ParseArgumentsIntoList`. This slice must not interpret pipes, redirects, or chained commands, so it uses `ArgumentList` only.

`CreateProcess` is invoked with a null application-name pointer and the quoted program name in the command line (`BuildCommandLine`). An empty `WorkingDirectory` is passed as null, so the child starts in the caller's current directory. The host does not call `Directory.SetCurrentDirectory` or `Environment.SetEnvironmentVariable`.

**Alternatives considered:**

- `UseShellExecute` true. Rejected. Windows then uses `ShellExecuteEx`, which runs `.cmd` and `.bat` files and can interpret a document verb. Unix shell execute can open a file instead of executing the named program.
- A shell string such as `cmd.exe /c` or `sh -c`. Rejected. That interprets shell syntax and is the leak path that would put a value on a command line if a later caller built one string.
- `Arguments` instead of `ArgumentList`. Rejected. The string form is parsed on Unix and is easy to split on spaces.

## Standard streams

**Decision:** Leave `RedirectStandardInput`, `RedirectStandardOutput`, and `RedirectStandardError` false. Do not read `StandardOutput` or `StandardError`, do not subscribe to data-received events, and do not write either stream to a file.

**Rationale:** With all three redirects false, Windows does not set `STARTF_USESTDHANDLES`, so the child inherits the parent's standard handles (`StartWithCreateProcess`). Unix passes the redirect flags as false to `ForkAndExecProcess` and treats the child as a terminal user (`usesTerminal`). That is the same terminal when the parent is attached to a terminal, and the same pipes when the parent's standard streams are pipes. The host never sits between the child and those streams, so it cannot combine them or insert a value.

**Alternatives considered:**

- Redirect and copy bytes to the parent console. Rejected. That is the relay the spec forbids, and it is a place a value could be logged.
- `CreateNewProcessGroup` true. Rejected. The property remarks state that a new process group disables Ctrl+C in the child. The child must see the same stop the developer would use for that program.

## Environment block

**Decision:** When the request has no assignments, do not touch `ProcessStartInfo.Environment`, so the runtime inherits the parent block. When the request has assignments, read `ProcessStartInfo.Environment` once, then set each accepted name to its value. Never call `Environment.SetEnvironmentVariable`.

**Rationale:** The getter copies `Environment.GetEnvironmentVariables()` into a new dictionary (`ProcessStartInfo.Environment`). The comparer is `StringComparer.OrdinalIgnoreCase` on Windows and `StringComparer.Ordinal` on Linux. Writing that dictionary does not write the parent process environment. Windows ignore-case lookup is the machine rule the spec requires for replacement. Linux ordinal lookup is exact spelling. Names are already unique under ASCII case-insensitive comparison before this write, so the host never asks the dictionary to hold both `PATH` and `Path`.

Empty text is stored as an empty string. The runtime skips null values in `GetEnvironmentVariablesBlock` and `CreateEnvp`, so a null value must be stored as `""` and not as a null entry. Newline characters are copied through. Neither helper rejects them.

**Alternatives considered:**

- Build a fresh dictionary with only the supplied names. Rejected. The child would lose the developer's existing environment.
- `EnvironmentVariables` (`StringDictionary`). Rejected. That wrapper is a second view of the same data and is not the API this slice needs.
- A Solo Dev Vault limit on value length or block size. Rejected. The operating system accepts or rejects the block. A second limit would disagree with the machine.

## Windows `.cmd` and `.bat`

**Decision:** Do not search `PATHEXT` and do not launch `cmd.exe` for a batch file. A program name that resolves only to `.cmd` or `.bat` fails inside `CreateProcess`. The host reports that as a start failure.

**Rationale:** `CreateProcess` appends `.exe` when the name has no extension. It does not run a batch file; the documented way to run one is to start the command interpreter. `StartWithCreateProcess` maps `ERROR_BAD_EXE_FORMAT` and an executable machine mismatch to a start exception. A missing file is a different start exception. Both become the same start failure in this slice, with no raw platform text. `dotnet.exe` is a direct executable, so the later `sv run dotnet run` path is unaffected. Names such as `npm` that exist only as `.cmd` shims fail on Windows. That matches the clarified spec.

**Alternatives considered:**

- Detect `.cmd` or `.bat` and run `cmd.exe /c`. Rejected. The clarification says those files are a start failure.
- Probe `PATHEXT` and fail only after confirming a batch file. Rejected. The extra probe can report a path, and `CreateProcess` already fails closed for a name that is not a direct executable.

## Values the machine will not accept

**Decision:** If any accepted value contains a null character (`U+0000`), return a start failure and do not call `Process.Start`. For every other value, pass the text through and let the operating system accept or reject the block. Any exception from start or from the wait is a start failure. The exception object is not rethrown, and its message is not copied.

**Rationale:** A null splits the Windows environment block and the Unix `key=value` string. The process could start with a truncated value. Checking first keeps that from happening and avoids a runtime exception whose text might include the value. Newlines are not rejected by the runtime helpers cited above. An environment block the machine refuses (Windows block limit, Unix `E2BIG`, a missing program, a directory used as a program) throws from `Process.Start`. `CreateExceptionForErrorStartingProcess` puts the file name and a platform sentence into that exception. The outcome replaces the whole exception with the fixed start sentence.

**Alternatives considered:**

- Catch only `Win32Exception`. Rejected. A different exception type would then escape with platform text.
- Include `Exception.Message` when it does not obviously contain the value. Rejected. The spec forbids the machine's raw error text, and the message can still contain a path or an argument fragment.

## Waiting and stop

**Decision:** After a successful start, call `WaitForExitAsync()` with no cancellation token. Then read `Process.ExitCode`. Do not call `Kill`, `CloseMainWindow`, or a timed `WaitForExit`. Dispose the `Process` after the exit code is read. `Dispose` releases the handle; it is not a request to stop the child.

**Rationale:** The parameterless wait completes when the process exits. It does not impose a time limit. No token is accepted, because cancelling the wait would either abandon a still-running child or force it to end, and the spec forbids both. The host does not install a `Console.CancelKeyPress` handler and does not create a new process group, so Ctrl+C or SIGINT reaches the child through the shared console or process group. If the child handles that stop and stays alive, the wait continues. The result is whatever `ExitCode` the runtime reports for the eventual exit, including a non-zero status and a signal encoding on Unix. The host does not map that code to success.

**Alternatives considered:**

- `CancellationToken` that calls `Kill`. Rejected. The spec says not to force the child to end.
- `CancellationToken` that only cancels the wait. Rejected. The host would return while the child is still running.
- `WaitForExit(int milliseconds)`. Rejected. A finite timeout is the time limit the spec forbids. The synchronous wait is also the wrong shape for this repository's asynchronous I/O rule. With redirects left off, the async wait has no redirected-stream deadlock to avoid.

## Library shape

**Decision:** Add public types under `SoloDevVault.ChildProcess` in the existing `src/SoloDevVault` project. `ChildProcessHost.RunAsync` returns a `ChildRunOutcome` and does not throw for a rejected request or a start failure. Name checks call the existing internal `ManifestNameValidator.IsValidEnvironmentName`. No new project and no new NuGet package.

**Rationale:** R1 and R2 already use one library and result types instead of thrown framework exceptions. The manifest validator is the environment-name rule this spec says to reuse. `Process` is in the shared framework. A second production project, or a public launcher interface, is not needed for the default tests: rejections never start a process, and a real child can be `/bin/sh` on the Linux CI agents. `InternalsVisibleTo` for `SoloDevVault.Tests` is already present, so tests can call an internal start-info builder to assert the flags that inheritance depends on.

`EnvironmentAssignment`, `ChildRunOutcome`, and `ChildRunFailure` override `ToString` to the type name. `EnvironmentAssignment` also has a debugger display that does not include the value. The outcome does not store assignments.

**Alternatives considered:**

- A new `SoloDevVault.Cli` project. Rejected. This slice is not `sv run` and does not add a command.
- An internal `IChildProcessLauncher` substituted in every test. Rejected. The behaviour under test is process start, environment inheritance, and exit status. A substitute would not show that the parent environment stayed unchanged.
- Static `RunAsync` only. Rejected. An instance matches `RequiredSecretReader` and keeps a later host seam off the public signature.

## Diagnostics

**Decision:** Use the fixed sentences in [contracts/diagnostics.md](contracts/diagnostics.md). A missing or blank program is reported before any environment-name check. Duplicate names are reported only after every name has passed the validator. A start failure may include the program name the caller supplied. It does not include a resolved path, an argument, a value, or platform text.

**Rationale:** FR-002 requires exactly one of those two checks, and it requires the program check to win when the program name is missing or blank. FR-003 requires the word duplicate and both spellings, and it forbids values. FR-008 requires the start sentence and allows the program name. Building that sentence by concatenation avoids `string.Format` throwing when a program name contains a brace.

**Alternatives considered:**

- Echo the illegal environment name. Rejected. FR-002 forbids the rejected text.
- One sentence for duplicates and illegal names. Rejected. The duplicate message has a different required shape, and it is allowed to contain the two legal names.

## Packages

**Decision:** Add no NuGet package. Implementation uses `System.Diagnostics.Process` from the shared framework targeted by `net10.0`.

**Rationale:** The repository already pins the SDK in `global.json`. Process start, argument lists, and environment blocks are in that framework. Constitution and `AGENTS.md` require an explicit instruction before a package is added. This slice does not need one.

**Alternatives considered:**

- A third-party process wrapper. Rejected. It would be another place that can log an environment block, and the runtime API already covers Windows and Linux.
