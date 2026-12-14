# Submission checklist

Chubb APAC Fullstack Developer assessment.
Package: `Chubb_APAC_Fullstack_Developer_Assessment_Submission.zip`.
Source commit: `HEAD` of `main` in <https://github.com/MengSeng99/Chubb-APAC> at the time of
packaging; the commit hash is also recorded in the Git log.

## 1. What is in the package

```
Chubb-Claims-Platform-Submission/
├── backend/            four projects: API, Application, Domain, Infrastructure
├── frontend/           claims-portal (Angular 19), nginx config, Dockerfile
├── tests/              Claims.UnitTests, Claims.IntegrationTests
├── docs/               architecture, database, API, decisions, demonstration guide
├── ai-journal.md
├── README.md
├── .env.example        placeholders only
├── .gitignore
├── .dockerignore
├── .config/            dotnet tool manifest (EF Core 8.0.11)
├── docker-compose.yml
├── Chubb.ClaimsPlatform.sln
└── SUBMISSION-CHECKLIST.md
```

There is no separate `database/` folder. The schema lives in EF Core migrations at
`backend/Claims.Infrastructure/Persistence/Migrations/`, which is where the project already
kept it. The seed data is code in `backend/Claims.Infrastructure/Seed/DatabaseSeeder.cs`.

The package was produced with `git archive`, so it holds exactly the committed files. No
`bin/`, `obj/`, `node_modules/`, `dist/`, `.angular/`, `.git/`, `storage/`, `.env` or log
files are included.

## 2. Final checklist

### Deliverables

- [x] Source code included (163 files, including this checklist).
- [x] Backend and frontend included.
- [x] README completed, with objectives, installation, run, configuration and limitations.
- [x] Architecture documentation completed, with a Mermaid diagram.
- [x] Database documentation completed, with a Mermaid ER diagram.
- [x] API documentation completed from the actual controllers.
- [x] Technical decisions documented, including a table of deferred work.
- [x] AI working journal completed.
- [x] Demonstration guide completed.
- [x] Database migrations and setup instructions included.
- [x] Configuration templates included (`.env.example`, placeholders only).
- [x] Sensitive information removed (see section 4).
- [x] Backend build verified.
- [x] Frontend production build verified.
- [x] Automated tests executed and results recorded (section 3).
- [x] Application startup instructions verified from a fresh clone (section 3).
- [x] Git repository and commit history available on `main`.
- [x] Final ZIP created and inspected (section 5).

### Needs your confirmation

- [ ] The submission channel: ZIP file, GitHub link, or both.
- [ ] Repository visibility and access for the assessor (`MengSeng99/Chubb-APAC` is public).
- [ ] Whether the fictional demo accounts and password in the README are acceptable for the
      panel (they are labelled as demonstration data).
- [ ] Whether to keep the `DOTNET_ROLL_FORWARD=LatestMajor` workaround in the instructions.
      It is written for this machine; a machine with the .NET 8 runtime can omit it.
- [ ] Whether to run the Compose stack on a machine with Docker before you submit, so the one
      untested part can be marked as verified.

## 3. Verification results

Run on the exported package (not on the original working copy) on 14 December 2026.

| Check | Command | Result |
| --- | --- | --- |
| Restore and build | `DOTNET_ROLL_FORWARD=LatestMajor dotnet build Chubb.ClaimsPlatform.sln` | Build succeeded, 0 warnings, 0 errors |
| Unit tests | `dotnet test tests/Claims.UnitTests/Claims.UnitTests.csproj` | 33 passed, 0 failed |
| Integration tests | `dotnet test tests/Claims.IntegrationTests/Claims.IntegrationTests.csproj` | 31 passed, 0 failed |
| Portal packages | `npm ci` | 951 packages installed, exit 0 |
| Portal build | `npx ng build` | Succeeded, 436.35 kB initial bundle |
| Portal tests | `npx ng test --watch=false --browsers=ChromeHeadless` | 23 passed, 0 failed |
| Fresh-clone run | API against LocalDB, portal in a browser | Seeded 13 users and 14 claims; 32 API checks passed; dashboard, exposure, claim detail and an officer action worked |

Not verified:

- `docker compose up`. Docker was not installed on the build machine. The YAML and the two
  Dockerfiles were written but never executed.
- Migration commands against SQL Server from the exported copy. The API applied the existing
  migration at start-up, and `dotnet ef` is restored through the local tool manifest.
- Accessibility, load and multi-instance behaviour.

## 4. Security and configuration review

