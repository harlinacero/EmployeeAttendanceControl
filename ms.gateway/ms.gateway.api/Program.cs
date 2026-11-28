using ms.gateway.api.Extensions;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Steeltoe.Configuration.ConfigServer;

var builder = WebApplication.CreateBuilder(args);

builder.AddConfigServer();

// Routes: ocelot.{Environment}.json when it exists (e.g. Local), otherwise ocelot.json (containers).
builder.Configuration.AddOcelotRoutes(builder.Environment);

builder.Services.AddOptions<SettingsOptions>().Bind(builder.Configuration);

builder.Services.AddGatewayAuthentication();
builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

app.UseAuthentication();
await app.UseOcelot();

app.Run();
