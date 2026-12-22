using Ragtime.AppHost;

const int WebPort = 5173;

var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddSqlServer("sql")
    .WithImageTag("2025-latest")
    .WithDataVolume("ragtime-sql")
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("ragtime");

var api = builder.AddDotnetProject("api", "../Ragtime.Api/Ragtime.Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Documents__SamplesPath", Path.GetFullPath("../../samples", builder.AppHostDirectory))
    .WithEnvironment("Mcp__Scope", "AllDocuments")
    // Only loopback names, so that a page which points its own name at this machine gets nothing (DNS rebinding).
    .WithEnvironment("AllowedHosts", "localhost;*.localhost;127.0.0.1;[::1]")
    .WithHttpHealthCheck("/alive");

await api.WithModelServerAsync();

builder.AddViteApp("web", "../web")
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint => endpoint.Port = WebPort)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
