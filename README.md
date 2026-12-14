# Chubb APAC Claims Platform

A take-home assessment implementation of a claims submission and assessment platform for
Chubb's APAC markets. Claimants submit claims. Claims officers assess, decide and settle them.
Managers see portfolio-wide counts and exposure.

All people, policies, claims and incidents in the demonstration data are fictional.

## Assessment objectives

This repository is the submission for the Chubb APAC Fullstack Developer technical
assessment. It aims to show:

- a modular monolith with a clear separation between transport, application, domain and
  infrastructure code;
- a claim workflow with real business rules: submission, assignment, information requests,
  assessment, decision and settlement;
- role-based and row-level authorisation, so a claimant sees only their claims and an officer
  only their market;
- operational reporting, including exposure by market, without hiding that currencies differ;
- asynchronous event handling through a transactional outbox;
- automated tests at unit and API level, and documentation of what was and was not verified.

The implementation choices are recorded in [`docs/technical-decisions.md`](docs/technical-decisions.md).
Limitations are listed below and are not hidden.

## Stack

| Part | Technology |
| --- | --- |
| Backend | .NET 8 Web API, Clean Architecture, MediatR, FluentValidation, EF Core 8 |
| Database | SQL Server (LocalDB for local development, SQL Server 2022 in Docker) |
| Auth | JWT bearer tokens, role claims, PBKDF2 password hashes |
| Frontend | Angular 19 standalone components, signals, reactive forms, route guards |
| Tests | xUnit unit tests and integration tests (WebApplicationFactory) |

## Repository layout

The project is the repository root, so these paths start at the folder that holds
`Chubb.ClaimsPlatform.sln`.

```
.
├── backend/
│   ├── Claims.API/            HTTP endpoints, authentication, middleware, Swagger
│   ├── Claims.Application/    Commands, queries, validators, DTOs, access rules
│   ├── Claims.Domain/         Claim aggregate, lifecycle rules, domain events
│   └── Claims.Infrastructure/ EF Core, migrations, JWT, password hashing, seed, outbox
├── frontend/claims-portal/    Angular portal
├── tests/
│   ├── Claims.UnitTests/      Domain, access, exposure and helper tests
│   └── Claims.IntegrationTests/ Real HTTP pipeline on SQLite with seeded demo data
├── docs/                      Architecture, database, API, decisions, demonstration guide
├── ai-journal.md              How AI was used and what changed because of it
├── docker-compose.yml         SQL Server + API + portal (not run locally, see below)
└── README.md
```

## Prerequisites

- .NET 8 SDK (the API targets `net8.0`)
- Node.js 20 or newer and npm
- SQL Server LocalDB, or another SQL Server instance with a changed connection string
- Docker Desktop, only if you want to use the Compose stack

This machine has the .NET 9 runtime but not the .NET 8 runtime. Every backend command below
therefore sets `DOTNET_ROLL_FORWARD=LatestMajor`. On a machine with .NET 8 installed, you can
omit it.

## Installation

```bash
# 1. Clone the repository
git clone https://github.com/MengSeng99/Chubb-APAC.git
cd Chubb-APAC

# 2. Restore backend packages and the local dotnet-ef tool
DOTNET_ROLL_FORWARD=LatestMajor dotnet restore Chubb.ClaimsPlatform.sln
DOTNET_ROLL_FORWARD=LatestMajor dotnet tool restore

# 3. Install the portal packages
cd frontend/claims-portal
npm install
cd ../..
```

The repository root is the folder that holds `Chubb.ClaimsPlatform.sln`. Every command in
this README starts from that folder unless it says otherwise.

Optional: copy `.env.example` to `.env` if you plan to use Docker Compose or want to override
the JWT key and the SQL Server password. The file contains placeholders only.

## Run locally

Start the API:

```bash
cd backend/Claims.API
DOTNET_ROLL_FORWARD=LatestMajor dotnet run --urls http://localhost:5080
```

The API applies EF Core migrations and seeds demo data on start (`Database:AutoMigrate`).
Swagger is at <http://localhost:5080/swagger>. Health is at <http://localhost:5080/health>.

Start the portal in a second terminal:

```bash
cd frontend/claims-portal
npm install
npx ng serve --port 4200 --host 127.0.0.1
```

Open <http://localhost:4200> and use one of the demo accounts.

## Demo accounts

Password for every account: `Chubb@2026`.

| Role | Email | Market |
| --- | --- | --- |
| Claimant | claimant.au@chubb-demo.com | AU |
| Claimant | claimant.sg@chubb-demo.com | SG |
| Claimant | claimant.hk@chubb-demo.com | HK |
| Claimant | claimant.my@chubb-demo.com | MY |
| Claimant | claimant.th@chubb-demo.com | TH |
| Claimant | claimant.id@chubb-demo.com | ID |
| Claims officer | officer.au@chubb-demo.com | AU |
| Claims officer | officer.sg@chubb-demo.com | SG |
| Claims officer | officer.hk@chubb-demo.com | HK |
| Claims officer | officer.my@chubb-demo.com | MY |
| Claims officer | officer.th@chubb-demo.com | TH |
| Claims officer | officer.id@chubb-demo.com | ID |
| Manager | manager.apac@chubb-demo.com | All APAC |

