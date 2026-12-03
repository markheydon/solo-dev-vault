# Feature Specification: `sv run`

**Feature Branch**: `004-sv-run`

**Created**: 2026-12-02

**Status**: Draft

**Input**: User description: "Parent roadmap: specs/sv-run-mvp/roadmap.md → entry R4."

## Clarifications

### Session 2026-12-02

- Q: When `sv run` does not start the program, which exit code should the shell see? → A: Exit code 1. When the program does start, the shell receives that program's exit code, including 1.
- Q: Where should Solo Dev Vault write the messages it produces itself? → A: The error stream only. When the program starts, Solo Dev Vault writes nothing of its own.
- Q: If the vault has not answered yet, should `sv run` keep waiting, or stop after 30 seconds? → A: Keep waiting until the platform succeeds or fails. The 30 second figure is only the target when the vault answers promptly and the program exits immediately.
- Q: If the developer stops `sv run` while it is still contacting the vault, what should the shell see? → A: Do not catch the stop. The shell sees the status the machine reports for an interrupted process. The program does not start, and no secret value is written.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run the repository's command with its required values (Priority: P1)

A developer who is already signed in to Azure, in a repository that contains an accepted `solo-vault.json`, runs `sv run` plus the program and arguments they would have typed themselves. The program can read the current secret values under the environment variable names in that file. The developer does not export those values, does not paste them into a note, and does not put them on the command line.

**Why this priority**: This is the workflow the epic exists to prove. The earlier slices parse a manifest, read named secrets, and start a program. This slice is the one command that joins them.

**Independent Test**: In a directory whose `solo-vault.json` is the canonical example below, while signed in as someone who can already read those two secrets, run `sv run` with a program that exits successfully only when `FREEAGENT_CLIENT_ID` and `FREEAGENT_CLIENT_SECRET` hold those secrets' current values. The program exits successfully. The command line that was typed contains neither value. Solo Dev Vault writes nothing of its own.

**Acceptance Scenarios**:

1. **Given** the canonical manifest and a signed-in developer who can read both mapped secrets, **When** they run `sv run` with a program and arguments, **Then** that program can read each current value under the environment variable name in the manifest, and can read the arguments in the order given.
2. **Given** the developer is already in a working directory and already has other environment values, **When** the program runs, **Then** it starts in that directory and can still read those existing values, except where a mapped name replaces one for the program only.
3. **Given** the shell already has `FREEAGENT_CLIENT_ID`, **When** the manifest maps that name to a secret, **Then** the program reads the secret's current value and the shell still has its original value after the command returns.
4. **Given** two environment variable names that map to the same secret name, **When** the run succeeds, **Then** both names in the program hold that secret's current value, and the developer learns nothing about any other secret in the vault.
5. **Given** a current value that is empty, **When** the run succeeds, **Then** the program receives empty text for that name.

---

### User Story 2 - Stop before the program starts, and do not reveal values (Priority: P1)

If the command is incomplete, the manifest cannot be used, the developer is not signed in, or a required secret cannot be read, Solo Dev Vault does not start the program. What the developer reads names the vault and the secret names involved, and never a secret value.

**Why this priority**: Starting the program with only some of the required values, or copying a value into the error the developer reads, would undo the point of the workflow.

**Independent Test**: Try a missing program, an option before the program, a directory with no `solo-vault.json`, a manifest a reviewer would reject, no usable sign-in, a secret with no current value, a secret the developer may not read, and a vault that cannot be reached. In each case the program does not start, the shell exit code is 1, and the message is on the error stream. No secret value appears in the message, the shell, or a file Solo Dev Vault wrote.

**Acceptance Scenarios**:

