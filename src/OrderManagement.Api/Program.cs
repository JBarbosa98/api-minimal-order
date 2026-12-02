using System.Text.Json.Serialization;
using OrderManagement.Api.Endpoints;
using OrderManagement.Api.ErrorHandling;
using OrderManagement.Application;
using OrderManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsLocalization.Apply);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddValidation();

// Without this, outside Development malformed JSON and binding failures become a 400 with no body,
// bypassing GlobalExceptionHandler and breaking the ProblemDetails contract (constitution principle V).
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    app.Services.MigrateDatabase();
}

app.MapOrderEndpoints();

app.Run();
