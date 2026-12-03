# Feature Specification: Install `sv`

**Feature Branch**: `005-install-sv`

**Created**: 2026-12-02

**Status**: Draft

**Input**: User description: "Parent roadmap: specs/sv-run-mvp/roadmap.md → entry R5."

## Clarifications

### Session 2026-12-02

- Q: If Azure CLI or git is missing, should the install of `sv` still succeed? → A: Install succeeds. The guide may still name Azure CLI and git for the later clone and sign-in steps, and their absence does not fail install.
- Q: If the .NET SDK is missing, should installing `sv` still succeed? → A: Install succeeds with no .NET SDK. `sv --version` works, and the SDK is only needed later for `sv run dotnet run`.
- Q: On a Linux Dev Container or Codespace that uses an Arm processor, and has no .NET SDK, must the published install still make `sv --version` work? → A: Yes on Linux Arm and on Windows Arm.
- Q: Before a new terminal is allowed to start `sv`, must install reject a release that does not match a published checksum? → A: Install succeeds only when the obtained release matches a published checksum. A mismatch fails and does not leave a new `sv`.
- Q: If a newer `sv` is already installed, can the published steps put an older release back? → A: No. The published steps always install the current release. They cannot put an older release back.
- Q: What must already be on a fresh machine before the published `sv` install steps are allowed to succeed? → A: A normal shell and a network connection are enough. No extra tool is required, and a missing-tool failure is not part of this slice.
- Q: When the published steps install the current release, which release is that? → A: The newest finished release only. Previews and drafts are ignored.
- Q: If the machine has no network connection, do the published removal steps still succeed? → A: Yes. Removal succeeds with no network, whether `sv` is installed or already absent.
- Q: After the published removal steps, if another program named `sv` was already on the machine, must a new terminal be unable to start any `sv`? → A: No. Removal removes only this published install. Another program named `sv` may still start.
- Q: If the published removal steps are interrupted before they finish, what does a new terminal start? → A: The previous good install still starts. Unfinished removal does not leave a broken `sv`.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Install `sv` and run it by name (Priority: P1)

A developer on a fresh supported machine follows the published install steps. They do not clone the Solo Dev Vault source. In a new terminal they can start `sv` by typing `sv`. They can then use the already specified `sv run` workflow in an application repository.

**Why this priority**: The epic is only proved when a new machine can run `sv run` after install, without a source checkout and without copying secrets from notes.

**Independent Test**: On a machine where `sv` is not already available and the .NET SDK is not installed, follow only the published install steps. Open a new terminal and run `sv --version`. It prints a release identity and exits successfully. In a separate application repository that already has an accepted manifest and a .NET SDK, `sv run` is available by name and follows the existing `sv run` rules.

**Acceptance Scenarios**:

1. **Given** a fresh supported environment where `sv` cannot be started by name, **When** the developer completes the published install steps, **Then** a new terminal can start `sv` by name with no path to a Solo Dev Vault source checkout.
2. **Given** a successful install on a machine with no .NET SDK, **When** the developer runs `sv --version`, **Then** they can read which release is installed, the command exits successfully, and it does not ask for a manifest, a .NET SDK, or an Azure sign-in.
3. **Given** a successful install and an application repository with an accepted manifest, **When** the developer runs `sv run` with a program and arguments, **Then** the outcome matches the existing `sv run` specification, including child-only secret exposure and an unchanged shell.
4. **Given** the published getting-started instructions, **When** a new developer reads them, **Then** those instructions include the install steps for each supported environment and the clone, sign-in, and `sv run` sequence, and they do not tell the adopter to clone Solo Dev Vault in order to obtain `sv`.

---

### User Story 2 - Install stays away from secrets, and a failed install stays clean (Priority: P1)

Install, a release check, and removal do not read or write secret values and do not change the application repository. If install cannot finish, the developer is told why, and a new terminal does not gain a broken `sv`.

**Why this priority**: A distribution step that fetches secrets, or that leaves a command which looks installed but cannot run, would undermine the product.

**Independent Test**: Run install while signed out of Azure, with no application repository open. Confirm success, and confirm the transcript names neither a vault nor a secret. Repeat with the .NET SDK missing, with Azure CLI missing, and with git missing. Each of those still succeeds, and a new terminal can start `sv`. Repeat with the release unavailable, and with a release that does not match its published checksum. Each of those failed attempts explains the block, and a new terminal does not start a new `sv` from that attempt.

**Acceptance Scenarios**:

