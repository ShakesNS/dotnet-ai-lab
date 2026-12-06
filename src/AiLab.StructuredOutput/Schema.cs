using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiLab.StructuredOutput;

// ---------------------------------------------------------------------------
// CIKTI SEMASI
//
// DIKKAT: Aciklamalar [Description] attribute'u ile yazilir.
// XML yorumu (///) JSON schema'ya DAHIL EDILMEZ - model onu hic gormez.
// Modelin bilmesini istedigin her kural buraya yazilmali.
// ---------------------------------------------------------------------------

internal sealed class YorumAnalizi
{
    [Description("Yorumun genel duygu tonu. Sikayet iceriyorsa Olumsuz.")]
    [JsonPropertyName("duygu")]
    public required Duygu Duygu { get; set; }

    [Description("Yorumun ASIL konusu. Yorumda en cok sikayet veya ovgu alan konuyu sec. " +
                 "Temizlik/hijyen sorunu varsa Temizlik. Bekleme suresi veya garson ilgisi " +
                 "varsa Servis. Fiyat veya porsiyon varsa Fiyat. Yemegin tadi ise Yemek.")]
    [JsonPropertyName("kategori")]
    public required Kategori Kategori { get; set; }

    // ONCE: public int Puan  -> model 0 dondurebiliyordu, cunku integer'in
    //                           minimum/maximum kurali ZORLANMIYOR.
    // SIMDI: enum            -> model sadece listedeki degerleri uretebilir.
    // DIKKAT: Enum metin olarak gittigi icin aciklama da secenek ISIMLERINDEN
    // bahsetmeli. Once "1 = cok kotu, 5 = cok iyi" yaziyordu; model sayi
    // gormedigi icin dordune de "Iyi" dedi.
    [Description("Musterinin genel memnuniyeti. " +
                 "Berbat = musteri ofkeli, bir daha gelmeyecegini soyluyor. " +
                 "Kotu = belirgin sikayet var. " +
                 "Ortalama = ne memnun ne sikayetci. " +
                 "Guzel = memnun. " +
                 "Mukemmel = cok memnun, aciktan oveyor.")]
    [JsonPropertyName("puan")]
    public required Puan Puan { get; set; }

    [Description("Isletme sahibinin ACILEN mudahale etmesi gerekiyorsa true. " +
                 "Hijyen sorunu, musteriyi kaybetme riski veya yonetim ilgisizligi varsa true.")]
    [JsonPropertyName("acilMudahale")]
    public required bool AcilMudahale { get; set; }

    [Description("Yorumun ozeti. EN FAZLA 10 KELIME. Tek cumle, acikla degil ozetle.")]
    [JsonPropertyName("ozet")]
    public required string Ozet { get; set; }
}

// Enum semaya METIN olarak gidiyor. O yuzden isimler modele anlam tasimali:
// "Uc" bir sey anlatmaz, "Orta" anlatir.
// Sayisal degerler bizim icin: (int)Puan.Iyi == 4, ortalama alabiliyoruz.
internal enum Puan { Berbat = 1, Kotu = 2, Ortalama = 3, Guzel = 4, Mukemmel = 5 }

[JsonConverter(typeof(JsonStringEnumConverter<Duygu>))]
internal enum Duygu { Olumlu, Notr, Olumsuz }

[JsonConverter(typeof(JsonStringEnumConverter<Kategori>))]
internal enum Kategori { Yemek, Servis, Fiyat, Temizlik, Diger }
