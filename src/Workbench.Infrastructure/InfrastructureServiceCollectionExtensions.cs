using Azure.AI.OpenAI;
using Azure.Core;
using Azure.Identity;
using Azure.Search.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workbench.Infrastructure.AiSearch;
using Workbench.Infrastructure.ContentUnderstanding;
using Workbench.Infrastructure.Images;
using Workbench.Infrastructure.Invoices;
using Workbench.Infrastructure.Language;
using Workbench.Infrastructure.Rag;
using Workbench.Infrastructure.Speech;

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
    /// Registers the handwriting analyzer (Content Understanding prebuilt-read). The endpoint is
    /// "ContentUnderstanding:Endpoint", falling back to "Rag:FoundryEndpoint" — same AIServices
    /// resource. Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddContentUnderstanding(this IServiceCollection services, IConfiguration config)
    {
        var options = new ContentOptions
        {
            Endpoint = config["ContentUnderstanding:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
            HandwritingAnalyzerId = config["ContentUnderstanding:HandwritingAnalyzerId"] ?? "prebuilt-read",
        };

        services.AddSingleton(options);
        services.AddSingleton<IHandwritingAnalyzer>(sp =>
            new ContentUnderstandingHandwritingAnalyzer(sp.GetRequiredService<TokenCredential>(), options));
        return services;
    }

    /// <summary>
    /// Registers the Speech services: the call analyzer (fast transcription + Foundry chat) and the SSML synthesizer. The endpoint is
    /// "Speech:Endpoint", falling back to "Rag:FoundryEndpoint" — same AIServices resource; the chat
    /// deployment falls back to "Rag:ChatDeployment". Auth stays Entra-only (ADR 007).
    /// </summary>
    public static IServiceCollection AddSpeech(this IServiceCollection services, IConfiguration config)
    {
        var options = new SpeechOptions
        {
            Endpoint = config["Speech:Endpoint"] ?? config["Rag:FoundryEndpoint"] ?? "",
            ChatDeployment = config["Speech:ChatDeployment"] ?? config["Rag:ChatDeployment"] ?? "",
            Locale = config["Speech:Locale"] ?? "en-US",
        };

        services.AddSingleton(options);
        services.AddSingleton(sp => new SsmlSynthesizer(sp.GetRequiredService<TokenCredential>(), options));
        services.AddSingleton(sp => new FastTranscriber(sp.GetRequiredService<TokenCredential>(), options));
        services.AddSingleton(sp => new CallAnalyzer(
            sp.GetRequiredService<FastTranscriber>(),
            new AzureOpenAIClient(new Uri(options.Endpoint), sp.GetRequiredService<TokenCredential>()),
            options));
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
