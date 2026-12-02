# Contract: Child process diagnostics

Messages for [library.md](library.md). A failed `RunAsync` returns one `ChildRunFailure`. The message is chosen from this file and is not built from exception text.

## Kinds

| Kind | When | `ProgramName` | Environment names |
| --- | --- | --- | --- |
| `Program` | The program is null, empty, or whitespace only. | Absent | Absent |
| `EnvironmentName` | The program was accepted, and an environment name is null or fails the naming rules. | Absent | Absent |
| `Duplicate` | The program and every environment name were accepted, and two names match under ordinal ignore-case. | Absent | Both spellings, earlier then later |
| `StartFailed` | The request was accepted, and the program did not start or the exit status could not be read. | The caller's program name | Absent |

`Program`, `EnvironmentName`, and `Duplicate` are the only kinds that can be returned before a start attempt. `StartFailed` is the only kind that names the program.

A value that contains a null character, a null argument, a missing executable, a Windows `.cmd` or `.bat` file, and an environment block the machine rejects are all `StartFailed`.

## Messages

Each sentence is fixed. Substitute only text that the matching kind is allowed to carry.

| Kind | Message |
| --- | --- |
| `Program` | `The program is missing.` |
| `EnvironmentName` | `The environment name check failed.` |
| `Duplicate` | `The environment names '{first}' and '{second}' are duplicates.` |
| `StartFailed` | `The program '{program}' could not be started.` |

The program and environment-name sentences are the whole message. They do not gain a suffix that contains the rejected text, a list position, an argument, or a value.

The duplicate sentence contains the two spellings and the word `duplicates`. It does not contain a value.

The start sentence is built by concatenation. A program name that contains a brace or a quote must not cause a format exception. The sentence does not contain an argument, a value, a resolved path, or the runtime's error text.

## Platform signals

The host does not classify native error codes. After the request is accepted, every failure to start or to read an exit status is `StartFailed`.

| Signal | Kind |
| --- | --- |
| Program null, empty, or whitespace only | `Program` |
| Environment name null or rejected by the manifest environment-name rule | `EnvironmentName` |
| Two accepted names equal under ordinal ignore-case | `Duplicate` |
| Value contains `U+0000` | `StartFailed` |
| Argument list contains a null entry | `StartFailed` |
| `Process.Start` throws, including a missing file, a directory, a `.cmd` or `.bat` file, and an environment block the machine rejects | `StartFailed` |
| The wait throws, or `ExitCode` cannot be read after the wait | `StartFailed` |

## Leak rules

- Do not place a supplied value in `Message`, an exception, a log line, a file, or a test assertion message.
- A test that rejects an illegal name or a blank program supplies a sentinel in the bad input and asserts that the message does not contain that sentinel.
- A test that forces a start failure supplies a sentinel value and asserts that the message does not contain that sentinel. It may assert that the message contains the program name.
- A duplicate test asserts both environment names and asserts that neither supplied value appears.
- A test that simulates a platform failure does not assert runtime exception text.
