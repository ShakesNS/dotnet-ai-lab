using System.Diagnostics;
using Microsoft.Extensions.AI;

namespace AiLab.Resilience;

/// <summary>
/// Kendi yazdigimiz ara katman.
///
/// DelegatingChatClient'tan tureyince, istegi alip bir sonraki katmana
/// gecirmeden once/sonra istedigini yapabilirsin.
/// HttpClient'taki DelegatingHandler ile BIREBIR ayni fikir.
///
/// Bu katman modele kac kez GERCEKTEN gidildigini sayar.
/// Cache calisirsa bu sayac artmaz - kanitimiz bu olacak.
/// </summary>
internal sealed class OlcumChatClient(IChatClient inner) : DelegatingChatClient(inner)
{
    private int _cagriSayisi;

    public int CagriSayisi => _cagriSayisi;

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var sira = Interlocked.Increment(ref _cagriSayisi);
        var sw = Stopwatch.StartNew();

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"      -> MODELE GIDILIYOR (#{sira})");
        Console.ResetColor();

        // Istegi bir sonraki katmana (sonunda modele) gecir.
        var cevap = await base.GetResponseAsync(messages, options, cancellationToken);

        sw.Stop();

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"      <- MODELDEN DONDU (#{sira}, {sw.ElapsedMilliseconds} ms)");
        Console.ResetColor();

        return cevap;
    }
}
