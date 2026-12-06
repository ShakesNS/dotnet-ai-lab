using System.ComponentModel;

namespace AiLab.ToolCalling;

/// <summary>
/// Modelin cagirabilecegi metotlar ("tools").
///
/// GUVENLIK NOTU:
/// _restoranId sinifin icinde, metot parametresi DEGIL. Model sadece
/// parametreleri gorur, bu alani goremez ve degistiremez.
/// Cok kiracili bir sistemde kiracı filtresi HER ZAMAN boyle verilmelidir;
/// modele parametre olarak gecirilirse model baskasinin verisini isteyebilir.
/// </summary>
internal sealed class RestoranAraclari(int restoranId)
{
    private readonly int _restoranId = restoranId;

    // Ornek veri. Gercekte burada EF Core sorgusu olurdu.
    private static readonly (string Ad, string Kategori, decimal Fiyat, int Stok)[] Menu =
    [
        ("Kunefe",        "tatli",     180, 12),
        ("Sutlac",        "tatli",     120,  0),
        ("Adana Kebap",   "ana yemek", 420, 25),
        ("Iskender",      "ana yemek", 480,  8),
        ("Mercimek Corba","corba",      90, 40),
        ("Ayran",         "icecek",     45, 99),
        ("Turk Kahvesi",  "icecek",     70,  3),
    ];

    [Description("Menudeki urunleri kategoriye gore listeler. Kategoriler: tatli, ana yemek, corba, icecek")]
    public string MenuAra(
        [Description("Aranacak urun kategorisi")] string kategori)
    {
        // Araclar ne zaman cagrildigini gorebilmek icin ekrana yaziyoruz.
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"   [ARAC CAGRILDI] MenuAra(kategori: \"{kategori}\")  restoran={_restoranId}");
        Console.ResetColor();

        var bulunan = Menu
            .Where(u => u.Kategori.Equals(kategori, StringComparison.OrdinalIgnoreCase))
            .Select(u => $"{u.Ad} ({u.Fiyat} TL)")
            .ToArray();

        return bulunan.Length > 0
            ? string.Join(", ", bulunan)
            : $"'{kategori}' kategorisinde urun bulunamadi.";
    }

    [Description("Bir urunun stok adedini dondurur.")]
    public string StokKontrol(
        [Description("Urun adi, menudeki yazimiyla")] string urunAdi)
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"   [ARAC CAGRILDI] StokKontrol(urunAdi: \"{urunAdi}\")  restoran={_restoranId}");
        Console.ResetColor();

        var urun = Menu.FirstOrDefault(u =>
            u.Ad.Contains(urunAdi, StringComparison.OrdinalIgnoreCase));

        if (urun.Ad is null)
            return $"'{urunAdi}' adli urun menude yok.";

        return urun.Stok == 0
            ? $"{urun.Ad}: STOKTA YOK"
            : $"{urun.Ad}: {urun.Stok} adet";
    }

    [Description("Menudeki en pahali urunun fiyatini ve adini dondurur.")]
    public string EnPahaliUrun()
    {
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"   [ARAC CAGRILDI] EnPahaliUrun()  restoran={_restoranId}");
        Console.ResetColor();

        var urun = Menu.MaxBy(u => u.Fiyat);
        return $"{urun.Ad} - {urun.Fiyat} TL";
    }
}
