# Build phase
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY  ./WardrobeManager.Shared /src/WardrobeManager.Shared/
COPY  ./WardrobeManager.Presentation /src/WardrobeManager.Presentation/

# Publish phase
FROM build AS publish

# Takes a while and installs a lot of deps but its ok because this not the final stage
RUN apt update
RUN apt install nodejs npm -y

ARG BUILD_CONFIGURATION=Release
ARG APP_VERSION=dev
# Diagnostic: the v0.1.3 builds failed at restore inside publish with no
# error logged. Probe the NuGet endpoint first (this step must never fail
# the build), then restore on its own with diagnostic verbosity so a restore
# failure prints the real NuGet error.
RUN curl -s -o /dev/null -w "nuget index: %{http_code}\n" https://api.nuget.org/v3/index.json || echo "nuget probe failed (curl missing or endpoint unreachable)"
RUN dotnet restore "./WardrobeManager.Presentation/WardrobeManager.Presentation.csproj" -v d
RUN dotnet publish "./WardrobeManager.Presentation/WardrobeManager.Presentation.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false /p:InformationalVersion=$APP_VERSION

FROM nginx:alpine AS final
WORKDIR /usr/share/nginx/html

COPY --from=publish /app/publish/wwwroot .

# Setup docker entrypoint script (used to dynamically update appsettings.Production.json based on env variable)
RUN apk add jq 
RUN apk add bash # lazy, fixlater, the update-appsettings.sh script does not work with sh
COPY ["./docker/WardrobeManager.Presentation/update-appsettings.sh", "/docker-entrypoint.d/40-script.sh"]
RUN chmod +x "/docker-entrypoint.d/40-script.sh"

COPY ["./docker/WardrobeManager.Presentation/nginx.conf", "/etc/nginx/nginx.conf"]

EXPOSE 80