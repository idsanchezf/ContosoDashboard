---

description: "Task list for Document Upload & Management feature"
---

# Tasks: Document Upload & Management

**Input**: `specs/001-document-management/spec.md`
**Prerequisites**: `specs/001-document-management/plan.md`, `specs/001-document-management/data-model.md`

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure for the feature

 [X] T001 [P] Create feature branch `feature/001-document-management` and initial commit with spec and plan in `specs/001-document-management/`
 [X] T002 [P] Add pages folder for documents: create `Pages/Documents/` and placeholder files `Pages/Documents/Index.razor`, `Pages/Documents/Upload.razor`
 [X] T003 [P] Add service placeholders: create `Services/DocumentService.cs`, `Services/IFileStorageService.cs`, `Services/LocalFileStorageService.cs`
 [X] T004 [P] Add data migration scaffolding: create `Data/Migrations/` and placeholder migration file for `Documents` tables
 [X] T005 [P] Configure dependency injection in `Program.cs` to register `IDocumentService` and `IFileStorageService` implementations
 [X] T006 Configure logging and activity logging infrastructure (update `Program.cs` and `Data/ApplicationDbContext.cs`) to support `DocumentActivityLog`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before any user story work

 [X] T007 Create `Document` entity and EF Core model in `Data/Models/Document.cs`
 [X] T008 Create `DocumentShare` entity in `Data/Models/DocumentShare.cs`
 [X] T009 Create `DocumentActivityLog` entity in `Data/Models/DocumentActivityLog.cs`
 [X] T010 [P] Update `Data/ApplicationDbContext.cs` to include new DbSet properties for documents, shares, and logs
 [X] T011 Add EF Core migration and apply it: `Data/Migrations/2026_001_AddDocuments.cs` and run `dotnet ef database update`
 [X] T012 Implement `LocalFileStorageService` file save/delete/download logic in `Services/LocalFileStorageService.cs` (store files under `%LOCALAPPDATA%\ContosoDashboard\uploads`)
 [X] T013 Implement atomic upload workflow in `Services/DocumentService.cs` (validate, generate path, save file, persist metadata, log activity)
 [X] T014 Add server-side validation utilities in `Services/Validation/FileValidator.cs` (size & extension whitelist)
[X] T015 [P] Add unit tests for `DocumentService` core logic in `ContosoDashboard.Tests/DocumentServiceTests/UploadAsyncTests.cs` (xUnit, Moq, one class per method/scenario)
[X] T016 [P] Add integration test skeleton for upload end-to-end in `ContosoDashboard.IntegrationTests/UploadTests/UploadDocumentTests.cs` (xUnit, TestServer, one class per scenario)
[X] T017 Implement simulated scan logging: ensure upload flow records a simulated scan entry in `DocumentActivityLog` (training behavior, see DocumentService)

**Checkpoint**: Foundation ready — user story implementation can begin

---

## Phase 3: User Story 1 - Upload & Attach Metadata (Priority: P1) 🎯 MVP

**Goal**: Upload workflow with required metadata and server-side persistence

**Independent Test**: Upload a 5 MB PDF with title and category; verify file saved and metadata persisted

- [X] T018 [US1] Implement Blazor upload component `Pages/Documents/Upload.razor` (handles multi-file upload, progress, metadata form)
- [X] T019 [US1] Implement backing page `Pages/Documents/Upload.razor.cs` or code-behind to call `DocumentService.UploadAsync`
- [X] T020 [US1] Implement API endpoint `Controllers/DocumentsController.Upload` (if using API) or server-side handler in Blazor to receive uploads
- [X] T021 [US1] Add client-side validation for file type and size in the upload component (Blazor `Pages/Documents/Upload.razor` validates allowed extensions and 25MB size limit)
- [X] T022 [US1] Add unit tests for upload validation in `ContosoDashboard.Tests/DocumentServiceTests/UploadAsyncTests.cs`
- [X] T023 [US1] Add integration test to exercise upload + DB persistence in `ContosoDashboard.IntegrationTests/UploadTests/UploadDocumentTests.cs`

**Checkpoint**: File upload and metadata storage should be functional

---

## Phase 4: User Story 2 - Browse, Search & Project Documents (Priority: P1)

**Goal**: List documents, filtering, sorting, and project-scoped views

**Independent Test**: Filter by category and search by tag in under 2 seconds for medium dataset

- [X] T024 [US2] Implement `Pages/Documents/Index.razor` and supporting view model `Models/ViewModels/DocumentListViewModel.cs`, including list state, paging, and project-scoped filtering.
- [X] T025 [US2] Implement service search API in `Services/DocumentService.SearchAsync` and optionally `Controllers/DocumentsController.Search`, supporting filters for title, category, tags, and project.
- [X] T026 [US2] Add DB indexes: add migration to create indexes on `UploaderId`, `AssociatedProjectId`, and text indexes for `Title`/`Tags` if supported
- [X] T027 [US2] Add unit/integration tests for search and filtering in `tests/integration/SearchTests.cs`
- [X] T028 [P] [US2] Add UI filters and sort controls in `Pages/Documents/Index.razor`