1. **Given** the developer is not signed in to Azure, **When** they install `sv`, **Then** install still succeeds and does not contact a vault.
2. **Given** any install, release check, bare `sv`, unknown command, or removal, **When** the developer reads the transcript and the shell, **Then** no secret value, token, vault name, or secret name appears, and no application repository file or git state changes.
3. **Given** the release cannot be obtained, or the obtained release does not match its published checksum, **When** the install attempt ends, **Then** it fails, the message says which block applied, a checksum failure says that the checksum check failed, and a new terminal does not gain a working `sv` from that attempt.
4. **Given** an install attempt fails after a previous good install, **When** the developer opens a new terminal, **Then** the previous good `sv` is still the one that starts, and it still reports the previous release.
5. **Given** the .NET SDK is missing, Azure CLI is missing, or git is missing, **When** the developer installs `sv`, **Then** install succeeds, does not contact a vault, and a new terminal can run `sv --version` without an Azure sign-in and without a .NET SDK.

---

### User Story 3 - The same outcome on each supported machine (Priority: P2)

A developer can install `sv` on Windows, in WSL, in a Dev Container, and in a Codespace. Each environment needs its own install. Opening a repository does not install `sv` by itself, and a Codespace does not need a prebuild that already contains `sv`.

**Why this priority**: The epic's success criterion names those machines. An install that only works on one of them does not meet it.

**Independent Test**: Install on Windows and, separately, in a Linux environment that is WSL, a Dev Container, or a Codespace. Repeat on 64-bit Intel/AMD and on 64-bit Arm, with no .NET SDK. A new terminal in the environment just installed can run `sv --version`. A new terminal in an environment that was not installed still cannot. Create a Codespace without a Solo Dev Vault prebuild and confirm the documented install works there. Rebuild a Dev Container and confirm `sv` is absent until install is repeated.

**Acceptance Scenarios**:

1. **Given** a fresh Windows environment and a fresh Linux environment, on 64-bit Intel/AMD and on 64-bit Arm, with no .NET SDK, **When** the developer follows the published steps in each, **Then** a new terminal in each can start `sv` by name.
2. **Given** `sv` was installed only on Windows, **When** the developer opens a new WSL terminal, **Then** that terminal cannot start the Windows install by typing `sv`.
3. **Given** a fresh Dev Container or a fresh Codespace, **When** the developer has not run the install steps, **Then** `sv` is not available, including when the application repository is opened.
4. **Given** a Codespace created without a prebuild that already contains `sv`, **When** the developer follows the published install steps inside it, **Then** a new terminal in that Codespace can start `sv` by name.
5. **Given** `sv` was installed inside a Dev Container, **When** that container is rebuilt, **Then** `sv` is not available until the developer installs it again.

---

### User Story 4 - See the release, replace it, and remove it (Priority: P2)

The developer can see which release a new terminal runs, replace it with the newest finished release, and remove it. They cannot choose an older finished release, a preview, or a draft. They do not edit shell startup files by hand.

**Why this priority**: Distribution is incomplete if the developer cannot tell what they installed or cannot get it off the machine.

**Independent Test**: Install a finished release, read `sv --version`, install the newest finished release when it is newer, and confirm a new terminal reports that newer identity. Confirm the published steps do not offer an older finished release, a preview, or a draft. Where a preview or a draft is what currently starts, confirm the steps replace it with the newest finished release. Follow the published removal steps with no network connection and confirm a new terminal can no longer start that installed `sv`. Repeat that removal when this install is already absent and confirm it succeeds offline and says that `sv` was not installed. Where another program named `sv` is also present, confirm removal removes only this published install and leaves the other program in place. Interrupt removal before it finishes and confirm the previous good install still starts and is not broken.

**Acceptance Scenarios**:

1. **Given** `sv` is installed, **When** the developer repeats the published install for the same release, **Then** the attempt succeeds and a new terminal still reports that release.
2. **Given** the newest finished release is newer than the installed finished one, **When** the developer repeats those steps, **Then** a new terminal reports that finished release and does not keep running the older one.
3. **Given** a newer finished `sv` is already installed, **When** the developer follows the published install steps, **Then** those steps do not put an older finished release back, and a new terminal still reports that newer finished release.
4. **Given** this published install is the `sv` a new terminal starts, no other program named `sv` would then start, and the machine has no network connection, **When** the developer follows the published removal steps, **Then** the attempt succeeds and a new terminal cannot start `sv` by name.
5. **Given** this published install is already absent and the machine has no network connection, **When** the developer follows the published removal steps, **Then** the attempt completes successfully, says that `sv` was not installed, and it does not remove any other program named `sv`.
6. **Given** the published install and removal steps, **When** the developer follows them, **Then** they do not hand-edit shell startup files and do not need administrator rights.
7. **Given** the `sv` a new terminal starts is a preview or a draft, and a finished release exists, **When** the developer follows the published install steps, **Then** a new terminal starts the newest finished release.
8. **Given** another program named `sv` is also on the machine, including a Solo Dev Vault source checkout, **When** the developer follows the published removal steps, **Then** the attempt succeeds, this published install is gone, and that other program may still start.
9. **Given** a good published install, **When** the published removal steps are interrupted before they finish, **Then** a new terminal still starts that previous good install, it is not broken, and another program named `sv` is not removed.

