using System.Text.Json.Serialization;
using ParcelBox.Api.Endpoints;
using ParcelBox.Application;
using ParcelBox.Application.Interfaces.Policies;
using ParcelBox.Application.Policies;
using ParcelBox.Infrastructure;
using ParcelBox.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false));
});
// Registered before AddApplication, which only adds the default policy when none is configured.
var returnPolicy = builder.Configuration.GetSection("ParcelReturns").Get<ParcelReturnPolicy>() ?? new ParcelReturnPolicy();
builder.Services.AddSingleton<IParcelReturnPolicy>(returnPolicy);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapParcelEndpoints();
app.MapLockerEndpoints();
app.MapPickupEndpoints();
app.MapRecoveryEndpoints();
app.MapReturnEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync();
}

await app.RunAsync();
