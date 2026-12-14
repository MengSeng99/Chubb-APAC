# Architecture

## 1. Context

The platform handles general insurance claims in six APAC markets: Australia, Singapore,
Hong Kong, Malaysia, Thailand and Indonesia. Three roles use it:

- **Claimant** submits a claim for their own market and answers information requests.
- **Claims officer** works claims in their own market: assign to self, request information,
  assess, decide and settle.
- **Manager** sees and acts on the whole APAC portfolio.

The assessment asks for a modular monolith with a clean separation between transport,
application logic, domain rules and infrastructure. Microservices, a message broker and a
separate read model are explicitly out of scope.

## 2. Solution structure

```
Claims.API             controllers, JWT setup, middleware, Swagger, Program.cs
   │
Claims.Application     commands, queries, validators, DTOs, access rules, dashboard
   │
Claims.Domain          Claim aggregate, lifecycle, entities, domain events, exceptions
   ▲
Claims.Infrastructure  EF Core, migrations, seeding, JWT tokens, PBKDF2, files, outbox
```

Dependencies point inward: `API → Application → Domain`. Infrastructure implements
interfaces declared in Application (`IApplicationDbContext`, `ITokenService`,
`IPasswordHasher`, `IFileStorage`, `IDateTimeProvider`, `IClaimNumberGenerator`) and is
composed in `Program.cs`. Domain has no EF Core or ASP.NET references.

```mermaid
flowchart LR
    subgraph Browser["Browser"]
        SPA["Angular 19 portal<br/>standalone components, guards, signals"]
    end

    subgraph Backend[".NET 8 Web API"]
        API["Claims.API<br/>controllers, JWT, middleware, Swagger"]
        APP["Claims.Application<br/>MediatR handlers, validators, access rules"]
        DOM["Claims.Domain<br/>Claim aggregate, lifecycle rules"]
    end

    subgraph Infrastructure["Claims.Infrastructure"]
        EF["EF Core 8 DbContext"]
        FILES["Local file storage"]
        OUTBOX["OutboxPublisher<br/>hosted service, 3 s poll"]
    end

    DB[("SQL Server<br/>ChubbClaims")]

    SPA -->|"REST + Bearer JWT"| API
    API --> APP --> DOM
    APP --> EF
    EF --> DB
    APP --> FILES
    EF -.->|"outbox rows in the same transaction"| OUTBOX
    OUTBOX -->|"Notification rows"| DB
    SPA -->|"GET /api/notifications"| API
```

## 3. Request pipeline

```
Angular component
  → HttpClient + auth interceptor (Bearer token)
    → controller action ([Authorize] role check)
      → MediatR Send
        → ValidationBehaviour (FluentValidation)
          → command / query handler
            → access rules (row-level check)
              → Claim aggregate method (business rules, history, domain events)
                → ClaimsDbContext.SaveChangesAsync (outbox rows added in the same save)
                  → SQL Server
```

Reads use `AsNoTracking` projections. Writes load the aggregate with children, call domain
methods and save once. There is no generic repository: handlers use the EF Core query surface
directly, which keeps the assessment code small and reviewable.

The same path for one workflow action:

```mermaid
sequenceDiagram
    autonumber
    participant U as Officer (Angular)
    participant C as ClaimsController
    participant V as ValidationBehaviour
    participant H as Command handler
    participant A as Claim aggregate
    participant S as ClaimsDbContext
    participant O as OutboxPublisher

    U->>C: POST /api/claims/{id}/assessment
    C->>V: MediatR Send(command)
    V-->>C: valid, or 400 ProblemDetails
    V->>H: Handle(command)
    H->>H: ClaimAccessRules.CanManageWorkflow
    H->>A: RecordAssessment(...)
    A->>A: check status, add history, raise event
    H->>S: SaveChangesAsync (claim + history + outbox row)
    S-->>H: committed
    H-->>U: 200 ClaimDetailDto
    Note over O,S: later poll
    O->>S: read unprocessed outbox rows
    O->>S: insert Notification, mark processed
```

## 4. Claim lifecycle

