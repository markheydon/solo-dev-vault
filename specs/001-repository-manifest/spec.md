# Feature Specification: Repository Manifest

**Feature Branch**: `001-repository-manifest`

**Created**: 2026-12-01

**Status**: Draft

**Input**: User description: "Parent roadmap: `specs/sv-run-mvp/roadmap.md` → entry **R1**."

## Clarifications

### Session 2026-12-01

- Q: Which characters may appear in a vault name, a secret name, and an environment variable name? → A: ASCII only: English letters `A-Z` and `a-z`, digits `0-9`, plus the hyphen or underscore already allowed for that kind of name.
- Q: Should a vault name that contains two hyphens in a row be rejected? → A: Yes. Reject consecutive hyphens in a vault name. A secret name may still contain them.
- Q: Should two secret names that differ only by English letter case be rejected? → A: Yes. Reject the manifest when two secret names differ only by English ASCII letter case. Identical spellings may still be shared.
- Q: When the repository root has no `solo-vault.json`, is that a failed check? → A: No. A missing file means there is no manifest. Empty, unreadable, oversized, and non-UTF-8 files that were supplied are still rejected.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Commit a vault and name map (Priority: P1)

A developer adds one file at the root of a repository that states which Azure Key Vault to use and which environment variable names should be filled from which Key Vault secret names. A reviewer can read that file in a pull request and see that it contains names only.

**Why this priority**: Without a committed, reviewable map, later slices have nothing safe to discover. The file is the artefact that makes `git clone` enough to know which secrets a repository needs.

**Independent Test**: Create `solo-vault.json` with one vault name and two environment mappings, using the canonical example below. Confirm a reader can list the vault name and both mappings, and that the file text contains no secret values.

**Acceptance Scenarios**:

1. **Given** a repository with no manifest, **When** the developer adds `solo-vault.json` at the repository root using only a vault name and environment mappings, **Then** the file is a valid manifest and each environment variable name maps to exactly one secret name.
2. **Given** the canonical example in this specification, **When** the manifest is accepted, **Then** the vault name is `mark-dev-secrets` and the two FreeAgent environment variables map to `freeagent-sandbox-client-id` and `freeagent-sandbox-client-secret`.
3. **Given** a valid manifest, **When** a reviewer reads the committed file, **Then** they can account for every field as either the vault name or a name-to-name mapping.

---

### User Story 2 - Reject values and unsafe diagnostics (Priority: P1)

A developer, or a later Solo Dev Vault command, checks a manifest that is incomplete, malformed, or contains pasted credential-like text. The check fails with a message that tells them what rule broke and where, without repeating the rejected text.

**Why this priority**: The manifest is safe to commit only if value-like content is refused and diagnostics cannot become a second copy of a secret.

**Independent Test**: Feed manifests that contain a vault URL, a connection string, a token with punctuation, an underscore in a secret name, a second vault field, and a case-only duplicate environment variable name. Each is rejected. The rejection text does not contain the rejected field value.

**Acceptance Scenarios**:

1. **Given** a file whose vault entry is a URL, a resource id, or any text that is not a vault name, **When** the manifest is checked, **Then** it is rejected and the message does not include that text.
2. **Given** a mapping whose secret name contains characters other than ASCII letters, digits, and hyphens (for example a connection string, a JWT, or a value with `=`), **When** the manifest is checked, **Then** it is rejected as value-like content and the message does not include that secret name text.
3. **Given** an environment variable name that is not a simple name, **When** the manifest is checked, **Then** it is rejected and the message does not include that name.
4. **Given** a valid environment variable name whose secret name is not a legal secret name, **When** the manifest is checked, **Then** the message may name that environment variable and the broken rule, and it does not include the secret name text.
5. **Given** a file that is empty, larger than 64 KB, not UTF-8, not a JSON object, or that repeats a key, **When** the manifest is checked, **Then** it is rejected and the message does not include file contents.
6. **Given** any rejection, **When** the developer reads the message, **Then** it identifies the rule and the location (the vault field, the environment map, or a named environment variable when that name itself is legal) and omits the rest of the file.
7. **Given** a repository root with no `solo-vault.json`, **When** this slice is applied, **Then** there is no manifest and no rejection.

---

### User Story 3 - One vault, one shape (Priority: P2)

A developer tries to record two vaults, a profile layout, or resource tags in the same file. The file is rejected so the MVP contract stays a single vault and a single map.

