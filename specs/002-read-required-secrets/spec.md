# Feature Specification: Read Required Secrets

**Feature Branch**: `002-read-required-secrets`

**Created**: 2026-12-02

**Status**: Draft

**Input**: User description: "Parent roadmap: specs/sv-run-mvp/roadmap.md → entry R2."

## Clarifications

### Session 2026-12-02

- Q: If a request has no secret names, or a vault or secret name that breaks the naming rules, and the developer is also not signed in to Azure, which failure should Solo Dev Vault report? → A: Reject the empty list or illegal name first, with no sign-in check and no vault contact.
- Q: When a missing, disabled, or soft-deleted secret and a permission failure look the same to Solo Dev Vault, which cause should the message state? → A: State that the secret could not be read, and do not claim "no current value" or "not allowed".
- Q: When a request is rejected before sign-in and before vault contact, what should the message tell the developer? → A: Name the failed check (no secret names, vault name, or secret name) and do not include the rejected text.
- Q: When a vault that cannot be reached or does not exist looks the same as a permission failure, which cause should the message state? → A: State that the secret could not be read, and do not claim "vault could not be reached" or "not allowed".

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read the current values that were named (Priority: P1)

A developer who is already signed in to Azure asks Solo Dev Vault for the current values of specific secrets in one vault. They name the vault and the secret names. They receive those current values, in the order they asked, and no others.

**Why this priority**: The run workflow cannot put development credentials into a command until those values have been read. This slice is that read. It does not discover a manifest and it does not start the command.

**Independent Test**: Sign in as a developer who is already allowed to read two secrets in one vault. Ask for those two secret names. Confirm both current values come back in the requested order, and that no other secret in the vault is read.

**Acceptance Scenarios**:

1. **Given** a signed-in developer who can read `freeagent-sandbox-client-id` and `freeagent-sandbox-client-secret` in vault `mark-dev-secrets`, **When** they request those two names in that order, **Then** the result is the current value of each, in that order.
2. **Given** a request that names the same secret twice, **When** the read succeeds, **Then** both entries carry that secret's current value and the vault is not asked for any other name.
3. **Given** a current value that is empty or contains more than one line, **When** the read succeeds, **Then** the caller receives that text unchanged.
4. **Given** a successful read, **When** the developer looks at the parent shell, Solo Dev Vault messages, files, and command arguments, **Then** the secret values are not shown there.

---

### User Story 2 - Fail without revealing values (Priority: P1)

A read cannot be completed because the developer is not signed in, is not allowed, the vault cannot be reached, or a named secret has no current value. Solo Dev Vault reports that failure and returns no secret values at all.

**Why this priority**: A partial result or a raw platform error would copy secret material into the place the developer looks when something goes wrong.

**Independent Test**: Attempt a read for each blocked case: no sign-in, no permission, a secret with no current value, a vault that cannot be reached, a name that is not a legal secret name, and a request with no secret names. Each attempt fails. An empty list or an illegal name fails before any sign-in check, including when the developer is not signed in. That message names the failed check and does not include the rejected text. No secret value appears in the result or the message.

**Acceptance Scenarios**:

1. **Given** the developer has no usable Microsoft Entra sign-in for local Azure work, **When** they request a legal vault and secret name, **Then** the read fails, tells them they are not signed in, and returns no values.
2. **Given** the developer is signed in but is not allowed to read one requested secret, **When** the read runs, **Then** it fails, names that vault and that secret, states that they are not allowed, and returns no values, including values already retrieved for earlier names.
3. **Given** the platform specifically indicates that a requested secret is missing, disabled, or only recoverable as a deleted secret, **When** the read runs, **Then** it fails, names that vault and secret, states that there is no current value, and returns no values.
4. **Given** the platform specifically indicates that the vault cannot be reached or does not exist, **When** the read runs, **Then** it fails, names the vault, states that the vault could not be reached, and returns no values.
5. **Given** the platform does not distinguish a missing, disabled, or soft-deleted secret from a permission failure, **When** the read fails, **Then** the message says the secret could not be read and does not claim "no current value" or "not allowed".
6. **Given** any failure, **When** the developer reads the message, **Then** it does not include a secret value, a token, or the platform's raw error text. It may include the vault name and any secret name that passed the naming rules.
7. **Given** the platform does not distinguish a vault that cannot be reached or does not exist from a permission failure, **When** the read fails, **Then** the message says the secret could not be read and does not claim "vault could not be reached" or "not allowed".

---

### User Story 3 - Only the named secrets, as the developer (Priority: P2)

