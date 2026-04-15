using System.Text.Json;
using System.Text.Json.Serialization;
using FastEndpoints;
using FastEndpoints.Swagger;
using SignalDesk.Application;
using SignalDesk.Infrastructure;
using SignalDesk.Presentation.Endpoints.Widgets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthentication(o =>
{
    // No default scheme specified yet.
    // We allow anonymous access to all endpoints via FastEndpoints configurator.
});
builder.Services.AddAuthorization();

builder.Services
    .AddFastEndpoints(o =>
    {
        o.Assemblies = [typeof(ListWidgetsEndpoint).Assembly];
    })
    .SwaggerDocument(o =>
    {
        o.DocumentSettings = s =>
        {
            s.Title = "SignalDesk API";
            s.Version = "v1";
            s.Description = "Financial dashboard and widgets API.";
        };
    });

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});

app
    .UseFastEndpoints(o =>
    {
        o.Endpoints.Configurator = ep =>
        {
            ep.AllowAnonymous();
        };
    })
    .UseSwaggerGen();

app.Run();
