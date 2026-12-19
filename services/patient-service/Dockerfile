# syntax=docker/dockerfile:1
# Multi-stage build: the SDK image (large) only builds; the runtime image ships the app.
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine3.23 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
# Copy project files first so "dotnet restore" is cached until dependencies change.
COPY src/Healthcare.Patients.Api/*.csproj src/Healthcare.Patients.Api/
COPY src/Healthcare.Patients.Application/*.csproj src/Healthcare.Patients.Application/
COPY src/Healthcare.Patients.Domain/*.csproj src/Healthcare.Patients.Domain/
COPY src/Healthcare.Patients.Infrastructure/*.csproj src/Healthcare.Patients.Infrastructure/
RUN dotnet restore src/Healthcare.Patients.Api/Healthcare.Patients.Api.csproj
COPY src/ src/
RUN dotnet publish src/Healthcare.Patients.Api/Healthcare.Patients.Api.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine3.23 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app .
# Non-root user provided by the official .NET images.
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
  CMD wget -qO /dev/null http://127.0.0.1:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "Healthcare.Patients.Api.dll"]