The same developer can read secrets with the Azure access they already have. Solo Dev Vault does not ask for a client secret of its own, does not list or change the vault, and does not treat a hosted application identity as a substitute for the developer being signed in.

**Why this priority**: The product promise is that `az login` (or an equivalent developer sign-in) is enough. A bootstrap secret, or a silent switch to a hosted identity, would break that promise.

**Independent Test**: Confirm a successful read works with the developer's existing sign-in and existing permission. Confirm the product has no setting for a Solo Dev Vault client secret. Confirm a request cannot list secrets, write a secret, or change who is allowed to read the vault.

**Acceptance Scenarios**:

1. **Given** a developer who can already read the named secrets in the Azure portal or with their existing Azure tools, **When** they request those names, **Then** the read uses that same identity and does not ask them to create an application or paste a client secret.
2. **Given** a machine that has a hosted application identity but the developer is not signed in, **When** they request a secret, **Then** the read fails as not signed in and does not use the hosted identity.
3. **Given** a successful or failed read, **When** the vault is inspected afterwards, **Then** the set of secrets, their values, and who can read them are unchanged by this slice.
4. **Given** a request for two secret names, **When** the read completes, **Then** the developer learns nothing about any other secret name in that vault.

---

### Edge Cases

- The request has a vault name but no secret names. It is rejected before any sign-in check and before any vault contact, even when the developer is not signed in. The message names that check as no secret names. No values are returned. If the vault name also breaks the naming rules, the message names the vault name check instead.
- The vault name or a secret name breaks the naming rules below (for example a vault URL, a connection string, an underscore in a secret name, or a name that is only whitespace). It is rejected before any sign-in check and before any vault contact, even when the developer is not signed in. The message names the failed check (vault name, or secret name) and does not include the rejected text. When both fail, the message names the vault name check. When more than one secret name fails, the message still only says secret name.
- The first secret can be read and a later secret cannot. The whole request fails and no values are returned.
- The same secret name appears twice. One current value is used for both entries. A failure for that name fails the whole request.
- The stored secret name differs only by English letter case from the requested spelling. The vault's own resolution applies. Diagnostics use the requested spelling, which already passed the naming rules.
- The current value is empty. The read succeeds and the caller receives empty text.
- The current value is longer than a typical password, up to the largest value the vault will return for that secret. The caller receives it unchanged, and it is still absent from messages and files.
- A specific secret version, a certificate, or a key is requested. This slice does not read those. Only the current secret value for a secret name is in scope.
- The developer signs in during a request that has already failed for lack of sign-in. That request stays failed. A new request can succeed.
- A missing, disabled, or soft-deleted secret looks the same as a permission failure. The message says the secret could not be read and does not claim "no current value" or "not allowed".
- A vault that cannot be reached or does not exist looks the same as a permission failure. The message says the secret could not be read and does not claim "vault could not be reached" or "not allowed".
- Checking names, or failing a request before contact, does not require a sign-in and does not require the vault to exist.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A read request MUST name exactly one vault and at least one secret name. The caller MUST supply those names. This slice MUST NOT search for `solo-vault.json`, start a program, change the parent shell, or write values into another file.
- **FR-002**: The product MUST accept a request only when it names at least one secret and the vault name and every secret name satisfy the naming rules below. Otherwise it MUST reject the request before any sign-in check and before contacting the vault, even when the developer is not signed in. The rejection MUST name exactly one failed check, using one of: vault name, no secret names, or secret name. It MUST choose the first of those that applies, in that order. It MUST NOT include the rejected text, a secret name, or a position in the list.
- **FR-003**: The product MUST read only the current value of each requested secret: the value the vault returns for that secret name when no version is requested. It MUST NOT list secrets, list versions, create, update, delete, or change access, and it MUST NOT read a secret that was not named in the request.
- **FR-004**: The product MUST perform the read as the developer's existing Microsoft Entra identity for local Azure work. It MUST NOT require a Solo Dev Vault application registration or a Solo Dev Vault client secret, and it MUST NOT store a new credential.
- **FR-005**: Access MUST be limited to the Azure permission that identity already has. This slice MUST NOT grant permission, create a vault, or change access policy.
- **FR-006**: A hosted application identity MUST NOT satisfy this slice. If the developer has no usable local sign-in, the read MUST fail as not signed in. That sign-in check MUST run only after FR-002 has accepted the request.
- **FR-007**: On success, the result MUST contain exactly one current value for each requested name, in request order. Names MUST keep the spelling the caller supplied. When the same secret name appears more than once, each entry MUST carry that same current value.
- **FR-008**: A current value MUST be delivered unchanged to the caller of this slice, including empty text. The product MUST NOT place that value in the parent shell, command arguments, files, logs, telemetry, exception text, or diagnostic messages.
- **FR-009**: If any requested secret cannot be read, the product MUST return no values from that request. It MUST stop at the first failure in request order. The message MUST name the vault. When the failing secret name passed the naming rules, the message MUST name that secret. The message MUST state one of: not signed in, not allowed, no current value, vault could not be reached, or secret could not be read. It MUST use "secret could not be read" when a missing, disabled, or soft-deleted secret and a permission failure look the same, and MUST NOT then claim "no current value" or "not allowed". It MUST also use "secret could not be read" when a vault that cannot be reached or does not exist looks the same as a permission failure, and MUST NOT then claim "vault could not be reached" or "not allowed". "Vault could not be reached" is only for a platform signal that specifically indicates that the vault cannot be reached or does not exist. It MUST NOT include a secret value, a credential, or the platform's raw error text.
- **FR-010**: When the platform specifically indicates that a secret is missing, disabled, or soft-deleted, the product MUST treat it as no current value. This slice MUST NOT return an older version instead. When that state and a permission failure look the same, FR-009 applies.
- **FR-011**: This slice MUST NOT display secret values as part of completing the read. Handing the values to the caller is the success result. Putting those values into a child process belongs to a later slice.