**Why this priority**: Profiles and tags are later roadmap work. Accepting them now would let repositories depend on a shape this epic does not honour.

**Independent Test**: Add a `profiles` field, a tags field, or any property other than `vault` and `environment`. The manifest is rejected. A file with one vault and two variables that share one secret name is accepted. A file whose secret names differ only by English ASCII letter case is rejected.

**Acceptance Scenarios**:

1. **Given** a manifest that includes any property other than `vault` and `environment`, **When** it is checked, **Then** it is rejected.
2. **Given** two environment variables that name the same secret, **When** the manifest is checked, **Then** it is accepted.
3. **Given** `FOO` and `foo` in the same environment map, **When** the manifest is checked, **Then** it is rejected because the names differ only by English ASCII letter case.
4. **Given** secret names `Token` and `token` on two mappings whose environment variable names are legal, **When** the manifest is checked, **Then** it is rejected because the secret names differ only by English ASCII letter case. The message may name those environment variables and the broken rule, and it does not include either secret name.

---

### Edge Cases

- The repository root has no `solo-vault.json`. The repository has no manifest. That absence is not a rejection. This slice does not search other paths or invent a file.
- A supplied file cannot be read (for example, the process is not allowed to read it). It is rejected without echoing file contents. A missing file is not this case.
- The file is empty, is not a JSON object, is a JSON array, or includes comments or trailing commas. It is rejected without echoing file contents.
- `vault` or any mapping value is missing, null, a number, a boolean, an object, or an array. It is rejected without echoing that value.
- `environment` is missing, is not an object, or has no entries. It is rejected.
- A JSON object repeats a key. The manifest is rejected rather than keeping one of the values silently.
- Names differ only by leading or trailing whitespace, or contain spaces. They are rejected (whitespace is not trimmed).
- A name contains a character outside the ASCII set for that name (for example an accented letter or a digit that is not `0-9`). It is rejected.
- A secret name uses underscores. It is rejected, even though an environment variable name may use underscores.
- The vault name is shorter than 3 characters, longer than 24, starts or ends with a hyphen, contains consecutive hyphens, or contains characters other than ASCII letters, digits, and hyphens. It is rejected.
- A secret name contains consecutive hyphens, such as `freeagent--sandbox`. It is accepted when the rest of the secret-name rule passes.
- A secret name is longer than 127 characters, or an environment variable name is longer than 128 characters. It is rejected as value-like.
- The file is larger than 64 KB. It is rejected without echoing contents.
- The file is UTF-8 with or without a byte order mark. It is eligible for the checks above. Any other encoding is rejected without echoing contents.
- Two mappings may share a secret name when the spelling is identical. That is valid.
- Two secret names differ only by English ASCII letter case, such as `Token` and `token`. The manifest is rejected. The message may name the environment variables and does not include either secret name.
- Checking a manifest does not contact Azure, does not require the vault or the secrets to exist, and does not read secret values.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A repository manifest MUST be a single file named `solo-vault.json` committed at the repository root. No other filename or location is a manifest for this slice.
- **FR-002**: The file MUST be a JSON object whose only properties are `vault` and `environment`.
- **FR-003**: `vault` MUST be a text vault name that identifies exactly one Key Vault. It MUST NOT be a URL, a resource id, a connection string, a secret value, or a name that contains consecutive hyphens.
- **FR-004**: `environment` MUST be a JSON object with at least one entry. Each entry MUST map one environment variable name to one Key Vault secret name. The entry value MUST be the secret name, never the secret value.
- **FR-005**: The product MUST accept a manifest only when the vault name, every environment variable name, and every secret name satisfy the naming rules below.
- **FR-006**: A missing `solo-vault.json` MUST be treated as no manifest. That absence is not a rejection, and this slice MUST NOT search other paths or invent a file. When a file is supplied, the product MUST reject it if it is unreadable, empty, larger than 64 KB, not UTF-8, not a single JSON object, contains duplicate keys, or stores a non-text value in `vault` or in a mapping.
- **FR-007**: The product MUST treat text that fails the naming rules as value-like content and MUST reject the manifest. Extra properties MUST be rejected as well, including profile layouts and resource tags.
- **FR-008**: A rejection message MUST state the broken rule and the location. It MUST NOT include the rejected text, any other file contents, or any secret value. When an environment variable name has itself passed the naming rules, the message MAY include that name.
- **FR-009**: An accepted manifest MUST yield exactly one vault name and the declared mappings. Spelling MUST be preserved as written. Letter case of environment variable names and secret names MUST be significant except for the case-only conflicts in FR-010 and FR-013.
- **FR-010**: The product MUST reject the manifest when two environment variable names differ only by English ASCII letter case.
- **FR-011**: The product MUST allow more than one environment variable to reference the same secret name when the secret name spelling is identical.
- **FR-012**: Accepting or rejecting a manifest MUST NOT contact Azure, fetch or display secret values, change the developer shell, or write secrets into another file, log, or diagnostic.
- **FR-013**: The product MUST reject the manifest when two secret names differ only by English ASCII letter case. The rejection message MAY name the environment variables whose names passed the naming rules, and it MUST NOT include either secret name.