---

### Edge Cases

- The terminal that was already open during install may not see `sv` yet. Success is judged in a new terminal. The published steps say that.
- Windows and WSL are separate environments. An install in one does not satisfy the other. A 64-bit Intel/AMD install does not satisfy a 64-bit Arm environment, and a 64-bit Arm install does not satisfy a 64-bit Intel/AMD environment.
- A Dev Container rebuild or a new Codespace created from scratch does not keep a previous install. Per-repository automatic install and Codespaces prebuilds are out of this slice, so the developer installs again.
- Opening an application repository, trusting a workspace, or starting a container does not install `sv`.
- A name `sv` already exists from something other than Solo Dev Vault. After a successful install, the `sv` a new terminal starts is this release. If the install cannot make that true, it fails and says the name is already taken, and it does not claim success. Removal removes only the `sv` placed by this published install. It does not remove that other program, and that other program may still start.
- Install is interrupted, the release cannot be obtained, or the obtained release does not match its published checksum. No new `sv` from that attempt appears in a new terminal. An older successful install, if there was one, still starts.
- Removal is interrupted before it finishes. The previous good install still starts and is not broken. Another program named `sv` is not removed.
- The developer is signed out, has no manifest, and has no application repository. Install, `sv --version`, and removal still behave as specified and do not contact a vault.
- `sv` with no further words, or a word that is not `run` and not `--version`, does not start a program, does not look for a manifest, and does not contact a vault.
- `sv run` with no program, a rejected manifest, or a failed secret read still follows the existing `sv run` specification. This slice does not add a second set of run rules.
- The developer asks install to add the .NET SDK, Azure CLI, git, another install tool, a per-repository automatic install, or a Codespaces prebuild. Those are outside this slice. A normal shell and a network connection are enough. A missing extra tool is not a failure of this slice. The guide names the .NET SDK for the later `sv run dotnet run` example, and names Azure CLI and git for the later clone and sign-in sequence. Missing any of those three does not fail install, and `sv --version` still works.
- A contributor can still run from a Solo Dev Vault source checkout. That path stays documented for contributors and is not the adopter install. Removal of the published install does not remove that source checkout, and a new terminal may still start `sv` from it.
- The developer wants an older finished release, a preview, or a draft. The published steps do not offer those, and they do not put an older finished release back. A preview or a draft that already starts is replaced by the newest finished release. If no finished release exists, install fails because the release cannot be obtained. Removal is how this published install leaves the machine. Removal does not need a network connection, whether this install is present or already absent. It does not remove another program named `sv`.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The product MUST provide published install steps that, on a fresh supported environment, make `sv` startable by name in a new terminal. The developer MUST NOT need a Solo Dev Vault source checkout, a hand-edited shell startup file, or administrator rights.
- **FR-002**: The supported environments are Windows, WSL, a Dev Container, and a Codespace. WSL, a Dev Container, and a Codespace are Linux environments for this slice. Each of Windows and Linux includes 64-bit Intel/AMD and 64-bit Arm. `sv --version` MUST succeed on each of those four combinations when the .NET SDK is not installed. Install for one operating system or processor type MUST NOT by itself make `sv` startable on another. A Dev Container rebuild MUST NOT keep the previous install.
- **FR-003**: Opening a repository, starting a Dev Container, or creating a Codespace MUST NOT install `sv` by itself. This slice MUST NOT require a per-repository automatic install or a Codespaces prebuild that already contains `sv`. The published steps MUST be enough inside a fresh Dev Container and inside a fresh Codespace.
- **FR-004**: After a successful install, `sv --version` MUST write a human-readable release identity to the normal output, exit successfully, and MUST NOT look for a manifest, start a program, or contact Azure. It MUST do this when the .NET SDK is not installed.
- **FR-005**: `sv` with no further words MUST write a short message to the error stream that names Solo Dev Vault, `sv run`, and `sv --version`, and MUST exit unsuccessfully. It MUST NOT look for a manifest, start a program, or contact Azure.
- **FR-006**: An invocation other than `sv`, `sv --version`, and `sv run` plus its existing arguments MUST fail on the error stream, say that the command is not part of this install, and MUST NOT look for a manifest, start a program, or contact Azure. `sv run` MUST keep the behaviour already specified for that command.
- **FR-007**: Install, release check, bare `sv`, unknown command, and removal MUST NOT read or write a secret value, MUST NOT contact a vault, MUST NOT require an Azure sign-in, and MUST NOT change application repository files or git state. Their messages MUST NOT include a secret value, a token, a vault name, or a secret name.
- **FR-008**: A normal shell and a network connection are the only conditions the published install steps require. This slice has no further install-step tool, and a missing extra tool is not a failure of this slice. On supported Linux install targets, a new terminal is assumed to include `$HOME/.local/bin` on `PATH` as in a typical user session; when it does not, install MUST fail with the published install contract message and MUST NOT count that as a missing-tool failure. The .NET SDK, Azure CLI, and git are not required for install. The SDK is required only for the later `sv run dotnet run` example. Azure CLI and git are required only for the later clone and sign-in sequence. Absence of any of those three MUST NOT fail install and MUST NOT prevent `sv --version`. Failing to obtain the release MUST fail the attempt and say that the release cannot be obtained. The obtained release MUST match a published checksum before install can succeed. A missing published checksum, or a mismatch, MUST fail as a release that cannot be obtained, MUST say that the checksum check failed, and MUST NOT leave a new `sv`. A failed attempt MUST NOT leave a new `sv` that a new terminal will start. If a previous install was already good, that previous release MUST remain the one a new terminal starts.
- **FR-009**: If the name `sv` is already taken by something other than this product and the install cannot make a new terminal start this release, the install MUST fail, say the name is already taken, and MUST NOT report success.
- **FR-010**: The published install steps MUST always install the current release (checksum and obtain-release failures remain as in FR-008). The current release is the newest finished release. Previews and drafts are not the current release and MUST NOT be offered or installed. If no finished release exists, install MUST fail because the release cannot be obtained. The steps MUST NOT put an older finished release back when a newer finished `sv` is already installed. Repeating the steps for the same finished release MUST succeed and leave that release in place. When the newest finished release is newer than the installed finished one, repeating the steps MUST make a new terminal start that finished release. When the `sv` that starts is a preview or a draft and a finished release exists, repeating the steps MUST make a new terminal start the newest finished release.
- **FR-011**: The published removal steps MUST remove only the `sv` placed by this product's published install. When that install is the `sv` a new terminal starts, and no other program named `sv` would then start, a new terminal MUST be unable to start `sv`. If another program named `sv` is already on the machine, including a Solo Dev Vault source checkout, removal MUST succeed, MUST NOT remove that other program, and a new terminal MAY still start that other program. If this published install is already absent, removal MUST complete successfully and say that it was not installed. Removal MUST succeed with no network connection, whether this install is present or already absent. Removal MUST NOT require a hand-edited shell startup file or administrator rights. If removal is interrupted before it finishes, the previous good install MUST still start, removal MUST NOT leave a broken `sv`, and it MUST NOT remove another program named `sv`.
- **FR-012**: The published getting-started instructions MUST include the install steps for each supported environment and the clone, sign-in, and `sv run` sequence. They MUST NOT tell an adopter to clone Solo Dev Vault in order to obtain `sv`. The contributor instructions for running from a source checkout MUST remain available and MUST say they are for contributors.

