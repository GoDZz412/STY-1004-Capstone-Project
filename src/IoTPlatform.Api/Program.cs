using System.Text.Json.Serialization;
using IoTPlatform.Api.Errors;
using IoTPlatform.Api.Startup;
using IoTPlatform.Application;
using IoTPlatform.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Contract key (docs/shared/Phase-2/CONTRACT.md). Docker sets it with ConnectionStrings__IoTPlatform.
var connectionString = builder.Configuration.GetConnectionString("IoTPlatform")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:IoTPlatform' is missing.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApplication();

// Enums travel as strings ("Pump", "Active"). Numbers like 3 are rejected, so an unknown value is always a 400.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

// Exceptions → ProblemDetails with the status codes from CONTRACT.md §4.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();

// On in every environment: Docker runs as Production and Swagger is how the API is demonstrated.
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

// Docker sets Database__MigrateOnStartup=true; locally you run `dotnet ef database update` instead.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.MigrateAndSeedAsync();
}

await app.RunAsync();

// Lets the integration tests use WebApplicationFactory<Program>.
public partial class Program;