### Naming rules

These rules are the value-like check for this slice. Text that matches is a name. Text that does not match is rejected.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Vault name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 3 to 24 | Starts with a letter. Ends with a letter or a digit. No consecutive hyphens. |
| Secret name | ASCII letters `A-Z` and `a-z`, digits `0-9`, hyphens | 1 to 127 | No other characters. Consecutive hyphens and leading or trailing hyphens are allowed. |
| Environment variable name | ASCII letters `A-Z` and `a-z`, digits `0-9`, underscores | 1 to 128 | Starts with a letter or an underscore. |

Letters and digits in this table mean English ASCII only. Any other character, including a letter or digit from another writing system, is rejected. Case comparison for FR-010 and FR-013 uses English ASCII letter case only.

### Key Entities

- **Repository manifest**: The committed `solo-vault.json` document. It holds one vault name and one environment map, and nothing else.
- **Vault name**: The short name of the Azure Key Vault that later slices will read. It is not a secret.
- **Environment mapping**: A pair of names: the environment variable name the child process will need, and the Key Vault secret name that holds the value. The pair does not include the value.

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

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer who knows their vault name and secret names can write a valid two-mapping manifest in under 5 minutes, using only the fields in this specification.
- **SC-002**: In a pull request review, a reviewer can confirm from the file alone that it names one vault and maps names to names, without opening Key Vault or running an application.
- **SC-003**: For a prepared set of invalid manifests covering a vault URL, a connection string, a punctuated token, an over-long name, an extra property, an empty map, a case-only duplicate variable name, and a case-only duplicate secret name, every file is rejected.
- **SC-004**: For every rejection in that set, a reader who has not seen the file cannot recover the rejected text from the diagnostic.
- **SC-005**: For every accepted example in this specification, the result lists the same vault name and the same mappings the file declared, with no additional settings.

## Assumptions

- This slice is roadmap entry R1 only. Discovering the file while running a command, reading secrets, injecting a child process, and installing `sv` belong to later slices (R2 through R5). A missing `solo-vault.json` is no manifest for this slice, not a failed check. A file that was supplied and is empty, unreadable, larger than 64 KB, or not UTF-8 is still rejected.
- The filename `solo-vault.json` and the two-field JSON shape above are the schema decision this slice exists to make. The published illustration used the same fields; this specification makes that illustration the contract.
- The vault entry is the vault's short name as shown in Azure, not a URI. Developers who have a vault URI use the name segment from it. Which cloud hosts the vault is not recorded in the file. A vault name with consecutive hyphens is rejected because Azure Key Vault does not allow that shape. A secret name may contain consecutive hyphens.
- "Value-like content" means text that is not a legal vault name, secret name, or environment variable name under the rules above, plus any extra field. Legal names use English ASCII only. The product does not score how random a legal name looks. A legal secret name such as `winter-2024` is accepted because it is a name, not because it was proved to be non-secret.
- Whitespace is not trimmed. Duplicate JSON keys are an error, not a last-value-wins merge.
- A file larger than 64 KB is outside the manifest contract so a pasted dump is refused without being copied into diagnostics.
- One vault per file. Multi-profile layouts and resource tags stay deferred (roadmap R14 and the R1 boundary). Unknown fields are rejected so those future shapes are not silently ignored.
- The manifest does not prove that the signed-in user can read the vault, or that the secret names exist. Those checks are later slices. Azure Key Vault treats secret names as case-insensitive, so two secret names that differ only by English ASCII letter case are rejected here rather than stored as two mappings.
- Applications do not read this file at runtime. It is input to Solo Dev Vault, not to the child program.
