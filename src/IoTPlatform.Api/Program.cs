using IoTPlatform.Application;
using IoTPlatform.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Contract key (docs/shared/Phase-2/CONTRACT.md). Docker sets it with ConnectionStrings__IoTPlatform.
var connectionString = builder.Configuration.GetConnectionString("IoTPlatform")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:IoTPlatform' is missing.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApplication();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Lets the integration tests use WebApplicationFactory<Program>.
public partial class Program;
