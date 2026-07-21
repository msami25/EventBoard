# AI-Assisted File Storage Refactoring Review

## Objective and scope

Improve the clean-code quality, cancellation correctness, filesystem safety, and
test coverage of `FileStorageService` while preserving its validation rules,
magic-byte checks, GUID filenames, path-traversal defense, `/uploads/{filename}`
contract, result DTO, and normal controller/API behavior.

Included scope:

- `FileStorageService` and `IFileStorageService`;
- `FileValidator` only where cancellation must flow through validation;
- direct production callers and directly affected test doubles;
- focused `FileStorageServiceTests`;
- DI only if a storage-related dependency changes;
- assignment evidence and prompt documentation.

Intentionally excluded: unrelated controllers and controller behavior,
authentication, weather, frontend, Docker, database schema, and broad solution
refactoring.

## Baseline

- Original branch: `feature/gate-phase-8-documentation-evidence`
- Improved branch: `feature/clean-code-refactor-file-storage`
- Baseline SHA: `769eb9b0b984042ae49eb22d523342503de66301`
- Original source: `backend/Services/FileStorageService.cs`
- Preserved copy: `docs/refactoring/file-storage/FileStorageService.original.md`
- Baseline build: passed with 0 warnings and 0 errors.
- Baseline tests: 88 passed, 0 failed, 0 skipped. Four unrelated nullable
  warnings already existed in the test project.

## Initial focused review

| Issue and evidence | Category | Impact | Concrete plan | Status |
|---|---|---|---|---|
| The constructor assigns `environment` and `logger` without null guards. | Correctness | Misconfiguration fails later with a less useful null-reference error. | Use `ArgumentNullException.ThrowIfNull` before assignment. | Planned |
| `UploadFileAsync` validates, resolves paths, creates directories, names files, writes bytes, logs, and translates errors in one method. Numbered comments compensate for missing abstractions. | Clean code / readability | Mixed responsibilities make security-sensitive behavior harder to review and test. | Extract small, intention-revealing helpers while retaining one service and the same external result. | Planned |
| Web-root fallback and uploads-path construction appear independently in upload and delete paths. | DRY | Future path changes could diverge and weaken containment assumptions. | Resolve one canonical uploads directory through a shared helper. | Planned |
| The interface, validator, file copy, and direct callers do not pass a `CancellationToken`. The broad upload catch would also translate an `OperationCanceledException` into a normal failure. | Correctness | Aborted HTTP requests can continue reading/writing, and cancellation semantics are lost. | Add optional tokens through the interface, validator, implementation, callers, and test doubles; rethrow cancellation before the general catch. | Planned |
| Upload storage uses `FileMode.Create`. | Correctness / security | Although GUID collision is extremely unlikely, `Create` permits overwriting an existing path. | Use `FileMode.CreateNew`, preserving normal GUID naming behavior. | Planned |
| Deletion containment always uses `OrdinalIgnoreCase`. | Security / correctness | On case-sensitive systems a differently cased sibling path can be treated as the uploads directory. | Use OS-appropriate path comparison while retaining the canonical-prefix boundary check. | Planned |
| The only service test combines upload naming, physical storage, traversal defense, and deletion in one large test. | Testing / readability | One failure obscures the broken contract and many validation/fallback cases are uncharacterized. | Replace it with isolated temporary-directory tests for success, failures, fallback, blank deletion, traversal, and cleanup. | Planned |
| `FileValidator` is static and therefore tightly coupled to the service. | SOLID / testability | Validator failures cannot be injected without real form-file streams. | Defer a DI abstraction: characterization through real validation is valuable here, and adding an abstraction would enlarge the three-hour scope. | Deferred |
| `DeleteFileAsync` performs synchronous filesystem operations while returning `Task`. | Asynchronous design | The name can imply asynchronous I/O that does not exist. | Preserve for interface compatibility; keep `Task.CompletedTask` and document why `Task.Run` is inappropriate. | Deferred |

## Planned sequence

1. Commit this baseline evidence without production changes.
2. Add characterization tests that pass against the original implementation.
3. Commit the tests separately.
4. Refactor incrementally and run targeted plus full tests after meaningful
   changes.
5. Complete this review and the AI prompt log, run final validation, and commit
   the documentation.

## Test evidence

Characterization tests were added before any production refactor and executed
against the original `FileStorageService`:

- Targeted command: `dotnet test EventBoard.Tests/EventBoard.Tests.csproj --filter FullyQualifiedName~FileStorageServiceTests`
- Targeted result: 14 passed, 0 failed, 0 skipped.
- Full command: `dotnet test EventBoard.Tests/EventBoard.Tests.csproj`
- Full result: 101 passed, 0 failed, 0 skipped.

An initial test-fixture failure occurred because the traversal test attempted to
write its sentinel before creating its unique content-root directory. The
fixture was corrected without changing production code. A sandboxed full-suite
attempt also lacked permission for the Windows EventLog provider; rerunning the
same suite with host permissions passed. Neither failure represented an
application behavior change.

## Commit history

Commit hashes will be populated after each required focused commit.
