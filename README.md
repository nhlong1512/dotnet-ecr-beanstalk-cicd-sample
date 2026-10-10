# ECommerce API

A RESTful e-commerce backend built with **.NET 10** and **Clean Architecture**.
It covers user authentication (register, login with JWT, logout, current user) and product management
(create, update, delete, list with search and paging) on **SQL Server**.

The goal is a small codebase that is easy to read, explain and test: one service per feature, no MediatR/CQRS,
and each design choice explained in [Design decisions and trade-offs](#design-decisions-and-trade-offs).

## Table of contents

1. [Quick start (Docker)](#quick-start-docker)
2. [Using the API](#using-the-api)
3. [Tech stack](#tech-stack)
4. [Architecture](#architecture)
5. [Running locally without Docker](#running-locally-without-docker)
6. [Testing](#testing)
7. [Error handling and logging](#error-handling-and-logging)
8. [Database](#database)
9. [Design decisions and trade-offs](#design-decisions-and-trade-offs)
10. [Project structure](#project-structure)
11. [Known limitations and next steps](#known-limitations-and-next-steps)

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
| Code style | `.editorconfig`, checked with `dotnet format` |

## Architecture

Clean Architecture: dependencies point inwards, and the inner layers know nothing about EF Core, ASP.NET Core or JWT.

<!-- DIAGRAM: Clean Architecture layers and dependency direction -->

| Layer | Project | Responsibility |
|---|---|---|
| Domain | `ECommerce.Domain` | Entities (`Product`, `User`) that protect their own invariants through private setters and factory methods; `DomainException`. No dependencies. |
| Application | `ECommerce.Application` | Use cases (`ProductService`, `AuthService`), DTOs, FluentValidation validators, and the interfaces they need (`IProductRepository`, `IUserRepository`, `IPasswordHasher`, `ITokenService`, `ITokenRevocationStore`). |
| Infrastructure | `ECommerce.Infrastructure` | Implementations of those interfaces: EF Core `AppDbContext`, entity configurations, migrations, seed data, repositories, JWT creation, password hashing, token revocation store. |
| WebApi | `ECommerce.WebApi` | Controllers, JWT bearer setup, global exception handler, Serilog, OpenAPI/Swagger, and the composition root (`Program.cs`). |

### Request flow

<!-- DIAGRAM: request pipeline — request logging → exception handler → status code pages → authentication (+ revoked-token check) → authorization → controller → service → repository → SQL Server -->

### Authentication flow

<!-- DIAGRAM: sequence — login issues a JWT with a jti → a protected call validates the token and checks the jti against RevokedTokens → logout stores the jti → the same token is rejected -->

## Running locally without Docker

Useful for debugging in an IDE.

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download), a SQL Server instance (for example SQL Server
Express, or only the database container: `docker compose up -d ecommercedb` from `src`), and the EF Core CLI
(`dotnet tool install --global dotnet-ef`).

1. Create `src/ECommerce.WebApi/appsettings.Development.json` (git-ignored, so each developer keeps their own):

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=.\\SQLEXPRESS;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True"
     },
     "Jwt": {
       "SigningKey": "replace-with-a-random-string-of-at-least-32-characters"
     }
   }
   ```

   With the database container instead, use
   `Server=localhost,1434;Database=ECommerceDb;User Id=sa;Password=ECommerce@Dev123;TrustServerCertificate=True`.

2. Create the database (from the repository root):

   ```bash
   dotnet ef database update --project src/ECommerce.Infrastructure --startup-project src/ECommerce.WebApi
   ```

3. Run the API and open **http://localhost:5080/swagger**:

   ```bash
   dotnet run --project src/ECommerce.WebApi --launch-profile http
   ```

   In Visual Studio, pick the `http` profile and press F5.

The app checks its JWT settings at startup and refuses to start if `Jwt:SigningKey` is missing or shorter than
32 characters (256 bits, the minimum for HS256). Outside Development, settings come from environment variables such
as `ConnectionStrings__DefaultConnection` and `Jwt__SigningKey`. Setting `Database__MigrateOnStartup=true` makes the
API apply migrations itself, as Docker Compose does.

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

<!-- DIAGRAM: entity-relationship diagram — Products, Users, RevokedTokens with keys and constraints -->

| Table | Columns and constraints |
|---|---|
| `Products` | `Id` (PK, GUID); `Name` NOT NULL, max 200, **CHECK** not blank, indexed; `Description` max 2000; `ImageUrl` NOT NULL, max 2048; `Price` `decimal(18,2)`, **CHECK** `>= 0`; `CreatedAtUtc`, `UpdatedAtUtc` |
| `Users` | `Id` (PK, GUID); `Email` NOT NULL, max 256, **UNIQUE**, **CHECK** email shape; `PasswordHash` NOT NULL, max 512; `CreatedAtUtc` |
| `RevokedTokens` | `TokenId` (PK, the JWT `jti`); `ExpiresAtUtc`, indexed for cleanup; `RevokedAtUtc` |

Seed data is part of the migrations (`HasData`), so every new database starts with the same data.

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

**Self-hosted JWT instead of a cloud identity provider.** The brief suggests a managed service (Auth0, Amazon
Cognito, Azure AD B2C). A self-hosted implementation was chosen so the project runs with no external account or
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
- **Not done yet:** a CI/CD pipeline and SonarCloud analysis.
