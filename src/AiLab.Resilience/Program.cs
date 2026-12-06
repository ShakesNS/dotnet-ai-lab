using System.Diagnostics;
using AiLab.Resilience;
using AiLab.Shared;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

// ---------------------------------------------------------------------------
// ADIM 4 - DAYANIKLILIK
//
// IChatClient bir PIPELINE'dir. ASP.NET middleware veya HttpClient'in
// DelegatingHandler'i ile ayni fikir: katmanlari ust uste sararsin.
//
//   Soru -> [Olcum] -> [Cache] -> Model
//
// En disdaki katman once calisir. Cache isabet ederse istek modele hic
// ulasmaz - Olcum sayaci artmaz, kanitimiz bu.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var (temelClient, model) = ChatClientFactory.Create(config);

// Modele kac kez gidildigini sayan kendi katmanimiz (en ice, modelin yanina).
var olcum = new OlcumChatClient(temelClient);

// Bellekte tutulan cache. Uretimde burasi Redis olurdu -
// QrAll'da zaten Redis var, ayni sekilde baglanir.
IDistributedCache cache = new MemoryDistributedCache(
    Options.Create(new MemoryDistributedCacheOptions()));

// Pipeline'i kuruyoruz. Sira onemli: UseDistributedCache disarida,
// yani cache isabet edince Olcum katmanina bile girilmiyor.
var chat = olcum
    .AsBuilder()
    .UseDistributedCache(cache)
    .Build();

var options = ChatClientFactory.DefaultOptions(temperature: 0.1f, maxTokens: 200);

Console.WriteLine($"Model: {model}");

// ===========================================================================
// 1) CACHE
// ===========================================================================
Console.WriteLine($"\n{new string('=', 70)}");
Console.WriteLine("1) CACHE - ayni soru 3 kez soruluyor");
Console.WriteLine(new string('=', 70));

const string Soru = "Restoran menusunde tatli olarak ne onerirsin? Tek cumle.";

for (var i = 1; i <= 3; i++)
{
    var sw = Stopwatch.StartNew();
    var cevap = await chat.GetResponseAsync(Soru, options);
    sw.Stop();

    var kaynak = sw.ElapsedMilliseconds < 100 ? "CACHE" : "MODEL";
    Console.WriteLine($"\n{i}. soru -> {sw.ElapsedMilliseconds,6} ms   [{kaynak}]");
    Console.WriteLine($"         {cevap.Text.Trim()}");
}

Console.WriteLine($"\nModele gercekte kac kez gidildi? {olcum.CagriSayisi}");
Console.WriteLine("(3 soru sorduk. Cache calistiysa bu sayi 1 olmali.)");

// ===========================================================================
// 2) TIMEOUT
// ===========================================================================
Console.WriteLine($"\n\n{new string('=', 70)}");
Console.WriteLine("2) TIMEOUT - 500 ms sinir koyuyoruz");
Console.WriteLine(new string('=', 70));

// CancellationToken .NET'in standart iptal mekanizmasi.
// LLM cagrilari uzun surebilir; kullaniciyi sonsuza kadar bekletemezsin.
using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

try
{
    var sw = Stopwatch.StartNew();
    var cevap = await chat.GetResponseAsync(
        "EF Core'da change tracking nasil calisir? Detayli anlat.",
        options,
        cts.Token);
    Console.WriteLine($"\nCevap geldi ({sw.ElapsedMilliseconds} ms) - sinir asilmadi.");
}
catch (OperationCanceledException)
{
    Console.WriteLine("\n500 ms doldu, istek IPTAL edildi.");
    Console.WriteLine("Uretimde burada kullaniciya 'su an yogunuz, tekrar deneyin' dersin.");
}
