using System.Diagnostics;
using System.Numerics.Tensors;
using AiLab.Rag;
using AiLab.Shared;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// ADIM 5 - RAG (Retrieval Augmented Generation)
//
// Fikir: Dokumanin tamamini degil, soruyla ILGILI parcalarini prompt'a koy.
//
// Akis:  soru -> vektore cevir -> en yakin parcalari bul
//               -> parcalari prompt'a koy -> model cevaplasin
//
// "--embedding" ile calistirirsan embedding'in ne oldugunu gosteren
// kucuk deneyi calistirir.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var (embedder, embedModel) = ChatClientFactory.CreateEmbeddingGenerator(config);

if (args.Contains("--embedding"))
{
    await EmbeddingDemosuAsync(embedder, embedModel);
    return;
}

var (chat, chatModel) = ChatClientFactory.Create(config);
var options = ChatClientFactory.DefaultOptions(temperature: 0.1f, maxTokens: 300);

Console.WriteLine($"Chat modeli      : {chatModel}");
Console.WriteLine($"Embedding modeli : {embedModel}");

// --- 1) HAZIRLIK: parcalari vektore cevirip depoya koy ---
// Bu is UYGULAMA ACILISINDA BIR KEZ yapilir. Her soruda degil.
var depo = new VektorDeposu(embedder);

var sw = Stopwatch.StartNew();
await depo.EkleAsync(BilgiTabani.Parcalar);
sw.Stop();

Console.WriteLine($"\n{depo.KayitSayisi} parca indekslendi ({sw.ElapsedMilliseconds} ms)");

string[] sorular =
[
    "Çölyak hastasıyım, sizde yiyebileceğim bir şey var mı?",
    "Köpeğimi getirebilir miyim?",
    "Yemek kartı geçerli mi?",
];

const string SystemPrompt = """
    Sen bir restoranin musteri asistanisin.
    SADECE sana verilen bilgileri kullanarak cevap ver.
    Verilen bilgilerde cevap yoksa "Bu konuda bilgim yok" de, tahmin etme.
    Kisa ve net cevap ver.
    """;

foreach (var soru in sorular)
{
    Console.WriteLine($"\n{new string('=', 72)}");
    Console.WriteLine($"SORU: {soru}");
    Console.WriteLine(new string('=', 72));

    // --- RAG'SIZ: model kendi bildigiyle cevaplasin ---
    var ragsiz = await chat.GetResponseAsync(
        [new(ChatRole.System, SystemPrompt), new(ChatRole.User, soru)],
        options);

    Console.WriteLine($"\n[RAG YOK]");
    Console.WriteLine($"  {ragsiz.Text.Trim()}");

    // --- RAG'LI ---
    // Adim 1: soruya en yakin parcalari bul
    var bulunanlar = await depo.AraAsync(soru, adet: 2);

    Console.WriteLine($"\n[RAG VAR]");
    Console.ForegroundColor = ConsoleColor.DarkGray;
    foreach (var (metin, benzerlik) in bulunanlar)
        Console.WriteLine($"  bulundu ({benzerlik:F3}): {metin[..Math.Min(70, metin.Length)]}...");
    Console.ResetColor();

    // Adim 2: bulunan parcalari prompt'a koy
    var baglam = string.Join("\n\n", bulunanlar.Select(b => b.Metin));

    var ragli = await chat.GetResponseAsync(
    [
        new(ChatRole.System, SystemPrompt),
        new(ChatRole.User, $"""
            Asagidaki bilgileri kullanarak soruyu cevapla.

            BILGILER:
            {baglam}

            SORU: {soru}
            """)
    ], options);

    Console.WriteLine($"  {ragli.Text.Trim()}");
}


// ---------------------------------------------------------------------------
// BOLUM A: Embedding nedir? ("--embedding" ile calisir)
// ---------------------------------------------------------------------------
static async Task EmbeddingDemosuAsync(
    IEmbeddingGenerator<string, Embedding<float>> embedder, string model)
{
    Console.WriteLine($"Embedding modeli: {model}");

    var ornek = await embedder.GenerateVectorAsync("glutensiz menu");
    var v = ornek.ToArray();

    Console.WriteLine($"\n\"glutensiz menu\"  ->  {v.Length} adet sayi");
    Console.WriteLine($"Ilk 8 tanesi: [{string.Join(", ", v.Take(8).Select(x => x.ToString("F3")))}, ...]");

    string[] cumleler =
    [
        "glutensiz menu secenekleri",
        "colyak hastasi icin uygun yemek",
        "bugdaysiz tarifler",
        "otopark ucreti ne kadar",
        "wifi sifresi nedir",
    ];

    var vektorler = await embedder.GenerateAsync(cumleler);
    var referans = vektorler[0].Vector.Span;

    Console.WriteLine($"\nReferans: \"{cumleler[0]}\"\n");

    for (var i = 1; i < cumleler.Length; i++)
    {
        var benzerlik = TensorPrimitives.CosineSimilarity(referans, vektorler[i].Vector.Span);
        Console.WriteLine($"{benzerlik,6:F3}  {new string('#', (int)(Math.Max(0, benzerlik) * 40))}");
        Console.WriteLine($"        \"{cumleler[i]}\"\n");
    }
}