| Finding | Severity | Status |
| --- | --- | --- |
| Development JWT signing key is committed in `backend/Claims.API/appsettings.Development.json` | Low, demonstration only | Kept so the demo runs with one command; documented in the README. Set `Jwt__Key` for any shared environment |
| `docker-compose.yml` has fallback values for the SQL Server password and the JWT key | Low, demonstration only | Kept so `docker compose up` works without setup; both are overridable through `.env` |
| Portal API address is hard-coded in `src/app/core/api.service.ts` | Low | Reported, not changed, because it keeps the local and Compose runs simple. A deployed portal needs a build-time environment file |
| No `.env` file and no real credentials in the package | None | Verified: only `.env.example` with placeholders is included |
| CORS allows only `localhost:4200` and `127.0.0.1:4200` | None | Correct for the local stack; change it if you host the portal elsewhere |
| Uploads limited by extension and 10 MB, refused on closed claims | None | Implemented in `UploadDocumentCommand` |
| No HTTPS, rate limiting or virus scan | Low, demonstration scope | Listed as a limitation |
| `npm ci` reports 52 advisories in the Angular toolchain | Informational | Transitive development dependencies; not changed, because updating the Angular toolchain is a risky change at submission time |

## 5. ZIP inspection

- Archive: `Chubb_APAC_Fullstack_Developer_Assessment_Submission.zip`.
- Single top-level folder: `Chubb-Claims-Platform-Submission/`.
- Integrity checked with `unzip -t` after creation.
- No ignored or generated files inside the archive.

## 6. Requirements traceability

| Requirement | Implementation Status | Relevant Files / Endpoints | Remarks |
|---|---|---|---|
| Claim submission | Implemented | `ClaimsController.Create`, `Claims.Application/Claims/Commands/CreateClaimCommand.cs`, `frontend/.../claimant/submit-claim.component.ts` | Claimant only, own market only; description 10-2000 characters, non-negative loss, no future incident date; returns `201` with the next claim number |
| Claim management | Implemented | `ClaimsController.GetList`, `GetById`, `Track`; `GetClaimsQuery.cs`, `GetClaimQueries.cs`; manager and officer list pages | Paging, filters by market, type, status, officer, search; sorting; row scoping applied in SQL |
| Claim assignment | Implemented | `POST /api/claims/{id}/assign`, `AssignClaimCommand.cs`, `ClaimAccessRules.CanAssign` | Officers assign only to themselves and only in their market; managers assign to any officer in the claim market; wrong market returns `409` |
| Claim assessment | Implemented | `POST /api/claims/{id}/assessment`, `AssessmentAndDecisionCommands.cs` | One or more assessments; first moves the claim to `Assessment`; refused while the claim waits for information |
| Claim lifecycle | Implemented | `backend/Claims.Domain/Claims/Claim.cs`, `ClaimStatusRules.cs`, `ClaimStatusHistory.cs` | Seven statuses, guarded transitions, history row and outbox event per transition; rejected and settled are terminal |
| Document management | Implemented | `POST/GET /api/claims/{id}/documents`, `.../download`, `UploadDocumentCommand.cs`, `Infrastructure/Files/LocalFileStorage.cs` | Allow-list of extensions, 10 MB limit, disk storage, no delete and no preview |
| Authentication and authorization | Implemented | `AuthController`, `AuthHandlers.cs`, `JwtTokenService.cs`, `Pbkdf2PasswordHasher.cs`, `ClaimAccessRules.cs`, `guards.ts` | JWT with role and market claims, PBKDF2 hashes, role attributes plus row-level checks; no refresh tokens or revocation |
| Dashboard and reporting | Implemented | `DashboardController`, `DashboardQueries.cs`, `manager/*` components | Summary cards, status distribution, officer workload, filters by market, type and dates |
| Operational exposure | Implemented | `GetDashboardSummaryQuery`, `ExposureByMarketQuery.cs`, `manager/exposure.component.html` | Outstanding estimated exposure excludes approved claims; approved-but-unsettled and settled are separate; no FX conversion, stated in the UI |
| Asynchronous processing | Partial (by design) | `Infrastructure/Outbox/OutboxPublisher.cs`, `OutboxEvents` table, `Notifications` endpoint and panel | Transactional outbox with a 3-second poller that writes in-app notifications; no Kafka or email, documented as deferred |
| Frontend integration | Implemented | `frontend/claims-portal/src/app/core/*`, `features/*`, `app.routes.ts` | Standalone components, Router guards, reactive forms, HttpClient interceptor, role-based navigation; all API calls go through the real backend |
| Automated testing | Partial | `tests/Claims.UnitTests` (33), `tests/Claims.IntegrationTests` (31), `frontend/claims-portal/src/app/**/*.spec.ts` (23) | Backend and small unit specs for the portal helpers and one shared component. No specs for pages, services or guards, and no end-to-end suite |
