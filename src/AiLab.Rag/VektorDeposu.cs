using System.Numerics.Tensors;
using Microsoft.Extensions.AI;

namespace AiLab.Rag;

/// <summary>
/// Bellekte calisan basit vektor deposu.
///
/// Uretimde burasi PostgreSQL + pgvector olur. Yaptigi is ayni:
///   Ekle()  -> INSERT INTO parcalar (metin, vektor) VALUES (...)
///   Ara()   -> SELECT metin FROM parcalar ORDER BY vektor <-> @soru LIMIT 3
///
/// Bellekte tutmamizin tek sebebi mekanizmayi net gormek.
/// </summary>
internal sealed class VektorDeposu(IEmbeddingGenerator<string, Embedding<float>> embedder)
{
    private readonly List<(string Metin, ReadOnlyMemory<float> Vektor)> _kayitlar = [];

    public int KayitSayisi => _kayitlar.Count;

    /// <summary>Metinleri vektore cevirip depoya ekler. Bu is BIR KEZ yapilir.</summary>
    public async Task EkleAsync(IEnumerable<string> metinler)
    {
        var liste = metinler.ToList();

        // Toplu cagri: her metin icin ayri istek atmak yerine hepsini bir kerede
        // gondermek cok daha hizli.
        var vektorler = await embedder.GenerateAsync(liste);

        for (var i = 0; i < liste.Count; i++)
            _kayitlar.Add((liste[i], vektorler[i].Vector));
    }

    /// <summary>
    /// Soruya en yakin N parcayi dondurur.
    ///
    /// ASIMETRIK EMBEDDING:
    /// Dokuman ve soru AYNI sekilde vektore cevrilmez. Qwen3-Embedding gibi
    /// modeller soru tarafinda bir gorev talimati bekler. Bu onek olmadan
    /// benzerlik skorlari birbirine yapisir ve dogru parca one cikmaz.
    /// Her embedding modelinin kendi kurali vardir, dokumanini oku.
    /// </summary>
    public async Task<(string Metin, float Benzerlik)[]> AraAsync(string soru, int adet = 3)
    {
        // bge-m3 gibi modeller onek istemez; Qwen3-Embedding ister.
        // Her embedding modelinin kurali farklidir, dokumanini oku.
        var soruMetni = soru;

        var soruVektoru = await embedder.GenerateVectorAsync(soruMetni);

        return _kayitlar
            .Select(k => (
                k.Metin,
                Benzerlik: TensorPrimitives.CosineSimilarity(soruVektoru.Span, k.Vektor.Span)))
            .OrderByDescending(x => x.Benzerlik)
            .Take(adet)
            .ToArray();
    }
}
