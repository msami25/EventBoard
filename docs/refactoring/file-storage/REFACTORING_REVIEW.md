# AI-Assisted File Storage Refactoring Review

## Assignment objective

Improve the clean-code quality, cancellation correctness, filesystem safety, and
test coverage of the existing `FileStorageService` while preserving observable
normal behavior. The refactor deliberately remains small enough for a focused
review rather than redesigning the entire solution.

## Scope

Included:

- `backend/Services/FileStorageService.cs`;
- `backend/Interfaces/IFileStorageService.cs`;
- cancellation support in `backend/Utilities/FileValidator.cs`;
- the two direct production callers in `EventCreationService` and
  `EventsController`;
- affected test doubles and focused storage tests;
- refactoring and AI-prompt documentation.

Intentionally excluded:

- unrelated controller behavior, authentication, weather, frontend, Docker,
  database schema, DTO shape, and API routes;
- replacement of all static filesystem APIs;
- a repository, mediator, third-party filesystem library, or broad validation
  rewrite.

## Baseline and code locations

- Original branch: `feature/gate-phase-8-documentation-evidence`
- Improved branch: `feature/clean-code-refactor-file-storage`
- Baseline SHA: `769eb9b0b984042ae49eb22d523342503de66301`
- Original source path: `backend/Services/FileStorageService.cs`
- Improved source path: `backend/Services/FileStorageService.cs`
- Preserved readable copy:
  `docs/refactoring/file-storage/FileStorageService.original.md`
- Baseline date: 2026-07-21

The baseline API build passed with 0 warnings and 0 errors. The baseline suite
passed 88 tests with 0 failures and 0 skips; four unrelated nullable warnings
already existed in the test project.

## Issues and outcomes

| Issue | Category | Impact | Concrete fix | Status |
|---|---|---|---|---|
| Constructor dependencies were assigned without null guards. | Correctness | Misconfigured DI or direct construction failed later with a less useful null-reference error. | Added `ArgumentNullException.ThrowIfNull` for environment and logger, plus focused tests. | Fixed |
| `UploadFileAsync` performed validation, path resolution, directory creation, naming, storage, logging, and error translation in one method. | Clean code / readability | Security-sensitive behavior was harder to scan, reason about, and change safely. | Extracted validation-failure handling, directory resolution, name generation, file saving, and public-path construction into named methods. | Fixed |
| Web-root fallback and uploads-path construction were duplicated between upload and delete flows. | DRY | Future edits could create inconsistent storage and containment roots. | Added one canonical `ResolveUploadsDirectory` method used by both flows. | Fixed |
| Upload and validation accepted no cancellation token; the broad catch would translate cancellation into a normal failed DTO. | Correctness | Aborted requests could continue file work and callers could not distinguish cancellation from validation/storage failure. | Added optional cancellation through the interface, validator, direct callers, and test doubles; passed it to `ReadAsync` and `CopyToAsync`; rethrew `OperationCanceledException`. | Fixed |
| The file stream used `FileMode.Create`. | Correctness / security | A theoretically colliding generated path could overwrite an existing file. | Changed to `FileMode.CreateNew`; normal GUID filename behavior is unchanged. | Fixed |
| Deletion containment always used `OrdinalIgnoreCase`. | Security / correctness | On a case-sensitive filesystem, a differently cased sibling could be treated as the uploads directory. | Use `OrdinalIgnoreCase` on Windows and `Ordinal` on case-sensitive hosts while retaining the canonical directory-prefix boundary. | Fixed |
| Buffer size and fallback/error strings were embedded in implementation mechanics. | Readability | Important storage policy was less discoverable and repeated literals were easier to drift. | Added `DefaultBufferSize`, `WebRootFolder`, `UploadsFolder`, and `UnexpectedUploadError` constants. | Fixed |
| One test combined naming, storage, traversal protection, and deletion. Failure and fallback paths were largely uncharacterized. | Testing / readability | Failures did not identify the broken contract, and refactoring risk was high. | Reorganized into isolated tests with a unique disposable content root for every case. | Fixed |
| `FileValidator` remains static. | SOLID / testability | Validator behavior cannot be injected independently of form-file streams. | Retained real validation in characterization tests. A DI abstraction was not worth widening this three-hour refactor. | Deferred |
| `File`, `Directory`, and `Path` remain static dependencies. | Testability | Rare filesystem errors and deterministic filename collisions are difficult to inject. | Real temporary directories cover normal/security behavior; a filesystem abstraction was deferred to avoid unnecessary architecture. | Deferred |
| `DeleteFileAsync` performs synchronous filesystem work while returning `Task`. | Asynchronous design | Its name may imply asynchronous deletion. | Preserved interface compatibility and documented `Task.CompletedTask`; `Task.Run` was rejected because it would only move synchronous work. | Deferred |

## Before and after

Before, the main upload method was a linear sequence separated by numbered
comments. It resolved the same root differently in two public methods, wrote
with overwrite-capable mode, and caught every exception—including request
cancellation—as a generic failure.

