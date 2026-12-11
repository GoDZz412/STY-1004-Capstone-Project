### Web app (Blazor Server)

The web app calls the API over HTTP. The API address comes from `Api:BaseUrl`
(`appsettings.json` locally, `Api__BaseUrl` in Docker).

Run both locally, in two terminals:

    dotnet run --project src/IoTPlatform.Api    # http://localhost:8080
    dotnet run --project src/IoTPlatform.Web    # http://localhost:8081

The Overview page shows whether the API answers `/health`.

Adding an API client (Phase 2):

1. Create `XxxApiClient : ApiClientBase` in `src/IoTPlatform.Web/Api/` (copy `HealthApiClient`).
2. Register it in `Program.cs`: `builder.Services.AddApiClient<XxxApiClient>();`
3. In a page, inject it, call it inside `try`, and on `catch (ApiException ex)` set
   `_problem = ex.Problem;`, then show it with `<ApiErrorAlert Problem="_problem" />`.