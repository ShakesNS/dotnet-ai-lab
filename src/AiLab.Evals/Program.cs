using System.Diagnostics;
using AiLab.Evals;
using AiLab.Shared;
using AiLab.StructuredOutput;
using Microsoft.Extensions.Configuration;

// ---------------------------------------------------------------------------
// ADIM 6 - EVAL
//
// "Duzeldi mi?" sorusunu goz karariyla degil olcerek cevaplamak.
//
// Unit test'ten farki: sonuc gecti/kaldi degil, YUZDE. Ayrica ayni girdi
// ayni ciktiyi vermedigi icin tek calistirma yetmez - tekrar tekrar
// calistirip tutarliligi da olceriz.
// ---------------------------------------------------------------------------

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var (chat, model) = ChatClientFactory.Create(config);
var options = ChatClientFactory.DefaultOptions(temperature: 0.1f);
var analizci = new YorumAnalizci(chat, options);

const int TekrarSayisi = 3;   // Her ornek kac kez calistirilacak

Console.WriteLine($"Model       : {model}");
Console.WriteLine($"Ornek sayisi: {TestSeti.Ornekler.Length}");
Console.WriteLine($"Tekrar      : {TekrarSayisi}");
Console.WriteLine($"Toplam calistirma: {TestSeti.Ornekler.Length * TekrarSayisi}");

var toplamSure = Stopwatch.StartNew();

// Her alan icin ayri sayac tutuyoruz. "Genel basari %70" demek yeterli degil;
// HANGI alanin kotu oldugunu bilmek gerekir.
var duyguDogru = 0;
var kategoriDogru = 0;
var acilDogru = 0;
var basarisiz = 0;
var toplam = 0;

// Tutarlilik: ayni ornek icin farkli sonuc cikti mi?
var tutarsizOrnekler = new List<string>();

Console.WriteLine($"\n{new string('=', 76)}");

foreach (var ornek in TestSeti.Ornekler)
{
    var duygular = new List<Duygu>();
    var satir = new List<string>();

    for (var t = 0; t < TekrarSayisi; t++)
    {
        toplam++;
        var sonuc = await analizci.AnalizEt(ornek.Yorum);

        if (sonuc is not { BasariliMi: true, Analiz: { } a })
        {
            basarisiz++;
            satir.Add("HATA");
            continue;
        }

        duygular.Add(a.Duygu);

        var d = a.Duygu == ornek.BeklenenDuygu;
        var k = a.Kategori == ornek.BeklenenKategori;
        var c = a.AcilMudahale == ornek.BeklenenAcil;

        if (d) duyguDogru++;
        if (k) kategoriDogru++;
        if (c) acilDogru++;

        // Her alan icin tek karakter: nokta = dogru, X = yanlis
        satir.Add($"{(d ? "." : "D")}{(k ? "." : "K")}{(c ? "." : "A")}");
    }

    // Ayni girdiye farkli cevap verdiyse not al.
    if (duygular.Distinct().Count() > 1)
        tutarsizOrnekler.Add(ornek.Yorum);

    var kisaYorum = ornek.Yorum[..Math.Min(52, ornek.Yorum.Length)];
    Console.WriteLine($"{string.Join("  ", satir),-18} {kisaYorum}...");
}

toplamSure.Stop();

// --- SONUC ---
var gecerli = toplam - basarisiz;

Console.WriteLine($"\n{new string('=', 76)}");
Console.WriteLine("SONUC   (D=duygu  K=kategori  A=acil mudahale  . = dogru)");
Console.WriteLine(new string('=', 76));

Yazdir("Duygu          ", duyguDogru, gecerli);
Yazdir("Kategori       ", kategoriDogru, gecerli);
Yazdir("Acil mudahale  ", acilDogru, gecerli);

Console.WriteLine($"\nBasarisiz calistirma : {basarisiz}/{toplam}");
Console.WriteLine($"Toplam sure          : {toplamSure.Elapsed.TotalSeconds:F1} sn");
Console.WriteLine($"Ornek basina         : {toplamSure.TotalMs() / toplam:F0} ms");

Console.WriteLine($"\nTUTARLILIK");
if (tutarsizOrnekler.Count == 0)
{
    Console.WriteLine($"  {TekrarSayisi} calistirmada tum ornekler ayni duygu sonucunu verdi.");
}
else
{
    Console.WriteLine($"  {tutarsizOrnekler.Count} ornek ayni girdiye FARKLI cevap verdi:");
    foreach (var y in tutarsizOrnekler)
        Console.WriteLine($"    - {y[..Math.Min(60, y.Length)]}...");
}

static void Yazdir(string ad, int dogru, int toplam)
{
    var oran = toplam == 0 ? 0 : (double)dogru / toplam;
    var bar = new string('#', (int)(oran * 30));
    Console.WriteLine($"{ad}: {dogru,2}/{toplam,-3} = {oran,6:P0}  {bar}");
}

internal static class StopwatchExtensions
{
    public static double TotalMs(this Stopwatch sw) => sw.Elapsed.TotalMilliseconds;
}
