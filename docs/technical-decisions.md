# Technical decisions

Each entry states the context, the decision and the consequences. The aim is to show the
reasoning and the trade-offs, not only the result.

## TD-1: Modular monolith, four projects

**Context.** The assessment requires a modular monolith and forbids microservices.

**Decision.** One deployable API with Domain, Application, Infrastructure and API projects.
Dependencies point inward. Application defines the interfaces that Infrastructure implements.

**Consequences.** Simple deployment and debugging. Boundaries are enforced by project
references, not by the network. A future split along the claim and reporting seams is possible
without rewriting the domain.

## TD-2: MediatR commands and queries, no generic repository

**Context.** Controllers could call EF Core directly, but then validation and authorization
would be duplicated.

**Decision.** Every use case is a MediatR request with one handler. A pipeline behaviour runs
FluentValidation. Handlers use `IApplicationDbContext` and EF Core queries directly.

**Consequences.** Controllers stay thin, validators are testable, and there is one place per
use case for access checks. No repository abstraction hides EF Core features. The cost is more
small files.

## TD-3: Rich domain model for the claim

**Context.** The workflow has many state rules (assessment before decision, settlement limits,
terminal states).

**Decision.** `Claim` is an aggregate with private setters and methods such as `Assign`,
`RequestInformation`, `RecordAssessment`, `RecordDecision` and `Settle`. Each method validates
the current state, writes status history and raises a domain event. Handlers cannot set
`Status` from outside.

**Consequences.** The rules are covered by fast unit tests and cannot be bypassed by a new
endpoint. The domain has no EF Core attributes; mapping is configured in `ClaimsDbContext`.

## TD-4: Explicit mapping, no AutoMapper

**Context.** The DTOs are small and the mapping needs names looked up in a second query.

**Decision.** `ClaimMapping` maps manually.

**Consequences.** Fewer dependencies, compile-time safety and no hidden conventions. Slightly
more code per DTO, which is acceptable at this size.

## TD-5: EF Core with SQL Server; SQLite for tests

**Context.** SQL Server is required. Tests must not depend on a developer's LocalDB state.

**Decision.** SQL Server in production and local development. Unit and integration tests use
SQLite in memory. Provider-specific configuration (rowversion) checks `Database.IsSqlServer()`.

**Consequences.** Fast, isolated tests. Two behaviours differ: SQLite has no `rowversion` and
its decimal and date handling is looser. The settlement rule therefore compares `Date` values
only, which also avoids timezone edge cases at midnight.

## TD-6: Transactional outbox instead of Kafka

**Context.** The brief mentions asynchronous event processing and Kafka, but adding a broker
would be disproportionate for a take-home and could not be verified here.

**Decision.** Domain events are serialised into an `OutboxEvents` table in the same
transaction as the business change. A hosted `OutboxPublisher` polls every three seconds and
writes in-app `Notification` rows.

**Consequences.** The business write never depends on a broker, failures are retryable and
visible, and the notification is genuinely asynchronous. The publisher is the only class to
replace when a real broker is added. Notifications are in-app only; no email is sent.

## TD-7: JWT with role claims and PBKDF2

**Context.** The API needs authentication and role-based authorization without introducing an
identity server.

**Decision.** `POST /api/auth/login` verifies a PBKDF2 hash and issues a JWT with `sub`,
`role` and `market`. The API validates issuer, audience, lifetime and signature. Passwords are
never stored in plain text and the login response does not reveal whether an email exists.

**Consequences.** The portal is stateless and the API is easy to test. There are no refresh
tokens or revocation list; tokens last eight hours in the demo. The signing key must be
provided by configuration and is at least 32 characters; start-up fails without it. The
development key is in `appsettings.Development.json` and is not a production secret.

## TD-8: Two layers of authorization

**Context.** Role checks alone are not enough: an AU officer must not read an SG claim.

**Decision.** Controller attributes check the role. Handlers call `ClaimAccessRules` to check
the row, market and ownership. List queries apply the same scope in SQL.

**Consequences.** Hiding a button in Angular is never the only control. Tests cover
cross-market reads, wrong-owner writes and role violations. The detail endpoint returns 403
rather than pretending the claim does not exist, which is a deliberate choice for a claims
organisation; a stricter anti-enumeration policy could return 404 instead.

## TD-9: Optimistic concurrency with rowversion

**Context.** Two officers could edit the same claim.

**Decision.** SQL Server `rowversion` on `Claims`. A stale update raises a concurrency
exception, mapped to `409` with a reload message. The client does not send the row version
back, because accepting a stale client value would defeat the check.

