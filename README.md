# Expense Tracker – Web API

A small, secure REST API for tracking personal expenses, built with **.NET 10** and **PostgreSQL**. It is the backend for the [Expense Tracker client web app](https://github.com/Thilrash/expense-tracker-client-web-app).

This is a learning and portfolio project, built step by step. The goal is clean, well-tested code with security practices applied from day one.

> **Status:** 🚧 In development. See the [issues](../../issues) for the roadmap.

## Features (planned)

- Register and log in with JWT authentication (ASP.NET Core Identity)
- Manage expense categories
- Create, read, update and delete expenses
- Filter expenses by date range and category
- Monthly summary endpoint (totals per category)
- Each user can only access their own data

## Tech stack

| Area | Choice |
|---|---|
| Framework | .NET 10 Web API (C#) |
| Database | PostgreSQL |
| ORM | Entity Framework Core with Npgsql |
| Auth | ASP.NET Core Identity + JWT |
| Validation | FluentValidation |
| API docs | OpenAPI / Swagger |
| Tests | xUnit, Testcontainers |
| Containers | Docker, Docker Compose |
| CI/CD | GitHub Actions |

## Security

Reviewed against the OWASP API Security Top 10 (2023):

| Risk | Status |
|---|---|
| API1 Broken object-level authorization | Every query filters by the authenticated user's id; other users' records return 404 |
| API2 Broken authentication | ASP.NET Core Identity (PBKDF2), 12+ character passwords, lockout after 5 failures, 30-minute JWTs, rate-limited login. Not yet: MFA, refresh tokens |
| API3 Broken object property-level authorization | Request and response DTOs only, so no mass assignment |
| API4 Unrestricted resource consumption | Rate limiting, page size capped at 100, 64 KB body limit |
| API5 Broken function-level authorization | All endpoints require authentication by default; only auth and health are anonymous |
| API6 Unrestricted access to sensitive flows | Registration is rate-limited. Accepted risk: no email verification or CAPTCHA |
| API7 Server-side request forgery | Not applicable, the API makes no outbound requests |
| API8 Security misconfiguration | Strict CORS, security headers, no server header, secrets outside Git, API docs only in development |
| API9 Improper inventory management | Single API version, docs not exposed in production |
| API10 Unsafe consumption of APIs | Not applicable, no third-party APIs consumed |

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) (for the local PostgreSQL database)
- An IDE such as JetBrains Rider or VS Code

## Getting started

Setup instructions will be added as the project is built (see the first issues for the solution scaffold and the local database).

## Project structure (planned)

```
src/
  ExpenseTracker.Api/     # controllers/endpoints, startup, middleware
  ExpenseTracker.Core/    # entities and business logic
  ExpenseTracker.Data/    # EF Core DbContext, migrations
tests/
  ExpenseTracker.Tests/   # unit and integration tests
```

## Related repositories

- Frontend: [expense-tracker-client-web-app](https://github.com/Thilrash/expense-tracker-client-web-app) (Angular)

## License

To be decided.
