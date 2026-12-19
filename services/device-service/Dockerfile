# syntax=docker/dockerfile:1
# Multi-stage build: the SDK image (large) only builds; the runtime image ships the app.
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine3.23 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
# Copy project files first so "dotnet restore" is cached until dependencies change.
COPY src/Healthcare.Devices.Api/*.csproj src/Healthcare.Devices.Api/
COPY src/Healthcare.Devices.Application/*.csproj src/Healthcare.Devices.Application/
COPY src/Healthcare.Devices.Domain/*.csproj src/Healthcare.Devices.Domain/
COPY src/Healthcare.Devices.Infrastructure/*.csproj src/Healthcare.Devices.Infrastructure/
RUN dotnet restore src/Healthcare.Devices.Api/Healthcare.Devices.Api.csproj
COPY src/ src/
RUN dotnet publish src/Healthcare.Devices.Api/Healthcare.Devices.Api.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine3.23 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app .
# Non-root user provided by the official .NET images.
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
  CMD wget -qO /dev/null http://127.0.0.1:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "Healthcare.Devices.Api.dll"]
