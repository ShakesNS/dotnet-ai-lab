namespace AiLab.StructuredOutput;

// ---------------------------------------------------------------------------
// IKINCI SAVUNMA HATTI
//
// Sema modelin cevabini BICIME sokar ama DEGERI garanti etmez.
// Modelden geleni, disaridan gelen kullanici girdisi gibi dogrula.
//
// Bu, senin API'lerinde yaptigin model validation'in aynisi - sadece
// girdinin kaynagi kullanici degil, LLM.
// ---------------------------------------------------------------------------

internal static class Dogrulama
{
    /// <summary>
    /// Sorun varsa aciklamasini, yoksa null dondurur.
    /// </summary>
    public static string? Kontrol(YorumAnalizi a)
    {
        // Puan kontrolu kaldirildi: artik modelden gelmiyor, kodda
        // hesaplaniyor (bkz. YorumAnalizi.Puan). Hesapladigimiz deger
        // her zaman gecerli oldugu icin dogrulanacak bir sey yok.
        //
        // DERS: Modele sorulan alan sayisi azaldikca dogrulama kodu da azalir.

        if (string.IsNullOrWhiteSpace(a.Ozet))
            return "Ozet bos geldi";

        // "En fazla 10 kelime" dedik; 15'e kadar tolerans tanıyoruz.
        var kelimeSayisi = a.Ozet.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        if (kelimeSayisi > 15)
            return $"Ozet cok uzun: {kelimeSayisi} kelime (en fazla 15 bekleniyor)";

        return null;
    }
}
