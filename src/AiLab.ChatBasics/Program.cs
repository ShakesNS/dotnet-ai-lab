using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using OpenAI;

// ---------------------------------------------------------------------------
// ADIM 1 - Microsoft.Extensions.AI ile temel LLM cagrisi
//
// Amac: IChatClient soyutlamasini tanimak. Saglayici degisse bile asagidaki
// is mantigi AYNI kalir.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var provider = config["Provider"] ?? "ollama";

IChatClient chat;
string modelId;

try
{
    (chat, modelId) = CreateChatClient(provider, config);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

// -- ChatOptions: modelin davranisini ayarladigin yer --
var options = new ChatOptions
{
    // 0'a yakin = tutarli ve tahmin edilebilir. 1'e yakin = yaratici ve savruk.
    // Veri cikarma / siniflandirma islerinde dusuk tut.
    Temperature = 0.3f,

    // Maliyet ve sure tavani. Model bu sayiyi asamaz.
    MaxOutputTokens = 600,

    // Saglayiciya ozel ayar: Ollama'nin "think" parametresi.
    // Standart OpenAI API'sinde boyle bir alan yok, bu yuzden
    // AdditionalProperties ile geciyoruz.
    AdditionalProperties = new AdditionalPropertiesDictionary { ["think"] = false }
};

Console.WriteLine($"Saglayici : {provider}");
Console.WriteLine($"Model     : {modelId}");
Console.WriteLine($"Temp      : {options.Temperature} | MaxTokens: {options.MaxOutputTokens} | Think: false");
Console.WriteLine(new string('-', 60));

// -- Konusma gecmisi --
// LLM API'si stateless'tir. Model hicbir sey hatirlamaz; gecmisi BIZ tutuyoruz.
List<ChatMessage> messages =
[
    new(ChatRole.System, """
        Sen kidemli bir .NET backend gelistiricisine yardim eden bir asistansin.
        Kisa, net ve teknik cevap ver. Gereksiz giris cumlesi kurma.
        """),
    new(ChatRole.User, "EF Core'da N+1 sorgu problemi nedir, nasil tespit edilir?")
];

// --- 1) Tek seferlik cevap ---
Console.WriteLine("\n[1] TEK SEFERLIK CEVAP\n");

var t0 = DateTimeOffset.UtcNow;
var response = await chat.GetResponseAsync(messages, options);
var elapsed = DateTimeOffset.UtcNow - t0;

Console.WriteLine(response.Text);

if (response.Usage is { } usage)
{
    Console.WriteLine($"""

        --- Kullanim ---
        Input  : {usage.InputTokenCount} token
        Output : {usage.OutputTokenCount} token
        Sure   : {elapsed.TotalMilliseconds:F0} ms
        """);
}

messages.AddRange(response.Messages);

// --- 2) Streaming cevap ---
Console.WriteLine($"\n{new string('-', 60)}");
Console.WriteLine("\n[2] STREAMING CEVAP\n");

messages.Add(new ChatMessage(ChatRole.User, "Peki bunu Hangfire job'i icinde nasil debug ederim?"));

var started = DateTimeOffset.UtcNow;
TimeSpan? firstToken = null;

await foreach (var update in chat.GetStreamingResponseAsync(messages, options))
{
    if (firstToken is null && !string.IsNullOrEmpty(update.Text))
        firstToken = DateTimeOffset.UtcNow - started;

    Console.Write(update.Text);
}

Console.WriteLine($"""


    --- Zamanlama ---
    Ilk token  : {firstToken?.TotalMilliseconds:F0} ms   (kullanici bu kadar bekliyor)
    Toplam     : {(DateTimeOffset.UtcNow - started).TotalMilliseconds:F0} ms
    """);

return 0;


// ---------------------------------------------------------------------------
// SAGLAYICI FABRIKASI
// Projenin tamaminda saglayiciyi bilen TEK yer burasi.
// ---------------------------------------------------------------------------
static (IChatClient, string) CreateChatClient(string provider, IConfiguration config)
{
    switch (provider.ToLowerInvariant())
    {
        // Lokal model, Ollama'nin KENDI API'si uzerinden.
        // OpenAI uyumlu endpoint yerine bunu kullaniyoruz, cunku "think"
        // gibi saglayiciya ozel ayarlar sadece burada calisiyor.
        case "ollama":
        {
            var model = config["Ollama:Model"] ?? "qwen3.5:9b";
            var endpoint = config["Ollama:Endpoint"] ?? "http://localhost:11434";

            IChatClient client = new OllamaApiClient(new Uri(endpoint), model);
            return (client, model);
        }

        // Ucretli bulut saglayici.
        case "openai":
        {
            var key = config["OpenAI:ApiKey"]
                ?? throw new InvalidOperationException(
                    "OpenAI:ApiKey bulunamadi. dotnet user-secrets set \"OpenAI:ApiKey\" \"<key>\"");

            var model = config["OpenAI:Model"] ?? "gpt-4o-mini";
            var client = new OpenAIClient(new ApiKeyCredential(key));

            return (client.GetChatClient(model).AsIChatClient(), model);
        }

        default:
            throw new InvalidOperationException($"Bilinmeyen saglayici: {provider}");
    }
}