The login page also has one-click buttons for a claimant, an officer and the manager.

## Tests

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/Claims.UnitTests/Claims.UnitTests.csproj
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/Claims.IntegrationTests/Claims.IntegrationTests.csproj

cd frontend/claims-portal
npx ng test --watch=false --browsers=ChromeHeadless
```

Last run on this machine:

- `Claims.UnitTests`: 33 passed
- `Claims.IntegrationTests`: 31 passed
- Portal specs: 23 passed

The integration tests host the real API, middleware and MediatR handlers against an
in-memory SQLite database and a temporary storage folder. They do not touch LocalDB.

The integration test project targets `net9.0` while the API targets `net8.0`. This machine
only has the .NET 9 runtime; the net8 TestHost package fails with that runtime
(`PipeWriter.UnflushedBytes`). On a machine with .NET 8 installed, change the test project
back to `net8.0` and `Microsoft.AspNetCore.Mvc.Testing` to `8.0.11`. See
`docs/technical-decisions.md`.

## Configuration

`backend/Claims.API/appsettings.json` holds the LocalDB connection string and non-secret
defaults. `appsettings.Development.json` holds the development-only JWT signing key.
For other environments set these values with environment variables:

| Variable | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Key` | JWT signing key, at least 32 characters (required) |
| `Jwt__Issuer`, `Jwt__Audience` | Token issuer and audience |
| `Storage__RootPath` | Folder for uploaded claim documents |
| `Database__AutoMigrate` | `true` to migrate and seed at start-up |

The API refuses to start if `Jwt:Key` is missing or shorter than 32 characters. The
development key in `appsettings.Development.json` exists only so the demo runs with one
command. It is not a production secret, and the code never uses it outside the Development
environment. For any other environment, set `Jwt__Key` yourself.

Uploaded files are stored on the local disk under `backend/Claims.API/storage` and are
excluded from Git.

## Docker Compose

`docker-compose.yml` starts SQL Server 2022, the API on port 5080 and the portal on port 4200:

```bash
docker compose up --build
```

Set `MSSQL_SA_PASSWORD` and `JWT_KEY` in the environment or a local `.env` file to override
the demonstration defaults.

Docker was not available on the machine where this was built, so this stack was **not run**.
The Dockerfiles follow the same build steps that were run locally, but treat the first
`docker compose up` as untested. See the demonstration guide for the local run, which was
verified.

## Known limitations

- No Kafka. Domain events go to an outbox table and an in-app notification row through a
  polling background worker. The publisher is the seam for a future broker.
- Documents are stored on the local disk, not in object storage. There is no virus scan.
- Amounts are in each market's currency. Portfolio totals add them without FX conversion and
  say so in the UI.
- Dashboard figures are operational counts and estimated exposure, not actuarial reserves.
  There is no IBNR, discounting or reinsurance.
- Optimistic concurrency uses SQL Server `rowversion`; the client never sends it back.
- No refresh tokens, password reset, user administration or audit export.
- Accessibility was considered (labels, focus states, table headers) but not audited.
- The portal has a small unit-test suite only. 23 specs cover the format helpers, the money
  pipe and the status badge. There are no specs for the pages, the services or the guards, and
  no end-to-end suite.

## Security notes

- Passwords are stored as PBKDF2 hashes with a per-user salt. Plain passwords are never
  stored or returned.
- Login returns the same `401` message for an unknown email and a wrong password.
- Role checks sit on the controllers, and row-level checks sit in the handlers. Hiding a
  button in the portal is never the only control.
- The API accepts no user id from the client as identity; it reads the validated JWT.
- Uploads are limited by extension (`.pdf`, `.jpg`, `.jpeg`, `.png`, `.docx`) and size
  (10 MB), and are refused on rejected or settled claims.
- `docker-compose.yml` ships demonstration defaults for the SQL Server password and the JWT
  key. Override `MSSQL_SA_PASSWORD` and `JWT_KEY` in a local `.env` before any shared use.
- This is a demonstration system: there is no TLS setup, no rate limiting and no virus scan.

## Documentation

- [Solution write-up](docs/solution-write-up.md) - approach, decomposition and trade-offs
- [Requirements traceability](docs/requirements-traceability.md) - brief to code
- [Architecture](docs/architecture.md)
- [Database design](docs/database-design.md)
- [API documentation](docs/api-documentation.md)
- [Technical decisions](docs/technical-decisions.md)
- [Demonstration guide](docs/demonstration-guide.md)
- [AI journal](ai-journal.md)
