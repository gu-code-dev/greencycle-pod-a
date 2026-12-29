using FluentValidation;
using FluentValidation.AspNetCore;

using GreenCycle.Application.Pickups;
using GreenCycle.Infrastructure;
using GreenCycle.Infrastructure.Persistence;
using GreenCycle.Infrastructure.Pickups;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);

// Prefer your Infrastructure extension method if it exists, e.g.:
builder.Services.AddInfrastructure(builder.Configuration);
// Otherwise register DbContext explicitly:
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

builder.Services.AddDbContext<GreenCycleDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IPickupService, PickupService>();
builder.Services.AddValidatorsFromAssemblyContaining<CreatePickupRequestValidator>();
builder.Services.AddFluentValidationAutoValidation();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // OpenAPI document: /openapi/v1.json. Swagger UI: /swagger
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
}

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapControllers();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;