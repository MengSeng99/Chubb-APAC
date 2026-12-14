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
7. Back as the officer, upload a small PDF with **Upload document** and open it again to show
   the download link. A file with another extension is refused with a message.
8. Click **Record assessment**: describe the damage, enter `8200`, choose `Approve`, add a
   remark. Status changes to `In assessment`.
9. Try **Approve** with an amount above the assessed value. The API rejects it and the form
   shows the business-rule message. Then approve at `8200`. Status changes to `Approved`.
10. Open **Settlement**, settle at `8200` with today's date. Status changes to `Settled` and
    the settlement panel shows the amount and date.
11. Try to settle again; the action is no longer offered, and a direct API call returns `400`.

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

## 4. API endpoints worth showing

Swagger is at <http://localhost:5080/swagger>. These are the requests that show the design
fastest; every one needs a bearer token except login and health.

| Method and path | Role | What it shows |
| --- | --- | --- |
| `POST /api/auth/login` | anonymous | JWT with role and market claims |
| `GET /api/claims?status=Submitted` | any | Server-side scoping by role and market |
| `GET /api/claims/track/CLM-AU-2026-00001` | any | Detail plus `allowedActions` |
| `POST /api/claims/{id}/assign` | officer, manager | Officers may assign only to themselves |
| `POST /api/claims/{id}/request-information` | officer, manager | Status moves to `InformationRequired` |
| `POST /api/claims/{id}/information-responses` | claimant | Answer returns the claim to `UnderReview` |
| `POST /api/claims/{id}/assessment` | officer, manager | Assessment before any decision |
| `POST /api/claims/{id}/decision` | officer, manager | Approval amount limited to the assessment |
| `POST /api/claims/{id}/settlement` | officer, manager | Settle once, then `400` |
| `GET /api/dashboard/summary` | officer, manager | Counts and the three exposure figures |
| `GET /api/dashboard/exposure-by-market` | officer, manager | Per-market amounts in local currency |
| `GET /api/notifications` | any | Rows written by the outbox worker |
| `GET /health` | anonymous | Liveness |

Two edge cases are quick to show with `curl` or Swagger: an AU officer opening an SG claim
returns `403`, and a manager assigning a TH claim to an AU officer returns `409`.

## 5. Suggested presentation sequence

About 12 minutes, with the API and the portal already running.

1. **Two minutes – the shape.** Show the repository layout, the four backend projects and the
   dependency direction. Mention the outbox and the two layers of authorisation.
2. **Three minutes – manager view.** Portfolio cards, market filter, exposure by market, the
   note that currencies are not converted.
3. **Four minutes – officer workflow.** Pick up a claim, request information, answer as the
   claimant, assess, try to approve too much, approve, settle, try to settle again.
4. **One minute – claimant view.** Submit a claim, show validation, see it in the list.
5. **One minute – asynchrony.** Open the notification panel after the actions and show the
   rows that the background worker created.
6. **One minute – tests.** Run the two `dotnet test` commands, or show the recorded output.
7. **Questions.** Use section 6 below.

## 6. Questions the panel may ask

- **Why a modular monolith?** The brief requires it, and the claim workflow is one
  transaction. Four projects keep the boundaries visible without network calls.
- **Why no Kafka?** The outbox is the seam. A broker would add infrastructure that could not
  be tested here. Notifications are created asynchronously instead.
- **How do you stop an AU officer reading an SG claim?** Controllers check the role and
  `ClaimAccessRules` checks the row and market. List queries apply the same filter in SQL, and
  the API returns `403` on a direct detail request.
- **Why are portfolio totals not converted?** Without a rate source and an as-of date a single
  total would be misleading. Per-claim and per-market amounts show the ISO code instead.
- **What happens with two officers on one claim?** SQL Server `rowversion` raises a concurrency
  error, the API returns `409` and the user reloads.
- **Why can the officer not assess while information is pending?** The domain only allows an
  assessment from `UnderReview` or `Assessment`. The claimant must answer first.
- **What if the outbox worker fails?** The row stays pending, the attempt count and last error
  are stored, and the poller retries up to five times.
- **How do you know it works?** 33 unit tests, 31 integration tests, a 32-check API
  walkthrough from a fresh clone and a browser pass over the main pages. The Docker stack is
  the one part that was never run here.
- **What would you do next?** A real broker, FX rates, object storage with scanning, refresh
  tokens and Playwright tests.

## 7. What was verified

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

## 8. Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| API exits with `JWT signing key is missing` | Run with `ASPNETCORE_ENVIRONMENT=Development`, or set `Jwt__Key` (32+ characters) |
| `You must install .NET 8` | Use `DOTNET_ROLL_FORWARD=LatestMajor` on this machine |
| Login fails from the portal | API is not running on port 5080, or the browser is not on port 4200 (CORS) |
| 500 with `UnflushedBytes` in tests | Test project is on net8.0; use net9.0 as committed, or run on a .NET 8 runtime |
| Old demo data | Drop the database and storage folder, then restart the API |
| `dotnet ef` not found | Run from the repository root so the local tool manifest applies |
