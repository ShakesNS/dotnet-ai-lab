namespace AiLab.Rag;

/// <summary>
/// Restoranin bilgi tabani, parcalara bolunmus hali.
///
/// CHUNKING (parcalama):
/// Dokumani oldugu gibi degil, parcalar halinde saklariz. Arama parca
/// bazinda calisir; 50 sayfalik tek parca bulunursa tamamini prompt'a
/// koymak zorunda kalirsin ve RAG'in amaci bozulur.
/// Iyi parca: tek konudan bahseder, kendi basina anlamlidir.
///
/// TURKCE KARAKTERLER:
/// Metinler duzgun Turkce yazilmistir (cols yerine colyak degil, "colyak"
/// degil "çölyak"). ASCII'lestirilmis Turkce embedding kalitesini dusurur -
/// "kopegimi" Turkce'de bir kelime degildir, model onu tanimaz.
/// </summary>
internal static class BilgiTabani
{
    public static readonly string[] Parcalar =
    [
        "Çalışma saatleri: Hafta içi 11:00 - 23:00, hafta sonu 10:00 - 01:00 arası hizmet veriyoruz. " +
        "Mutfak kapanıştan 45 dakika önce sipariş almayı bırakır.",

        "Glutensiz seçenekler: Mercimek çorbası, ızgara köfte, çoban salata ve sütlaç glutensizdir. " +
        "Çölyak hastaları için ayrı hazırlık alanı kullanıyoruz, çapraz bulaşma riski yoktur. " +
        "Sipariş sırasında lütfen personeli bilgilendirin.",

        "Alerjen bilgisi: Künefe ve sütlaç süt içerir. Adana kebap ve İskender gluten içerir. " +
        "Tüm tatlılarımızda fındık kullanılmaktadır; fındık alerjisi olan misafirlerimiz " +
        "meyve tabağı tercih edebilir.",

        "Rezervasyon: 8 kişiye kadar telefonla, üzeri için online form üzerinden alınır. " +
        "Rezervasyon 15 dakika tutulur, gecikme durumunda masa serbest bırakılır. " +
        "Cumartesi akşamları rezervasyon zorunludur.",

        "İade ve şikayet: Sipariş yanlış geldiyse veya üründen memnun kalmadıysanız " +
        "15 dakika içinde bildirdiğinizde ücret alınmaz, ürün yenilenir. " +
        "Hesap ödendikten sonraki şikayetler için müşteri hizmetlerine yönlendirme yapılır.",

        "Otopark: Restoran önünde 12 araçlık ücretsiz otopark bulunmaktadır. " +
        "Dolu olduğu durumlarda yan sokaktaki anlaşmalı otoparkta ilk 2 saat ücretsizdir, " +
        "fişinizi kasaya göstermeniz yeterlidir.",

        "Evcil hayvan: Bahçe bölümümüzde evcil hayvan kabul edilir, iç mekanda kabul edilmez. " +
        "Bahçede köpekler için su kabı ve mama servisi ücretsiz sunulur. " +
        "Kedi ve köpeğinizi tasmalı olarak getirmeniz gerekir.",

        "Ödeme: Nakit, kredi kartı ve yemek kartı (Sodexo, Multinet, Setcard) geçerlidir. " +
        "Hesap bölme yapılabilir. 10 kişi üstü gruplarda yüzde 10 servis ücreti eklenir.",
    ];
}