### Key Entities

- **Supported environment**: One of Windows, WSL, a Dev Container, or a Codespace, as a separate install target, on 64-bit Intel/AMD or 64-bit Arm. WSL, a Dev Container, and a Codespace use the Linux build for that processor type.
- **Installed command**: The `sv` a new terminal starts by name after a successful install in that environment. It is not a path into a Solo Dev Vault source checkout. Removal removes this command only.
- **Release identity**: The human-readable text `sv --version` prints so the developer can tell one published release from another, including a finished release from a preview or a draft.
- **Current release**: The newest finished published release. Previews and drafts are not the current release.
- **Published steps**: The adopter-facing install, upgrade, and removal instructions. The install steps require a normal shell and a network connection, and no further install-step tool. The removal steps require a normal shell and do not require a network connection. The .NET SDK is named only for the later `sv run dotnet run` example. Azure CLI and git are named only for the later clone and sign-in sequence.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On a fresh supported environment with a normal shell and a normal network connection, a developer who follows only the published install steps can run `sv --version` successfully in a new terminal within 10 minutes, without cloning Solo Dev Vault, without administrator rights, without an extra install tool, and without the .NET SDK, Azure CLI, or git.
- **SC-002**: In a trial of one successful install while signed out, one successful install with the .NET SDK, Azure CLI, or git missing, one same-release reinstall, one failed attempt where the release cannot be obtained, and one failed attempt where the obtained release does not match its published checksum, a person who sees the transcripts, the shell, and the application repository cannot find a secret value, a vault name, or a secret name. The two failures do not add a new `sv` in a new terminal. The checksum failure says that the checksum check failed.
- **SC-003**: After a successful install, a developer who is already allowed to use an accepted manifest can complete the epic sequence (clone, sign in, `sv run` with the program they intended) and get the outcomes already required for `sv run`. The shell after that command matches the shell from before it.
- **SC-004**: The install outcome in SC-001 holds on Windows and on Linux, for both 64-bit Intel/AMD and 64-bit Arm, with no .NET SDK. A WSL session, a Dev Container, or a Codespace satisfies the Linux check for its processor type. An install performed in only one of Windows or WSL, or for only one processor type, leaves the others unable to start `sv` by name.
- **SC-005**: Creating a Codespace without a Solo Dev Vault prebuild, and opening a repository in a fresh Dev Container, leaves `sv` unavailable until the published steps are run there. After those steps, a new terminal in that environment can run `sv --version`. After a Dev Container rebuild, `sv` is unavailable until install is repeated.
- **SC-006**: After the published steps install a newer finished release, a new terminal's `sv --version` shows that finished release. Those steps do not install a preview or a draft, and they do not put an older finished release back. A preview or a draft that already starts is replaced by the newest finished release. After the published removal steps, including with no network connection, that published install is gone. When it was the only `sv`, a new terminal cannot start `sv` by name. Another program named `sv` may still start, and removal does not remove it. The same offline removal succeeds when this install is already absent and says that it was not installed. If removal is interrupted before it finishes, the previous good install still starts and is not broken. A developer reading the published getting-started instructions can find install steps for every supported environment without being sent to clone Solo Dev Vault.

