# --- Dashboard build stage ---
# Base images are pinned to exact patch versions; bump them deliberately (see .github/workflows/security.yml).
FROM node:22.23.3-alpine3.23 AS dashboard-build
WORKDIR /src/Armada.Dashboard
# The dashboard links the TypeScript client (file:../../sdk/typescript) and compiles its source. npm ci needs only the
# client's package.json; the source comes after it, so a change to the client does not install everything again.
COPY sdk/typescript/package.json /sdk/typescript/

COPY src/Armada.Dashboard/package.json src/Armada.Dashboard/package-lock.json* ./
RUN npm ci
COPY sdk/typescript/ /sdk/typescript/

COPY src/Armada.Dashboard/ ./
COPY src/Armada.Core/Resources/ ../Armada.Core/Resources/
RUN npm run build

# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0.401-noble AS build
WORKDIR /src

# Restore first (layer cache): restore individual projects, not the sln
# (sln references test projects we don't need in the image)
COPY src/Directory.Build.props src/Directory.Build.props
COPY src/Armada.Core/Armada.Core.csproj src/Armada.Core/
COPY src/Armada.Runtimes/Armada.Runtimes.csproj src/Armada.Runtimes/
COPY src/Armada.Server/Armada.Server.csproj src/Armada.Server/
RUN dotnet restore src/Armada.Server/Armada.Server.csproj

# Build
COPY src/Armada.Core/ src/Armada.Core/
COPY examples/employee-templates/ examples/employee-templates/
COPY examples/organizations/ examples/organizations/
COPY src/Armada.Runtimes/ src/Armada.Runtimes/
COPY src/Armada.Server/ src/Armada.Server/
# Fixture battery packs (data only). Armada.Server.csproj publishes battery/ next to the binary only when the folder is
# in the build context; without this copy the image shipped no packs and Evaluate had nothing to run.
COPY battery/ battery/
# The React dashboard built above; Armada.Server.csproj publishes it to /app/dashboard so the Admiral
# serves it at /dashboard (without it /dashboard only says that the dashboard is not built).
COPY --from=dashboard-build /src/Armada.Dashboard/dist/ src/Armada.Dashboard/dist/
RUN dotnet publish src/Armada.Server -c Release -f net10.0 -o /app --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0.12-noble AS runtime
WORKDIR /app

# curl is required for the container healthcheck (probes 127.0.0.1). git is required for any mission the
# Admiral runs itself (vessel bare clones, dock worktrees, landing), for example an ApiEndpoint captain:
# without it dock provisioning fails and missions stay Pending.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl git \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

# Run as the image's built-in non-root user (APP_UID, 1654). All state lives under /app/data
# (settings.json, database, logs, docks, repos); bind-mounted host directories must be writable by
# that UID (for example: sudo chown -R 1654:1654 docker/armada/db docker/armada/logs).
ENV ARMADA_DATA_DIR=/app/data
# Managed battery packs: writable by the Admiral (pack management) and seeded on every start from the read-only
# /app/battery bundle without overwriting edited or custom packs. Mount a volume here to keep them across upgrades.
ENV ARMADA_BATTERY_DIR=/app/data/battery-packs
RUN mkdir -p /app/data/db /app/data/logs /app/data/docks /app/data/repos /app/data/battery-packs \
    && chown -R $APP_UID:$APP_UID /app/data
USER $APP_UID

# Armada default ports: 7890 (Admiral + WebSocket at /ws), 7891 (MCP)
LABEL org.opencontainers.image.title="Armada Admiral" \
      org.opencontainers.image.description="Armada Admiral 2.0: run an organization of AI agents and coding agents across your git repos." \
      org.opencontainers.image.url="https://armadago.ai" \
      org.opencontainers.image.source="https://github.com/jchristn/Armada" \
      org.opencontainers.image.documentation="https://github.com/jchristn/Armada/blob/main/docs/DOCKER.md" \
      org.opencontainers.image.licenses="MIT"

EXPOSE 7890 7891

ENTRYPOINT ["dotnet", "Armada.Server.dll"]
