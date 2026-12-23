using FastEndpoints;
using Workbench.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Telemetry is optional until the monitoring resource is provisioned: wire
// Application Insights only when a (nonsecret) connection string is configured.
var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
        options.ConnectionString = appInsightsConnectionString);
}

builder.Services.AddWorkbenchInfrastructure();
builder.Services.AddRagServices(builder.Configuration);
builder.Services.AddDeveloperAssistant(builder.Configuration);
builder.Services.AddTravelPlanner(builder.Configuration);
builder.Services.AddAiSearch(builder.Configuration);
builder.Services.AddInvoices(builder.Configuration);
builder.Services.AddContentUnderstanding(builder.Configuration);
builder.Services.AddSpeech(builder.Configuration);
builder.Services.AddImages(builder.Configuration);
builder.Services.AddLanguage(builder.Configuration);
builder.Services.AddFastEndpoints();

var app = builder.Build();

app.UseFastEndpoints();

app.Run();
