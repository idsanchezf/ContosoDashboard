# data-model.md — Document Upload & Management

## Entities

### Document
- **Table**: Documents
- **Columns**:
  - `DocumentId` (int) PK, identity
  - `Title` (nvarchar(500)), NOT NULL
  - `Description` (nvarchar(max)), NULL
  - `Category` (nvarchar(200)), NOT NULL
  - `Tags` (nvarchar(1000)), NULL -- comma-separated or JSON array
  - `UploaderId` (int) FK -> Users
  - `UploadDateTime` (datetime2)
  - `FileSize` (bigint)
  - `ContentType` (nvarchar(255))
  - `FilePath` (nvarchar(1000)) -- relative path to storage
  - `AssociatedProjectId` (int) NULL FK -> Projects

### DocumentShare
- **Table**: DocumentShares
- **Columns**:
  - `DocumentShareId` (int) PK, identity
  - `DocumentId` (int) FK -> Documents
  - `SharedWithUserId` (int) NULL
  - `SharedWithTeamId` (int) NULL
  - `SharedByUserId` (int) FK -> Users
  - `SharedDateTime` (datetime2)
  - (Enforce either `SharedWithUserId` OR `SharedWithTeamId`)

### DocumentActivityLog
- **Table**: DocumentActivityLogs
- **Columns**:
  - `ActivityId` (int) PK, identity
  - `DocumentId` (int) FK -> Documents
  - `ActionType` (nvarchar(50)) -- upload/download/delete/share
  - `PerformedByUserId` (int)
  - `PerformedAt` (datetime2)
  - `Metadata` (nvarchar(max)) -- JSON blob for additional context (errors, ip, result of simulated scan)

## Indexes & Constraints
- Index on `UploaderId` + `UploadDateTime` for `My Documents` queries
- Index on `AssociatedProjectId`
- Full-text or indexed columns on `Title`, `Description`, and `Tags` if available (optional for training)

## EF Core Notes
- Use navigation properties: Document -> ICollection<DocumentShare>, ICollection<DocumentActivityLog>
- Migrations: add initial migration to create tables and seed sample documents for training

