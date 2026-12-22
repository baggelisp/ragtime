using System.Text.Json;
using System.Text.Json.Serialization;
using Ragtime.Api.Agent;
using Ragtime.Api.Ai;
using Ragtime.Api.Chat;
using Ragtime.Api.Collections;
using Ragtime.Api.Conversations;
using Ragtime.Api.Data;
using Ragtime.Api.Documents;
using Ragtime.Api.Http;
using Ragtime.Api.Mcp;
using Ragtime.Api.Sessions;
using Ragtime.ServiceDefaults;

// The same app parses uploaded files in a child process, which needs none of the web host.
if (ExtractionProcess.IsRequested(args)) return ExtractionProcess.Run(args);

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRagtimeData();
builder.AddRagtimeAi();
builder.AddRagtimeRateLimits();
builder.AddDocuments();
builder.AddCollections();
builder.AddChat();
builder.AddAgent();
builder.AddConversations();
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
app.UseCrossSiteRequestBlocking();
app.UseVisitorSession();
app.UseRateLimiter();

app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapAiEndpoints();
app.MapDocumentsEndpoints();
app.MapCollectionEndpoints();
app.MapChatEndpoints();
app.MapConversationEndpoints();
app.MapMcpEndpoints();
app.MapFallback("/api/{**path}", () => TypedResults.NotFound());
app.MapFallbackToFile("index.html");

await app.MigrateDatabaseAsync();
await app.RunAsync();

return 0;

/// <summary>Visible to the integration tests.</summary>
public partial class Program;
