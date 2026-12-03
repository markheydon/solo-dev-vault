# Feature Specification: Child Process Host

**Feature Branch**: `003-child-process-host`

**Created**: 2026-12-02

**Status**: Draft

**Input**: User description: "Parent roadmap: specs/sv-run-mvp/roadmap.md → entry R3."

## Clarifications

### Session 2026-12-02

- Q: On Windows, if the program name matches only a `.cmd` or `.bat` file, should this slice start it? → A: No. Start only a direct executable. A name that resolves only to `.cmd` or `.bat` is a start failure.
- Q: When you run a program from your terminal, should that program use the same terminal for typing, normal output, and error output? → A: Yes. The program uses that terminal directly. Solo Dev Vault does not relay, combine, or store those streams.
- Q: If you stop a running program the way you normally would and that program keeps running, should Solo Dev Vault force it to end? → A: No. Wait until the program exits on its own, including when it handles the stop.
- Q: When two environment names are the same apart from letter case, what should the rejection message call that failure? → A: Call it a duplicate and include both environment names. Include no supplied value.
- Q: When input and output are pipes rather than a terminal, should the program use those same pipes directly? → A: Yes. The program uses those pipes directly for typing, normal output, and error output. Solo Dev Vault does not relay or combine the streams.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run a command with supplied values (Priority: P1)

A developer asks Solo Dev Vault to run one program, with the arguments they supply, and with environment values they supply by name. The running program can read those values. The developer's own shell does not gain them, and it does not lose the values it already had.

**Why this priority**: The run workflow only helps if the program being started can see the credentials and the shell the developer typed in stays unchanged. This slice is that hand-off. It does not find a manifest and it does not fetch secrets.

**Independent Test**: From a shell that does not contain `FREEAGENT_CLIENT_ID`, ask Solo Dev Vault to run a program that exits successfully only when that name is set to a known value, and pass that name and value in the request. The program exits successfully. After Solo Dev Vault returns, the shell still does not contain `FREEAGENT_CLIENT_ID`.

**Acceptance Scenarios**:

1. **Given** a request that names a program, its arguments, and `FREEAGENT_CLIENT_ID` with a value, **When** the program runs, **Then** that program can read that value and the arguments, in the order given.
2. **Given** the developer is already in a working directory and already has other environment values, **When** the program runs, **Then** it starts in that same directory and can still read those existing values, except where a supplied name replaces one for the program only.
3. **Given** the shell already has `FREEAGENT_CLIENT_ID`, **When** the request supplies a different value for that name, **Then** the program reads the supplied value and the shell still has its original value after Solo Dev Vault returns.
4. **Given** a request with a program and no environment values, **When** the program runs, **Then** it still starts with the developer's existing environment and working directory.
5. **Given** a program that writes normal output, writes error output, and reads input, **When** it runs from the developer's terminal, **Then** the program uses that same terminal for all three. The developer sees each stream as the program wrote it, and what they type is delivered to the program. Solo Dev Vault does not combine those streams, store them, or insert the supplied values into them.
6. **Given** the same program, **When** its input and output are pipes rather than a terminal, **Then** the program uses those same pipes for typing, normal output, and error output. Solo Dev Vault does not relay or combine those streams.

---

### User Story 2 - The result is the child's exit status (Priority: P1)

When the program starts, Solo Dev Vault waits until it finishes and reports that program's exit status as the result. A failure to start is a different outcome, so a caller can tell "it never started" from "it started and exited with a failure status".

**Why this priority**: The developer, and the later `sv run` step, need the real outcome of the program. Replacing a failure status with success, or inventing a status when nothing started, would hide what happened.

**Independent Test**: Run a program that exits with status 0, a program that exits with status 3, and a request whose program cannot be started. The first result is 0, the second is 3, and the third is a start failure with no exit status. In all three, the shell is unchanged and no supplied value appears in Solo Dev Vault's message.

**Acceptance Scenarios**:

