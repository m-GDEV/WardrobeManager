# Builds the website and the server into one image. Run it from the root of the repository:
#   docker build -f docker/Dockerfile -t wardrobe-manager .

# Docker fills these in. The building happens on the computer's own platform, which is much faster than imitating another.
ARG BUILDPLATFORM
FROM --platform=$BUILDPLATFORM node:24-slim AS website
WORKDIR /src
ENV CI=1 EXPO_NO_TELEMETRY=1
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build:web

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS server
ARG TARGETARCH
WORKDIR /src
COPY backend/Directory.Build.props ./
COPY backend/WardrobeManager.Api/WardrobeManager.Api.csproj WardrobeManager.Api/
RUN dotnet restore WardrobeManager.Api -a $TARGETARCH
COPY backend/WardrobeManager.Api/ WardrobeManager.Api/
RUN dotnet publish WardrobeManager.Api --no-restore -a $TARGETARCH --self-contained false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=server /app ./
COPY --from=website /src/dist ./wwwroot

# A short command for people who forgot their password.
RUN printf '#!/bin/sh\ncd /app && exec dotnet WardrobeManager.Api.dll reset-password\n' > /usr/local/bin/reset-password \
  && chmod +x /usr/local/bin/reset-password

# The server doesn't run as root, so the data folder has to belong to the user it does run as.
RUN mkdir /data && chown $APP_UID /data
ENV DataFolder=/data
VOLUME /data
USER $APP_UID
EXPOSE 8080

# The image has no curl, so this asks with bash.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --start-interval=1s CMD \
  ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "WardrobeManager.Api.dll"]
