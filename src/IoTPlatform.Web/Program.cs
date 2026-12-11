using IoTPlatform.Web.Api;
using IoTPlatform.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// API access: binds Api:BaseUrl (Docker sets Api__BaseUrl) and fails at startup if it is missing or not a URL.
// Phase 2: each member adds one AddApiClient<...>() line for their own client class.
builder.Services.AddApiOptions(builder.Configuration);
builder.Services.AddApiClient<HealthApiClient>();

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