# dotnet-ai-lab

.NET ile LLM (büyük dil modeli) uygulama geliştirmeyi adım adım öğrenmek için hazırlanmış örnek proje.

Her adım, bağımsız çalışan bir konsol uygulaması olarak `src/` altında duruyor. Örnek senaryo olarak **restoran yorumu analizi** kullanılıyor: serbest metin hâlindeki müşteri yorumlarını, kodla işlenebilir yapılandırılmış veriye çevirmek.

```
"45 dakika bekledik, garson bir kere bile uğramadı"
                    ↓
{ duygu: Olumsuz, kategori: Servis, puan: Kotu, acilMudahale: true }
```

Sol taraf kodla işlenemez, sağ taraf işlenebilir. Projenin konusu bu dönüşümü güvenilir biçimde yapmak.

## Ortam

- .NET 10
- [Ollama](https://ollama.com) + `qwen3.5:9b` — lokal çalışır, ücretsiz, API anahtarı gerekmez
- `Microsoft.Extensions.AI` + `OllamaSharp`

Sağlayıcı seçimi tek yerde: [`ChatClientFactory.cs`](src/AiLab.Shared/ChatClientFactory.cs). Projenin geri kalanı yalnızca `IChatClient` arayüzünü görür, hangi sağlayıcının kullanıldığını bilmez.

## Kurulum

```powershell
winget install Ollama.Ollama
ollama pull qwen3.5:9b
dotnet run --project src\AiLab.ChatBasics
```

Bulut sağlayıcıya geçmek için kodda değişiklik gerekmez:

```powershell
dotnet user-secrets set "Provider" "openai" --project src\AiLab.ChatBasics
dotnet user-secrets set "OpenAI:ApiKey" "<key>" --project src\AiLab.ChatBasics
```

## Adımlar

| # | Proje | Konu | Durum |
|---|---|---|---|
| 1 | `AiLab.ChatBasics` | Temel çağrı, streaming, token ve süre ölçümü, `ChatOptions` | ✅ |
| 2 | `AiLab.StructuredOutput` | JSON schema ile tip güvenli çıktı, doğrulama, retry | ✅ |
| 3 | `AiLab.ToolCalling` | Modele C# metodu çağırtma | ⬜ |
| 4 | `AiLab.Resilience` | Timeout, retry, rate limit, logging middleware | ⬜ |
| 5 | `AiLab.Rag` | Embedding + vektör arama ile kendi verini kullandırma | ⬜ |
| 6 | `AiLab.Evals` | Cevap kalitesini ölçme | ⬜ |

## Temel kavramlar

1. **LLM, bir sonraki token'ı tahmin eden bir fonksiyondur.** Streaming bu yüzden vardır.
2. **Her şey token ile ölçülür.** Türkçe metin, İngilizceye göre yaklaşık 1,5-2 kat fazla token tüketir.
3. **Model dondurulmuştur, öğrenmez.** Kendi verinizi kullandırmak için modeli eğitmezsiniz; veriyi istek anında gönderirsiniz (RAG).
4. **API stateless'tır.** Konuşma geçmişini uygulama tutar ve her istekte tamamını gönderir. Uzun konuşma = artan maliyet.
5. **Aynı girdi aynı çıktıyı vermez.** Bu yüzden `Assert.Equal` ile test edilmez, eval ile ölçülür.
6. **Halüsinasyon bir hata değil, normal çalışma biçimidir.** Mühendislik işi, modelin yanlış yapabileceği alanı daraltmaktır.

## Adım 2'de ölçülenler

Bu adımda yapılan deneyler ve sonuçları:

### Düşünme modunun maliyeti

`qwen3.5` bir *thinking* modeli. Düşünme token'ları üretilir ama kullanıcıya gösterilmez; yine de süre ve para harcar.

| | Think açık | Think kapalı |
|---|---|---|
| İlk token | 32.904 ms | **142 ms** |
| Toplam süre | 38.110 ms | 4.922 ms |
| Output token | 2.158 | 243 |

Ollama'nın `think` parametresi yalnızca kendi API'sinde çalışır; OpenAI uyumlu `/v1` endpoint'i bu alanı sessizce yok sayar.

### Şemanın hangi kısmı zorlanıyor?

JSON schema'nın her kuralı aynı ölçüde uygulanmaz:

| Şemadaki kural | Zorlanıyor mu? |
|---|---|
| Alan adları | ✅ |
| Tipler (`integer`, `boolean`) | ✅ |
| `enum` seçenekleri | ✅ |
| `required` listesi | ✅ |
| `minimum` / `maximum` | ❌ |

Sebep: tip ve seçenek kontrolü üretim sırasında yapılabilir, sayı aralığı kontrolü ise sayı tamamlandıktan sonra gerekir.

**Pratik sonuç:** Kısıtlı bir değer kümesi istiyorsanız `int` + `[Range]` yerine `enum` kullanın.

### `required` olmadan alanlar sessizce kayboluyor

`required` belirtilmeyen alanları model yazmayabilir. Yazmadığında C# varsayılan değeri atar:

| Alan tipi | Gelmezse | Sonuç |
|---|---|---|
| `enum` | `0` | Tanımsız değer, doğrulama yakalar |
| `bool` | `false` | **Sessizce "hayır" olur** |

İkincisi tehlikeli: modelin hiç cevaplamadığı bir soruyu "hayır demiş" sanırsınız. Alanları `required` yapmak bu sınıf hatayı tamamen kaldırdı.

| | `required` yok | `required` var |
|---|---|---|
| Başarılı analiz | 2/4 | **4/4** |
| Toplam model çağrısı | 9 | **5** |

### Açıklamalar `[Description]` ile yazılır

XML yorumu (`///`) JSON schema'ya dahil **edilmez**, model onu hiç görmez. Modelin bilmesi gereken her kural `[Description]` attribute'una yazılmalıdır.

Ayrıca enum'lar şemaya **metin** olarak gider. Bu yüzden açıklama, sayılardan değil seçenek isimlerinden bahsetmelidir.

### Halüsinasyon örneği

Model, EF Core'da N+1 problemiyle ilgili bir soruya cevap verirken `Microsoft.EntityFrameworkCore.Profiler` paketini önerdi. NuGet'e sorulduğunda: **HTTP 404, böyle bir paket yok.** Gerçek paket adlarındaki örüntüyü (`.SqlServer`, `.Design`, `.Tools`) kullanıp yeni bir isim uydurmuştu.

Modelin verdiği her somut bilgi (paket adı, komut parametresi, API metodu) doğrulanmalıdır.

## Lisans

MIT