1. **Given** a program that exits with status 0, **When** Solo Dev Vault runs it, **Then** the result is exit status 0.
2. **Given** a program that exits with a non-zero status, **When** Solo Dev Vault runs it, **Then** the result is that same status, not success.
3. **Given** a program name that cannot be started, **When** the request runs, **Then** Solo Dev Vault reports that the program could not be started, does not report an exit status, and does not include any supplied value.
4. **Given** a program that keeps running, **When** the developer has not stopped it, **Then** Solo Dev Vault waits until the program exits and does not stop it because of a time limit.
5. **Given** a program that is running, **When** the developer stops the run in the same way they would stop that program and the program then exits, **Then** the result is the exit status the machine reports for that exit.
6. **Given** a program that handles that stop and keeps running, **When** the developer has used that stop, **Then** Solo Dev Vault waits until the program exits on its own and does not force it to end. The result is the exit status the machine reports for that later exit.
7. **Given** a Windows program name that resolves only to a `.cmd` or `.bat` file, **When** the request runs, **Then** Solo Dev Vault reports that the program could not be started, does not report an exit status, and does not include any supplied value.

---

### User Story 3 - Supplied values stay out of the shell and out of Solo Dev Vault (Priority: P1)

The values in the request are placed where the program can read them as environment values. They are not added to the shell, not placed on the program's argument list, and not written into Solo Dev Vault messages or files.

**Why this priority**: This slice is the boundary the product promises. A value left in the shell, or copied into a message when startup fails, is the leak the workflow exists to avoid.

**Independent Test**: Run one successful program and one start failure, each with a distinctive supplied value. Afterwards, that value is absent from the shell, from Solo Dev Vault's messages, and from files Solo Dev Vault created. The successful program was able to read the value. The argument list does not contain it.

**Acceptance Scenarios**:

1. **Given** a successful run, **When** the developer inspects the shell, Solo Dev Vault messages, and files Solo Dev Vault wrote, **Then** the supplied values are not there.
2. **Given** a start failure or a rejected request, **When** the developer reads the message, **Then** it does not include a supplied value.
3. **Given** a request whose arguments do not already contain a supplied value, **When** the program starts, **Then** Solo Dev Vault has not added that value to the program name or the arguments.
4. **Given** any completed request, **When** the shell is inspected, **Then** its environment values and working directory are the same as before the request.
5. **Given** a request with `PATH` and `Path`, **When** the request is rejected, **Then** the message calls the failure a duplicate, includes both environment names, and includes no supplied value.

---

### User Story 4 - The same outcomes on Windows and Linux (Priority: P2)

A developer on Windows, and a developer on Linux, can use this slice for the same kind of request. WSL, a Dev Container, and a Codespace count as Linux.

**Why this priority**: The MVP is promised on those machines. A host that only works on one of them would not support the later run command.

**Independent Test**: On Windows and on Linux, repeat the independent tests for User Stories 1 to 3 with the same names, values, and exit statuses. Each environment returns the same outcomes. The Linux check may be WSL, a Dev Container, or a Codespace.

**Acceptance Scenarios**:

1. **Given** the same program behaviour, arguments, and supplied names and values, **When** the request runs on Windows and on Linux, **Then** the program can read the values, the shell is unchanged, and the exit status matches.
2. **Given** a Codespace, a Dev Container, or WSL, **When** the developer runs the request there, **Then** it is treated as Linux for this slice.

---

### Edge Cases

