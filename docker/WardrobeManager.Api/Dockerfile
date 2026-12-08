# Build phase
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release

COPY  ./WardrobeManager.Shared /src/WardrobeManager.Shared/
COPY  ./WardrobeManager.Api /src/WardrobeManager.Api/

WORKDIR /src

# Publish phase
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG APP_VERSION=dev
# Diagnostic: the v0.1.3 builds failed at restore inside publish with no
# error logged. Probe the NuGet endpoint first (this step must never fail
# the build), then restore on its own with diagnostic verbosity so a restore
# failure prints the real NuGet error.
RUN curl -s -o /dev/null -w "nuget index: %{http_code}\n" https://api.nuget.org/v3/index.json || echo "nuget probe failed (curl missing or endpoint unreachable)"
RUN dotnet restore "./WardrobeManager.Api/WardrobeManager.Api.csproj" -v d
RUN dotnet publish "./WardrobeManager.Api/WardrobeManager.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false /p:InformationalVersion=$APP_VERSION

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# bind-mount for db and images
RUN mkdir -p /data

ENTRYPOINT ["dotnet", "WardrobeManager.Api.dll"]

EXPOSE 8080