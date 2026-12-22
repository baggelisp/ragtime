using System.Text.Json;
using System.Text.Json.Serialization;
using Ragtime.Api.Ai;
using Ragtime.Api.Chat;
using Ragtime.Api.Data;
using Ragtime.Api.Documents;
using Ragtime.Api.Http;
using Ragtime.Api.Mcp;
using Ragtime.Api.Sessions;
using Ragtime.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRagtimeData();
builder.AddRagtimeAi();
builder.AddRagtimeRateLimits();
builder.AddDocuments();
builder.AddChat();
builder.AddRagtimeMcp();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddVisitorSession();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(
    new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseVisitorSession();
app.UseRateLimiter();

app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapAiEndpoints();
app.MapDocumentsEndpoints();
app.MapChatEndpoints();
app.MapMcpEndpoints();
app.MapFallback("/api/{**path}", () => TypedResults.NotFound());
app.MapFallbackToFile("index.html");

await app.MigrateDatabaseAsync();
await app.RunAsync();

/// <summary>Visible to the integration tests.</summary>
public partial class Program;
