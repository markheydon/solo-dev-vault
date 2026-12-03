# Research: Repository Manifest

Phase 0 for [spec.md](spec.md). Every technical choice below is resolved. There is no remaining NEEDS CLARIFICATION item.

## Parser

**Decision:** Parse with `System.Text.Json.Utf8JsonReader` in one pass inside `src/SoloDevVault`. Set comment handling to disallow and do not allow trailing commas (the reader defaults). Detect duplicate property names with an ordinal set while reading each object, and emit our own diagnostic.

**Rationale:** The manifest rules are stricter than a normal deserialize. Only two properties are legal, duplicate keys are errors, and a rejection must not repeat the rejected text. On the installed runtime (`System.Text.Json` 10.0.15), `JsonDocumentOptions.AllowDuplicateProperties` defaults to true because the struct field is stored negated so the default value is true. With the default, a second `vault` or a second environment key is kept as the last value and the first is dropped. Setting the flag to false throws `JsonException` whose message includes the property name (`Duplicate property 'vault' encountered during deserialization.` and the same shape for an environment key). `JsonDocument.Parse` also rejects a leading UTF-8 BOM (`0xEF` is an invalid start of a value) and rejects comments and trailing commas. Those framework messages are the wrong surface for this slice. A reader pass can apply the spec and build diagnostics from fixed sentences.

**Alternatives considered:**

- `JsonDocument` with `AllowDuplicateProperties = false`, then discard `Exception.Message`. Less code, but duplicate detection depends on framework text, and the thrown message already contains the key.
- `JsonSerializer` into a DTO. Unknown properties and duplicate keys need extra converters, and the last-value-wins default conflicts with the spec.
- Newtonsoft.Json or a JSON Schema package. A new NuGet dependency is not justified for one object with two properties.

## Encoding, BOM, and size

**Decision:** Treat 64 KB as 65,536 bytes (`64 * 1024`). Reject a file only when its length is greater than 65,536. Measure the file length before reading it into a buffer. After a short read, if the buffer is still larger than 65,536, reject it and do not format the buffer. If the buffer starts with the UTF-8 BOM `EF BB BF`, remove those three bytes. If nothing remains, the result is empty. Decode the remaining bytes with `UTF8Encoding` constructed to throw on invalid bytes. A decoder failure is "not UTF-8". Only then run the JSON reader.

**Rationale:** The spec allows UTF-8 with or without a BOM, and it rejects other encodings without echoing contents. The installed `JsonDocument` parser does not accept a BOM, so the library must strip it first. A pre-check separates "not UTF-8" from "not a JSON object" without copying reader exception text. Checking length before a full read stops a pasted dump from being loaded. A file of exactly 65,536 bytes is not larger than 64 KB.

**Alternatives considered:**

- 64,000 decimal bytes. Rejected because KB in this limit means kibibytes, and the cap exists to refuse a dump, not to match a decimal marketing figure.
- Let `Utf8JsonReader` report bad bytes. The reader message names the offending byte and is a poorer match for the "do not echo contents" rule.
- Leave the BOM in place. The shared parser rejects it, which would turn a legal UTF-8 file into a false failure.

## Absence versus rejection

**Decision:** `ReadAsync` looks only at `{repositoryRoot}/solo-vault.json`. `FileNotFoundException` and `DirectoryNotFoundException` mean there is no manifest (`Absent`). `UnauthorizedAccessException` and other `IOException` values mean the supplied file could not be read (`Rejected`) with a fixed sentence and no file contents. `Parse` is for bytes the caller already supplied: empty, oversized, and non-UTF-8 input is `Rejected`. `Parse` has no absence result.

**Rationale:** Clarification on 2026-12-01: a missing file is not a failed check. A file that was supplied and is empty, unreadable, oversized, or not UTF-8 is still rejected. Discovery while running `sv run` is slice R4; this API still has to implement the R1 absence rule so later slices do not invent a second lookup.

**Alternatives considered:**

