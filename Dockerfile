# syntax=docker/dockerfile:1
# Headroom image (BLU-003 §9, SPR-001-BE T-009): one image serves the API and the SPA; the same image runs
# the jobs CLI (`dotnet /app/jobs/Headroom.Jobs.dll <job-name>`).
#   frontend : Node 24 builds frontend/ (Vite output in dist/)
#   build    : .NET SDK restores (locked) and publishes Headroom.Api and Headroom.Jobs
#   runtime  : aspnet:10.0 base with both apps, non-root
#   final    : runtime + the SPA build in wwwroot (default target)

FROM node:24-alpine AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV DOTNET_NOLOGO=true DOTNET_CLI_TELEMETRY_OPTOUT=true ContinuousIntegrationBuild=true
COPY backend/ backend/
RUN dotnet restore backend/src/Headroom.Api/Headroom.Api.csproj --locked-mode \
 && dotnet restore backend/src/Headroom.Jobs/Headroom.Jobs.csproj --locked-mode
# openapi.json is generated and committed by CI builds; the image does not regenerate it.
RUN dotnet publish backend/src/Headroom.Api/Headroom.Api.csproj -c Release --no-restore \
      -p:OpenApiGenerateDocuments=false -o /out/api \
 && dotnet publish backend/src/Headroom.Jobs/Headroom.Jobs.csproj -c Release --no-restore -o /out/jobs

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 DOTNET_NOLOGO=true
COPY --from=build /out/api ./
COPY --from=build /out/jobs ./jobs/
# Non-root: the built-in 'app' user of the .NET images.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Headroom.Api.dll"]

FROM runtime AS final
COPY --from=frontend /src/frontend/dist ./wwwroot/
