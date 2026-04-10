# research.md — Document Upload & Management

## Decision: Malware scanning in training

- Chosen: Simulated scanning in training (Option A). Uploaded files are accepted; a scan event is recorded in the activity log and debug logs. Simulated scanning does not block uploads.

Rationale:
- Keeps the training environment simple and offline-friendly.
- Enables demonstration of scan-event logging and how to integrate a scanner in production without requiring heavy tooling for learners.

Alternatives considered:
- ClamAV local integration: feasible but adds installation overhead for students and platform differences.
- Cloud scanning (VirusTotal, vendor APIs): requires external network and API keys; not suitable for offline training.

## File storage pattern

- Decision: Use GUID-based filenames stored outside `wwwroot`, organized by `{userId}/{projectId or "personal"}/{guid}.{ext}`. Store the relative path in DB.

Rationale:
- Prevents path traversal and filename collisions.
- Keeps file serving controllable via protected controller endpoints.

## Atomicity & error handling

- Save sequence: Generate unique path → Save file to disk → Persist metadata in DB within a transaction or use compenstating delete if DB write fails.
- On upload failure after file write, delete file to avoid orphaned files.

## Preview support

- Support in-browser preview for PDFs and images using `FileStreamResult` or a protected endpoint that returns correct `Content-Type`.
- Office format previews are out-of-scope; recommend server-side conversion (future) or client-side integrations.

## Search/indexing

- Index title, description, tags, uploader display name, associatedProjectId.
- For training scale (<=500 docs/user), simple DB text searches with appropriate indexes suffice. For production/scale consider full-text index or search service.