## Assumptions

- This slice is roadmap entry R5. It distributes the `sv` command from R4. It does not change manifest rules, secret reads, child-process rules, or `sv run` outcomes.
- One published install method is enough. A normal shell and a network connection are enough for those steps. No extra install tool is required, and a missing extra tool is not a failure of this slice. Install accepts a release only when it matches a published checksum. A missing checksum or a mismatch fails and does not leave a new `sv`. The .NET SDK, Azure CLI, and git are not installed by this slice, and their absence does not fail install. `sv --version` works without the SDK. The SDK remains a prerequisite of the later `sv run dotnet run` example. Azure CLI and git remain prerequisites of the later clone and sign-in sequence.
- Install is for the current user in that environment. It does not need administrator rights and does not install for every account on the machine.
- The developer judges success in a new terminal. The terminal that was open during install is not the proof.
- Windows and WSL are always separate installs. A Dev Container and a Codespace are separate from the host. Rebuilds and brand-new Codespaces need install again because per-repository automatic install and Codespaces prebuilds are deferred.
- Supported processors are 64-bit Intel/AMD and 64-bit Arm, on both Windows and Linux. 32-bit environments are out of this slice. The published steps for a machine install the build for that operating system and processor type.
- There is no silent background update. The published steps always install the newest finished release. Previews and drafts are ignored. The developer gets that finished release only by repeating those steps. The steps cannot put an older finished release back. A preview or a draft that already starts is replaced by the newest finished release.
- Removal uses only what is already on the machine. It does not need a network connection. It removes only the `sv` placed by this published install. It succeeds when that install is present and when it is already absent. Another program named `sv`, including a contributor source checkout, may still start. If removal is interrupted before it finishes, the previous good install still starts and is not broken.
- `sv --version`, bare `sv`, and unknown commands exist so the developer can confirm the install without a manifest and so this install does not pretend to provide later commands such as doctor, init, or env.
- macOS, package-manager catalogues beyond the one published method, and install of the .NET SDK, Azure CLI, or git are out of this slice.
- Contributor checks for install failure, removal, release identity, and an unchanged application repository do not need a live vault. Confirming a live `sv run` after install is the epic workflow and is not required for every contributor check.
