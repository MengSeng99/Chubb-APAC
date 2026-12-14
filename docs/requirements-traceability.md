# Requirements traceability

Each row maps a requirement of the brief to the code that meets it. Status is what I saw,
not what I hoped.

| Requirement | Status | Where it lives | Notes |
| --- | --- | --- | --- |
| Claim submission | Implemented | `ClaimsController.Create`, `CreateClaimCommand`, `claimant/submit-claim.component.ts` | Claimants only, own market only; description 10-2000 characters, non-negative loss, no future incident date; returns `201` with the next claim number |
| Claim management | Implemented | `ClaimsController.GetList`, `GetById`, `Track`; `GetClaimsQuery`, `GetClaimQueries`; manager and officer list pages | Paging, filters by market, type, status, officer and search; sorting; row scope applied in SQL |
| Claim assignment | Implemented | `POST /api/claims/{id}/assign`, `AssignClaimCommand`, `ClaimAccessRules.CanAssign` | Officers assign only to themselves, only in their market; managers to any officer in the claim's market; wrong market returns `409` |
| Claim assessment | Implemented | `POST /api/claims/{id}/assessment`, `AssessmentAndDecisionCommands` | One or more assessments; the first moves the claim to `Assessment`; refused while the claim awaits information |
| Claim lifecycle | Implemented | `Claims.Domain/Claims/Claim.cs`, `ClaimStatusRules.cs`, `ClaimStatusHistory.cs` | Seven statuses, guarded transitions, one history row and one outbox event per transition; rejected and settled are terminal |
| Document management | Implemented | `POST/GET /api/claims/{id}/documents`, `.../download`, `UploadDocumentCommand`, `LocalFileStorage` | Extension allow-list, 10 MB limit, disk storage, no delete and no preview |
| Authentication and authorization | Implemented | `AuthController`, `AuthHandlers`, `JwtTokenService`, `Pbkdf2PasswordHasher`, `ClaimAccessRules`, `guards.ts` | JWT with role and market claims, PBKDF2 hashes, role attributes plus row-level checks; no refresh tokens or revocation |
| Dashboard and reporting | Implemented | `DashboardController`, `DashboardQueries`, `manager/*` components | Summary cards, status distribution, officer workload, filters by market, type and dates |
| Operational exposure | Implemented | `GetDashboardSummaryQuery`, `ExposureByMarketQuery`, exposure page | Outstanding estimated exposure excludes approved claims; approved-but-unsettled and settled are separate; no FX conversion, stated in the UI |
| Asynchronous processing | Partial, by design | `OutboxPublisher`, `OutboxEvents` table, notifications endpoint and panel | Transactional outbox with a 3-second poller that writes in-app notifications; no Kafka or email, recorded as deferred |
| Frontend integration | Implemented | `frontend/claims-portal/src/app/core/*`, `features/*`, `app.routes.ts` | Standalone components, Router guards, reactive forms, HttpClient interceptor, role-based navigation; every screen calls the real API |
| Automated testing | Partial | `tests/Claims.UnitTests` (33), `tests/Claims.IntegrationTests` (31), portal specs (23) | Domain, access, exposure and API pipeline covered; no end-to-end suite, no specs for the portal pages |
| SQL Server | Implemented | `ClaimsDbContext`, migrations in `Claims.Infrastructure/Migrations` | LocalDB locally, SQL Server 2022 in Compose |
| Swagger | Implemented | `Program.cs`, `/swagger` | Bearer token supported in the UI |
| Docker Compose | Written, not run | `docker-compose.yml`, `backend/Claims.API/Dockerfile`, `frontend/claims-portal/Dockerfile` | Docker was not installed on the build machine; treat the first run as untested |
| Documentation | Implemented | This pack, plus the repository README and `docs/` | Diagrams are inline Mermaid |

## Deliberate omissions

Not built, and named as gaps instead of stubbed: a message broker, email or SMS delivery, FX
conversion, refresh tokens, user administration, object storage with virus scanning, a
Playwright suite, and CI. The reasons and the work each would need are in the deferred-work
table (TD-16) of the decisions document.
