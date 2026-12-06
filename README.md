# DotnetAiLab

.NET ile LLM / AI uygulama geliştirmeyi adım adım öğrenmek için kurulmuş çalışma projesi.
Her adım kendi konsol uygulaması olarak `src/` altında duruyor.

## Amaç

Sağlayıcıya bağımlı olmayan, `IChatClient` soyutlaması üzerinden çalışan,
production'da işe yarayacak pratikleri (maliyet ölçümü, structured output,
tool calling, RAG, eval) sırayla öğrenmek.

## Ortam

- .NET SDK 10
- Sağlayıcı: **Ollama** (lokal, ücretsiz, limitsiz)
  - Model: `qwen3.5:9b`
  - Endpoint: `http://localhost:11434`
- Paketler: `Microsoft.Extensions.AI` 11.0.1, `OllamaSharp` 5.5.2

> **Not:** Proje ilk olarak GitHub Models ile kurulmuştu. O servis
> **30 Temmuz 2026'da kapatıldı**, bu yüzden Ollama'ya geçildi. Geçiş sırasında
> iş mantığında tek satır değişmedi — sadece `CreateChatClient` fabrikası.
> `IChatClient` soyutlamasının varlık sebebi tam olarak budur.

## Kurulum

```powershell
winget install Ollama.Ollama
ollama pull qwen3.5:9b
dotnet run --project src\AiLab.ChatBasics
```

Bulut sağlayıcıya geçmek istersen, kodda değişiklik yok, sadece ayar:

```powershell
dotnet user-secrets set "Provider" "openai" --project src\AiLab.ChatBasics
dotnet user-secrets set "OpenAI:ApiKey" "<key>" --project src\AiLab.ChatBasics
```

## Adımlar

| # | Proje | Konu | Durum |
|---|---|---|---|
| 1 | `AiLab.ChatBasics` | Temel çağrı, streaming, token/maliyet ölçümü, ChatOptions | ✅ |
| 2 | `AiLab.StructuredOutput` | JSON schema ile tip güvenli çıktı | ⬜ |
| 3 | `AiLab.ToolCalling` | Modele C# metodu çağırtma | ⬜ |
| 4 | `AiLab.Resilience` | Timeout, retry, rate limit, logging middleware | ⬜ |
| 5 | `AiLab.Rag` | pgvector ile embedding + hybrid search | ⬜ |
| 6 | `AiLab.Evals` | Cevap kalitesini ölçme | ⬜ |

## Notlar — LLM temelleri

1. **LLM bir sonraki token'ı tahmin eden fonksiyondur.** Streaming bu yüzden var.
2. **Her şey token ile ölçülür.** Türkçe, İngilizceye göre ~1.5-2 kat daha fazla
   token tüketir — system prompt'u İngilizce yazmak gerçek bir maliyet optimizasyonudur.
3. **Model dondurulmuştur, öğrenmez.** Ağırlıklar inference sırasında değişmez.
   Kendi verini kullandırmak için modeli eğitmezsin, veriyi prompt'a koyarsın (RAG).
4. **API stateless'tır.** Konuşma geçmişini uygulama tutar; her istekte tamamı
   tekrar gönderilir. Uzun sohbet = artan maliyet + context window sınırı.
5. **Aynı girdi aynı çıktıyı vermez.** `Assert.Equal` ile test edilmez, eval ile ölçülür.
6. **Halüsinasyon bug değil, normal çalışmadır.**

### Ölçülen: düşünme modunun maliyeti

`qwen3.5` bir thinking modeli. Düşünme token'ları üretilir ama kullanıcıya
gösterilmez — yine de süre ve para harcar.

| | Think açık | Think kapalı |
|---|---|---|
| İlk token | 32.904 ms | **142 ms** |
| Toplam süre | 38.110 ms | 4.922 ms |
| Output token | 2.158 | 243 |

Ollama'nın `think` parametresi yalnızca **kendi API'sinde** çalışır;
OpenAI uyumlu `/v1` endpoint'i bu alanı sessizce yok sayar. Bu yüzden
Ollama tarafında `OllamaSharp` kullanıyoruz.

### Canlı halüsinasyon örneği

Model, N+1 sorusuna cevap verirken `Microsoft.EntityFrameworkCore.Profiler`
paketini önerdi. NuGet'e sorulduğunda: **HTTP 404, böyle bir paket yok.**
Gerçek paket adlarındaki (`.SqlServer`, `.Design`, `.Tools`) örüntüyü
kullanıp yeni bir isim uydurdu.

**Kural:** LLM'in verdiği her somut bilgiyi (paket adı, komut parametresi,
API metodu) doğrula.

## Sertifika hedefi

- **AI-200** — Azure AI Cloud Developer Associate (backend odaklı, 83 USD / TR)
- **AI-103** — Azure AI Apps and Agents Developer Associate (Foundry + agent, 83 USD / TR)

İkisi de Python bekliyor; C# ile sınava girilmiyor.