1. **Given** `sv run` with no program, **When** the command runs, **Then** it fails before any sign-in check and before any vault contact, says the program is missing, and does not start a program.
2. **Given** a first word that begins with `-`, such as a profile option, **When** the command runs, **Then** it fails before any sign-in check and before any vault contact, says this command does not accept options, and does not start a program.
3. **Given** a directory with no `solo-vault.json`, **When** the developer runs `sv run` with a program, **Then** the command fails before any sign-in check and before any vault contact, says there is no manifest in the current directory, and does not start the program.
4. **Given** a `solo-vault.json` that is not an accepted manifest, **When** the developer runs `sv run` with a program, **Then** the command fails before any sign-in check and before any vault contact, and the message follows the manifest rejection rules: it names the broken rule and the location, and it does not include the rejected text or any other file contents.
5. **Given** an accepted manifest and no usable Microsoft Entra sign-in, **When** the developer runs the command, **Then** it fails, says they are not signed in, does not start the program, and returns no secret values.
6. **Given** a signed-in developer who is not allowed to read one mapped secret, **When** the command runs, **Then** it fails, names that vault and that secret, states that they are not allowed, does not start the program, and does not reveal any value, including a value already retrieved for an earlier name.
7. **Given** the platform specifically indicates that a mapped secret is missing, disabled, or only recoverable as a deleted secret, **When** the command runs, **Then** it fails, names that vault and secret, states that there is no current value, and does not start the program.
8. **Given** the platform specifically indicates that the vault cannot be reached or does not exist, **When** the command runs, **Then** it fails, names the vault, states that the vault could not be reached, and does not start the program.
9. **Given** a missing, disabled, or soft-deleted secret that looks the same as a permission failure, or a vault that cannot be reached or does not exist that looks the same as a permission failure, **When** the command fails, **Then** the message says the secret could not be read and does not claim a more specific cause.
10. **Given** any of these failures, **When** the developer reads the message, **Then** that message is on the error stream, the normal output stream has no Solo Dev Vault text, and the message does not include a secret value, a token, or the platform's raw error text.

---

### User Story 3 - The result is the program's exit status, and the exposure is stated honestly (Priority: P1)

When the program starts, the command's result is that program's exit status, and the shell receives that same status. When it never starts, the shell receives exit code 1, and that code is not presented as the program's exit status. The developer's shell environment is unchanged either way. A person reading the description of this command can see that the values sit in the program's environment while it runs, and that this is short-lived exposure rather than hidden storage.

**Why this priority**: The developer needs the real outcome of `dotnet run` or whatever they started. The epic also requires this slice to say plainly that a child environment is not secure storage.

**Independent Test**: Run a program that exits with status 0, a program that exits with status 3, and a program name that cannot be started after a successful read would have been possible. The first result is 0, the second is 3, and the third says the program could not be started, the command exits with code 1, and that code is not presented as the program's exit status. The shell is unchanged in all three, and no secret value appears in Solo Dev Vault's message. Separately, read the product description of `sv run` and confirm it states the exposure in the words required below.

**Acceptance Scenarios**:

1. **Given** a program that exits with status 0, **When** Solo Dev Vault runs it, **Then** the command's result is exit status 0.
2. **Given** a program that exits with a non-zero status, **When** Solo Dev Vault runs it, **Then** the command's result is that same status.
3. **Given** a program name that cannot be started, **When** the manifest was accepted and the secrets were read, **Then** Solo Dev Vault reports that the program could not be started on the error stream, the shell receives exit code 1, that code is not presented as the program's exit status, and the message does not include any secret value.
4. **Given** any completed command, **When** the shell is inspected, **Then** its environment values and working directory are the same as before the command.
5. **Given** the product description of this command, **When** a developer reads it, **Then** it states that secret values are placed only in the program's environment for the life of that program, that anyone who can inspect that environment can read them, that this is deliberate short-lived exposure rather than secure or invisible storage, that the shell is unchanged, and that Solo Dev Vault does not keep the values after the program exits.

---

### User Story 4 - The same outcomes on Windows and Linux (Priority: P2)

A developer on Windows, and a developer on Linux, can use `sv run` for the same kind of command. WSL, a Dev Container, and a Codespace count as Linux.

**Why this priority**: The epic's success criterion names those machines. A command that only works on one of them does not meet it.

**Independent Test**: On Windows and on Linux, repeat the independent tests for User Stories 1 to 3 with the same manifest names, program outcomes, and failure cases that do not need a live vault. Each environment returns the same outcomes. The Linux check may be WSL, a Dev Container, or a Codespace.

**Acceptance Scenarios**:

1. **Given** the same manifest, program behaviour, and arguments, **When** the command runs on Windows and on Linux, **Then** the program can read the mapped values, the shell is unchanged, and the exit status matches.
2. **Given** a Codespace, a Dev Container, or WSL, **When** the developer runs the command there, **Then** it is treated as Linux for this slice.

---

### Edge Cases

