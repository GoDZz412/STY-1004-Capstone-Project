# IoTPlatform Web (Blazor Server) image (G05). Build from the repo root:
#   docker build -f src/IoTPlatform.Web/Dockerfile .
# docker-compose.yml does this for you.

# ---- Stage 1: build with the full SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project file first: the restore layer is cached until the .csproj changes.
# Web has no project references (it calls the API over HTTP), so nothing else is needed.
COPY src/IoTPlatform.Web/IoTPlatform.Web.csproj src/IoTPlatform.Web/
RUN dotnet restore src/IoTPlatform.Web/IoTPlatform.Web.csproj

# Then the source, and publish. No --no-restore (G07): the restore above sees only the .csproj, and the
# SDK adds the Blazor script package (blazor.web.js) only once it sees the .razor files.
COPY src/IoTPlatform.Web/ src/IoTPlatform.Web/
RUN dotnet publish src/IoTPlatform.Web/IoTPlatform.Web.csproj -c Release -o /app/publish

# ---- Stage 2: run on the small ASP.NET runtime image ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# The image listens on 8080 by default (ASPNETCORE_HTTP_PORTS) and runs as a non-root user.
# docker-compose.yml publishes it as 8081 on the host.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "IoTPlatform.Web.dll"]