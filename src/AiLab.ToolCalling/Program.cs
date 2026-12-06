using AiLab.Shared;
using AiLab.ToolCalling;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// ADIM 3 - TOOL CALLING
//
// Model kodu CALISTIRMAZ. Sadece "su metodu su argumanlarla cagir" der.
// Metodu calistiran, sonucu modele geri gonderen bizim kodumuzdur.
//
// UseFunctionInvocation() bu dongutu otomatik yonetir.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var (temelClient, model) = ChatClientFactory.Create(config);

// Arac cagirma dongusunu otomatiklestiren katman.
// Bu olmadan model "su metodu cagir" der, kimse cagirmaz, is orada kalir.
var chat = temelClient
    .AsBuilder()
    .UseFunctionInvocation()
    .Build();

// Kiracı kimligini BIZ veriyoruz. Model bunu goremez, degistiremez.
var araclar = new RestoranAraclari(restoranId: 42);

var options = ChatClientFactory.DefaultOptions(temperature: 0.1f);
options.Tools =
[
    AIFunctionFactory.Create(araclar.MenuAra),
    AIFunctionFactory.Create(araclar.StokKontrol),
    AIFunctionFactory.Create(araclar.EnPahaliUrun),
];

// Araclarin kapali oldugu ayar - karsilastirma icin.
var araclarsizOptions = ChatClientFactory.DefaultOptions(temperature: 0.1f);

const string SystemPrompt = """
    Sen bir restoranin musteri asistanisin.
    Menu, stok ve fiyat sorularini yanitla.
    Bilgiye ihtiyacin varsa elindeki araclari kullan, tahmin etme.
    Kisa ve net cevap ver.
    """;

Console.WriteLine($"Model: {model}");
Console.WriteLine($"Tanimli arac sayisi: {options.Tools.Count}");

string[] sorular =
[
    "Sutlac stokta var mi?",
    "Menude hangi tatlilar var?",
    "En pahali urun ne kadar?",
];

// --- 1. TUR: ARACSIZ ---
Console.WriteLine($"\n{new string('=', 70)}");
Console.WriteLine("1. TUR - ARACLAR KAPALI (modelin bilgiye erisimi yok)");
Console.WriteLine(new string('=', 70));

foreach (var soru in sorular)
{
    Console.WriteLine($"\nSORU : {soru}");
    var cevap = await chat.GetResponseAsync(
        [new ChatMessage(ChatRole.System, SystemPrompt), new ChatMessage(ChatRole.User, soru)],
        araclarsizOptions);
    Console.WriteLine($"CEVAP: {cevap.Text.Trim()}");
}

// --- 2. TUR: ARACLARLA ---
Console.WriteLine($"\n\n{new string('=', 70)}");
Console.WriteLine("2. TUR - ARACLAR ACIK (model gercek veriye ulasabiliyor)");
Console.WriteLine(new string('=', 70));

foreach (var soru in sorular)
{
    Console.WriteLine($"\nSORU : {soru}");

    var cevap = await chat.GetResponseAsync(
        [new ChatMessage(ChatRole.System, SystemPrompt), new ChatMessage(ChatRole.User, soru)],
        options);

    Console.WriteLine($"CEVAP: {cevap.Text.Trim()}");

    // Kac mesaj alisverisi oldugunu gosterir: arac cagrildiysa 1'den fazladir.
    Console.WriteLine($"       (model ile {cevap.Messages.Count} mesajlik alisveris)");
}