After, each public method reads as a short orchestration of named operations.
Both flows use the same canonical uploads directory. Validation and copying are
cancellable, cancellation remains observable to ASP.NET Core, new files cannot
overwrite an existing path, and deletion uses platform-correct path comparison.
The external DTO, validation messages for normal invalid requests, lowercase
extensions, GUID names, `/uploads/{filename}` path, and controller status behavior
remain unchanged.

## SOLID improvements

- Single-responsibility clarity improved inside the service by separating path,
  naming, persistence, response-path, and validation-failure concerns.
- Interface segregation was preserved: no broad storage or filesystem API was
  added to `IFileStorageService`.
- Dependency behavior is now explicit at construction through fail-fast guards.
- A validator abstraction was considered but deferred because adding DI types
  and registration would exceed the value of this focused refactor.

## DRY and readability improvements

- Web-root fallback and uploads-directory canonicalization now exist once.
- Named constants replace storage and error literals.
- Named helpers replace numbered procedural comments.
- Focused tests identify the exact broken contract rather than combining upload,
  deletion, and security behavior in one method.

## Correctness and security improvements

- `FileMode.CreateNew` prevents accidental overwrite.
- Cancellation tokens reach magic-byte reads and asynchronous file copy.
- `OperationCanceledException` is explicitly rethrown.
- GUID-based lowercase names still prevent reuse of an untrusted client name.
- Canonical path-prefix checking still blocks traversal, with correct casing
  semantics for Windows and case-sensitive operating systems.
- Logs remain structured and do not reveal full local paths or file contents.

## Tests added and reorganized

The original combined test was replaced by focused coverage for:

- valid PNG success and `/uploads/` format;
- GUID filename and lowercase extension;
- rejection of unsafe original filename reuse;
- physical file content in the uploads directory;
- empty file failure;
- unsupported extension and content type;
- invalid magic bytes;
- no uploads directory after validation failure;
- null `WebRootPath` fallback to `{ContentRootPath}/wwwroot`;
- successful deletion;
- traversal attempt preserving an external sentinel;
- blank deletion paths;
- null constructor dependencies;
- cancellation propagation with no stored file.

Every test gets a unique directory under the system temporary root and deletes
that directory in `Dispose`.

## Test evidence and behavior preservation

| Stage | Targeted storage tests | Full suite | Build |
|---|---:|---:|---|
| Original baseline | 1 existing test within 88 total | 88 passed, 0 failed, 0 skipped | Passed; 0 warnings/errors |
| Characterization before production refactor | 14 passed, 0 failed, 0 skipped | 101 passed, 0 failed, 0 skipped | Compiled as part of tests |
| Final refactor | 17 passed, 0 failed, 0 skipped | 104 passed, 0 failed, 0 skipped | Passed; 0 warnings/errors |

The 14 characterization cases passed against the original production source
before it changed. The same cases pass after refactoring, demonstrating preserved
normal success, failure, naming, fallback, physical storage, deletion, and
traversal behavior. Three new tests prove intentional improvements: fail-fast
constructor guards and cancellation propagation.

One initial characterization attempt found a fixture setup error: the traversal
test wrote a sentinel before its unique content root existed. The fixture—not
production—was corrected. Sandboxed integration runs also lacked permission for
the Windows EventLog provider; the same full suite passed with host permission.

## Commands used

```powershell
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj --filter FullyQualifiedName~FileStorageServiceTests
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
```

`--no-restore` was used on repeated local verification after the initial restore.

## Assignment commit history

| Commit | Purpose |
|---|---|
| `bc503f7` | `docs: capture file storage refactoring baseline` |
| `9c7d213` | `test: add file storage characterization coverage` |
| `8d24e7f` | `refactor: improve file storage service design` |
| Documentation commit containing this final review | `docs: document AI-assisted file storage refactoring` |

## Remaining risks and deferred improvements

- Static validator and filesystem APIs limit injected fault tests.
- A symbolic link created inside the uploads tree could require stronger
  real-path resolution under an adversarial host filesystem; the application
  itself never creates such links.
- GUID generation is not injected, so collision behavior is protected by
  `CreateNew` but not deterministically forced in a unit test.
- Orphan deletion deliberately remains best effort and logs rather than throws.

These items do not change established normal request behavior and were deferred
to keep the assignment focused.

## Non-technical user impact

Users upload and delete event images exactly as before. Internally, the code is
easier to review, stops promptly when a request is canceled, is safer against
accidental overwrite and path mistakes, and has much clearer automated evidence
for successful uploads and rejected unsafe files.

## Review with Git

View the authoritative original service:

```powershell
git show 769eb9b0b984042ae49eb22d523342503de66301:backend/Services/FileStorageService.cs
```

Compare original and improved service:

```powershell
git diff 769eb9b0b984042ae49eb22d523342503de66301..HEAD -- backend/Services/FileStorageService.cs
```

Review every assignment change:

```powershell
git diff 769eb9b0b984042ae49eb22d523342503de66301..HEAD
git log --oneline --decorate 769eb9b0b984042ae49eb22d523342503de66301..HEAD
```