- The current directory has no `solo-vault.json`, but a parent directory has one. This command does not use the parent file. The result is the missing-manifest failure.
- The current directory is not the checkout root, and `solo-vault.json` is in that current directory. This command uses that file. It does not require a version-control marker.
- `solo-vault.json` is empty, unreadable, larger than 64 KB, not UTF-8, not a single JSON object, or otherwise not an accepted manifest. The command fails before sign-in and before vault contact. The message does not include file contents.
- The manifest is accepted and the first mapped secret can be read, but a later one cannot. The program does not start, and no mapped value is left in the shell.
- The same secret name is mapped from two environment variables. Both receive that current value. A failure for that name fails the whole command.
- The developer signs in during a command that has already failed for lack of sign-in. That command stays failed. A new command can succeed.
- A hosted application identity is present, and the developer is not signed in. The command fails as not signed in and does not use the hosted identity.
- The vault has not answered yet. The command keeps waiting until the platform succeeds or fails. It does not fail merely because 30 seconds have passed.
- The developer stops the command while it is still contacting the vault. The command does not catch that stop and does not rewrite it as exit code 1. The program does not start. The shell sees the status the machine reports for the interrupted process. No secret value is written.
- The program cannot be found, cannot be started, or the machine rejects the environment as too large. The program does not start, the shell exit code is 1, that code is not presented as the program's exit status, and the message does not include a secret value. It may name the program.
- On Windows, the program name resolves only to a `.cmd` or `.bat` file. The program does not start, the shell exit code is 1, that code is not presented as the program's exit status, and the message does not include a secret value.
- A mapped value contains more than one line, or is empty. The program receives that text unchanged when the machine accepts it as an environment value. When the machine does not accept it, the program does not start and the message does not include the value.
- The shell already has a name that matches a mapped name. The program sees the secret value. On Linux, matching is exact spelling. On Windows, matching follows the machine's own rule for environment names, which ignores English letter case. The shell keeps its original value.
- The program changes its own environment or working directory while it runs. The developer's shell keeps the environment and directory from before the command.
- The program prints a secret value itself. Solo Dev Vault shows that stream as the program wrote it and does not add a copy in its own messages or files.
- The developer runs from a terminal, or through pipes. The program uses that same terminal, or those same pipes, for typing, normal output, and error output. Solo Dev Vault does not relay or combine those streams. Any message Solo Dev Vault writes itself is on the error stream only. When the program starts, Solo Dev Vault writes nothing of its own, before or after the start.
- The words after the program name include spaces as separate arguments, or characters such as `|` and `>`. Each word is one argument. Solo Dev Vault does not interpret shell syntax.
- The developer stops a running program in the same way they would stop that program. If it exits, the result is the exit status the machine reports. If it handles the stop and keeps running, Solo Dev Vault waits until it exits on its own and does not force it to end.
- The developer asks this command to export values into the shell, write user-secrets, list every secret, change the vault, choose a profile, or run a different Solo Dev Vault command. Those are outside this slice.
- Installing `sv` on a fresh machine is outside this slice. This slice defines what `sv run` does when the developer can already invoke it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The command is `sv run`, followed by one program name and zero or more arguments. The first word after `sv run` is the program name. Each later word is one argument, in order. The command MUST NOT accept Solo Dev Vault options in this slice, including a profile option. If there is no program name, the command MUST fail and say the program is missing. If the first word begins with `-`, the command MUST fail and say that this command does not accept options. Either failure MUST happen before any sign-in check, before any vault contact, and before a program starts, and the message MUST NOT include a secret value.
- **FR-002**: After FR-001 has accepted the program name, the command MUST look for a manifest only as a file named `solo-vault.json` in the current working directory. If that file is absent, the command MUST fail before any sign-in check, before any vault contact, and before a program starts. The message MUST say that there is no manifest in the current directory. The command MUST NOT search parent directories, other filenames, or invent a file.
- **FR-003**: If `solo-vault.json` is present but is not an accepted repository manifest, the command MUST fail before any sign-in check, before any vault contact, and before a program starts. The message MUST follow the repository manifest rejection rules: it names the broken rule and the location, it may name an environment variable only when that name itself passed those rules, and it MUST NOT include the rejected text, any other file contents, or a secret value.
- **FR-004**: For an accepted manifest, the command MUST read only the current value of each mapped secret from the one named vault, using the developer's existing Microsoft Entra identity for local Azure work and the Azure permission that identity already has. It MUST NOT require a Solo Dev Vault application or a Solo Dev Vault client secret, MUST NOT store a new credential, and MUST NOT treat a hosted application identity as a sign-in. It MUST NOT list secrets, write a secret, change access, or read a secret that the manifest does not name.
- **FR-005**: If any mapped secret cannot be read, the command MUST NOT start the program and MUST NOT leave any fetched value in the shell. It MUST stop at the first failure in manifest order. The message MUST name the vault. When the failing secret name passed the naming rules, the message MUST name that secret. The message MUST state one of: not signed in, not allowed, no current value, vault could not be reached, or secret could not be read. It MUST use "secret could not be read" when a missing, disabled, or soft-deleted secret and a permission failure look the same, and MUST NOT then claim "no current value" or "not allowed". It MUST also use "secret could not be read" when a vault that cannot be reached or does not exist looks the same as a permission failure, and MUST NOT then claim "vault could not be reached" or "not allowed". "Vault could not be reached" is only for a platform signal that specifically indicates that the vault cannot be reached or does not exist. The message MUST NOT include a secret value, a credential, or the platform's raw error text.
- **FR-006**: When every mapped secret has been read, the command MUST start the program in the current working directory, with the developer's existing environment values, and with each mapping applied for that program only. The environment variable name from the manifest receives that secret's current value, unchanged, including empty text. Two mappings that share one secret name MUST both receive that value. A mapped name MUST replace an existing value for the program when the machine treats the names as the same environment name. On Linux, that match is exact spelling. On Windows, that match follows Windows environment name matching. The command MUST NOT run the request through a shell and MUST NOT interpret shell syntax in the program name or arguments. On Windows, the command MUST start only a program the machine can run directly. A program name that resolves only to a `.cmd` or `.bat` file MUST fail as a start failure under FR-009.
- **FR-007**: When the developer's input, normal output, and error output are a terminal, the program MUST use that same terminal. When they are pipes, the program MUST use those same pipes. The command MUST NOT relay those streams, combine them, insert secret values into them, or record either stream in a file of its own. Any message Solo Dev Vault writes itself MUST go to the error stream only. When the program starts, Solo Dev Vault MUST write nothing of its own, before or after the start.
- **FR-008**: When the program starts, the command MUST wait until the program exits, including when the developer stops it the same way they would stop that program themselves. If the program handles that stop and keeps running, the command MUST NOT force it to end. The command's result MUST be the exit status the machine reports for that program. The command MUST NOT impose a time limit, MUST NOT report success when the reported status is not success, and MUST NOT report a result while the program is still running.
- **FR-009**: When the program cannot be started, the command MUST report on the error stream that the program could not be started and MUST NOT present an exit status for that program. The shell's process exit code MUST be 1. The message MAY include the program name. It MUST NOT include a secret value, any argument, or the machine's raw error text.
- **FR-010**: The command MUST NOT change the developer's shell environment or working directory. After success, a failure before start, a start failure, or a non-zero exit status, the shell's environment values and working directory MUST match what they were before the command.
- **FR-011**: The command MUST NOT place a secret value in the program name, the argument list, the shell, a file, a log, telemetry, exception text, or a diagnostic message. Arguments the developer already typed stay as given.
- **FR-012**: The command MUST NOT export values into the developer shell, write user-secrets, or persist the values after the program has exited.
- **FR-013**: Secret values in the program's environment are deliberate short-lived exposure, not secure storage and not invisible storage. While the program is running, anyone who can inspect that program's environment can read them. The product description of this command MUST state that the values are placed only in that environment for the life of the program, that inspection of that environment reveals them, that the shell is unchanged, and that Solo Dev Vault does not keep the values after the program exits.
- **FR-014**: The supported machines are Windows and Linux. WSL, a Dev Container, and a Codespace MUST be treated as Linux. The outcomes in FR-006 through FR-012 and FR-015 through FR-017 MUST hold on each.
- **FR-015**: When the command fails and the program does not start, the shell's process exit code MUST be 1. This includes a missing or rejected invocation, a missing or rejected manifest, a failed secret read, and a failure to start the program. The message MUST NOT describe that code as the program's exit status. When the program starts, the shell's process exit code MUST be the exit status the machine reports for that program, including 0 and 1. An interrupted vault wait is FR-017, not exit code 1.
- **FR-016**: The command MUST NOT impose a time limit on reading mapped secrets. It MUST wait until the platform succeeds or fails. Passing 30 seconds is not itself a failure, and MUST NOT be reported as "vault could not be reached" or "secret could not be read".
- **FR-017**: If the developer stops the command while it is still contacting the vault, the command MUST NOT catch that stop and MUST NOT replace the machine's interrupt status with exit code 1. The program MUST NOT start. The command MUST NOT write a secret value. The shell's result is the status the machine reports for that interrupted process.

