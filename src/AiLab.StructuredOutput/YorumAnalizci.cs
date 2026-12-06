using Microsoft.Extensions.AI;

namespace AiLab.StructuredOutput;

/// <summary>
/// Bir yorumu analiz eder. Gecersiz cevap gelirse modele hatasini soyleyip
/// tekrar dener (self-correction).
/// </summary>
internal sealed class YorumAnalizci(IChatClient chat, ChatOptions options)
{
    private const string SystemPrompt = """
        Sen bir restoran yorum analiz sistemisin.
        Yorumu tarafsiz degerlendir, musterinin sikayetini ciddiye al.
        Sadece yorumda yazani kullan, tahmin ekleme.
        """;

    public async Task<AnalizSonucu> AnalizEt(string yorum, int maxDeneme = 3)
    {
        // Konusma gecmisi. Her deneme bunun uzerine ekleniyor.
        List<ChatMessage> mesajlar =
        [
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, $"Bu restoran yorumunu analiz et:\n\n{yorum}")
        ];

        string? sonHata = null;
        string? sonHamCevap = null;   // teshis icin: modelin ham JSON'u

        for (var deneme = 1; deneme <= maxDeneme; deneme++)
        {
            var cevap = await chat.GetResponseAsync<YorumAnalizi>(mesajlar, options);
            sonHamCevap = cevap.Text;

            // Durum A: Cevap semaya bile uymadi (nadir ama olur).
            if (!cevap.TryGetResult(out var analiz))
            {
                sonHata = "Cevap semaya uymadi";
                mesajlar.Add(new ChatMessage(ChatRole.User,
                    "Cevabin istenen JSON formatina uymuyordu. Sadece istenen alanlari iceren JSON ver."));
                continue;
            }

            // Durum B: Sema gecti, degerleri kontrol et.
            var sorun = Dogrulama.Kontrol(analiz);
            if (sorun is null)
                return AnalizSonucu.Basarili(analiz, deneme, sonHamCevap);   // <-- istedigimiz sonuc

            // Durum C: Deger gecersiz. ISTE KRITIK KISIM:
            // Modelin kendi yanlis cevabini ve bizim uyarimizi gecmise ekliyoruz.
            // Bir sonraki denemede model kendi hatasini baglamda gorecek.
            sonHata = sorun;
            mesajlar.AddRange(cevap.Messages);                  // modelin yanlis cevabi
            mesajlar.Add(new ChatMessage(ChatRole.User,         // bizim uyarimiz
                $"Cevabinda su hata var: {sorun}. Hatayi duzelt ve cevabi tekrar ver."));
        }

        // Butun denemeler tukendi. Basarisizligi GIZLEMIYORUZ, raporluyoruz.
        return AnalizSonucu.Basarisiz(maxDeneme, sonHata ?? "bilinmiyor", sonHamCevap);
    }
}

/// <summary>Analizin sonucu: ya gecerli bir nesne, ya da sebebiyle birlikte basarisizlik.</summary>
internal sealed record AnalizSonucu(YorumAnalizi? Analiz, int DenemeSayisi, string? Hata, string? HamCevap = null)
{
    public bool BasariliMi => Analiz is not null;

    public static AnalizSonucu Basarili(YorumAnalizi a, int deneme, string? ham) => new(a, deneme, null, ham);
    public static AnalizSonucu Basarisiz(int deneme, string hata, string? ham) => new(null, deneme, hata, ham);
}
