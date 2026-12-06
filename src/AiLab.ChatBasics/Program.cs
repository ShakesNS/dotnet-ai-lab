using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

// ---------------------------------------------------------------------------
// ADIM 1 - Microsoft.Extensions.AI ile temel LLM cagrisi
//
// Amac: IChatClient soyutlamasini tanimak. Saglayici (GitHub Models, Azure
// OpenAI, OpenAI, Ollama...) degisse bile asagidaki is mantigi AYNI kalir.
// Tek degisen yer: client'in olusturuldugu 3-4 satir.
// ---------------------------------------------------------------------------

// 1) Konfigurasyon: token'i ASLA kod icine yazmiyoruz.
//    Once user-secrets, sonra ortam degiskeni.
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var token = config["GitHubModels:Token"] ?? config["GITHUB_TOKEN"];
var modelId = config["GitHubModels:Model"] ?? "openai/gpt-4o-mini";

if (string.IsNullOrWhiteSpace(token))
{
    Console.Error.WriteLine("""
        HATA: GitHub Models token'i bulunamadi.

        Kurulum (proje klasorunde):
          dotnet user-secrets init
          dotnet user-secrets set "GitHubModels:Token" "<github_pat>"

        Token'i https://github.com/settings/personal-access-tokens adresinden
        fine-grained PAT olarak olustur, 'models:read' izni yeterli.
        """);
    return 1;
}

// 2) IChatClient olusturma. GitHub Models OpenAI-uyumlu oldugu icin
//    OpenAI SDK'sini kullanip sadece Endpoint'i degistiriyoruz.
var openAi = new OpenAIClient(
    new ApiKeyCredential(token),
    new OpenAIClientOptions { Endpoint = new Uri("https://models.github.ai/inference") });

IChatClient chat = openAi.GetChatClient(modelId).AsIChatClient();

Console.WriteLine($"Model: {modelId}");
Console.WriteLine(new string('-', 60));

// 3) Mesaj listesi. System mesaji modelin rolunu/kurallarini belirler.
List<ChatMessage> messages =
[
    new(ChatRole.System, """
        Sen kidemli bir .NET backend gelistiricisine yardim eden bir asistansin.
        Kisa, net ve teknik cevap ver. Gereksiz giris cumlesi kurma.
        """),
    new(ChatRole.User, "EF Core'da N+1 sorgu problemi nedir, nasil tespit edilir?")
];

// --- 3a) Tek seferlik cevap (blocking) ---
Console.WriteLine("\n[1] TEK SEFERLIK CEVAP\n");

var response = await chat.GetResponseAsync(messages);
Console.WriteLine(response.Text);

// Maliyet olcumu: her cagrida token sayisini gormeyi aliskanlik yap.
if (response.Usage is { } usage)
{
    Console.WriteLine($"""

        --- Kullanim ---
        Input  : {usage.InputTokenCount} token
        Output : {usage.OutputTokenCount} token
        Toplam : {usage.TotalTokenCount} token
        """);
}

// --- 3b) Streaming cevap ---
// Kullanici deneyimi icin kritik: ilk token'a kadar bekleme suresi (TTFT)
// 2-3 saniye olabilir, ama streaming'de kullanici beklemedigini hisseder.
Console.WriteLine($"\n{new string('-', 60)}");
Console.WriteLine("\n[2] STREAMING CEVAP\n");

messages.Add(new ChatMessage(ChatRole.User, "Peki bunu Hangfire job'i icinde nasil debug ederim?"));

var started = DateTimeOffset.UtcNow;
TimeSpan? firstToken = null;

await foreach (var update in chat.GetStreamingResponseAsync(messages))
{
    if (firstToken is null && !string.IsNullOrEmpty(update.Text))
        firstToken = DateTimeOffset.UtcNow - started;

    Console.Write(update.Text);
}

Console.WriteLine($"""


    --- Zamanlama ---
    Ilk token  : {firstToken?.TotalMilliseconds:F0} ms
    Toplam     : {(DateTimeOffset.UtcNow - started).TotalMilliseconds:F0} ms
    """);

return 0;
