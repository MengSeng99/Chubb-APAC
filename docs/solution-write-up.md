# Solution write-up

## 1. The brief as I read it

The brief is deliberately open. It asks for a claims platform for the APAC region, a modular
monolith, a fixed stack, and effective use of AI. It does not define the claim workflow, the
reporting figures, the roles, or what "APAC" means for data access. Those gaps are the
interesting part, so I state my reading of them and build against it.

| Open point | My reading |
| --- | --- |
| Which claims process? | One general-insurance claim lifecycle shared by all markets: submit, assign, request information, assess, decide, settle. |
| Who are the users? | Three roles: claimant, claims officer, manager. Market membership is a property of the user, not of a tenant. |
| Which markets? | Six: AU, SG, HK, MY, TH, ID, each with its own currency and its own officer and claimants. |
| What is exposure? | Estimated loss on active claims. An operational indicator, not an actuarial reserve. |
| Must it be production-ready? | No. It must be honest, runnable and explainable in a short walkthrough. |

## 2. Scope: built and not built

**Built, working, tested**

- Claim creation with validation and a per-market claim number.
- Assignment with row-level rules (officers assign to themselves; managers to any officer in
  the claim's market).
- Information requests and claimant responses, with status changes and history.
- Assessments, one or more per claim, and the approve or reject decision.
- Settlement with amount and date rules, and terminal states.
- Document upload and download, with an extension allow-list and a 10 MB limit.
- Role and row scoped reads and writes, enforced in handlers and in SQL.
- Manager dashboards: counts by status, officer workload, exposure by market.
- Transactional outbox and in-app notifications through a polling publisher.
- 33 unit tests, 31 integration tests, 23 portal unit specs, and a runnable demo.

**Not built, on purpose**

A message broker, email, FX conversion, refresh tokens, user administration, object storage,
virus scanning, end-to-end browser tests, and a CI pipeline. Each one is in the deferred-work
table (TD-16) with what it would take. I would rather name a gap than ship a stub.

## 3. Decomposition

The brief asks for a modular monolith. I used four projects so that the boundaries are enforced
by the compiler, not by discipline:

```
Claims.API             controllers, JWT, middleware, Swagger, composition root
Claims.Application     commands, queries, validators, DTOs, access rules, dashboard
Claims.Domain          Claim aggregate, lifecycle rules, history, domain events
Claims.Infrastructure  EF Core, migrations, seed, tokens, hashing, files, outbox
```

`API -> Application -> Domain`. Infrastructure implements interfaces that Application declares
(`IApplicationDbContext`, `ITokenService`, `IPasswordHasher`, `IFileStorage`,
`IDateTimeProvider`, `IClaimNumberGenerator`) and is wired in `Program.cs`. Domain references
neither EF Core nor ASP.NET.

Why not fewer projects? One project would let a controller call `DbContext` directly, and the
assessment is partly about separation. Why not more? A separate reporting service or a read
model would add deployment and consistency problems with no benefit at this size.

Within the backend, each use case is one MediatR request and one handler. A pipeline behaviour
runs FluentValidation before the handler. Controllers do three things: authorize by role, send
the request, return the result. This keeps validation, access checks and domain rules in one
place per use case.

## 4. Domain model

`Claim` is a proper aggregate: private setters, and methods named for the business action
(`Assign`, `RequestInformation`, `RespondToInformation`, `RecordAssessment`, `RecordDecision`,
`Settle`). Each method checks the current status, appends a `ClaimStatusHistory` row and raises
a domain event. No handler can write `Status` from outside.

Rules that live in the aggregate, not in endpoints:

- an incident date cannot be in the future;
- an assessment needs an assigned claim and the right officer or a manager;
- a decision needs at least one assessment;
- an approved amount cannot exceed the assessed amount or the estimated loss;
- a settlement cannot exceed the approved amount or be dated before the decision;
- rejected and settled are terminal.

Two data-model details that cost me debugging time and are worth explaining:

1. **Every key is a `Guid` created in the domain**, so EF Core assumed a non-default key meant
   an existing row. New history rows became `UPDATE` statements and claim creation failed with
   a concurrency conflict. The fix is `ValueGenerated.Never` in `OnModelCreating`; no schema
   change.
2. **Settlement compares dates, not timestamps.** A settlement recorded just after midnight was
   rejected against a decision made just before it. Comparing `.Date` fixed the bug and is also
   the correct business rule.

## 5. Data and persistence

SQL Server with EF Core 8. The database is normalised: users, claims, status history,
assessments, documents, notifications, outbox events. Keys and indexes are in the database
design document.

Points that matter:

- Writes load the aggregate with its children and save once, so the status change, the history
  row and the outbox row commit together.
- Reads use `AsNoTracking` projections straight into DTOs.
- Optimistic concurrency uses SQL Server `rowversion`, and a stale update returns `409`. The
  client does not send the row version back, because a stale client value would defeat the
  check.
- Tests use SQLite in memory. Provider-specific setup is guarded with `Database.IsSqlServer()`,
  so the API code stays the same.
- Seed data is created by driving the real aggregate methods, so a seeded "settled" claim
  really passed through assessment and approval, and its history and events are valid.

## 6. Authorization

Role checks alone would let an AU officer read an SG claim. So there are two layers, and both
are mandatory:

1. `[Authorize(Roles = ...)]` on the controller action.
2. Row scope in the handler through `ClaimAccessRules`: claimants see their own claims,
   officers see their market, managers see everything. List queries apply the same scope in
   SQL, so a filtered list cannot leak a row that a detail request would hide.

The API never takes a user id from the client as identity; `ICurrentUser` is built from the
validated JWT. The detail response also returns the actions the caller may take, and the UI
uses that list to show buttons. The UI is a convenience; the API validates again.

The detail endpoint returns `403` for a claim outside your scope rather than `404`. That is a
deliberate choice for a claims organisation: it tells a legitimate user why they were refused.
A stricter anti-enumeration policy would return `404`.

## 7. Asynchronous work

Domain events are written to an `OutboxEvents` table in the same transaction as the business
change. A hosted `OutboxPublisher` polls every three seconds, takes a batch of unprocessed rows
and writes in-app `Notification` rows. Failures are recorded with an attempt count and error
text, so a failure is visible and retryable.

The brief mentions asynchronous processing, and Kafka by example, but also forbids
unnecessary infrastructure. An outbox gives the same properties that matter here - the write
never depends on a broker, and events are not lost - and it can be tested in the same process.
The publisher is the single class to replace when a broker arrives. No email is sent.

## 8. Frontend

Angular 19 with standalone components and lazy feature routes:

- `core/` - models, API base URL, auth, claim, dashboard and notification services,
  interceptor, functional guards, formatting helpers.
- `layout/` - the shell, with role-aware navigation and a notification panel.
- `features/` - login, officer inbox, assigned claims, claim detail, new claim, claimant
  dashboard and claim list, manager dashboard, status list, workload, exposure, forbidden.
- `shared/` - status badge, money pipe, loading, empty state, pagination, claims table,
  dashboard filter.

State is held in signals inside services and components; there is no NgRx. Reactive forms
handle input and show server validation messages per field. The interceptor adds the bearer
token and sends a `401` back to the login page. Guards check authentication and role before a
feature loads.

The claim detail page is the centre of the app: it shows the claim, its history, its documents
and the action sidebar, and it recomputes the allowed actions from the API response after each
action.

## 9. Money and exposure

Six currencies. A single combined total would be a lie without exchange rates, so:

- per-claim and per-market amounts show the ISO code: `AUD 8,500.00`;
- portfolio totals show plain numbers with a visible note that currencies are not converted;
- IDR drops the decimals, because 2,500,000.00 IDR is noise.

Exposure has three separate figures that do not double count: outstanding estimated exposure
(active claims only), approved but unsettled, and settled amount. An approved claim is not
counted again in estimated exposure. That rule is stated in the UI and covered by a unit test.

## 10. Trade-offs

| Choice | Alternative | Why I chose this |
| --- | --- | --- |
| Modular monolith, 4 projects | Microservices per context | The brief forbids microservices; one deployable is easier to run and explain in 20 minutes |
| Rich domain model | Anaemic model with service layer | The workflow rules are the risky part; putting them in one tested place removes whole classes of bugs |
| MediatR per use case | Fat controllers | One place per use case for validation, access checks and side effects |
| Hand-written mapping | AutoMapper | Small DTOs; explicit code is faster to review, and names need a second query anyway |
| EF Core in handlers | Generic repository | The repository hid EF features and added no behaviour |
| Transactional outbox | Kafka | Same reliability with no extra infrastructure; the publisher is the seam |
| Local file storage | S3 or Blob | Runs with no cloud account; one interface to swap later |
| `403` out of scope | `404` for all out-of-scope claims | Honest refusal for a claims team; noted as a policy decision |
| In-app notifications | Email or SMS | No mail server available; the outbox makes it a later consumer |
| JWT with no refresh | Session store or identity server | Stateless and easy to test in a sprint; tokens last 8 hours in the demo |

## 11. How AI was used

AI wrote most of the code, and I directed it. I set the stack, the folder layout, the "no fake
data" and "no unverified claims" rules, and the product decisions (exposure definitions, no FX
conversion, outbox instead of Kafka, local file storage). I reviewed each layer as it appeared
and ran the system after each stage.

Several AI suggestions were rejected or corrected because they were wrong or disproportionate:
AutoMapper, a generic repository, a Kafka producer, returning a stale row version from the
client, and a test suite that was changed to match bad assertions instead of fixing the code.
The details, including four real defects the AI introduced and how they were found, are in the
AI journal.

## 12. Verification

I do not report a feature as working until I have seen it work. On the exported package:
build succeeded with no warnings, 33 unit tests and 31 integration tests passed, the portal
built, and 23 portal specs passed. A script exercised the live API end to end, and I walked the
claimant, officer and manager journeys in a browser.

Not verified: `docker compose up` (Docker was not installed on my machine), migration commands
run from a clean SQL Server, accessibility, load and multi-instance behaviour. These are named
as gaps rather than implied to work.

## 13. What I would do with more time

1. Publish outbox events to Kafka, with consumers for email and analytics.
2. FX rates with an as-of date, so portfolio totals can be compared honestly.
3. Object storage plus virus scanning for claim documents.
4. Refresh tokens, account lockout and an audit export for compliance.
5. Playwright journeys for the claimant and officer paths, and page-level Angular specs.
6. Update the Angular toolchain (the current one reports transitive advisories).
7. Run the Compose stack and add a CI workflow that builds and tests on every push.
