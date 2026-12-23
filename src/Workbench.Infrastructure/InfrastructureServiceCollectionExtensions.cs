using System.ClientModel.Primitives;
using Azure.AI.Projects;
using Azure.Core;
using Azure.Identity;
using Azure.Search.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using Workbench.Infrastructure.AiSearch;
using Workbench.Infrastructure.ContentUnderstanding;
using Workbench.Infrastructure.GenerativeAi;
using Workbench.Infrastructure.Images;
using Workbench.Infrastructure.Invoices;
using Workbench.Infrastructure.Language;
using Workbench.Infrastructure.Rag;
using Workbench.Infrastructure.Speech;
using Workbench.Infrastructure.Travel;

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
        services.AddSingleton<TokenCredential>(_ => new CachedTokenCredential(new DefaultAzureCredential()));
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
        services.AddSingleton(sp => new ChatClient(
            options.ChatDeployment,
            new BearerTokenPolicy(sp.GetRequiredService<TokenCredential>(), "https://cognitiveservices.azure.com/.default"),
            new OpenAIClientOptions { Endpoint = new Uri(new Uri(options.FoundryEndpoint), "openai/v1/") }));
        services.AddSingleton<RagService>();
        return services;
    }

    /// <summary>
    /// Registers the Developer Assistant, an agent in Foundry Agent Service. The project endpoint is nonsecret
    /// config ("GenerativeAi:ProjectEndpoint", written by bootstrap.ps1). Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddDeveloperAssistant(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton(sp => new DeveloperAssistant(new AIProjectClient(
            new Uri(config["GenerativeAi:ProjectEndpoint"] ?? ""),
            sp.GetRequiredService<TokenCredential>())));
        return services;
    }

    /// <summary>
    /// Registers the travel planner (Microsoft Agent Framework workflow). It uses the same chat client as RAG
    /// (<see cref="AddRagServices"/>). "OpenWeather:ApiKey" is the only API key in the app, kept in user-secrets
    /// (ADR 042). Without it, the plan says that there is no forecast.
    /// </summary>
    public static IServiceCollection AddTravelPlanner(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton(sp => new OpenWeather(
            new HttpClient(), config["OpenWeather:ApiKey"], sp.GetRequiredService<ILogger<OpenWeather>>()));
        services.AddSingleton<TravelPlanner>();
        return services;
    }

    /// <summary>
    /// Registers the AI Search Lab services: an Azure AI Search client bound to the reviews
    /// index and the <see cref="AiSearchService"/>. Endpoints/names are nonsecret config under
    /// "AiSearch" (the search endpoint falls back to "Rag:SearchEndpoint" — same service).
    /// Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddAiSearch(this IServiceCollection services, IConfiguration config)
    {
        var options = new AiSearchOptions
        {
            SearchEndpoint = config["AiSearch:SearchEndpoint"] ?? config["Rag:SearchEndpoint"] ?? "",
            SearchIndexName = config["AiSearch:SearchIndexName"] ?? "reviews-index",
            SemanticConfiguration = config["AiSearch:SemanticConfiguration"] ?? "reviews-semantic",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new AiSearchService(
            new SearchClient(new Uri(options.SearchEndpoint), options.SearchIndexName,
                sp.GetRequiredService<TokenCredential>()),
            options));
        return services;
    }
    /// <summary>
    /// Registers the invoice analyzer (Document Intelligence prebuilt-invoice) and the Cosmos invoice store. The endpoint is
    /// "Invoices:DocumentIntelligenceEndpoint", falling back to "Rag:FoundryEndpoint" — same
    /// AIServices resource. Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddInvoices(this IServiceCollection services, IConfiguration config)
    {
        var options = new InvoiceOptions
        {
            DocumentIntelligenceEndpoint =
                config["Invoices:DocumentIntelligenceEndpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
            Locale = config["Invoices:Locale"] ?? "sv-SE",
            CosmosEndpoint = config["Invoices:CosmosEndpoint"] ?? "",
            CosmosDatabase = config["Invoices:CosmosDatabase"] ?? "workbench",
            CosmosContainer = config["Invoices:CosmosContainer"] ?? "invoices",
        };

        services.AddSingleton(options);
        services.AddSingleton<IInvoiceAnalyzer>(sp =>
            new DocumentIntelligenceInvoiceAnalyzer(sp.GetRequiredService<TokenCredential>(), options));
        services.AddSingleton<IInvoiceStore>(sp =>
            new CosmosInvoiceStore(sp.GetRequiredService<TokenCredential>(), options));
        return services;
    }

    /// <summary>
    /// Registers the custom image analyzer (Content Understanding). The endpoint is
    /// "ContentUnderstanding:Endpoint", falling back to "Rag:FoundryEndpoint" — same AIServices
    /// resource. Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddContentUnderstanding(this IServiceCollection services, IConfiguration config)
    {
        var endpoint = config["ContentUnderstanding:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "";
        services.AddSingleton(sp => new ImageSafetyAnalyzer(sp.GetRequiredService<TokenCredential>(), endpoint));
        return services;
    }

    /// <summary>
    /// Registers the Speech services: fast transcription and the SSML synthesizer. The endpoint is
    /// "Speech:Endpoint", falling back to "Rag:FoundryEndpoint" — same AIServices resource.
    /// Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddSpeech(this IServiceCollection services, IConfiguration config)
    {
        var options = new SpeechOptions
        {
            Endpoint = config["Speech:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
            Locale = config["Speech:Locale"] ?? "en-US",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new SsmlSynthesizer(sp.GetRequiredService<TokenCredential>(), options));
        services.AddSingleton(sp => new FastTranscriber(sp.GetRequiredService<TokenCredential>(), options));
        return services;
    }

    /// <summary>
    /// Registers Image Studio (gpt-image edits). The endpoint is "Images:Endpoint", falling back to
    /// "Rag:FoundryEndpoint"; the deployment is "Images:Deployment" (written by bootstrap.ps1).
    /// Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddImages(this IServiceCollection services, IConfiguration config)
    {
        var options = new ImageOptions
        {
            Endpoint = config["Images:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
            Deployment = config["Images:Deployment"] ?? "gpt-image-2",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new ImageEditor(sp.GetRequiredService<TokenCredential>(), options));
        return services;
    }

    /// <summary>
    /// Registers AI Language (Azure Translator: translate + transliterate; PII detection). The endpoint is
    /// "Language:Endpoint", falling back to "Rag:FoundryEndpoint" — same AIServices resource.
    /// Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddLanguage(this IServiceCollection services, IConfiguration config)
    {
        var options = new LanguageOptions
        {
            Endpoint = config["Language:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new TranslatorClient(sp.GetRequiredService<TokenCredential>(), options));
        services.AddSingleton(sp => new PiiClient(sp.GetRequiredService<TokenCredential>(), options));
        return services;
    }
}
