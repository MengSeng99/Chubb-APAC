# AI journal

This journal records how AI was used to build the assessment, which decisions were
deliberate, which problems the AI created and how they were fixed, and what was actually
verified. It is written to be useful to a reviewer, not to advertise the tooling.

## How I worked

I used an AI coding assistant for the whole implementation: scaffolding, domain and
application code, the Angular portal, tests and documentation. I set the constraints up
front (stack, folder layout, no microservices, no fake data, honest reporting) and made the
product decisions: how exposure is defined, that currency totals are not converted, that
documents are stored locally, that the outbox publishes in-app notifications instead of
Kafka. I reviewed and ran the result at each stage: builds, an end-to-end API script, the
browser walkthrough and the test suites.

The most important rule I kept: do not report a feature or a test as working until it has
been executed and the output seen. Several claims in this journal are marked unverified for
that reason.

This journal is a record of decisions and evidence, not a chat transcript. The tool does not
keep verbatim prompts, so where a detail of the conversation is uncertain I say so rather
than reconstructing it.

## What I asked the AI

The tool does not keep verbatim prompts, so these are the instructions I gave, in my own
words, grouped by phase. They are not quotes.

**Constraints, before any code**

- Build a take-home for the Chubb APAC brief: .NET 8 API, Angular 19 portal, SQL Server,
  modular monolith. No microservices, no extra infrastructure.
- Use these folder names and this project split: Claims.API, Claims.Application,
  Claims.Domain, Claims.Infrastructure, plus unit and integration test projects.
- Seed realistic demo data for six markets. No hard-coded fake responses in the UI.
- Do not tell me a feature or a test passes unless you ran it. Mark gaps as gaps.

**Design**

- Model the claim as an aggregate with methods for each workflow action, and keep the status
  rules inside it. Give me a status history table and domain events.
- Define exposure clearly: active estimated loss, approved but unsettled, and settled, with no
  double counting. Six currencies, so do not convert totals; show ISO codes instead.
- Authorise at two levels: role on the controller, row and market scope in the handler. Lists
  must apply the same scope in SQL.
- Use an outbox table and a polling publisher for notifications. No Kafka.

**Build**

- Write the EF Core configuration, migration and seeder. Use `Guid` keys.
- Write the MediatR handlers, FluentValidation validators and ProblemDetails error handling.
- Scaffold the Angular app: standalone components, lazy routes, guards, interceptor, reactive
  forms, signals, a role-aware shell, claim list, detail, dashboards and exposure.
- Write unit tests for the lifecycle and access rules and integration tests through the real
  HTTP pipeline.

**Review and correction**

- Review this handler for missing access checks.
- These three tests fail; tell me whether the code or the assertion is wrong before you change
  either.
- This endpoint returns 409 when I create a claim. Find the cause.
- The demo steps failed at this point. Explain why, and fix the guide rather than the API.
- Check that every statement in this document matches code that exists.
- Add tests so `ng test` passes, then update the README limitation. Keep it small.

**Packaging**

- Export only committed files, check the archive for ignored or secret files, and run the
  build and the tests on the exported copy, not on my working copy.

## What I accepted, changed and rejected

| Area | Suggestion | Outcome | Reason |
| --- | --- | --- | --- |
| Project layout | Four projects: API, Application, Domain, Infrastructure | Accepted | The brief asks for a modular monolith with visible boundaries |
| Mapping | AutoMapper for DTOs | Rejected | Small DTOs, and two needs a second query for names; explicit mapping is easier to review |
| Data access | Generic repository over EF Core | Rejected | It hides EF features and adds a layer with no behaviour |
| Events | Kafka producer and consumers | Rejected for now | The brief forbids unnecessary infrastructure; an outbox gives the same seam and can be tested |
| Money display | One formatted total with a currency symbol | Rejected | Six currencies; a combined total would be misleading without FX rates |
| Concurrency | Client sends the row version back | Rejected | A stale client value would defeat the check |
| Integration tests | net8.0 with TestHost 8.x | Modified | Every request returned 500 on the .NET 9 runtime here; the test project now targets net9.0 |
| Angular template | `@else if (data(); as d)` | Rejected by the compiler | Replaced with `@else { @let d = data()!; ... }` |
| Demo script | Assessment straight after the information request | Corrected | The API refused it; the claimant answers first |
| Test expectations | Change the app to match three failing assertions | Rejected | The assertions were wrong (workload counts active claims only, date rules, unassigned claims) |