### Naming rules

These are the same vault and secret name rules as the repository manifest. Text that matches is a name. Text that does not match is rejected before any vault contact.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Vault name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 3 to 24 | Starts with a letter. Ends with a letter or a digit. No consecutive hyphens. |
| Secret name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 1 to 127 | No other characters. Consecutive hyphens and leading or trailing hyphens are allowed. |

Letters and digits in this table mean English ASCII only.

### Key Entities

- **Read request**: One vault name and an ordered list of one or more secret names. It contains no secret values.
- **Current secret value**: The text the vault returns for one secret name when no version is requested. It exists only as the result of a successful read.
- **Read failure**: A completed request that returned no values, with a cause the developer can act on and with names only.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer who is already signed in and already allowed to read two named secrets can obtain both current values, in the requested order, in one request. When the vault answers promptly, that request completes in under 30 seconds.
- **SC-002**: In a set of one successful read and the blocked cases in the independent test for User Story 2, a person who sees only Solo Dev Vault messages, files, command arguments, and the parent shell cannot recover any secret value.
- **SC-003**: For every request in which at least one named secret cannot be read, the caller receives zero secret values.
- **SC-004**: In a review of a successful read of two named secrets, an observer can confirm that no other secret was read and that the vault's secrets, values, and access are unchanged.
- **SC-005**: A developer who already has Azure access does not need a new application, a new client secret, or a change to vault access in order to complete a successful read of secrets they can already read.

## Assumptions

- This slice is roadmap entry R2 only. Parsing `solo-vault.json` is R1. Starting a child process is R3. Discovering the manifest, fetching, injecting, and returning the child exit code is R4. Installing `sv` is R5. Listing, setting, access changes, vault creation, and managed identity for hosted applications stay deferred.
- The caller of this slice supplies a vault name and secret names. Those names are expected to come from an accepted manifest, but this slice does not open the file. A missing manifest is not a result this slice produces.
- "Current value" means the value returned for a secret name when the caller does not ask for a version. Older versions, certificates, and keys are out of scope.
- The vault is identified by its short name, as in the manifest. Which Azure cloud hosts it is the cloud the developer is already using for local Azure work. Sovereign-cloud selection is not a separate setting in this slice.
- The supported sign-in is the developer's Microsoft Entra identity for local development, the same kind of sign-in the MVP workflow already requires before a run. How that sign-in is located on the machine is a planning choice, provided FR-004 and FR-006 hold.
- Azure permission the developer already holds is sufficient. This slice does not name or assign roles.
- An empty current value is a successful read. Trimming values would change the secret.
- "No current value" is used only when the platform specifically indicates that the secret is missing, disabled, or soft-deleted. When that state and a permission failure look the same, the message says the secret could not be read.
- "Vault could not be reached" is used only when the platform specifically indicates that the vault cannot be reached or does not exist. When that state and a permission failure look the same, the message says the secret could not be read.
- Failing the whole request when one name fails matches "required secrets": a later step must not run with a subset.
- Contributor checks that cover illegal names, an empty request, and messages that omit values do not need a live vault. Confirming a live read needs a vault the developer can already access and is not required for every contributor check.
- Secret values are not written to git, configuration, or diagnostics by this slice. The caller is trusted to hold the values in memory until a later slice places them only in a child process.