### Key Entities

- **Run command**: `sv run`, one program name, and an ordered argument list. It contains no secret values.
- **Accepted manifest**: The `solo-vault.json` in the current directory that already satisfies the repository manifest rules: one vault name and one or more environment variable names mapped to secret names.
- **Mapped value**: The current secret text for one mapping, delivered only into the started program's environment under the environment variable name.
- **Child result**: The exit status of a program that actually started. That status is the command's result.
- **Command failure**: A completed command that failed and did not start the program. The shell exit code is 1. There is no program exit status. An interrupted vault wait is not a command failure.

### Canonical example

```json
{
  "vault": "mark-dev-secrets",
  "environment": {
    "FREEAGENT_CLIENT_ID": "freeagent-sandbox-client-id",
    "FREEAGENT_CLIENT_SECRET": "freeagent-sandbox-client-secret"
  }
}
```

For that file, the primary command is `sv run dotnet run`. The program receives the two current values as `FREEAGENT_CLIENT_ID` and `FREEAGENT_CLIENT_SECRET`. The typed command does not contain those values.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer who is already signed in, already allowed to read the two secrets in the canonical manifest, and already in that directory can run `sv run` with a program that checks those two environment values and receive that program's exit status. When the vault answers promptly and the program exits immediately, the command completes in under 30 seconds. That figure is a target for a prompt run, not a deadline. A slower platform response MUST NOT fail the command by itself.
- **SC-002**: In a set of one successful run, one non-zero exit, one start failure, one missing manifest, one rejected manifest, and one failed secret read, a person who sees only the shell, the typed command, Solo Dev Vault messages, and files Solo Dev Vault wrote cannot recover any secret value. Solo Dev Vault's own messages appear only on the error stream. The successful run and the non-zero exit add no Solo Dev Vault message. The successful program could read its values while it was running.
- **SC-003**: For every command whose program actually starts, the shell exit code is the status the machine reports for that program, including status 0 and a non-zero status. For every command that fails before the program starts, or whose program cannot be started, the shell exit code is 1 and that outcome is not presented as that program's exit status. If the developer stops the command while it is still contacting the vault, the shell sees the status the machine reports for that interrupted process.
- **SC-004**: For every completed command, the shell's environment values and working directory are unchanged.
- **SC-005**: A developer who reads the product description of this command can find the statement required by FR-013 without being told that environment values are secure or invisible storage.
- **SC-006**: The outcomes in SC-002, SC-003, and SC-004 hold on Windows and on Linux. A WSL session, a Dev Container, or a Codespace satisfies the Linux check.

