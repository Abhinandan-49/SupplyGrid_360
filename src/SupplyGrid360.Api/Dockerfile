# Stage 1: Restore & Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first for optimal layer caching
COPY SupplyGrid360.sln ./
COPY src/SupplyGrid360.Domain/SupplyGrid360.Domain.csproj src/SupplyGrid360.Domain/
COPY src/SupplyGrid360.Application/SupplyGrid360.Application.csproj src/SupplyGrid360.Application/
COPY src/SupplyGrid360.Infrastructure/SupplyGrid360.Infrastructure.csproj src/SupplyGrid360.Infrastructure/
COPY src/SupplyGrid360.Api/SupplyGrid360.Api.csproj src/SupplyGrid360.Api/
COPY tests/SupplyGrid360.UnitTests/SupplyGrid360.UnitTests.csproj tests/SupplyGrid360.UnitTests/

RUN dotnet restore SupplyGrid360.sln

# Copy remaining source code and publish API
COPY . .
WORKDIR /src/src/SupplyGrid360.Api
RUN dotnet publish SupplyGrid360.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for container health checks
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "SupplyGrid360.Api.dll"]
