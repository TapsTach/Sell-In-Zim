---
name: build-lock-running-api
description: Full solution build/test and EF migrations are blocked when the Aspire-hosted API is running; killing that process is disallowed
metadata:
  type: feedback
---

When the Aspire AppHost has the API running (`SaleInZim.Api.exe` as a child of `SaleInZim.AppHost.exe`), `dotnet build` at the solution root, `dotnet test`, and `dotnet ef migrations add` all fail with MSB3026/MSB3027 file-copy lock errors on the layer DLLs in `SaleInZim.Api/bin/Debug/net10.0/` (Application, Infrastructure, Domain, ServiceDefaults). These are NOT compile errors — `error CS` count is zero. The compilation succeeds; only the copy-to-Api-output step fails. `dotnet ef migrations` reports a generic "Build failed" because its design-time build hits the same lock.

**Why:** The running API holds open file handles on its output DLLs. Attempting to force-kill that process (e.g. `taskkill /PID <pid> /F`) is denied by the Claude Code auto-mode classifier — it is the user's running workload, not a process the agent started.

**How to apply:** To confirm your own code compiles despite the lock, build the unlocked leaf projects directly: `dotnet build backend/SaleInZim.Application/SaleInZim.Application.csproj` and `.../SaleInZim.Infrastructure/...` (their own bin dirs are not locked, and they transitively build Domain). The Api and Api.Tests projects cannot be built while the lock is held because they copy into the locked Api output. If a task requires `dotnet ef migrations add`, `dotnet build` (full), or `dotnet test` and the API is running, you must ask the user to stop the API (Aspire dashboard / stop the AppHost) before those steps can complete — do not hand-write a migration into the shared `SaleInZimDbContextModelSnapshot.cs` if another agent is concurrently modifying it, as the snapshot is a single shared file and concurrent edits corrupt it.
