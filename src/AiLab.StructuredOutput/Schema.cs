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

public sealed class YorumAnalizi
{
    [Description("Yorumun genel duygu tonu. Sikayet iceriyorsa Olumsuz.")]
    [JsonPropertyName("duygu")]
    public required Duygu Duygu { get; set; }

    [Description("Yorumun ASIL konusu. Yorumda en cok sikayet veya ovgu alan konuyu sec. " +
                 "Temizlik/hijyen sorunu varsa Temizlik. Bekleme suresi veya garson ilgisi " +
                 "varsa Servis. Fiyat veya porsiyon varsa Fiyat. Yemegin tadi ise Yemek.")]
    [JsonPropertyName("kategori")]
    public required Kategori Kategori { get; set; }

    // Onceki tanim "musteriyi kaybetme riski" diyordu. Eval gosterdi ki bu
    // cok genis: fiyat sikayetine de acil dedi. Tanimi daralttik.
    // DERS: Model tutarli bicimde "yanlis" yapiyorsa once ETIKETINI ve
    // TANIMINI supheli gor, modeli degil.
    [Description("Isletme sahibinin ACILEN mudahale etmesi gerekiyorsa true. " +
                 "Hijyen sorunu, musteriyi kaybetme riski veya yonetim ilgisizligi varsa true.")]
    [JsonPropertyName("acilMudahale")]
    public required bool AcilMudahale { get; set; }

    [Description("Yorumun ozeti. EN FAZLA 10 KELIME. Tek cumle, acikla degil ozetle.")]
    [JsonPropertyName("ozet")]
    public required string Ozet { get; set; }

    // ---------------------------------------------------------------------
    // MODELDEN ISTENMEYEN ALAN
    //
    // Puan'i modelden istiyorduk ve 4/4 yanlis geliyordu: "duygu": "Olumsuz"
    // derken ayni cevapta "puan": "Mukemmel" yaziyordu.
    //
    // Oysa Duygu ve AcilMudahale zaten dogru geliyor. Puan bunlardan
    // turetilebilir - yani modele sormaya hic gerek yok.
    //
    // [JsonIgnore] bu alani semadan tamamen cikarir: model bu soruyu gormez.
    // Sonuc: hata ihtimali sifir, cevap daha kisa, uretim daha hizli.
    // ---------------------------------------------------------------------
    [JsonIgnore]
    public Puan Puan => (Duygu, AcilMudahale) switch
    {
        (Duygu.Olumsuz, true) => Puan.Berbat,
        (Duygu.Olumsuz, false) => Puan.Kotu,
        (Duygu.Notr, _) => Puan.Ortalama,
        (Duygu.Olumlu, _) => Puan.Guzel,
        _ => Puan.Ortalama
    };
}

// Enum semaya METIN olarak gidiyor. O yuzden isimler modele anlam tasimali:
// "Uc" bir sey anlatmaz, "Orta" anlatir.
// Sayisal degerler bizim icin: (int)Puan.Iyi == 4, ortalama alabiliyoruz.
public enum Puan { Berbat = 1, Kotu = 2, Ortalama = 3, Guzel = 4, Mukemmel = 5 }

[JsonConverter(typeof(JsonStringEnumConverter<Duygu>))]
public enum Duygu { Olumlu, Notr, Olumsuz }

[JsonConverter(typeof(JsonStringEnumConverter<Kategori>))]
public enum Kategori { Yemek, Servis, Fiyat, Temizlik, Diger }
