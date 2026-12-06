using AiLab.Shared;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// ADIM 1 - Temel LLM cagrisi
//
// Ogrenilen: IChatClient soyutlamasi, konusma gecmisi, streaming,
//            token/maliyet olcumu, ChatOptions.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

// Saglayiciyi bilen tek yer: AiLab.Shared/ChatClientFactory.cs
var (chat, model) = ChatClientFactory.Create(config);
var options = ChatClientFactory.DefaultOptions(temperature: 0.3f, maxTokens: 600);

Console.WriteLine($"Model : {model}");
Console.WriteLine($"Temp  : {options.Temperature} | MaxTokens: {options.MaxOutputTokens} | Think: false");
Console.WriteLine(new string('-', 60));

// -- Konusma gecmisi --
// LLM API'si stateless'tir. Model hicbir sey hatirlamaz; gecmisi BIZ tutuyoruz
// ve her istekte tamami tekrar gonderiliyor.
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
