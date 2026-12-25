# Base images are pinned to exact patch versions; bump them deliberately (see .github/workflows/security.yml).
# --- Build stage ---
FROM node:22.23.3-alpine3.23 AS build
WORKDIR /src/Armada.Dashboard
# The dashboard links the TypeScript client (file:../../sdk/typescript) and compiles its source. npm ci needs only the
# client's package.json; the source comes after it, so a change to the client does not install everything again.
COPY sdk/typescript/package.json /sdk/typescript/
COPY src/Armada.Dashboard/package.json src/Armada.Dashboard/package-lock.json* ./
RUN npm ci
COPY sdk/typescript/ /sdk/typescript/
COPY src/Armada.Dashboard/ .
COPY src/Armada.Core/Resources/ ../Armada.Core/Resources/
RUN npm run build

# --- Runtime stage ---
# nginx-unprivileged runs as the non-root nginx user (UID 101) and listens on 8080.
FROM nginxinc/nginx-unprivileged:1.30.5-alpine3.24
# The build uses the base path /dashboard/, so it lives under /dashboard/ in the web root.
COPY --from=build /src/Armada.Dashboard/dist /usr/share/nginx/html/dashboard
# Rendered to /etc/nginx/conf.d/default.conf by the image entrypoint, substituting ARMADA_SERVER_URL.
COPY src/Armada.Dashboard/nginx.conf /etc/nginx/templates/default.conf.template
ENV ARMADA_SERVER_URL=http://armada-server:7890
LABEL org.opencontainers.image.title="Armada dashboard" \
      org.opencontainers.image.description="Armada 2.0 web dashboard: talk to executives, answer Needs You, and review agent work." \
      org.opencontainers.image.url="https://armadago.ai" \
      org.opencontainers.image.source="https://github.com/jchristn/Armada" \
      org.opencontainers.image.documentation="https://github.com/jchristn/Armada/blob/main/docs/DOCKER.md" \
      org.opencontainers.image.licenses="MIT"

EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
