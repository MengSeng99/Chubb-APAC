# Demonstration guide

This guide walks through the assessment walkthrough: how to run the system, what to show,
and what was verified. Total time: about 15 minutes.

## 1. Before you start

Prerequisites: .NET 8 SDK, Node.js 20+, SQL Server LocalDB. This build machine has the .NET 9
runtime only, so every backend command uses `DOTNET_ROLL_FORWARD=LatestMajor`.

Terminal 1 – API:

```bash
cd backend/Claims.API
DOTNET_ROLL_FORWARD=LatestMajor dotnet run --urls http://localhost:5080
```

Wait for `Seeded 13 users and 14 claims across six markets` and `Application started`.
Open <http://localhost:5080/swagger> to confirm the API is up.

Terminal 2 – portal:

```bash
cd frontend/claims-portal
npm install
npx ng serve --port 4200 --host 127.0.0.1
```

Open <http://localhost:4200>. The login page shows the API address and one-click demo
account buttons. All passwords are `Chubb@2026`.

If the database was used in an earlier session and you want the exact seeded numbers, reset
it first from the repository root (the folder that holds `Chubb.ClaimsPlatform.sln`):

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet ef database drop -f \
  -p backend/Claims.Infrastructure -s backend/Claims.API
rm -rf backend/Claims.API/storage
```

Restart the API. It migrates and seeds again.

## 2. Demo script

### 2.1 Manager: portfolio overview (2 minutes)

1. Sign in as `manager.apac@chubb-demo.com`.
2. The dashboard shows cards for total claims, active claims, awaiting information, awaiting
   assessment, approved, rejected, settled, outstanding estimated exposure, approved but
   unsettled, and settled amount. The seeded portfolio has 14 claims across six markets.
3. Show the status distribution and the officer workload table.
4. Change the market filter to `SG`. Every card and table narrows to Singapore.
5. Open **Exposure by market**. Show the per-market table and the calculation notes: no FX
   conversion, approved claims are not counted again as estimated exposure.

Talking points: figures are operational counts, not actuarial reserves; the market filter is
applied on the server; an officer would see only their own market.

### 2.2 Officer: assignment and workflow (5 minutes)

1. Sign out and sign in as `officer.au@chubb-demo.com`.
2. Open **Claims**. The list is scoped to AU. Filter by status `Submitted`.
3. Open `CLM-AU-2026-00001` (Alice Tan, motor, submitted). The detail page shows the claim,
   the empty timeline and the actions sidebar.
4. Click **Assign to me**. Status changes to `Under review` and a timeline entry appears.
5. Click **Request information** and ask for `Please upload the repair quote and two photos of
   the damage.` Status changes to `Information required`.
6. The claim is now `Information required`, so the officer cannot assess it yet. In a private
   window, sign in as `claimant.au@chubb-demo.com`, open `CLM-AU-2026-00001` and answer the
   pending question. Status returns to `Under review`.
7. Back as the officer, click **Record assessment**: describe the damage, enter `8200`,
   choose `Approve`, add a remark. Status changes to `In assessment`.
8. Try **Approve** with an amount above the assessed value. The API rejects it and the form
   shows the business-rule message. Then approve at `8200`. Status changes to `Approved`.
9. Open **Settlement**, settle at `8200` with today's date. Status changes to `Settled` and the
   settlement panel shows the amount and date.
10. Try to settle again; the action is no longer offered, and a direct API call returns `400`.

Talking points: every transition is a domain method with validation, history and an outbox
event; the buttons come from `allowedActions`, and the API still checks permissions.

### 2.3 Claimant: submission and information response (3 minutes)

1. Sign in as `claimant.au@chubb-demo.com`.
2. On the claimant dashboard, open **Submit a claim**.
3. Submit a motor claim with a description of at least 10 characters and an estimate. The new
   claim gets the next number, for example `CLM-AU-2026-00004`, and appears in the list.
4. Submit an invalid form first (short description, negative amount) to show client and server
   validation. Then submit a valid one.
5. Open the SG claimant in a private window (`claimant.sg@chubb-demo.com`) and open
   `CLM-SG-2026-00001`. It is already `Information required`; answer the pending question.
   The status returns to `Under review` and the timeline shows both the question and answer.

Talking points: a claimant can only see their own claims and only submit in their own market;
cross-market access returns `403`.

### 2.4 Notifications and asynchrony (1 minute)

1. As the officer, open the notification panel in the header. New items appear a few seconds
   after the workflow actions, written by the outbox worker, not by the request.
2. In Swagger, show `GET /api/notifications` for the same user.

### 2.5 API and tests (2 minutes)

1. In Swagger, sign in through `POST /api/auth/login`, copy the token into **Authorize**, and
   call `GET /api/claims` and `GET /api/dashboard/summary`.
2. Run the tests:

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/Claims.UnitTests/Claims.UnitTests.csproj
DOTNET_ROLL_FORWARD=LatestMajor dotnet test tests/Claims.IntegrationTests/Claims.IntegrationTests.csproj
```

Expected on this machine: 33 unit tests and 31 integration tests pass. The integration tests
seed their own SQLite database and do not touch LocalDB.

## 3. Edge cases worth showing

- An AU officer tries to open `CLM-SG-2026-00001` – `403`.
- A claimant calls `POST /api/claims` with `"market":"SG"` – `403`.
- A manager assigns a TH claim to the AU officer – `409` (wrong market).
- An officer answers an information request that belongs to the claimant – `400` business rule
  or `403` depending on the route.
- An ended claim is read-only: no more assessment, decision, settlement or upload.

## 4. What was verified

Verified on this machine:

- API end-to-end script with 44 checks: login and 401s, claim creation and numbering,
  cross-market and cross-owner 403s, assignment, double assignment, decision before assessment,
  information request and response, PDF upload and `.exe` rejection, download byte equality,
  assessment, over-estimate approval, approval, settlement, double settlement, manager
  cross-market assignment conflict, dashboard counts and outbox pending events, workload,
  by-status, filters and sorting, notifications.
- Portal in a browser: login, manager dashboard and filters, claim detail timeline and actions,
  assignment, assessment, decision, claimant dashboard, new claim submission, information
  response, exposure page.
- `dotnet build` of the API and solution, `ng build` (436 kB initial bundle).
- `dotnet test`: 33 unit + 31 integration tests pass.
- ISO currency display in a browser, after the change to `currencyDisplay: 'code'`: the
officer dashboard showed `AUD 42,000.00`, the exposure table showed `AUD`, `HKD`, `MYR`,
`SGD` and `THB` codes and `IDR 45,000` with no decimals, every claim list showed the code of
its own market, and claim detail showed `AUD 42,000.00`, `AUD 11,000.00` and
`AUD 11,000.00 · 04 Nov 2026`. No `$` symbol appeared.

Not verified:

- `docker compose up` (Docker not installed here).
- Accessibility audit, load testing and multiple API instances.

## 5. Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| API exits with `JWT signing key is missing` | Run with `ASPNETCORE_ENVIRONMENT=Development`, or set `Jwt__Key` (32+ characters) |
| `You must install .NET 8` | Use `DOTNET_ROLL_FORWARD=LatestMajor` on this machine |
| Login fails from the portal | API is not running on port 5080, or the browser is not on port 4200 (CORS) |
| 500 with `UnflushedBytes` in tests | Test project is on net8.0; use net9.0 as committed, or run on a .NET 8 runtime |
| Old demo data | Drop the database and storage folder, then restart the API |
| `dotnet ef` not found | Run from the repository root so the local tool manifest applies |