## Assumptions

- This slice is roadmap entry R4. Parsing and rejecting a manifest is R1. Reading named secrets is R2. Starting one program with supplied environment values, leaving the parent shell unchanged, and returning the child exit status is R3. This command uses those outcomes; it does not change them. Installing `sv` on a fresh machine is R5.
- The happy path is the epic workflow: the developer is in the directory that contains `solo-vault.json`, has already signed in, and types `sv run` plus the program and arguments. Looking only in the current directory is the discovery rule. Walking parent directories, and choosing a profile, stay out of this slice.
- A missing `solo-vault.json` is a failed command here. In the manifest slice, that absence is "no manifest" rather than a rejected file. The difference is that this command was asked to run from a manifest, so absence is a reason not to start the program.
- An accepted manifest already has at least one mapping, one vault, and names that passed the manifest rules. This command does not invent a second schema.
- "Current value" means the value for a secret name when no version is requested. Older versions, certificates, and keys are out of scope. An empty current value is still a successful read.
- The read failure wording matches the required-secrets slice, including when the platform does not distinguish "no current value", "vault could not be reached", and "not allowed". A slow answer is not one of those failures. The command waits for the platform. A stop during that wait is the machine's interrupt result, not exit code 1.
- The developer does not need a new application, a new client secret, or a change to vault access when they can already read the mapped secrets.
- Which Azure cloud hosts the vault is the cloud the developer is already using for local Azure work. Sovereign-cloud selection is not a separate setting in this slice.
- Zero arguments after the program name is valid. The program still starts once the manifest has been accepted and the secrets have been read.
- The program is named as the developer would name it on that machine. Finding `dotnet` through the developer's existing environment is part of starting the program. On Windows, a name that resolves only to a `.cmd` or `.bat` file does not start.
- The child environment is visible to the program and to ordinary inspection of that program. That exposure is intentional and must stay written in this specification and in the product description (FR-013). It is not a promise that environment values are hidden.
- Contributor checks for a missing program, a rejected or missing manifest, an unchanged shell, and messages that omit values do not need a live vault. Confirming a live run needs a vault the developer can already access and is not required for every contributor check.
- This slice does not add `sv doctor`, `sv get`, `sv list`, `sv set`, `sv sync`, `sv env`, `sv init`, profiles, or vault discovery.
