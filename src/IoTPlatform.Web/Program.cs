using IoTPlatform.Web.Api;
using IoTPlatform.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// API access: binds Api:BaseUrl (Docker sets Api__BaseUrl) and fails at startup if it is missing or not a URL.
builder.Services.AddApiOptions(builder.Configuration);
builder.Services.AddApiClient<HealthApiClient>();
builder.Services.AddApiClient<DevicesApiClient>();

// Phase 2: uncomment only your own line once your client class exists.
// builder.Services.AddApiClient<TelemetryApiClient>();

// builder.Services.AddApiClient<AlertRulesApiClient>();

// builder.Services.AddApiClient<MaintenanceApiClient>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();