**Consequences.** No lost updates. A user must reload after a conflict. The UI shows the 409
message from the API.

## TD-10: Local file storage behind an interface

**Context.** Claim documents must be uploadable and downloadable, without cloud setup.

**Decision.** `IFileStorage` with a local disk implementation under the configured
`Storage:RootPath`. File names are generated; the original name is kept in the database.
Extensions are allow-listed and size is limited.

**Consequences.** Easy to run and test. Not suitable for multiple API instances without a
shared volume. No virus scan and no content-type sniffing. Replacing it with S3 or Azure Blob
storage means one new implementation.

## TD-11: Angular 19 standalone with signals

**Context.** The brief requires standalone components, Router, reactive forms, HttpClient and
guards.

**Decision.** Standalone components, lazy feature routes, functional guards and interceptor,
signals for component state, reactive forms for every input, and a small set of shared UI
components. Styles are plain SCSS with design tokens in `styles.scss`.

**Consequences.** No NgModules and no state library; the portal is small enough for service
and component signals. The bundle is about 436 kB initial. Role-aware navigation and route
guards keep users out of pages they cannot use, and the API remains the authority.

## TD-12: Currency display without FX conversion

**Context.** Six markets use different currencies. A single combined total would be
misleading without exchange rates.

**Decision.** Per-claim and per-market amounts show the ISO code (`AUD 8,500.00`). Portfolio
totals show plain numbers with a note that currencies are not converted.

**Consequences.** Honest reporting. A real portfolio view needs an FX rate source and an
as-of date, which is out of scope.

## TD-13: "Exposure" definitions

**Decision.** `OutstandingEstimatedExposure` sums `estimatedLoss` for active claims only.
`ApprovedButUnsettledExposure` sums approved amounts for `Approved` claims.
`SettledAmount` sums settlements. An approved claim is not counted again in estimated
exposure.

**Consequences.** The three figures describe different stages without double counting. These
are operational indicators, not reserves: no IBNR, discounting or reinsurance.

## TD-14: .NET runtime workaround on the build machine

**Context.** The API targets .NET 8 as required, but this machine only has the .NET 9
runtime. Running the API with `DOTNET_ROLL_FORWARD=LatestMajor` works. The first integration
test run failed with every request returning 500:
`The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`.
This is a mismatch between the net8 `Microsoft.AspNetCore.TestHost` package and the .NET 9
shared framework.

**Decision.** Keep the API on `net8.0`. Target `net9.0` for the integration test project and
use `Microsoft.AspNetCore.Mvc.Testing` 9.0.4, which matches the installed runtime.

**Consequences.** All 31 integration tests pass here. On a machine with the .NET 8 runtime,
revert the test project to `net8.0` and `Microsoft.AspNetCore.Mvc.Testing` 8.0.11 (documented
in the README). This is an environment workaround, not an application design choice.

## TD-15: Seed data through the domain, not SQL

**Context.** Demo data must look realistic and stay consistent with the workflow.

**Decision.** `DatabaseSeeder` creates users and drives seeded claims through the real
aggregate methods. Seeding is idempotent and runs after migration when `AutoMigrate` is true.

**Consequences.** History and outbox events are valid, and a seeded "settled" claim really
passed through assessment and approval. Seeding is slower than bulk SQL but runs once.

## TD-16: Deferred work (not implemented)

Everything above describes code in this repository. The items below are **not** implemented,
and are recorded so the gap is explicit rather than implied:

| Item | Why it is not here | What it would take |
| --- | --- | --- |
| Kafka or another broker | The assessment forbids unnecessary infrastructure; the outbox is the seam | A producer in `OutboxPublisher` and separate consumers |
| Email or SMS notifications | No mail server available; notifications are in-app rows | A consumer that reads the outbox and sends mail |
| FX conversion of portfolio totals | Needs a rate source and an as-of date; totals are labelled as unconverted | A rates table, a rate provider and a conversion policy |
| Refresh tokens, revocation, lockout | Out of scope for a stateless demo | A token store and an identity provider or custom store |
| Object storage and virus scanning | Local disk is enough when there is one API instance | An `IFileStorage` implementation plus a scanner step |
| Frontend test coverage | 23 specs cover the format helpers, the money pipe and the status badge; pages, services and guards have none | Specs for services, guards and the main pages |
| Playwright or other end-to-end tests | The API script and the browser walkthrough covered the journeys by hand | A Playwright project against the running stack |
| CI pipeline | No repository automation was requested | A workflow that builds, tests and builds the portal |
| Docker Compose run | Docker was not installed on the build machine | Run it once and record the result |