## How I reviewed the generated code

- I set the stack, folder names and rules before code generation, then reviewed each layer
  as it appeared: the aggregate first, then handlers, then controllers, then the portal.
- I did not accept behaviour on trust. Every claim in the verification ledger comes from a
  command I ran: `dotnet build`, `dotnet test`, `ng build`, a Python script against the live
  API, or a browser session.
- When a test failed I checked whether the code or the test was wrong before changing either.
  That is how the wrong assertions in the integration suite were found, and how the demo
  guide error was found later.
- I kept the fixes in the domain and infrastructure where they belonged: `ValueGenerated.Never`
  in `OnModelCreating` rather than patches in each handler; date-only settlement in the
  aggregate rather than in one endpoint.
- The documentation names what was not verified (Docker Compose, accessibility, load) instead
  of implying full coverage.

## Chronological log

### 1. Skeleton and stack

**Goal.** Four backend projects, one Angular app, two test projects, exact folder names from
the brief.

**What the AI did.** Created the solution, project references, package versions (.NET 8,
EF Core 8, MediatR, FluentValidation, Angular 19) and the folder layout.

**Check.** `dotnet build` and `ng new` succeeded. No product code yet.

### 2. Domain first

**Goal.** Put the claim rules in one place before building endpoints.

**What the AI did.** Wrote `Claim` as an aggregate with private setters and explicit methods
for assignment, information requests, assessment, decision and settlement. Added
`ClaimStatusRules`, status history rows and domain events on every transition.

**Decision I made.** Approved claims are "awaiting settlement", not "closed". Settled amounts
are reported separately, and active estimated exposure excludes approved claims to avoid
double counting. This is documented in the dashboard notes and the technical decisions.

**Check.** Unit tests for the lifecycle were written early; they found two assertions that
expected the base `DomainException` while the domain throws the more specific
`InvalidStatusTransitionException`. Changed the assertions to `Assert.ThrowsAny<DomainException>`.

### 3. API and persistence

**Goal.** EF Core with SQL Server, JWT, Swagger, ProblemDetails, seed data, document storage.

**What the AI did.** `ClaimsDbContext` with table and index configuration, explicit enum to
string conversions, unique claim number, rowversion concurrency. Initial migration.
`DatabaseSeeder` that drives real aggregate methods. PBKDF2 hashing, JWT service, exception
middleware, controllers, MediatR handlers, FluentValidation validators.

**Problem 1: new child rows were saved as updates.** Every entity key is a `Guid` generated in
the domain. EF assumed a non-default key meant an existing row, so adding a status history row
to a new claim produced an `UPDATE` with no matching row. The API returned
`409 Concurrency conflict` on claim creation. **Fix:** mark every `Guid Id` property
`ValueGenerated.Never` in `OnModelCreating`. No schema change was needed.

**Problem 2: settlement failed at midnight.** The settlement rule compared full timestamps.
An end-to-end test recorded the decision just before midnight and the settlement just after,
and the API rejected a valid settlement. **Fix:** compare `.Date` only. Date-only is also the
right business rule for a settlement date.

**Problem 3: Angular template syntax.** A template used `@else if (data(); as d)`, which the
Angular compiler rejects. **Fix:** moved to `@else { @let d = data()!; ... }`. Also had to
import `DatePipe` and `DecimalPipe` explicitly in standalone components.

**Check.** A 44-check Python script against the running API (`/tmp/e2e.py`, not part of the
repository) passed all 44 checks: auth failures, creation and numbering, cross-market 403s,
assignment conflicts, workflow ordering, upload and download, settlement limits, dashboard
counts, outbox processing and notifications. The portal was then checked in a browser on
login, dashboards, claim detail, assignment, assessment, decision, new claim and information
response.

### 4. Frontend

**Goal.** A portal that shows the workflow without hiding the API model.

**What the AI did.** Standalone Angular 19 components, lazy routes, functional guards and
interceptor, signals, reactive forms, a shell with role-aware navigation, claims table with
filters and sorting, detail page with timeline and action sidebar, dashboard with cards and
market filter, exposure page, notification panel.

**Decision I made.** Show ISO currency codes per market and do not convert portfolio totals.
The UI says the totals are not FX converted. A single number without that note would be
misleading.

