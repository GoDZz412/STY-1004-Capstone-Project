# IoTPlatform API image (B02). Build from the repo root:
#   docker build -f src/IoTPlatform.Api/Dockerfile .
# docker-compose.yml does this for you.

# ---- Stage 1: build with the full SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first: the restore layer is cached until a .csproj changes.
COPY src/IoTPlatform.Domain/IoTPlatform.Domain.csproj                 src/IoTPlatform.Domain/
COPY src/IoTPlatform.Application/IoTPlatform.Application.csproj       src/IoTPlatform.Application/
COPY src/IoTPlatform.Infrastructure/IoTPlatform.Infrastructure.csproj src/IoTPlatform.Infrastructure/
COPY src/IoTPlatform.Api/IoTPlatform.Api.csproj                       src/IoTPlatform.Api/
RUN dotnet restore src/IoTPlatform.Api/IoTPlatform.Api.csproj

# Then the source, and publish (includes Infrastructure's Seeding/Data/*.json).
COPY src/ src/
RUN dotnet publish src/IoTPlatform.Api/IoTPlatform.Api.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: run on the small ASP.NET runtime image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# The image listens on 8080 by default (ASPNETCORE_HTTP_PORTS) and runs as a non-root user.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "IoTPlatform.Api.dll"]
