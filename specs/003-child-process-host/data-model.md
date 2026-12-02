# Data Model: Child Process Host

Entities for [spec.md](spec.md). The public shape is [contracts/library.md](contracts/library.md). Messages are [contracts/diagnostics.md](contracts/diagnostics.md).

This slice does not open `solo-vault.json`, does not read a vault, and does not persist a value. The value exists in the request and in the child environment for the lifetime of that process. It is not a field on the outcome.

## Run request

Input to one call. It is not stored on the host after the call returns.

| Field | Type | Rules |
| --- | --- | --- |
| `Program` | string | One program name. Null, empty, or whitespace only is a missing program. Any other spelling is kept, including spaces. It is not trimmed and it is not parsed as a shell command. |
| `Arguments` | ordered list of strings | Optional. Null is an empty list. An empty list still starts the program. A null entry is a start failure before `Process.Start`. Entries are not split on spaces or shell characters. |
| `Environment` | ordered list of assignments | Optional. Null is an empty list. Zero assignments is a valid request. |

Validation order, with no process started:

1. Program name missing or blank.
2. Environment name, for the first entry whose name is null or fails the naming rules.
3. Duplicate environment names, case-insensitive, for the first later name that collides with an earlier accepted name.

The first failing check is the only one reported.

## Environment assignment

One pair the caller asks the child to see. Present only on the request.

| Field | Type | Rules |
| --- | --- | --- |
| `Name` | string | Must pass the environment name rule before the child starts. The spelling is kept. |
| `Value` | string | Delivered unchanged when the machine accepts it, including empty text and text that contains newlines. Null is stored as empty text. A null character is a start failure and the child does not start. |

`ToString` and the debugger display do not include `Value`.

## Child run outcome

| Kind | Payload |
| --- | --- |
| Exited | The exit status the runtime reports. No failure. |
| Failed | No exit status. One run failure. |

There is no third state for "still running". The call returns only after a rejection, a start failure, or the child exiting.

## Run failure

| Field | Type | Rules |
| --- | --- | --- |
| `Kind` | closed enumeration | `Program`, `EnvironmentName`, `Duplicate`, or `StartFailed`. |
| `Message` | string | The fixed sentence for that kind. |
| `ProgramName` | string or absent | Set only for `StartFailed`, to the program name the caller supplied. Absent for a missing program. |
| `FirstEnvironmentName` | string or absent | Set only for `Duplicate`. The earlier spelling. |
| `SecondEnvironmentName` | string or absent | Set only for `Duplicate`. The later spelling. |

`Program` and `EnvironmentName` do not carry the rejected text. `Duplicate` carries the two names and no values. `StartFailed` carries no argument and no value.

## Name rules

The same environment-name rule as the repository manifest. The implementation calls the existing manifest name validator. No trimming. ASCII only.

| Item | Allowed | Length | Shape |
| --- | --- | --- | --- |
| Environment variable name | ASCII letters `A-Z` and `a-z`, digits `0-9`, underscores | 1 to 128 | Starts with a letter or an underscore. |

Case comparison for duplicates uses ordinal ignore-case on names that have already passed this rule. That is English ASCII case only, because no other letters remain.

## State transitions

```text
request
  -> program missing              (no process)
  -> environment name rejected    (no process)
  -> duplicate names              (no process)
  -> null character in a value    (no process, start failure)
  -> null argument                (no process, start failure)
  -> process start throws         (start failure, no exit status)
  -> process exits                (exit status)
```

A running child stays in the wait until it exits. A stop the child handles does not create a transition of its own.

## Relationships

- A run request has zero or more environment assignments.
- An exited outcome has an exit status and no failure.
- A failed outcome has one run failure and no exit status.
- The host does not retain the request, the assignments, or the process start info after it returns.
