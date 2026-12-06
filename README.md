# DotnetAiLab

.NET ile LLM / AI uygulama geliştirmeyi adım adım öğrenmek için kurulmuş çalışma projesi.
Her adım kendi konsol uygulaması olarak `src/` altında duruyor.

## Amaç

Sağlayıcıya bağımlı olmayan, `IChatClient` soyutlaması üzerinden çalışan,
production'da işe yarayacak pratikleri (maliyet ölçümü, structured output,
tool calling, RAG, eval) sırayla öğrenmek.

## Ortam

- .NET SDK 10.0.115
- Sağlayıcı: [GitHub Models](https://github.com/marketplace/models) (ücretsiz katman)
  - Endpoint: `https://models.github.ai/inference` (OpenAI uyumlu)
  - Limitler: ~15 istek/dk, ~150 istek/gün, 8.000 input / 4.000 output token
- Paketler: `Microsoft.Extensions.AI` 11.0.1, `Microsoft.Extensions.AI.OpenAI` 11.0.1

## Kurulum

GitHub'dan `Models: Read-only` izinli bir fine-grained PAT oluştur, sonra:

```powershell
dotnet user-secrets init --project src\AiLab.ChatBasics
dotnet user-secrets set "GitHubModels:Token" (Read-Host "GitHub token") --project src\AiLab.ChatBasics
```

Token `%APPDATA%\Microsoft\UserSecrets\` altına yazılır, repoya girmez.

Çalıştırmak için:

```powershell
dotnet run --project src\AiLab.ChatBasics
```

## Adımlar

| # | Proje | Konu | Durum |
|---|---|---|---|
| 1 | `AiLab.ChatBasics` | Temel çağrı, streaming, token/maliyet ölçümü | ✅ |
| 2 | `AiLab.StructuredOutput` | JSON schema ile tip güvenli çıktı | ⬜ |
| 3 | `AiLab.ToolCalling` | Modele C# metodu çağırtma | ⬜ |
| 4 | `AiLab.Resilience` | Timeout, retry, rate limit, logging middleware | ⬜ |
| 5 | `AiLab.Rag` | pgvector ile embedding + hybrid search | ⬜ |
| 6 | `AiLab.Evals` | Cevap kalitesini ölçme | ⬜ |

## Notlar — LLM temelleri

Öğrenirken sürekli dönülecek maddeler:

1. **LLM bir sonraki token'ı tahmin eden fonksiyondur.** Streaming bu yüzden var.
2. **Her şey token ile ölçülür.** Türkçe, İngilizceye göre ~1.5-2 kat daha fazla
   token tüketir — system prompt'u İngilizce yazmak gerçek bir maliyet optimizasyonudur.
3. **Model dondurulmuştur, öğrenmez.** Ağırlıklar inference sırasında değişmez.
4. **API stateless'tır.** Konuşma geçmişini uygulama tutar; her istekte tamamı
   tekrar gönderilir. Bu yüzden uzun sohbet = artan maliyet + context window sınırı.
5. **Aynı girdi aynı çıktıyı vermez.** Bu yüzden `Assert.Equal` ile test edilmez,
   eval ile ölçülür.
6. **Halüsinasyon bug değil, normal çalışmadır.** Mühendislik işi, modelin yanlış
   cevap verebileceği alanı daraltmaktır:
   - Kesin bilgi → RAG ile prompt'a koy
   - Kesin işlem → tool calling ile kodda yap
   - Kesin format → structured output ile şemayı zorla
   - Doğrulama → kodda yap, modele güvenme

## Sertifika hedefi

- **AI-200** — Azure AI Cloud Developer Associate (backend odaklı, 83 USD / TR)
- **AI-103** — Azure AI Apps and Agents Developer Associate (Foundry + agent, 83 USD / TR)

İkisi de Python bekliyor; C# ile sınava girilmiyor.
