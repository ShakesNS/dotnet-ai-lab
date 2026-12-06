using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using OpenAI;

namespace AiLab.Shared;

/// <summary>
/// Projenin tamaminda saglayiciyi bilen TEK yer.
/// Adim projeleri sadece IChatClient gorur; Ollama/OpenAI kelimesini bile gormez.
/// Saglayici degisirse degisen tek dosya budur.
/// </summary>
public static class ChatClientFactory
{
    public static (IChatClient Client, string Model) Create(IConfiguration config)
    {
        var provider = (config["Provider"] ?? "ollama").ToLowerInvariant();

        return provider switch
        {
            "ollama" => CreateOllama(config),
            "openai" => CreateOpenAI(config),
            _ => throw new InvalidOperationException($"Bilinmeyen saglayici: {provider}")
        };
    }

    /// <summary>
    /// Lokal model. Ollama'nin KENDI API'si kullaniliyor (OpenAI uyumlu /v1 degil),
    /// cunku "think" gibi saglayiciya ozel ayarlar sadece burada calisiyor.
    /// </summary>
    private static (IChatClient, string) CreateOllama(IConfiguration config)
    {
        var model = config["Ollama:Model"] ?? "qwen3.5:9b";
        var endpoint = config["Ollama:Endpoint"] ?? "http://localhost:11434";

        IChatClient client = new OllamaApiClient(new Uri(endpoint), model);
        return (client, model);
    }

    private static (IChatClient, string) CreateOpenAI(IConfiguration config)
    {
        var key = config["OpenAI:ApiKey"]
            ?? throw new InvalidOperationException(
                "OpenAI:ApiKey bulunamadi. dotnet user-secrets set \"OpenAI:ApiKey\" \"<key>\"");

        var model = config["OpenAI:Model"] ?? "gpt-4o-mini";
        var client = new OpenAIClient(new ApiKeyCredential(key));

        return (client.GetChatClient(model).AsIChatClient(), model);
    }

    /// <summary>
    /// Embedding uretecini olusturur.
    ///
    /// DIKKAT: Bu AYRI bir modeldir. Chat modeli metin uretir,
    /// embedding modeli metni sayi listesine (vektore) cevirir.
    /// Ikisi farkli isler yapar, birbirinin yerine kullanilamaz.
    /// </summary>
    public static (IEmbeddingGenerator<string, Embedding<float>> Generator, string Model)
        CreateEmbeddingGenerator(IConfiguration config)
    {
        var model = config["Ollama:EmbeddingModel"] ?? "bge-m3";
        var endpoint = config["Ollama:Endpoint"] ?? "http://localhost:11434";

        IEmbeddingGenerator<string, Embedding<float>> generator =
            new OllamaApiClient(new Uri(endpoint), model);

        return (generator, model);
    }

    /// <summary>
    /// Adim projelerinin ortak varsayilan ayarlari.
    /// Dusuk temperature = tutarli ve tahmin edilebilir cikti.
    /// </summary>
    public static ChatOptions DefaultOptions(float temperature = 0.2f, int maxTokens = 800) => new()
    {
        Temperature = temperature,
        MaxOutputTokens = maxTokens,
        // Ollama'ya ozel: dusunme modunu kapat. Diger saglayicilar bu alani yok sayar.
        AdditionalProperties = new AdditionalPropertiesDictionary { ["think"] = false }
    };
}