```
Submitted ──assign──▶ UnderReview ──request info──▶ InformationRequired
                          │                              │
                          │◀──── claimant responds ──────┘
                          │
                          ├── assessment ──▶ Assessment ──approve──▶ Approved ──settle──▶ Settled
                          │                       └────reject────▶ Rejected
                          └── (assessment recorded directly from UnderReview)
```

Rules enforced in `Claims.Domain/Claims/Claim.cs` and `ClaimStatusRules.cs`:

- A future incident date is rejected at creation.
- A claim needs a minimum description length and a non-negative estimated loss.
- Only an assigned claim can be managed, and only by the assignee or a manager.
- A decision needs at least one assessment.
- An approved amount cannot exceed the assessed amount or the estimated loss.
- A settlement needs an approved claim, cannot exceed the approved amount, and cannot be
  dated before the decision date.
- Rejected and settled claims are terminal.
- Every transition adds a `ClaimStatusHistory` row and a domain event.

## 5. Authorization

Two layers, both mandatory:

1. **Role** on the controller action, for example
   `[Authorize(Roles = "ClaimsOfficer,Manager")]`.
2. **Row scope** in the handlers through `ClaimAccessRules`:
   - claimants see only their own claims;
   - officers see claims assigned to them or in their market;
   - managers see everything;
   - officers may assign only to themselves and only inside their market.

The API never accepts a user id from the client as identity. `ICurrentUser` is built from the
validated JWT (`sub`, `role`, `market`). List queries apply the same scope in SQL, so a
filtered list cannot leak rows that a detail request would hide.

`ClaimActionPolicy` computes the allowed actions that the detail endpoint returns. The UI uses
them to show or hide buttons; the API still validates every action.

## 6. Asynchronous work: transactional outbox

A business change and its integration event are written in one database transaction.
`ClaimsDbContext.SaveChangesAsync` copies domain events from tracked aggregates into
`OutboxEvents`. `OutboxPublisher` is a hosted service that polls every three seconds, takes a
batch of unprocessed rows, and turns each event into an in-app `Notification` row for the
affected user. Failures are recorded with an attempt count and error text.

The publisher is deliberately a seam. In a fuller system it would publish to Kafka (or
another broker) and separate consumers would send email or update analytics. No broker was
added because the assessment forbids unnecessary infrastructure.

## 7. Frontend

Angular 19 standalone components with lazy-loaded feature routes:

```
core/      models, API base URL, auth/claim/dashboard/notification services,
           interceptor, guards, formatting helpers
layout/    shell with role-aware navigation and notification panel
features/  auth, dashboard, claims (list, detail, new, track), exposure, not-found
shared/    status badge, money pipe, loading, empty state, pagination, claims table,
           dashboard filter
```

State is held in signals inside services and components. Route guards check authentication
and role before loading a feature. The auth interceptor adds the token and sends the user to
the login page on a 401. Reactive forms handle validation, with server-side validation
messages shown per field.

Money is formatted per market using the ISO currency code (`AUD 8,500.00`). Portfolio totals
add different currencies without FX conversion and say so in the dashboard and exposure pages.

## 8. Cross-cutting concerns

- **Errors**: `ExceptionHandlingMiddleware` maps domain, validation, forbidden, not-found,
  authentication and concurrency failures to RFC 7807 `application/problem+json`. Unknown
  errors return 500 without internal details and log the trace id.
- **Validation**: FluentValidation validators run in a MediatR pipeline behaviour for every
  command. Domain methods also enforce invariants; both layers agree.
- **Time**: `IDateTimeProvider` supplies UTC now. JSON responses use a UTC converter so the
  browser receives an explicit `Z`.
- **Concurrency**: SQL Server `rowversion` on `Claims` detects two officers editing the same
  claim. The API returns 409 and asks the user to reload.
- **Observability**: structured request logs, outbox batch logs, Swagger and `/health`.

## 9. Deployment view

Locally: API on port 5080 against LocalDB, portal on port 4200 through the Angular dev
server. `docker-compose.yml` describes the same topology with SQL Server 2022, the API
container and an nginx container for the built portal. The Compose stack was not run on the
build machine (Docker unavailable); the local run was.

## 10. Deliberate omissions

No service bus, no CQRS read database, no event sourcing, no multi-tenancy beyond the market
field, no background email sender, no file virus scanning, no refresh tokens. These are
documented as limitations rather than half-built features.
