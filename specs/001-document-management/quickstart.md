# quickstart.md — Document Upload & Management (Local Developer)

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB
- Visual Studio 2022 or VS Code

## Run the app locally

```powershell
cd ContosoDashboard
dotnet run
```

1. Open browser to `https://localhost:5001` (or URL printed by `dotnet run`).
2. Login via the mock login page (select a user).
3. Navigate to `/documents` (or the Documents page in the UI).
4. Use the upload modal to select files and submit required metadata.

## Test upload flow

- Use small PDF/image (under 5 MB) to confirm upload and preview.
- Observe application logs for `DocumentActivityLog` events.

## Cleaning DB (if needed)

To reset LocalDB data during development:

```powershell
# If EF tools are available
dotnet ef database drop --force
# Or stop & delete localdb instance
sqllocaldb stop mssqllocaldb
sqllocaldb delete mssqllocaldb
```

## Notes
- The training build simulates malware scanning: uploads are accepted and an activity log entry is created describing the simulated scan result.
- Files are stored under `%LOCALAPPDATA%\ContosoDashboard\uploads\{userId}\...` by default for local training.