---

## Phase 5: User Story 3 - Access, Preview, Replace, Delete (Priority: P2)

**Goal**: Preview PDFs/images, replace files, edit metadata, delete with authorization

**Independent Test**: Owner replaces file and deletes it; file and DB record removed

- [X] T029 [US3] Implement preview endpoint `Controllers/DocumentsController.Preview` or Blazor preview handler and protected file stream serving.
- [X] T030 [US3] Implement replace endpoint `Controllers/DocumentsController.Replace` and update `DocumentService.ReplaceAsync`, with owner/project-manager authorization checks.
- [X] T031 [US3] Implement delete endpoint `Controllers/DocumentsController.Delete` and update `DocumentService.DeleteAsync` to remove file and DB record, enforcing owner/project-manager permissions.
- [X] T032 [US3] Add UI flows: Replace button and Delete confirmation modal in `Pages/Documents/Index.razor` and `Pages/Documents/Detail.razor`
- [X] T033 [US3] Add tests for replace and delete flows in `tests/integration/ReplaceDeleteTests.cs`

---

## Phase 6: User Story 4 - Share & Notifications (Priority: P2)

**Goal**: Share documents with users/teams and notify recipients

**Independent Test**: Share document with teammate; teammate receives in-app notification and can access document

 [X] T034 [US4] Implement `DocumentShare` creation flow in `Services/DocumentService.ShareAsync`
 [X] T035 [US4] Add share API `POST /api/documents/{id}/share` in `Controllers/DocumentsController` and validate recipients
 [X] T036 [US4] Hook into existing `NotificationService` to send in-app notifications in `Services/DocumentService` on share
 [X] T045 [US4] Implement ShareModal component in `Pages/Documents/ShareModal.razor` for selecting users/teams and submitting share requests
 [X] T046 [US4] Integrate ShareModal into `Pages/Documents/Index.razor` and add 'Share' button to document actions
	- [X] T047 [US4] Implement 'Shared with Me' filter in `Pages/Documents/Index.razor` to show documents shared with the current user
	- [X] T047a Add SharedWithUserId to DocumentSearchRequest and SharedWithMe to DocumentListViewModel
	- [X] T047b Update DocumentRepository.SearchDocumentsAsync to support filtering by SharedWithUserId
	- [X] T047c Update LoadDocumentsAsync and UI logic to use the filter
[X] T048 [US4] Add integration and unit tests for share UI and filter in `ContosoDashboard.Tests/` and `ContosoDashboard.IntegrationTests/ShareNotificationTests.cs`

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, accessibility, and final checks

- [ ] T039 [P] Update `specs/001-document-management/quickstart.md` with any new developer steps
- [ ] T040 [P] Add documentation for `IFileStorageService` interface and how to swap implementations in `docs/` or `README.md`
- [ ] T041 [P] Add accessibility checks and keyboard support for upload UI
- [ ] T042 [P] Add logging details for activity auditing and ensure `DocumentActivityLog` entries exist for upload/download/share/delete
- [ ] T043 [P] Update README and stakeholder docs to reflect current document management feature coverage and training limitations
- [ ] T043 [P] Run performance checks for search and list pages (measure and tune DB indexes)
- [ ] T044 [P] Add integration smoke tests that run end-to-end for the MVP story in `tests/integration/SmokeMvpTests.cs`

---

## Phase 8: Future Improvements & Team Collaboration

- [ ] T050 [P] Permitir compartir documentos con múltiples usuarios/equipos en una sola acción
- [ ] T051 [P] Mejorar la experiencia de usuario en el modal de compartir (búsqueda, autocompletado, validaciones avanzadas)
- [ ] T052 [P] Agregar historial de compartidos y revocación de acceso en la UI
- [ ] T053 [P] Soporte para notificaciones por correo electrónico (solo en producción)
- [ ] T054 [P] Métricas y reportes de uso de documentos compartidos

---

## Dependencies & Execution Order

- **Phase 1**: Setup tasks (T001-T006) can run immediately and mostly in parallel.
- **Phase 2**: Foundational tasks (T007-T017) block User Story phases. Do not start user stories until T011-T013 complete.
- **User Stories (Phase 3+)**: Implement in priority order (US1 → US2 → US3 → US4). Many tasks marked [P] can be parallelized across team members.
- **Polish**: Final tasks (T039-T044) run after user stories reach stability.

## Parallel Execution Examples

- While T011 (migrations) is pending, other team members can implement UI placeholders (T002, T018 skeleton) and unit tests (T015).
- Multiple developers can implement UI for different stories in parallel: Upload component (T018) and Document list (T024) are independent once the service interface exists.

## Implementation Strategy

- MVP first: Complete Phase 1 and Phase 2; then implement User Story 1 (T018-T023) to deliver basic upload capabilities.
- Stop and validate the MVP (smoke test). If stable, continue with User Story 2 (search/list) and then management and sharing.

