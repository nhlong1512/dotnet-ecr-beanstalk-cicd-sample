# Build context: the repository root (global.json and every project are needed).
#   docker build -f src/ECommerce.WebApi/Dockerfile -t ecommerce-api .

# ---- Build: restore and publish with the SDK image ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so the restore layer is cached until a dependency changes.
COPY global.json ./
COPY src/ECommerce.Domain/ECommerce.Domain.csproj src/ECommerce.Domain/
COPY src/ECommerce.Application/ECommerce.Application.csproj src/ECommerce.Application/
COPY src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj src/ECommerce.Infrastructure/
COPY src/ECommerce.WebApi/ECommerce.WebApi.csproj src/ECommerce.WebApi/
RUN dotnet restore src/ECommerce.WebApi/ECommerce.WebApi.csproj

COPY src/ src/
RUN dotnet publish src/ECommerce.WebApi/ECommerce.WebApi.csproj -c Release -o /app --no-restore

# ---- Runtime: the smaller ASP.NET image, running as the non-root "app" user ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app ./

# Serilog's file sink writes to ./logs, which the non-root user must own.
RUN mkdir -p /app/logs && chown app /app/logs
USER app

# The ASP.NET image listens on 8080 by default (ASPNETCORE_HTTP_PORTS).
EXPOSE 8080
ENTRYPOINT ["dotnet", "ECommerce.WebApi.dll"]
