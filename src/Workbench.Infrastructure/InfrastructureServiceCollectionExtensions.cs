using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Workbench.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers the single Entra credential shared by every Azure SDK client.
    /// Azure authentication uses <see cref="DefaultAzureCredential"/> only — no API
    /// keys, secrets or connection strings for auth (ADR 007). Locally this resolves
    /// to the signed-in developer identity (e.g. Azure CLI); when hosted, to the
    /// assigned managed identity.
    /// </summary>
    public static IServiceCollection AddWorkbenchInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<TokenCredential>(_ => new DefaultAzureCredential());
        return services;
    }
}
