# Implementation Plan: Document Upload & Management

**Branch**: `feature/001-document-management` | **Date**: 2026-04-06 | **Spec**: spec.md

## Summary

Add document upload, secure storage, browsing, preview, sharing, and integration with projects/tasks. Implementation is offline-first for training (LocalFileStorageService), with an `IFileStorageService` abstraction to enable future Azure Blob migration.

## Current Progress

- Upload workflow is implemented in `Pages/Documents/Upload.razor` and `Services/DocumentService.cs`.
- Server-side validation, file storage, document metadata persistence, and upload activity logging are in place.
- Unit and integration tests for upload validation, persistence, and audit logging are present.
- Browse/search, preview, replace/delete, and share/notification flows remain to be built.

## Technical Context

**Language/Version**: .NET 10 (C#)
**Primary Dependencies**: ASP.NET Core (Blazor Server), Entity Framework Core, xUnit (tests), AutoMapper (optional), Bootstrap 5
**Storage**: SQL Server LocalDB (training), files on local filesystem (`AppData/uploads`) via `LocalFileStorageService`
**Testing**: xUnit + integration tests using TestServer; contract tests for API endpoints
**Target Platform**: Windows developer machines (works cross-platform, but training uses LocalDB)
**Project Type**: Web application (Blazor Server) — integrate into existing `ContosoDashboard` project
**Performance Goals**: Uploads <=25MB complete within 30s (95%); document list and search within 2s for up to 500 docs per user
**Constraints**: Offline-first; no runtime external services in training; virus/malware scanning simulated in training (logs only)

## Constitution Check

Gates evaluated against `.specify/memory/constitution.md`:

- **Training-First**: PASS — plan uses LocalFileStorageService and avoids external dependencies by default.
- **Security**: PASS (with conditions) — files stored outside `wwwroot`, authorization on download endpoints, GUID filenames; note: training uses simulated scanning; production MUST integrate real scanning and full enforcement before merge to production branch.
- **Test-First**: PASS (requirement) — unit tests + integration tests are required for service layer and critical flows; tests must be present before merging feature branches for major changes.
- **Observability & Simplicity**: PASS — structured logging required for upload/download/share actions; keep UI and APIs simple.
- **Versioning & Breaking Changes**: PASS — plan documents migration for breaking schema changes; follow semantic versioning.

No gate violations that prevent Phase 0 research.

## Project Structure

Integrate into existing repository structure (DEFAULT: Web app):

```
ContosoDashboard/
├── Data/                   # add Document entity here
├── Models/                 # add DTOs and view models
├── Services/               # DocumentService, FileStorage implementations
├── Pages/                  # Blazor pages/components for upload, My Documents
├── Api/                    # (optional) API controllers for downloads/search
└── tests/                  # unit & integration tests
```

**Structure Decision**: Use existing `ContosoDashboard` project; add `Services/DocumentService.cs`, `Services/LocalFileStorageService.cs`, Data migrations in `Data/` and Blazor pages under `Pages/Documents`.

## Phase 0: Research (deliverable: research.md)

- Clarify scanning approach for training (resolved: simulate scanning — logs only).
- Evaluate local file path patterns and safe file serving patterns for Blazor Server.
- Confirm LocalDB migrations strategy and sample data seeding.

## Phase 1: Design & Contracts (deliverables: data-model.md, contracts/, quickstart.md)

- Data model includes `Document`, `DocumentShare`, `DocumentActivityLog`.
- API contract defines upload, download, preview, metadata update, delete, share, and search endpoints.
- Quickstart to demonstrate developer setup and local testing of upload flows.

## Complexity Tracking

No constitution violations. Complexity notes:
- Malware scanning in training is simulated — production integration is required later (calls out to external service).
- Ensure atomicity across file save + DB insert to avoid orphaned records (use transaction patterns where possible; if file write cannot be rolled back, ensure compensating delete on failure).

## Deliverables (this command)
- `plan.md` (this file)
- `research.md` (phase 0)
- `data-model.md` (phase 1)
- `quickstart.md` (phase 1)
- `/contracts/*` (phase 1)

## Remaining Work

The document upload feature currently has a working upload flow with server-side validation, file storage, metadata persistence, and activity logging. The next prioritized work is:

- Complete `US2` (Browse, Search & Project Documents): document listing, filtering, search endpoint, and list performance tuning.
- Complete `US3` (Access, Preview, Replace, Delete): protected preview/download, replace flow, delete flow, and authorization checks for owners and project managers.
- Complete `US4` (Share & Notifications): share creation, recipient visibility, and integration with `NotificationService`.
- Validate security and access controls for all document endpoints and ensure `DocumentActivityLog` covers upload/download/delete/share.
- Keep the plan and tasks updated with progress status as each story is implemented.

