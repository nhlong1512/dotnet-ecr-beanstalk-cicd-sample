# ECommerce API

## Database setup (local, without Docker)

> Temporary: these manual steps will be replaced by Docker Compose.

**Prerequisites**

- .NET 10 SDK
- SQL Server (e.g. SQL Server Express)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

**1. Configure the connection string** in `src/ECommerce.WebApi/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

**2. Apply the migrations** (creates the database, tables, constraints and seed data). Run from the repository root:

```bash
dotnet ef database update --project src/ECommerce.Infrastructure --startup-project src/ECommerce.WebApi
```

**Adding a new migration** after changing an entity or its configuration:

```bash
dotnet ef migrations add <MigrationName> --project src/ECommerce.Infrastructure --startup-project src/ECommerce.WebApi --output-dir Persistence/Migrations
```
