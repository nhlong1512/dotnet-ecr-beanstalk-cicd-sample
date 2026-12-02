# ECommerce API

A RESTful e-commerce backend built with **.NET 10** and **Clean Architecture**.
It covers user authentication (register, login with JWT, logout, current user) and product management
(create, update, delete, list with search and paging) on **SQL Server**.

Every push to `main` goes through a full CI/CD pipeline: tests, SonarCloud quality gate, Docker image to Amazon ECR,
and deployment to AWS Elastic Beanstalk, with no AWS keys stored in GitHub.

## Table of contents

1. [Quick start (Docker)](#quick-start-docker)
2. [Using the API](#using-the-api)
3. [Tech stack](#tech-stack)
4. [Architecture](#architecture)
5. [Testing](#testing)
6. [CI/CD](#cicd)
7. [Deployment (AWS)](#deployment-aws)
8. [Error handling and logging](#error-handling-and-logging)
9. [Database](#database)
10. [Design decisions and trade-offs](#design-decisions-and-trade-offs)
11. [Project structure](#project-structure)
12. [Known limitations and next steps](#known-limitations-and-next-steps)

## Quick start (Docker)

Requires [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Docker Engine with Compose v2).

```bash
git clone <repository-url>
cd <repository-folder>/src
docker compose up -d --build
```

Open **http://localhost:5080/swagger** and log in with **`demo@ecommerce.local`** / **`Demo@12345`**.

What `docker compose up` does:

1. Starts SQL Server 2022 and waits until its health check passes.
2. Builds and starts the API, which applies the EF Core migrations on startup: tables, constraints and seed data
   (5 products and the demo account).
3. Exposes the API on `http://localhost:5080` with Swagger UI enabled.

| Command | Effect |
|---|---|
| `docker compose logs -f ecommerce.api` | Follow the API logs |
| `docker compose ps` | Container status (the database should be `healthy`) |
| `docker compose down` | Stop everything, keep the database |
| `docker compose down -v` | Stop everything and delete the database (next start re-creates and re-seeds it) |

The database is also reachable from the host on `localhost,1434` (user `sa`, password `ECommerce@Dev123`, trust the
server certificate), for example with SSMS or Azure Data Studio. Port 1434 avoids clashing with a locally installed
SQL Server. All passwords and keys in the compose files are for local use only.

> The first run downloads the .NET SDK, ASP.NET and SQL Server images (about 2 GB). On Apple Silicon, enable
> Rosetta emulation in Docker Desktop, because the SQL Server image is amd64 only.

## Using the API

### Seed data

| What | Value |
|---|---|
| Demo account | `demo@ecommerce.local` / `Demo@12345` |
| Products | Wireless Mouse, Mechanical Keyboard, USB-C Hub, 27-inch Monitor, Laptop Stand |

### Endpoints

| Method | Route | Auth | Description | Success | Errors |
|---|---|---|---|---|---|
| POST | `/api/auth/register` | — | Create an account (email + password, 8–128 characters) | 201 | 400, 409 |
| POST | `/api/auth/login` | — | Exchange email and password for a JWT | 200 | 400, 401 |
| GET | `/api/auth/me` | 🔒 | Current user (id, email, created at) | 200 | 401 |
| POST | `/api/auth/logout` | 🔒 | Revoke the token used for this request | 204 | 401 |
| GET | `/api/products?search=&page=&pageSize=` | — | List products filtered by name, paged (default 10, max 100) | 200 | — |
| GET | `/api/products/{id}` | — | Get one product | 200 | 404 |
| POST | `/api/products` | 🔒 | Create a product | 201 | 400, 401 |
| PUT | `/api/products/{id}` | 🔒 | Update a product | 200 | 400, 401, 404 |
| DELETE | `/api/products/{id}` | 🔒 | Delete a product | 204 | 401, 404 |

Reading products is public; anything that changes data requires a token.

### In Swagger UI

1. Call `POST /api/auth/login` with `{ "email": "demo@ecommerce.local", "password": "Demo@12345" }` and copy
   `accessToken`.
2. Click **Authorize**, paste the token (without the `Bearer ` prefix) and confirm.
3. Endpoints with a padlock now send `Authorization: Bearer <token>`.
4. After `POST /api/auth/logout` the same token is rejected with 401. Swagger UI keeps the token it stored, so click
   **Authorize → Logout** to clear it.

### With curl

```bash
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"demo@ecommerce.local","password":"Demo@12345"}' | jq -r .accessToken)

curl -s "http://localhost:5080/api/products?search=mouse"
curl -s http://localhost:5080/api/auth/me -H "Authorization: Bearer $TOKEN"
```

## Tech stack

| Concern | Choice |
|---|---|
| Runtime | .NET 10, ASP.NET Core Web API (controllers) |
| Database | SQL Server, Entity Framework Core 10 (code-first migrations) |
| Authentication | JWT bearer tokens (HS256); passwords hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2) |
| Validation | FluentValidation, plus invariants in the domain entities and constraints in the database |
| API documentation | Built-in OpenAPI document and Swagger UI, with the bearer security scheme |
| Error responses | RFC 9457 ProblemDetails through `IExceptionHandler` |
| Logging | Serilog (console and daily JSON files) |
| Tests | xUnit, NSubstitute, `WebApplicationFactory`, Testcontainers (real SQL Server in Docker) |
| Containers | Multi-stage Dockerfile, Docker Compose (API + SQL Server) |
| CI/CD | GitHub Actions, SonarCloud quality gate, AWS access through GitHub OIDC |
| Hosting | AWS Elastic Beanstalk (Docker), Amazon ECR, Amazon RDS for SQL Server |
| Code style | `.editorconfig`, checked with `dotnet format` |

## Architecture

Clean Architecture: dependencies point inwards, and the inner layers know nothing about EF Core, ASP.NET Core or JWT.

![Clean Architecture layers: WebApi calls the Application services and wires in Infrastructure, Infrastructure implements the Application interfaces, and Application uses the Domain entities](assets/diagrams/clean-architecture.png)

Project references: `WebApi → Infrastructure → Application → Domain`. WebApi references Infrastructure only for
dependency injection in `Program.cs`.

### Request flow

![Request pipeline: request logging, exception handler, status code pages, authentication with the revoked-token check, authorization, controller, service, repository, SQL Server](assets/diagrams/request-pipeline.png)

A revoked token does not end the request by itself: the request continues without a user, and only `[Authorize]`
endpoints answer 401.

### Authentication flow

<p align="center">
  <img src="assets/diagrams/auth-flow.png" width="720" alt="Authentication sequence: login issues a JWT with a jti, a protected call checks the jti against RevokedTokens, logout stores the jti, and the same token is then rejected">
</p>

## Testing

```bash
dotnet test                                    # everything
dotnet test tests/ECommerce.UnitTests          # unit tests only (no Docker needed)
dotnet test tests/ECommerce.IntegrationTests   # integration tests (Docker must be running)
```

| Project | What it covers |
|---|---|
| `ECommerce.UnitTests` | `ProductService` and `AuthService` rules, with the repository, hasher and token service mocked (NSubstitute); validators are real. |
| `ECommerce.IntegrationTests` | The real API hosted in memory (`WebApplicationFactory`) against a throwaway SQL Server container (Testcontainers) built from the real migrations: product listing and search, register/login/me/logout (including the revoked token being rejected), protected product writes, and every error shape (400, 401, 404, 409, and 500 without leaked details). |

`IntegrationTestWebFactory` starts the container and applies the migrations; `BaseIntegrationTest` gives each test an
`HttpClient`, direct `DbContext` access and a `LoginAsync` helper.

## CI/CD

Runs on every push to `main` ([`ci-cd.yml`](.github/workflows/ci-cd.yml)). AWS access goes through GitHub OIDC, so no
AWS keys are stored in GitHub.

![CI/CD pipeline: build, unit and integration tests in parallel, SonarCloud quality gate, publish the image to ECR, deploy to Elastic Beanstalk](assets/diagrams/cicd-pipeline.png)

| Secret / variable | Value |
|---|---|
| `SONAR_TOKEN` (secret), `SONAR_PROJECT_KEY`, `SONAR_ORGANIZATION` | SonarCloud |
| `AWS_ROLE_ARN`, `AWS_REGION` | OIDC role, `ap-southeast-1` |
| `ECR_REPOSITORY`, `EB_APPLICATION`, `EB_ENVIRONMENT` | `ecommerce-api`, `ecommerce-api`, `ecommerce-api-prod` |

## Deployment (AWS)

Free-tier sized: one instance, no load balancer.

![AWS deployment: GitHub Actions assumes an IAM role through OIDC, pushes to ECR and deploys to a single-instance Elastic Beanstalk environment that connects to RDS for SQL Server](assets/diagrams/aws-deployment.png)

| Beanstalk environment property | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | RDS connection string |
| `Jwt__SigningKey` | At least 32 characters |
| `Database__MigrateOnStartup` | `true` |

## Error handling and logging

### One error format

Every error, whether thrown by the application or produced by the framework (missing token, unknown route,
malformed JSON), is returned as `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "Product with id '…' was not found.",
  "instance": "GET /api/products/…",
  "code": "NOT_FOUND",
  "traceId": "00-31c8f578cb2b4fa6e3fec98f6d076a08-3f7a598583a5f18f-00"
}
```

Validation failures add `errors`, keyed by camelCase field name: `{ "email": ["…"], "password": ["…"] }`.

| Exception | Status | `code` |
|---|---|---|
| `ValidationException` (FluentValidation) | 400 | `VALIDATION_FAILED` |
| `DomainException` | 400 | `BUSINESS_RULE_VIOLATION` |
| `UnauthorizedException` | 401 | `UNAUTHORIZED` |
| `NotFoundException` | 404 | `NOT_FOUND` |
| `ConflictException` (including unique-index violations) | 409 | `CONFLICT` |
| Anything else | 500 | `INTERNAL_ERROR`, with a generic message and no exception details |

Services throw meaningful exceptions and `GlobalExceptionHandler` maps them in one place, so controllers and services
contain no `try/catch` for HTTP concerns.

### Logging

Serilog writes to the console and to `logs/ecommerce-yyyyMMdd.json` (compact JSON, one file per day, 14 days kept):

- one summary line per request with method, path, status code, duration and, when authenticated, the user id;
- 4xx errors logged at Information (client mistakes), 5xx at Error with the full stack trace;
- every event carries the request's trace id, the same value returned as `traceId` in error responses, so a bug
  report can be matched to the server logs.

Log levels are set in the `Serilog` section of `appsettings.json`.

## Database

```mermaid
erDiagram
    Products {
        uniqueidentifier Id PK
        nvarchar_200 Name "NOT NULL, CHECK not blank, IX_Products_Name"
        nvarchar_2000 Description "nullable"
        nvarchar_2048 ImageUrl "NOT NULL"
        decimal_18_2 Price "CHECK >= 0"
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc "nullable"
    }
    Users {
        uniqueidentifier Id PK
        nvarchar_256 Email "NOT NULL, UNIQUE IX_Users_Email, CHECK email shape"
        nvarchar_512 PasswordHash "NOT NULL, PBKDF2"
        datetime2 CreatedAtUtc
    }
    RevokedTokens {
        nvarchar_64 TokenId PK "JWT jti"
        datetime2 ExpiresAtUtc "IX_RevokedTokens_ExpiresAtUtc"
        datetime2 RevokedAtUtc
    }
```

The tables have no foreign keys. Seed data is part of the migrations (`HasData`), so every new database starts with
the same data.

## Design decisions and trade-offs

**Clean Architecture without MediatR/CQRS.** Each feature has one service in Application (`ProductService`,
`AuthService`). The call path stays obvious (controller → service → repository); for a project of this size a mediator
would add indirection without a real benefit.

**Exceptions and one global handler instead of a Result type.** Services throw `NotFoundException`,
`ConflictException` and so on, and `GlobalExceptionHandler` turns them into ProblemDetails. Services and controllers
stay short and every status code is decided in one file. The cost is the small runtime price of exceptions and the
debugger pausing on them; a Result pattern avoids both but requires every layer to pass results along.

**Validation at three levels.** FluentValidation returns all field errors at once for a friendly 400; the domain
entities enforce the same rules so an invalid object can never exist; database constraints are the last line of
defence for data that bypasses the API. The limits are shared constants (`Product.NameMaxLength`, …), so the three
levels cannot drift apart.

**Self-hosted JWT instead of a cloud identity provider.** A managed service (Auth0, Amazon
Cognito, Azure AD B2C) is the usual choice. A self-hosted implementation was chosen so the project runs with no external account or
credentials and the mechanics are visible in the code. In production, a managed identity provider would be the safer
default.

**Logout with a token denylist.** JWTs are stateless and cannot be deleted, so logout stores the token's `jti` in
`RevokedTokens` and every authenticated request checks it in `OnTokenValidated`. Logout takes effect immediately and
only for that token, so other sessions keep working. The cost is one primary-key lookup per authenticated request;
at scale this could move to a cache, or be replaced by short-lived access tokens with refresh tokens.

**Generic login errors.** "Unknown email" and "wrong password" return the same message, so the API does not reveal
which emails are registered. Emails are normalised (trimmed, lower-cased) so `Bob@Mail.com` and `bob@mail.com` are
one account; a unique index enforces this even when two registrations race.

**Passwords hashed with ASP.NET Core Identity's `PasswordHasher`.** PBKDF2 with HMAC-SHA512, a random salt and
100,000 iterations, wrapped behind `IPasswordHasher` so Application does not depend on Identity. No custom
cryptography.

**Migrations applied at startup only when asked.** `Database:MigrateOnStartup` is off by default and turned on by
Docker Compose, which gives a one-command start without changing how tests or other environments run. A production
deployment would more likely run migrations as a separate pipeline step.

**UTC everywhere.** Timestamps are stored in UTC (`CreatedAtUtc`), so data does not depend on the server's time zone
(containers and CI run in UTC).

**Integration tests against a real SQL Server.** Testcontainers gives each run a fresh database built from the real
migrations, so SQL translation, constraints and `LIKE` search behave as in production. It needs Docker, but an
in-memory provider would not test the database constraints at all.

**Configuration validated at startup.** Missing or weak JWT settings stop the app immediately with a clear message,
instead of failing on the first login.

## Project structure

```text
.
├── .github/workflows/ci-cd.yml      Build, test, SonarCloud, publish to ECR, deploy to Elastic Beanstalk
├── assets/diagrams/                 README diagrams (PNG) and their Archify sources (src/*.json)
├── src/
│   ├── ECommerce.Domain/            Entities, DomainException
│   ├── ECommerce.Application/       Services, DTOs, validators, interfaces (Abstractions/)
│   ├── ECommerce.Infrastructure/
│   │   ├── Authentication/          JwtTokenService, PasswordHasher, TokenRevocationStore
│   │   └── Persistence/             AppDbContext, Configurations/, Migrations/, Repositories/, Seed/
│   ├── ECommerce.WebApi/
│   │   ├── Controllers/             AuthController, ProductsController
│   │   ├── Authentication/          JWT bearer setup, claim helpers
│   │   ├── ExceptionHandling/       GlobalExceptionHandler, ErrorCodes
│   │   ├── Logging/                 Serilog setup
│   │   ├── OpenApi/                 OpenAPI document and bearer security scheme
│   │   └── Dockerfile
│   ├── docker-compose.yml           Services: SQL Server and the API
│   └── docker-compose.override.yml  Local settings: ports, environment variables, health check
├── tests/
│   ├── ECommerce.UnitTests/
│   └── ECommerce.IntegrationTests/
├── .editorconfig
└── ECommerce.slnx
```

### Working with migrations

```bash
dotnet ef migrations add <Name> --project src/ECommerce.Infrastructure --startup-project src/ECommerce.WebApi --output-dir Persistence/Migrations
dotnet ef database update --project src/ECommerce.Infrastructure --startup-project src/ECommerce.WebApi
```

### Code style

```bash
dotnet format --verify-no-changes   # check
dotnet format                       # fix
```

## Known limitations and next steps

- **Revoked tokens are never cleaned up.** Rows can be deleted once `ExpiresAtUtc` has passed (the column is indexed
  for it); a background job would do this.
- **No roles.** Any authenticated user can create, update and delete products; an admin role would restrict writes.
- **No refresh tokens.** Access tokens live 60 minutes (`Jwt:ExpiryMinutes`).
- **Search uses `LIKE '%term%'`,** which cannot use the `Name` index; full-text search would be the next step for a
  large catalogue.
- **HTTP only in production.** The Beanstalk domain serves plain HTTP; HTTPS needs a custom domain with an ACM
  certificate, which in turn needs a load balancer or CloudFront in front of the instance.
- **One instance, one Availability Zone.** A deployment or instance failure means a short outage. Load balancing,
  auto scaling and Multi-AZ RDS would remove that, at a higher cost.
- **Migrations run at application startup in production.** A separate migration step in the pipeline (for example an
  EF Core migration bundle) would be safer once there is more than one instance.
- **No health endpoint.** Beanstalk's enhanced health uses request metrics only; a `/health` endpoint with a
  database check would give a clearer signal.
- **Secrets as plain environment properties.** The connection string and signing key are visible to anyone who can
  read the Beanstalk configuration; SSM Parameter Store or Secrets Manager would hide them.