- The request has a program and no environment values. The program still runs with the developer's existing environment. The shell is unchanged.
- A supplied value is empty. The program receives empty text for that name. The request is not rejected for being empty.
- A supplied value spans more than one line. The program receives that text unchanged when the machine accepts it as an environment value. When the machine does not accept it, the program does not start, no exit status is reported, and the message does not include the value.
- A supplied value contains a null character. The program does not start. The message does not include the value.
- The same environment name appears twice, including names that differ only by English ASCII letter case. The request is rejected before the program starts. The message calls the failure a duplicate, includes both environment names, and does not include a supplied value.
- An environment name breaks the naming rules below. The request is rejected before the program starts. When the program name is also missing, validation still reports the missing program first (FR-002). Otherwise the message names the failed environment-name check and does not include the rejected text or any supplied value.
- The program name is missing or blank. The request is rejected before start. The message says the program is missing and does not include any supplied value.
- The program cannot be found, cannot be started, or the machine rejects the environment as too large. The program does not start, no exit status is reported, and the message does not include any supplied value. It may name the program.
- On Windows, the program name resolves only to a `.cmd` or `.bat` file. The program does not start, no exit status is reported, and the message does not include any supplied value. It may name the program.
- A supplied name matches an existing environment name. The program sees the supplied value. On Linux, matching is exact spelling. On Windows, matching follows the machine's own rule for environment names, which ignores English letter case. The shell keeps its original value.
- The program changes its own environment or working directory while it runs. The developer's shell keeps the environment and directory from before the request.
- The program prints a supplied value itself, on its normal output or its error output. Solo Dev Vault shows that stream as the program wrote it on the developer's terminal and does not add a copy of the value in its own messages or files.
- The developer runs from a terminal. The program uses that same terminal for typing, normal output, and error output. Solo Dev Vault does not relay or combine those streams.
- The developer's input and output are pipes. The program uses those same pipes for typing, normal output, and error output. Solo Dev Vault does not relay or combine those streams.
- The argument list is empty. The program still starts.
- The program name or an argument contains spaces. Solo Dev Vault treats the program name as one program and each argument as one argument. It does not interpret shell syntax such as pipes, redirects, or chained commands.
- The developer stops a running program in the same way they would stop that program. If the program exits, Solo Dev Vault reports the exit status the machine reports. If the program handles the stop and keeps running, Solo Dev Vault waits until it exits on its own and does not force it to end. Solo Dev Vault does not report a result while the program is still running.
- This slice is asked to read `solo-vault.json`, contact Azure, export values into the shell, or write user-secrets. Those are outside this slice.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A run request MUST name one program and MAY include an ordered argument list and an ordered list of environment assignments. Each assignment is one environment name and one value. The caller MUST supply the program, the arguments, and the values. This slice MUST NOT search for `solo-vault.json`, contact Azure, sign the developer in, or fetch secret values.
- **FR-002**: The product MUST accept a request only when the program name is not blank and every environment name satisfies the naming rules below. Otherwise it MUST reject the request before starting a program. The rejection MUST name exactly one failed check, using one of: program, or environment name. It MUST choose program when the program name is missing or blank, and environment name when any environment name fails the naming rules. It MUST NOT include the rejected text or any supplied value.
- **FR-003**: The product MUST reject the request before starting a program when two environment names are the same, including names that differ only by English ASCII letter case. This check MUST run only after FR-002 has accepted the program name and every environment name. The message MUST call the failure a duplicate and MUST include both environment names. It MUST NOT include any supplied value.
- **FR-004**: The product MUST start the program in the developer's current working directory, with the developer's existing environment values, and with each accepted assignment applied for that program only. A supplied name MUST replace an existing value for the program when the machine treats the names as the same environment name. On Linux, that match is exact spelling. On Windows, that match follows Windows environment name matching. The product MUST NOT run the request through a shell and MUST NOT interpret shell syntax in the program name or arguments. On Windows, the product MUST start only a program the machine can run directly. A program name that resolves only to a `.cmd` or `.bat` file MUST fail as a start failure under FR-008.
- **FR-005**: The product MUST deliver each accepted value to the program unchanged, including empty text and text that spans more than one line, when the machine accepts that value as an environment value. A value that contains a null character, or a value or environment block the machine will not accept, MUST fail as a start failure under FR-008.
- **FR-006**: When the developer's input, normal output, and error output are a terminal, the program MUST use that same terminal. When they are pipes, the program MUST use those same pipes. The developer MUST see each stream as the program wrote it and MUST be able to type to the program while it runs. The product MUST NOT relay those streams, combine normal output with error output, insert supplied values into them, or record either stream in a file of its own.
- **FR-007**: When the program starts, the product MUST wait until the program exits, including when the developer stops it the same way they would stop that program themselves. If the program handles that stop and keeps running, the product MUST NOT force it to end; it MUST wait until the program exits on its own. The result MUST be the exit status the machine reports for that program. The product MUST NOT impose a time limit and MUST NOT report success when the reported status is not success. It MUST NOT report a result while the program is still running.
- **FR-008**: When the program cannot be started, the product MUST report a start failure and MUST NOT report an exit status. The message MUST say that the program could not be started. It MAY include the program name. It MUST NOT include any supplied value, any argument, or the machine's raw error text.
- **FR-009**: The product MUST NOT change the developer's shell environment or working directory. After success, start failure, rejection, or a non-zero exit status, the shell's environment values and working directory MUST match what they were before the request.
- **FR-010**: The product MUST NOT place a supplied value in the program name, the argument list, the shell, a file, a log, telemetry, exception text, or a diagnostic message. Arguments the caller already supplied stay as given; this slice does not rewrite them.
- **FR-011**: This slice MUST NOT export values into the developer shell, write user-secrets, or persist the values anywhere after the program has exited. Those behaviours belong to later work.
- **FR-012**: The supported machines are Windows and Linux. WSL, a Dev Container, and a Codespace MUST be treated as Linux. The outcomes in FR-004 through FR-010 MUST hold on each.

