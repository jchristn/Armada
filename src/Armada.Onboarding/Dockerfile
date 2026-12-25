# Armada.Onboarding: hosted sign-up, account portal and billing service (see docs/ONBOARDING.md).
# Build from the repository root:  docker build -f src/Armada.Onboarding/Dockerfile -t armada-onboarding .

# --- Portal build stage ---
# Base images are pinned to exact patch versions; bump them deliberately (see .github/workflows/security.yml).
FROM node:22.23.3-alpine3.23 AS portal-build
WORKDIR /src/Armada.Onboarding/portal

COPY src/Armada.Onboarding/portal/package.json src/Armada.Onboarding/portal/package-lock.json* ./
RUN npm ci

COPY src/Armada.Onboarding/portal/ ./
RUN rm -rf dist && npm run build

# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0.401-noble AS build
WORKDIR /src

# Restore first (layer cache) using only the projects the onboarding image needs.
COPY src/Directory.Build.props src/Directory.Build.props
COPY src/Armada.Core/Armada.Core.csproj src/Armada.Core/
COPY src/Armada.Client/Armada.Client.csproj src/Armada.Client/
COPY src/Armada.Onboarding/Armada.Onboarding.csproj src/Armada.Onboarding/
RUN dotnet restore src/Armada.Onboarding/Armada.Onboarding.csproj

# Build. The portal build output goes in portal/dist, which the project publishes to /app/portal.
COPY src/Armada.Core/ src/Armada.Core/
COPY examples/employee-templates/ examples/employee-templates/
COPY examples/organizations/ examples/organizations/
COPY src/Armada.Client/ src/Armada.Client/
COPY src/Armada.Onboarding/ src/Armada.Onboarding/
RUN rm -rf src/Armada.Onboarding/portal
COPY --from=portal-build /src/Armada.Onboarding/portal/dist/ src/Armada.Onboarding/portal/dist/
RUN dotnet publish src/Armada.Onboarding -c Release -f net10.0 -o /app --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/runtime:10.0.12-noble AS runtime
WORKDIR /app

# curl is required for the container healthcheck.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

# Settings, the SQLite database (when PostgreSQL is not configured) and the email outbox live in /app/data.
# Mount a volume there. Every setting can also come from ARMADA_ONBOARDING_* environment variables.
ENV ARMADA_ONBOARDING_SETTINGS=/app/data/onboarding.json
RUN mkdir -p /app/data && chown -R $APP_UID:$APP_UID /app
VOLUME ["/app/data"]

# Run as the image's built-in non-root user (APP_UID, 1654).
USER $APP_UID

# Armada.Onboarding default port: 7895
LABEL org.opencontainers.image.title="Armada onboarding" \
      org.opencontainers.image.description="Armada 2.0 onboarding: sign-up and account service of the hosted Armada platform." \
      org.opencontainers.image.url="https://armadago.ai" \
      org.opencontainers.image.source="https://github.com/jchristn/Armada" \
      org.opencontainers.image.documentation="https://github.com/jchristn/Armada/blob/main/docs/DOCKER.md" \
      org.opencontainers.image.licenses="MIT"

EXPOSE 7895

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://127.0.0.1:7895/api/v1/health || exit 1

ENTRYPOINT ["dotnet", "Armada.Onboarding.dll"]
