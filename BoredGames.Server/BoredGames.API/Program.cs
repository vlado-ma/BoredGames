using BoredGames.API.Extensions;
using BoredGames.API.Filters;
using BoredGames.API.Hubs;
using BoredGames.API.Middlewares;
using BoredGames.API.Models;
using BoredGames.Common.Utils;
using FluentValidation;
using FluentValidation.AspNetCore;
using Keycloak.AuthServices.Authentication;
using Keycloak.AuthServices.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orleans.Dashboard;

var builder = WebApplication.CreateBuilder(args);

// Setup Orleans client
builder.SetupOrleansClient();

// Setup logging
builder.SetupSerilog();

// Miscellaneous 
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining(typeof(MakeMoveValidator));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCustomCors();

// Setup SignalR
builder.Services.AddSignalR(hubOptions =>
{
    hubOptions.AddFilter<HubKeyAttribute>();
});

// Setup Auth
builder.Services
    .AddKeycloakWebApiAuthentication(builder.Configuration, options =>
    {
        builder.Configuration.GetSection("Authentication:Schemes:Bearer").Bind(options);
    });
builder.Services
    .AddAuthorization()
    .AddKeycloakAuthorization(builder.Configuration);


var app = builder.Build();

// Swagger
if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.RoutePrefix = string.Empty;
    });
}

// Custom Middlewares
app.UseMiddleware<LoggingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

// Web Socket
var webSocketOptions = new WebSocketOptions();
foreach (var originUrl in CorsPolicyExtensions.GetCorsOriginURLs())
{
    webSocketOptions.AllowedOrigins.Add($"{originUrl}");
}
app.UseWebSockets(webSocketOptions);

// Routing
app.UseRouting();

// CORS
app.UseCors(CorsPolicyExtensions.CorsPolicyName);

// Default Middlewares
if (CurrentEnvironment.IsLocal())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();

// Controllers and Hubs
app.MapControllers();
app.MapHub<GameHub>($"/hubs/{nameof(GameHub)}")
    .RequireCors(CorsPolicyExtensions.CorsPolicyName);
app.MapOrleansDashboard(routePrefix: "/dashboard");
app.Run();

// In order to enable tests to run a test instance of a host
namespace BoredGames.API
{
    public partial class Program { }
}
