using AiLab.Shared;
using AiLab.StructuredOutput;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// ADIM 2 - STRUCTURED OUTPUT
//
// 1. Modelden duz metin yerine doldurulmus "form" istiyoruz (C# sinifi).
// 2. Sema BICIMI garanti eder, DEGERI etmez -> kodda dogruluyoruz.
// 3. Gecersiz cevapta modele hatasini soyleyip tekrar deniyoruz.
// 4. Basarisizligi gizlemiyoruz, rapora yaziyoruz.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

// "--schema" ile calistirilirsa modele giden tarifi bas ve cik.
if (args.Contains("--schema"))
{
    var schema = AIJsonUtilities.CreateJsonSchema(typeof(YorumAnalizi));
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(
        schema, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return;
}

var (chat, model) = ChatClientFactory.Create(config);
var options = ChatClientFactory.DefaultOptions(temperature: 0.1f);
var analizci = new YorumAnalizci(chat, options);

Console.WriteLine($"Model: {model}");
Console.WriteLine(new string('=', 78));

string[] yorumlar =
[
    "Yemekler cok lezzetliydi ama 45 dakika bekledik, garson bir kere bile ugramadi.",
    "Fiyatlar gayet uygun, porsiyonlar doyurucu. Tekrar gelirim.",
    "Masada kir vardi, catal bicak lekeliydi. Mudur ilgilenmedi bile. Bir daha asla.",
    "Idare eder. Ne iyi ne kotu.",
];

var basarili = new List<YorumAnalizi>();
var basarisiz = new List<string>();
var toplamDeneme = 0;

foreach (var yorum in yorumlar)
{
    Console.WriteLine($"\nYORUM: {yorum}");

    var sonuc = await analizci.AnalizEt(yorum);
    toplamDeneme += sonuc.DenemeSayisi;

    if (sonuc is { BasariliMi: true, Analiz: { } a })
    {
        basarili.Add(a);
        var etiket = sonuc.DenemeSayisi > 1 ? $"  ({sonuc.DenemeSayisi}. denemede duzeldi)" : "";
        Console.WriteLine($"  Duygu    : {a.Duygu}");
        Console.WriteLine($"  Kategori : {a.Kategori}");
        Console.WriteLine($"  Puan     : {(int)a.Puan}/5{etiket}");
        Console.WriteLine($"  Acil mi  : {a.AcilMudahale}");
        Console.WriteLine($"  Ozet     : {a.Ozet}");
        // Teshis amacli: modelin ham JSON'u (tek satira indirgenmis).
        var ham = sonuc.HamCevap?.Replace("\r", "").Replace("\n", " ");
        while (ham?.Contains("  ") == true) ham = ham.Replace("  ", " ");
        Console.WriteLine($"  [HAM] {ham}");
    }
    else
    {
        basarisiz.Add(yorum);
        Console.WriteLine($"  !! BASARISIZ ({sonuc.DenemeSayisi} deneme) - son hata: {sonuc.Hata}");
        Console.WriteLine($"     MODELIN HAM CEVABI: {sonuc.HamCevap}");
    }
}

// --- RAPOR ---
// Basarisizlik oranini gorunur kilmak sart. Gizlersek istatistik yaniltici olur.
Console.WriteLine($"\n{new string('=', 78)}");
Console.WriteLine($"Toplam yorum    : {yorumlar.Length}");
Console.WriteLine($"Basarili        : {basarili.Count}");
Console.WriteLine($"Basarisiz       : {basarisiz.Count}");
Console.WriteLine($"Toplam cagri    : {toplamDeneme}  (yorum basina {(double)toplamDeneme / yorumlar.Length:F1})");

if (basarili.Count > 0)
{
    Console.WriteLine($"\nOrtalama puan   : {basarili.Average(x => (int)x.Puan):F1}");
    Console.WriteLine($"Acil mudahale   : {basarili.Count(x => x.AcilMudahale)} yorum");
    Console.WriteLine($"Olumsuz         : {basarili.Count(x => x.Duygu == Duygu.Olumsuz)} yorum");
}
