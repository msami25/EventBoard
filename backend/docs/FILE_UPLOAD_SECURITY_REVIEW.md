# File Upload Security Review

This review describes the event-image upload implementation as it exists in Event Board. It does not claim controls that are not present.

## Implemented controls

### Endpoints and authorization

- `POST /api/Events` accepts the image used when creating an event and requires an authenticated user.
- `POST /api/Events/{id}/upload-image` replaces an event image and requires the `Admin` role.
- Both actions consume `multipart/form-data`.

### Type and content validation

`FileValidator` allows only these combinations:

- Extensions: `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`
- MIME types: `image/jpeg`, `image/png`, `image/gif`, `image/webp`
- Header signatures: JPEG `FF D8 FF`, PNG's eight-byte signature, GIF's `GIF8` prefix, and WebP's `RIFF` prefix

Extension and client-supplied MIME checks are not trusted alone; the uploaded stream header must also match the selected extension.

### Size enforcement

- Intended maximum file size: 5 MiB (`FileValidator.MaxFileSizeBytes`).
- Maximum multipart request body: 6 MiB (`FileValidator.MaxMultipartBodyLengthBytes`) to allow normal multipart headers around a 5 MiB file.
- Both upload actions use `RequestSizeLimit` and `RequestFormLimits`, so an oversized multipart body can be rejected during request/form processing.
- `file.Length` is still checked by `FileValidator` as defense in depth.
- No unlimited global `FormOptions` or Kestrel body limit is configured by this project.

### Filename and path handling

- Original client filenames are never used as stored filenames.
- `FileStorageService` generates a GUID and appends only the validated extension.
- Images are stored under `wwwroot/uploads` and represented by `/uploads/{guid}.{extension}` paths.
- Deletion resolves a canonical full path and accepts only descendants of the configured uploads directory.
- Deletion requests containing traversal paths or paths outside uploads are ignored and logged without exposing a physical server path.
- Missing files are ignored safely.

### Static exposure

ASP.NET Core `UseStaticFiles` serves files under `wwwroot`, so uploaded images are publicly readable when their URL is known. Reading an image does not require authentication.

### Replacement, rollback, and deletion

- A replacement is validated and saved under a new GUID filename first.
- The event record is updated before the previous image is deleted.
- If the database update fails or the event disappears, the newly uploaded file is removed and the previous image remains referenced.
- After a successful database update, deletion of the previous local image is attempted.
- After successful event deletion, deletion of its local image is attempted.
- Storage deletion is best effort. A missing file or deletion failure does not undo a successful database operation; the failure is logged and may leave an orphan for later cleanup.

## Not implemented

- Antivirus or malware scanning
- Full image decoding or re-encoding
- Detection of decompression bombs
- Reliable polyglot-file detection
- Corruption checks beyond the short header signature
- EXIF or other metadata stripping
- Content moderation
- Per-user upload quotas or storage quotas
- Upload-specific rate limiting
- A scheduled orphan-file cleanup process
- Authenticated/private delivery of uploaded images

## Known limitations and residual risks

- Header checks prove only a small prefix. In particular, the WebP check verifies `RIFF` but does not fully parse the container.
- A file can have a valid image header while containing malformed, unexpected, or additional content.
- Public static access can expose image contents and embedded metadata to anyone with the URL.
- Repeated valid uploads can exhaust disk space without quotas, rate limiting, monitoring, or orphan cleanup.
- A process crash after saving a new file but before completing the database update can leave an orphan.
- A deletion failure after a successful replacement or event deletion leaves an unreferenced file but does not fail the user operation.
- Image replacement is admin-only, while authenticated users may provide an image during event creation. This is an intentional difference in the current authorization model.

## Recommended future improvements

1. Decode and re-encode accepted images with a maintained image library, enforcing pixel and frame limits.
2. Add malware scanning where the deployment risk model requires it.
3. Strip metadata before public delivery.
4. Add per-user quotas, rate limits, disk monitoring, and alerts.
5. Run a scheduled reconciliation job for unreferenced files.
6. Move uploads to object storage with private origins and controlled delivery if images should not be public.
7. Add moderation and abuse-reporting controls if uploads become user-visible without administrative review.
