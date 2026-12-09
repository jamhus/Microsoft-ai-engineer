using Azure.AI.OpenAI;
using Azure.Core;
using Azure.Identity;
using Azure.Search.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workbench.Infrastructure.DestinationSearch;
using Workbench.Infrastructure.Rag;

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

    /// <summary>
    /// Registers the RAG runtime services: an Azure AI Search client bound to the index,
    /// an Azure AI Foundry chat client, and the <see cref="RagService"/> orchestrator.
    /// Endpoints/names are nonsecret config under "Rag"; auth stays Entra-only (ADR 007).
    /// Clients are created lazily, so the app still starts if RAG config is absent.
    /// </summary>
    public static IServiceCollection AddRagServices(this IServiceCollection services, IConfiguration config)
    {
        var options = new RagOptions
        {
            SearchEndpoint = config["Rag:SearchEndpoint"] ?? "",
            SearchIndexName = config["Rag:SearchIndexName"] ?? "rag-index",
            FoundryEndpoint = config["Rag:FoundryEndpoint"] ?? "",
            ChatDeployment = config["Rag:ChatDeployment"] ?? "",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new SearchClient(
            new Uri(options.SearchEndpoint), options.SearchIndexName, sp.GetRequiredService<TokenCredential>()));
        services.AddSingleton(sp => new AzureOpenAIClient(
            new Uri(options.FoundryEndpoint), sp.GetRequiredService<TokenCredential>()));
        services.AddSingleton<RagService>();
        return services;
    }

    /// <summary>
    /// Registers the destination-search (AI Search Lab) services: an Azure AI Search client
    /// bound to the reviews index and the <see cref="DestinationSearchService"/>. Endpoints/
    /// names are nonsecret config under "DestinationSearch" (the search endpoint falls back
    /// to "Rag:SearchEndpoint" — same service). Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddDestinationSearch(this IServiceCollection services, IConfiguration config)
    {
        var options = new DestinationSearchOptions
        {
            SearchEndpoint = config["DestinationSearch:SearchEndpoint"] ?? config["Rag:SearchEndpoint"] ?? "",
            SearchIndexName = config["DestinationSearch:SearchIndexName"] ?? "destinations-index",
            SemanticConfiguration = config["DestinationSearch:SemanticConfiguration"] ?? "dest-semantic",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new DestinationSearchService(
            new SearchClient(new Uri(options.SearchEndpoint), options.SearchIndexName,
                sp.GetRequiredService<TokenCredential>()),
            options));
        return services;
    }
}
