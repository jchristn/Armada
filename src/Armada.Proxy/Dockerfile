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

# Restore first (layer cache) using only the projects needed for the proxy image.
COPY src/Directory.Build.props src/Directory.Build.props
COPY src/Armada.Core/Armada.Core.csproj src/Armada.Core/
COPY src/Armada.Proxy/Armada.Proxy.csproj src/Armada.Proxy/
RUN dotnet restore src/Armada.Proxy/Armada.Proxy.csproj

# Build
COPY src/Armada.Core/ src/Armada.Core/
COPY examples/employee-templates/ examples/employee-templates/
COPY examples/organizations/ examples/organizations/
COPY src/Armada.Proxy/ src/Armada.Proxy/
COPY --from=dashboard-build /src/Armada.Dashboard/dist/ src/Armada.Dashboard/dist/
RUN dotnet publish src/Armada.Proxy -c Release -f net10.0 -o /app --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/runtime:10.0.12-noble AS runtime
WORKDIR /app

# curl is required for the container healthcheck (probes 127.0.0.1:7893/proxy-api/v1/status/health).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

# Run as the image's built-in non-root user (APP_UID, 1654); the working directory stays writable for its data.
RUN chown -R $APP_UID:$APP_UID /app
USER $APP_UID

# Armada.Proxy default port: 7893
LABEL org.opencontainers.image.title="Armada proxy" \
      org.opencontainers.image.description="Armada 2.0 proxy: remote access portal and tunnel relay for an Admiral that is not exposed." \
      org.opencontainers.image.url="https://armadago.ai" \
      org.opencontainers.image.source="https://github.com/jchristn/Armada" \
      org.opencontainers.image.documentation="https://github.com/jchristn/Armada/blob/main/docs/DOCKER.md" \
      org.opencontainers.image.licenses="MIT"

EXPOSE 7893

ENTRYPOINT ["dotnet", "Armada.Proxy.dll"]