### Naming rules

Environment names use the same rules as the repository manifest. Text that matches is a name. Text that does not match is rejected before a program starts.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Environment variable name | ASCII letters `A-Z` and `a-z`, digits `0-9`, underscores | 1 to 128 | Starts with a letter or an underscore. |

Letters and digits in this table mean English ASCII only. Any other character, including a letter or digit from another writing system, is rejected. Case comparison for FR-003 uses English ASCII letter case only.

### Key Entities

- **Run request**: One program name, an ordered list of arguments, and an ordered list of environment assignments. The assignments carry the values. The program name and arguments are not a place for those values.
- **Environment assignment**: One accepted environment name and the text value the program should read for that name.
- **Child result**: The exit status of a program that actually started.
- **Start failure**: A completed request that did not start the program and therefore has no exit status.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer can run a program that requires one supplied environment value and receive that program's exit status. For a program that exits immediately, the run completes in under 5 seconds when the machine is otherwise idle.
- **SC-002**: In a set of one successful run, one non-zero exit, one start failure, and one rejected request, a person who sees only the shell, Solo Dev Vault messages, and files Solo Dev Vault wrote cannot recover any supplied value. The successful program could read its value while it was running.
- **SC-003**: For every request whose program actually starts, the reported exit status is the status the machine reports for that program, including status 0 and a non-zero status.
- **SC-004**: For every completed request, the shell's environment values and working directory are unchanged, including names the request supplied and names the program changed for itself.
- **SC-005**: The outcomes in SC-002, SC-003, and SC-004 hold on Windows and on Linux. A WSL session, a Dev Container, or a Codespace satisfies the Linux check.

## Assumptions

- This slice is roadmap entry R3 only. Parsing `solo-vault.json` is R1. Reading secret values is R2. Discovering the manifest, fetching, injecting, and returning the child exit code as `sv run` is R4. Installing `sv` is R5. `sv env` and user-secrets stay deferred.
- The caller of this slice supplies the values. Those values are expected to come from a successful read, but this slice does not open a vault or a manifest. A missing manifest is not a result this slice produces.
- Zero environment assignments is a valid request. The program still runs, which is how the host can be checked without any secret value.
- An empty value is a real value. Trimming it would change what the program receives.
- The program is named as the developer would name it on that machine, plus separate arguments. Finding `dotnet` through the developer's existing environment is part of starting the program. On Windows, a name that resolves only to a `.cmd` or `.bat` file does not start. Shell pipelines, redirects, and chained commands are out of scope.
- The developer sees the program's own normal output and error output on the same terminal, or on the same pipes when input and output are piped, including output that happens to contain a value the program printed. Solo Dev Vault does not relay, combine, filter, or store those streams. Writing the threat note that a child environment is ephemeral exposure, not secret storage, belongs to R4. This slice still must not copy values into the shell, arguments, files, or its own messages.
- On Windows, two names that differ only by English letter case are one environment name. The request is rejected as a duplicate before start, which avoids depending on which spelling the machine would keep. The rejection message includes both environment names and no supplied value.
- Contributor checks for rejection, an unchanged shell, and a start failure do not need Azure. A live vault is not part of this slice.
- Stopping the program uses the same action the developer would use for that program in that environment. If the program keeps running after that action, Solo Dev Vault waits until it exits on its own and does not force it to end. This slice does not add a separate cancel command.