- Throw when the file is missing. That makes absence look like a broken manifest.
- Search parent directories or accept another filename. The spec forbids both.

## Names, case, and order

**Decision:** Validate the unescaped JSON string, with no trimming. Vault, secret, and environment rules are the character classes and lengths in the spec. Compare case conflicts by mapping ASCII `A-Z` to `a-z` only. Identical secret spellings may be shared. Preserve mapping order from the file. Fail on the first broken rule in the order in [contracts/diagnostics.md](contracts/diagnostics.md).

**Rationale:** The spec says spelling is significant, whitespace is not trimmed, and case conflicts use English ASCII letter case. `ToLowerInvariant` is the wrong tool because it is culture-aware. File order is the order a reviewer sees in the pull request, and `Utf8JsonReader` yields properties in that order (confirmed on a two-key object: `environment` then `vault`, and map keys `B` then `A`).

**Alternatives considered:**

- Accept any string that "looks like a name" and score entropy. The spec says a legal name is accepted and anything else is value-like. No scorer.
- Reject shared secret names. The spec allows them when the spelling is identical.
- Collect every violation. A second message is more likely to include a later secret name. One diagnostic is enough for the success criteria.

## Diagnostics

**Decision:** Return `ManifestOutcome.Rejected` with a `ManifestDiagnostic`. Do not throw for a rule failure. Build `Message` from a fixed sentence per rule. The only caller-supplied text that may be copied into the diagnostic is an environment variable name that has already passed its naming rule, and only on the rules that say so. Do not log the document. Catch reader failures at the boundary and replace them with the structural rule.

**Rationale:** On this runtime, duplicate-key exceptions embed the key, `GetString` on a number throws `InvalidOperationException` that names the JSON kind but not the number, and depth and trailing-comma failures name positions. None of those strings are safe to forward. A result object gives tests a stable rule and location without parsing prose for secrets. `OperationCanceledException` is not a manifest result and still propagates.

**Alternatives considered:**

- Throw `FormatException` or `JsonException`. Callers and test logs would surface framework text.
- Include the offending vault or secret text "because it is only a name". The spec requires the opposite for rejected text, including vault URLs and connection strings.

## Project shape and public API record

**Decision:** Ship the types in the existing `SoloDevVault` project under the `SoloDevVault.Manifest` namespace. Use records for the accepted manifest, each mapping, the outcome, and the diagnostic. One sealed reader type owns `ReadAsync` and `Parse`. No interface, no second project, and no CLI. The implementing change adds an Accepted ADR because this is the first public API of the library.

**Rationale:** Constitution principle IV and the implementation guardrails require the smallest structure that meets the spec. There is one implementation and no second host in this slice. `CONVENTIONS.md` already allows folders inside `src/SoloDevVault` and says a Cli/Core/Azure split is optional later. The csharp rule prefers records for immutable DTOs. The constitution requires an ADR for a public API change with the implementing change, not a new package or project.

**Alternatives considered:**

- Split `SoloDevVault.Core` now so the CLI can reference it later. Nothing in R1 needs a second assembly. R4 can move types if a real host boundary appears.
- Hide the parser as `internal` until the CLI exists. The slice's independent test is "check this file", and the test project already references the library as a public surface. Internal-only types would need `InternalsVisibleTo` for no product gain.
- Skip the ADR because the schema lives in the spec. The schema is specified. The ADR records the implementation choice (in-process reader, no Azure, absence versus rejection), which is the public API decision.

## Azure and tests

**Decision:** This slice does not reference `Azure.Security.KeyVault.Secrets`, `Azure.Identity`, or the Azure CLI. Tests call `Parse` with UTF-8 bytes and, for the file rules, a temporary directory. No NSubstitute.

**Rationale:** Constitution principle III. The spec says a check does not contact Azure and does not require the vault or the secrets to exist. The test project already has NSubstitute for later boundaries; this slice has no boundary to substitute.

**Alternatives considered:**

- A live "vault name exists" check. That is a later slice and would block CI on credentials.
