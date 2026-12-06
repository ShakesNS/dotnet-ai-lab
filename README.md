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
| 3 | `AiLab.ToolCalling` | Modele C# metodu çağırtma | ✅ |
| 4 | `AiLab.Resilience` | Cache, timeout, özel ara katman (DelegatingChatClient) | ✅ |
| 5 | `AiLab.Rag` | Embedding + vektör arama ile kendi verini kullandırma | ✅ |
| 6 | `AiLab.Evals` | Cevap kalitesini ölçme, tutarlılık, A/B karşılaştırma | ✅ |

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

## Adım 3-5'te ölçülenler

### Tool calling: 0/3 → 3/3

Aynı üç soru önce araçsız, sonra araçlarla soruldu.

| | Araçsız | Araçlarla |
|---|---|---|
| Doğru cevap | 0/3 | 3/3 |
| Uydurma | 2 kez | 0 |

Araçsızken, stoğu sıfır olan ürüne "mevcut" dedi ve menüde olmayan bir ürünü fiyatıyla birlikte uydurdu. Araçlarla, hangi metodun çağrılacağına model kendi karar verdi.

**Çok kiracılı sistemlerde:** Kiracı kimliği metot parametresi değil, sınıf alanı olmalıdır. Model parametreleri görür, sınıf alanlarını görmez — böylece başkasının verisini isteyemez.

### Cache: 3180 ms → 0 ms

Aynı soru üç kez soruldu; modele yalnızca bir kez gidildi.

`IChatClient` bir pipeline'dır; `DelegatingChatClient` ile kendi katmanını yazabilirsin. `HttpClient`'ın `DelegatingHandler`'ı ile aynı fikir.

Cache anahtarı tüm istektir — tek kelime değişirse cache miss olur. Sabit ve tekrarlayan sorularda işe yarar, kullanıcıya özel cevaplarda kullanılmamalıdır.

### RAG: embedding modeli seçimi belirleyici

Türkçe bir bilgi tabanında aynı soru, iki farklı embedding modeliyle:

| Model | Doğru parçanın sırası | Skoru |
|---|---|---|
| `qwen3-embedding:0.6b` | 4. / 8 | 0,226 |
| `bge-m3` | **1. / 8** | **0,646** |

Doğru model ile doğru parça belirgin şekilde öne çıkıyor; yanlış model ile alakasız parçaların altında kalıyor.

Denenip **işe yaramayan** müdahaleler: soruya görev talimatı öneki eklemek, metinleri ASCII yerine düzgün Türkçe yazmak. İkisi de skorları bir miktar değiştirdi ama sıralamayı düzeltmedi.

**Sonuç:** RAG kalitesi önce embedding modeline bağlıdır. Prompt ayarıyla telafi edilmez. Modeli kendi dilinde ve kendi verinle test et.

### RAG'in zayıf halkası model değil, arama

Yanlış parça getirildiğinde model doğru cevap veremez. Bu durumda doğru davranış uydurmak değil, bilmediğini söylemektir — system prompt'a şu satır eklenerek sağlandı:

> Verilen bilgilerde cevap yoksa "Bu konuda bilgim yok" de, tahmin etme.

### Eval: ölçmeden değiştirme

8 örnekli bir test seti, her biri 3 kez çalıştırılıyor (24 çalıştırma).

```
Duygu          : 24/24  = %100
Kategori       : 22/24  =  %92
Acil mudahale  : 20/24  =  %83
Tutarlılık     : 3 çalıştırmada tüm örnekler aynı duygu sonucunu verdi
```

Alan bazında kırılım şart: "genel başarı %92" deseydik, `Duygu`'nun kusursuz, sorunun başka alanlarda olduğunu göremezdik.

**Ölçülen bir karşılaştırma.** `AcilMudahale` alanının şemadaki tanımı daraltıldı — daha net, hangi durumların acil *olmadığını* da sayan bir metin yazıldı. Sonuç:

| Tanım | İsabet |
|---|---|
| Geniş: "hijyen, müşteriyi kaybetme riski, yönetim ilgisizliği" | **%83** |
| Dar: "sadece şu üç durum... fiyat/bekleme acil değildir" | %75 |

İnsan gözüne daha iyi görünen metin, ölçümde daha kötü çıktı. Eski tanım korundu.

**Deney kuralı:** Tek seferde tek değişken. İlk denemede hem şema tanımı hem test seti etiketi aynı anda değiştirildi ve ölçüm yorumlanamaz hale geldi.

**Model tutarlı biçimde "yanlış" yapıyorsa önce kendi etiketinden şüphelen.** Fiyat şikayetine üç çalıştırmada da "acil" diyen model kararsız değildi; şemadaki tanıma uyuyordu. Hatalı olan tanımdı.
