# syntax=docker/dockerfile:1.7

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=true \
    DOTNET_NOLOGO=true

WORKDIR /src

COPY ERPInventory.API.sln ./
COPY ERPInventory.API/ERPInventory.API.csproj ERPInventory.API/
COPY ERPInventory.Application/ERPInventory.Application.csproj ERPInventory.Application/
COPY ERPInventory.Domain/ERPInventory.Domain.csproj ERPInventory.Domain/
COPY ERPInventory.Infrastructure/ERPInventory.Infrastructure.csproj ERPInventory.Infrastructure/

RUN dotnet restore ERPInventory.API/ERPInventory.API.csproj

COPY . .

RUN dotnet publish ERPInventory.API/ERPInventory.API.csproj \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=1

WORKDIR /app

RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /app/wwwroot/files/ERPInventory /app/logs

COPY --from=build /app/publish ./

RUN chown -R app:app /app
USER app

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
  CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ERPInventory.API.dll"]
