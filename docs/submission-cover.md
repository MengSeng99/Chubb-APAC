# Chubb APAC Claims Platform - solution write-up

**Assessment:** Chubb APAC Fullstack Developer, sprint take-home
**Delivered:** 14 December 2026
**Format:** design and decision documents, as asked. Source code is not attached.

## What is in this folder

| File | Contents |
| --- | --- |
| `README.md` | This cover page: how to read the pack and the main assumptions |
| `01-solution-write-up.md` | The brief as I read it, the decomposition, the design, and the trade-offs |
| `02-ai-journal.md` | What I asked the AI, what I accepted, changed or overrode, and why |
| `03-architecture.md` | Component view, request pipeline, lifecycle and deployment view, with diagrams |
| `04-database-design.md` | Tables, keys, indexes and the entity diagram |
| `05-api-reference.md` | Endpoints, request and response shapes, error format |
| `06-decisions-and-trade-offs.md` | Decision records TD-1 to TD-16, including deferred work |
| `07-demonstration-guide.md` | A 15-minute script to run and walk through the system |
| `08-requirements-traceability.md` | Each requirement of the brief, where it is met, and its status |

The diagrams are Mermaid blocks. They render on GitHub, in VS Code, in Typora and in most
Markdown viewers. If your viewer does not render Mermaid, the same information is in the text
beside each diagram.

## The system in one paragraph

An ASP.NET Core 8 Web API and an Angular 19 portal for general insurance claims in six APAC
markets - Australia, Singapore, Hong Kong, Malaysia, Thailand and Indonesia. A claimant
submits a claim and answers questions about it. A claims officer assigns the claim, requests
information, records assessments, decides, and settles. A manager sees portfolio counts and
exposure by market. The backend is a modular monolith with four projects, a rich domain model,
MediatR handlers, FluentValidation, EF Core on SQL Server, JWT with role and market claims, and
a transactional outbox that drives in-app notifications.

## Main assumptions I made

These are my reading of the deliberately open parts of the brief. Each one shaped the design.

1. **One workflow, three roles.** I built a single claim lifecycle (submitted, under review,
   awaiting information, in assessment, approved, rejected, settled) rather than several
   separate flows per market. Markets differ by currency, data scope and users, not by process.
2. **"APAC" means a market scope, not multi-tenancy.** A user belongs to one market, or to all
   markets as a manager. Scope is enforced in SQL and in handlers, not only in the UI.
3. **Exposure is an operational figure.** It is the estimated loss on active claims. It is not
   an actuarial reserve. There is no IBNR, discounting or reinsurance.
4. **No currency conversion.** Six currencies are reported with ISO codes. Portfolio totals
   add different currencies and say so on screen. A converted total without a rate source and
   an as-of date would be a false number.
5. **Asynchronous work means a reliable event path, not a broker.** A transactional outbox with
   a polling publisher gives the same seam as Kafka without adding infrastructure the brief
   forbids. Email is out; in-app notifications are in.
6. **A sprint, not a product.** Authentication is JWT with seeded users. There are no refresh
   tokens, no password reset, no user administration, and no document virus scan. These are
   recorded as deferred, not half-built.

## What I verified, and what I did not

Every "passed" below comes from a command I ran and output I read, on the exported package.

| Check | Result |
| --- | --- |
| `dotnet build Chubb.ClaimsPlatform.sln` | Succeeded, 0 warnings, 0 errors |
| Unit tests (xUnit) | 33 of 33 passed |
| Integration tests (real HTTP pipeline, SQLite) | 31 of 31 passed |
| Portal production build | Succeeded, 436 kB initial bundle |
| Portal unit specs | 23 of 23 passed |
| API checks against a live run | Passed |
| Browser walkthrough of the main journeys | Passed |
| `docker compose up` | **Not run.** Docker was not available on my machine |
| Accessibility, load, multi-instance behaviour | **Not tested** |

I can run the system on my own machine during the walkthrough if the panel wants that.
