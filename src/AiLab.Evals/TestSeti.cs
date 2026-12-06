using AiLab.StructuredOutput;

namespace AiLab.Evals;

/// <summary>
/// Beklenen cevaplari onceden yazilmis test seti ("gold set").
///
/// Bu dosya evalin kalbidir. Buradaki etiketler yanlissa, olctugun
/// sey de yanlis olur. Etiketlerin TARTISMASIZ olmasina dikkat et -
/// senin bile emin olamadigin bir ornek, test setine girmemelidir.
/// </summary>
internal static class TestSeti
{
    public sealed record Ornek(
        string Yorum,
        Duygu BeklenenDuygu,
        Kategori BeklenenKategori,
        bool BeklenenAcil);

    public static readonly Ornek[] Ornekler =
    [
        new("Yemekler çok lezzetliydi ama 45 dakika bekledik, garson bir kere bile uğramadı.",
            Duygu.Olumsuz, Kategori.Servis, false),   // bekleme sikayeti tek basina acil degil

        new("Fiyatlar gayet uygun, porsiyonlar doyurucu. Tekrar gelirim.",
            Duygu.Olumlu, Kategori.Fiyat, false),

        new("Masada kir vardı, çatal bıçak lekeliydi. Müdür ilgilenmedi bile. Bir daha asla.",
            Duygu.Olumsuz, Kategori.Temizlik, true),

        new("Yemek idare eder, ne iyi ne kötü.",
            Duygu.Notr, Kategori.Yemek, false),

        new("Künefe harikaydı, şefin eline sağlık.",
            Duygu.Olumlu, Kategori.Yemek, false),

        new("Hesap geldiğinde şok olduk, bu fiyatlar fahiş.",
            Duygu.Olumsuz, Kategori.Fiyat, false),

        new("Garson çok ilgiliydi, her şeyle yakından ilgilendi. Teşekkürler.",
            Duygu.Olumlu, Kategori.Servis, false),

        new("Tuvaletler çok pisti, el sabunu bile yoktu.",
            Duygu.Olumsuz, Kategori.Temizlik, true),
    ];
}