**Check.** `ng build` passed (436 kB initial). Pages were opened in a browser with seeded
data. I re-checked the later change to `currencyDisplay: 'code'` in the browser: the officer
dashboard showed `AUD 42,000.00`, the exposure table showed a code on each market row, claim
detail showed `AUD 11,000.00 · 04 Nov 2026`, and no `$` symbol appeared.

### 5. Tests

**Goal.** Real coverage of the risky logic, not coverage theatre.

**What the AI did.** 33 unit tests for the lifecycle, access rules, exposure calculations,
claim number generation and password hashing, using SQLite in memory. 31 integration tests
that host the real API with `WebApplicationFactory`, a private SQLite database, seeded demo
users and temporary file storage.

**Problems found and fixed while running them:**

- The exposure test inserted claims assigned to a random officer id that did not exist in
  `Users`, so SQLite rejected the foreign key. Fixed by creating an officer user and using its
  id.
- The integration tests initially failed with every request returning `500`:
  `The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`.
  Cause: the API targets net8.0 but this machine only has the .NET 9 runtime, and the net8
  TestHost package is incompatible with that runtime. Fix: the integration test project
  targets net9.0 with `Microsoft.AspNetCore.Mvc.Testing` 9.0.4. The API stays on net8.0, as
  required. The README explains how to revert on a .NET 8 machine.
- Three integration assertions were wrong, not the application: workload counts active claims
  only (the settled AU claim is not active); a settlement dated yesterday is before a decision
  made today; and an unassigned claim cannot be decided (403 before the domain check). The
  tests now assign the claim first and assert the correct expectations.

**Check.** `dotnet test`: 33/33 unit and 31/31 integration pass. Integration tests never touch
LocalDB.

### 6. Documentation, Docker and reset

**What the AI did.** Reset LocalDB and the storage folder so the demo starts from the seeded
14 claims. Wrote this journal, the README, the five docs pages and a Compose stack (SQL
Server 2022, API image, nginx image for the portal) with Dockerfiles.

**What I could not verify.** Docker is not installed on this machine, so `docker compose up`
was never run. The Dockerfiles follow the same commands that were run locally, but they are
untested. The database reset was verified: the API log said
`Seeded 13 users and 14 claims across six markets` and `/health` returned `ok`.

### 7. Rehearsal from a fresh clone

**Goal.** Check that a reviewer gets a copy that runs, not only one that builds.

**What the AI did.** Cloned the public repository into a temporary folder, built it,
installed the portal packages, dropped the LocalDB database and the storage folder, then
followed the demonstration guide step by step.

**Problem 4: the demo script asked for an assessment too early.** Step 6 recorded an
assessment straight after the information request, while the claim was `Information
required`. The API refused it with `400` and `Cannot move claim from InformationRequired to
the requested action`. The API and the domain rules are right: the officer must wait for the
answer. The guide was wrong. **Fix:** moved the claimant's answer before the assessment in
the walkthrough and renumbered the steps.

**Check.** The corrected walkthrough passed 32 of 32 API checks, and the dashboard, exposure
and claim detail pages were opened in a browser from the same clone.

### 8. Submission package

**What the AI did.** Added Mermaid diagrams to the architecture and database documents, a
`.env.example` with placeholders only, a security section in the README, a deferred-work
table in the technical decisions, a submission checklist, and the API and presentation
sections of the demonstration guide. The demonstration guide gained a document upload step.

**What I checked.** Every documentation change describes code that exists in this
repository. I read the controllers, handlers, access rules, outbox publisher and Angular
routes before writing them, and re-ran the build, the tests and the portal build on a copy
exported from Git so the package matches the submitted source.

## Verification ledger

| Item | Status |
| --- | --- |
| Backend build | Passed |
| Unit tests (33) | Passed |
| Integration tests (31) | Passed |
| Angular production build | Passed |
| API end-to-end script (44 checks) | Passed |
| Browser walkthrough of main pages | Passed, including the ISO currency display |
| Database reset and reseed | Passed |
| Docker Compose | Not run (Docker unavailable) |
| Accessibility, load, multi-instance | Not tested |

## What I would do next with more time

- Publish outbox events to Kafka and add separate consumers for email and analytics.
- Add FX rates with an as-of date so portfolio totals can be compared honestly.
- Replace local file storage with object storage and add malware scanning.
- Add refresh tokens, account lockout and an audit export.
- Add Playwright tests for the critical claimant and officer journeys.
- Run the Compose stack on a machine with Docker and add a CI pipeline.
