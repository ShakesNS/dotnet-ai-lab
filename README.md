# dotnet-ai-lab

.NET ile LLM tabanlı uygulama geliştirmenin pratiklerini gösteren örnek proje.

Altı bağımsız konsol uygulaması, bir LLM'i üretim ortamında güvenilir biçimde kullanmak için gereken teknikleri uçtan uca gösterir: tip güvenli çıktı, tool calling, RAG, dayanıklılık katmanları ve ölçüm.

Örnek senaryo bir restoran işletmesi: müşteri yorumlarının otomatik analizi ve menü/stok sorularını yanıtlayan bir asistan.

Projenin konusu tek bir dönüşüm:

```
"45 dakika bekledik, garson bir kere bile uğramadı"
                    ↓
{ duygu: Olumsuz, kategori: Servis, puan: Kotu, acilMudahale: true }
```

Sol taraf kodla işlenemez, sağ taraf işlenebilir. Zor olan bu dönüşümü yapmak değil — **güvenilir biçimde** yapmak.

## Bu proje ne gösteriyor

Çalışan örneklerin yanında, her tekniğin **ölçülmüş sonucu** da belgelenmiş durumda. İşe yaramayan denemeler de dahil — asıl bilgi genelde orada.

Hedef kitle: .NET bilen, LLM'i bir uygulamaya entegre etmesi gereken geliştiriciler. LLM'in nasıl eğitildiğini değil, nasıl **kullanıldığını** konu alır.

## Temel yaklaşım

> LLM güvenilmez bir bileşendir. Mühendislik işi onu güvenilir kılmak değil, **yanlış yapabileceği alanı daraltmaktır.**

Projede denenen müdahalelerin sonucu bu yaklaşımı destekliyor:

| Müdahale | Tür | Sonuç |
|---|---|---|
| Alanı şemadan kaldırıp kodda türetmek | Tasarım | ✅ Hata sınıfı tamamen kalktı |
| `int` yerine `enum` kullanmak | Tasarım | ✅ Geçersiz değer imkânsız hale geldi |
| Alanları `required` yapmak | Tasarım | ✅ Başarı 2/4 → 4/4 |
| Modele araç (tool) tanıtmak | Tasarım | ✅ Doğruluk 0/3 → 3/3 |
| Embedding modelini değiştirmek | Tasarım | ✅ İsabet 4. sıradan 1. sıraya |
| Alan açıklamasını netleştirmek | Prompt | ❌ Değişmedi |
| Enum isimlerini anlamlandırmak | Prompt | ❌ Değişmedi |
| Soruya görev talimatı öneki eklemek | Prompt | ❌ Değişmedi |
| Tanımı daraltıp sınırları yazmak | Prompt | ❌ İsabet %83 → %75 |

Prompt ikna etmeye çalışır; tasarım hatayı imkânsız kılar.

---

## Kurulum

```powershell
winget install Ollama.Ollama
ollama pull qwen3.5:9b
ollama pull bge-m3

dotnet run --project src\AiLab.ChatBasics
```

Tamamen lokal çalışır; API anahtarı veya ücretli hesap gerekmez.

Bulut sağlayıcıya geçmek için kod değişikliği gerekmez:

```powershell
dotnet user-secrets set "Provider" "openai" --project src\AiLab.ChatBasics
dotnet user-secrets set "OpenAI:ApiKey" "<key>" --project src\AiLab.ChatBasics
```

## Ortam

- .NET 10
- [Ollama](https://ollama.com) — sohbet: `qwen3.5:9b`, embedding: `bge-m3`
- `Microsoft.Extensions.AI` + `OllamaSharp`

Sağlayıcıyı bilen tek yer [`ChatClientFactory.cs`](src/AiLab.Shared/ChatClientFactory.cs); geri kalan kod yalnızca `IChatClient` arayüzünü görür.

## Projeler

| Proje | Konu |
|---|---|
| [`AiLab.ChatBasics`](src/AiLab.ChatBasics) | Temel çağrı, streaming, token ve süre ölçümü, `ChatOptions` |
| [`AiLab.StructuredOutput`](src/AiLab.StructuredOutput) | JSON schema ile tip güvenli çıktı, doğrulama, self-correction |
| [`AiLab.ToolCalling`](src/AiLab.ToolCalling) | Modele C# metodu çağırtma, çok kiracılı güvenlik |
| [`AiLab.Resilience`](src/AiLab.Resilience) | Cache, timeout, `DelegatingChatClient` ile özel ara katman |
| [`AiLab.Rag`](src/AiLab.Rag) | Embedding, vektör arama, kendi dokümanlarını kullandırma |
| [`AiLab.Evals`](src/AiLab.Evals) | Cevap kalitesini ölçme, tutarlılık, A/B karşılaştırma |
| [`AiLab.Shared`](src/AiLab.Shared) | Sağlayıcı fabrikası, ortak ayarlar |

---

# Bulgular

Aşağıdaki ölçümlerin tamamı `qwen3.5:9b` ile lokal ortamda alınmıştır. Mutlak değerler modele ve donanıma göre değişir; önemli olan karşılaştırmalardır.

## Structured output: şemanın hangi kısmı zorlanır?

JSON schema'nın her kuralı aynı ölçüde uygulanmaz:

| Şemadaki kural | Zorlanıyor mu? |
|---|---|
| Alan adları | ✅ |
| Tipler (`integer`, `boolean`) | ✅ |
| `enum` seçenekleri | ✅ |
| `required` listesi | ✅ |
| `minimum` / `maximum` | ❌ |

Sebep: tip ve seçenek kontrolü üretim sırasında yapılabilir; sayı aralığı kontrolü sayı tamamlandıktan sonra gerekir ve o noktada geri dönüş yoktur.

**Sonuç:** Kısıtlı bir değer kümesi isteniyorsa `int` + `[Range]` yerine `enum` kullanılmalıdır. `[Range]` şemaya `minimum`/`maximum` olarak yansır ama uygulanmaz.

## `required` olmayan alanlar sessizce kaybolur

Model, `required` listesinde olmayan alanları yazmayabilir. Yazmadığında C# varsayılan değeri atar:

| Alan tipi | Gelmezse | Sonuç |
|---|---|---|
| `enum` | `0` | Tanımsız değer, doğrulama yakalar |
| `bool` | `false` | **Sessizce "hayır" olur** |

İkincisi tehlikelidir: modelin hiç cevaplamadığı bir soru "hayır demiş" gibi okunur.

| | `required` yok | `required` var |
|---|---|---|
| Başarılı analiz | 2/4 | **4/4** |
| Toplam model çağrısı | 9 | **5** |

## Açıklamalar `[Description]` ile yazılır

XML yorumu (`///`) JSON schema'ya dahil **edilmez**; model onu hiç görmez. Modelin bilmesi gereken her kural `[Description]` attribute'una yazılmalıdır.

Enum'lar şemaya **metin** olarak gider, bu nedenle açıklama sayılardan değil seçenek isimlerinden bahsetmelidir.

## Modele türetilebilen bir şey sorulmamalı

Bir memnuniyet puanı alanı modelden isteniyordu ve dört örnekte de yanlış geliyordu: aynı cevapta `"duygu": "Olumsuz"` derken `"puan": "Mukemmel"` yazıyordu.

İşe yaramayan denemeler: açıklamayı düzeltmek, enum isimlerini anlamlandırmak.

Çözüm alanı şemadan tamamen çıkarmak oldu. Puan artık doğru gelen iki alandan (`Duygu`, `AcilMudahale`) kodda hesaplanıyor.

Yan kazanımlar: şemada bir alan daha az, daha kısa cevaplar, doğrulama kodunun bir bölümünün gereksizleşmesi.

## Doğrulama ve self-correction

Şema biçimi garanti eder, **değeri** etmez. Modelden gelen veri, dışarıdan gelen kullanıcı girdisi gibi doğrulanmalıdır.

Geçersiz cevapta modelin kendi yanlış çıktısı ve bir düzeltme talebi konuşma geçmişine eklenip istek tekrarlanır. Bu, geçici hatada aynı isteği tekrarlayan klasik retry'dan farklıdır — girdi değiştirilir.

Başarısızlık gizlenmemelidir. Geçersiz kayıtları sessizce elemek bozuk veriden daha tehlikelidir: elenen kayıtlar rastgele değil, genellikle en zor örneklerdir ve istatistik sistematik olarak kayar.

## Tool calling: 0/3 → 3/3

Aynı üç soru önce araçsız, sonra araçlarla soruldu:

| | Araçsız | Araçlarla |
|---|---|---|
| Doğru cevap | 0/3 | **3/3** |
| Uydurma | 2 kez | 0 |

Araçsızken model, stoğu sıfır olan ürüne "mevcut" dedi ve menüde olmayan bir ürünü fiyatıyla birlikte uydurdu — üstelik "menüyü kontrol ediyorum" ifadesiyle.

Model kodu çalıştırmaz; "şu metodu şu argümanlarla çağır" der, çağıran uygulamadır. `UseFunctionInvocation()` bu döngüyü yönetir.

Hangi metodun çağrılacağına ve argümanların ne olacağına model karar verir; ayrı bir niyet sınıflandırma katmanı gerekmez.

### Çok kiracılı sistemlerde güvenlik

Kiracı kimliği metot parametresi değil, sınıf alanı olmalıdır:

```csharp
internal sealed class RestoranAraclari(int restoranId)
{
    private readonly int _restoranId = restoranId;    // model göremez

    public string StokKontrol(string urunAdi) { ... } // model yalnızca bunu görür
}
```

Model parametreleri görür, sınıf alanlarını görmez. Kiracı filtresi parametre olarak verilirse model başka bir kiracının verisini isteyebilir.

Genel kural: okuma yapan metotlar serbestçe tanıtılabilir; yazma yapanlar (silme, iptal, ödeme) tanıtılmamalı ya da onay adımına bağlanmalıdır.

## RAG: belirleyici olan embedding modelidir

Türkçe bir bilgi tabanında aynı soru, iki farklı embedding modeliyle:

| Model | Doğru parçanın sırası | Skoru |
|---|---|---|
| `qwen3-embedding:0.6b` | 4. / 8 | 0,226 |
| `bge-m3` | **1. / 8** | **0,646** |

İşe yaramayan denemeler: soruya görev talimatı öneki eklemek, metinleri ASCII yerine tam Türkçe karakterlerle yazmak. İkisi de skorları değiştirdi ama sıralamayı düzeltmedi.

RAG kalitesi önce embedding modeline bağlıdır ve prompt ayarıyla telafi edilmez. Model, hedef dilde ve gerçek veriyle test edilmelidir.

### Anlamsal arama

Embedding, metni sayı listesine çeviren ayrı bir modeldir; anlamca yakın metinler sayıca da yakın olur:

```
Referans: "glutensiz menü seçenekleri"

0,643  "çölyak hastası için uygun yemek"    ← ortak kelime yok, ilgili
0,588  "buğdaysız tarifler"                 ← ortak kelime yok, ilgili
0,428  "wifi şifresi nedir"                 ← alakasız
0,392  "otopark ücreti ne kadar"            ← alakasız
```

`LIKE '%gluten%'` ilk iki satırı bulamazdı.

Benzerlik skorlarının mutlak değeri anlamlı değildir; alakasız içerik de 0'a değil 0,4 civarına oturur. Sabit eşik yerine "en yakın N parça" tercih edilmelidir.

[`VektorDeposu`](src/AiLab.Rag/VektorDeposu.cs) bellekte çalışır; üretimdeki karşılığı PostgreSQL + pgvector'dür:

```sql
SELECT metin FROM parcalar ORDER BY vektor <-> @soruVektoru LIMIT 3;
```

### Zayıf halka arama tarafıdır

Yanlış parça getirildiğinde model doğru cevap veremez. Bu durumda beklenen davranış uydurmak değil, bilmediğini söylemektir. System prompt'a eklenen tek satır bunu sağladı:

> Verilen bilgilerde cevap yoksa "Bu konuda bilgim yok" de, tahmin etme.

Arama başarısız olduğu bir denemede model gerçekten uydurmadı. Aynı soruya RAG'siz verdiği cevap ise yanlıştı ve kendinden emindi.

## Dayanıklılık ve maliyet

`IChatClient` bir pipeline'dır; ASP.NET middleware veya `HttpClient`'ın `DelegatingHandler`'ı ile aynı fikir:

```
Soru → [Ölçüm] → [Cache] → Model
```

### Cache

Aynı soru üç kez soruldu:

| | Süre | Kaynak |
|---|---|---|
| 1. soru | 3180 ms | Model |
| 2. soru | 10 ms | Cache |
| 3. soru | 0 ms | Cache |

Modele gerçekte bir kez gidildi. Üretimde `MemoryDistributedCache` yerine Redis kullanılır.

Cache anahtarı tüm istektir; tek kelime değişirse cache miss olur. Sabit ve tekrarlayan sorularda etkilidir, kullanıcıya özel veya zamana bağlı cevaplarda kullanılmamalıdır.

### Düşünme modunun gizli maliyeti

`qwen3.5` bir *thinking* modelidir. Düşünme token'ları üretilir ama kullanıcıya gösterilmez; yine de süre ve ücret doğurur.

| | Think açık | Think kapalı |
|---|---|---|
| İlk token | 32.904 ms | **142 ms** |
| Toplam süre | 38.110 ms | 4.922 ms |
| Output token | 2.158 | 243 |

Ollama'nın `think` parametresi yalnızca kendi API'sinde çalışır; OpenAI uyumlu `/v1` endpoint'i bu alanı sessizce yok sayar.

### Timeout

`CancellationToken` ile sınır konur. LLM çağrıları saniyeler sürebilir ve takılabilir; kullanıcı ve bağlantı havuzu süresiz bekletilmemelidir.

LLM entegrasyonu için ayrı bir mühendislik yaklaşımı gerekmez; logging, retry, metrik ve circuit breaker bilinen .NET desenleriyle eklenir.

## Ölçüm olmadan değişiklik yapılmamalı

8 örnekli test seti, her biri 3 kez çalıştırılarak (24 çalıştırma):

```
Duygu          : 24/24  = %100
Kategori       : 22/24  =  %92
Acil mudahale  : 20/24  =  %83
Başarısız      :  0/24
Tutarlılık     : 3 çalıştırmada tüm örnekler aynı sonucu verdi
```

Alan bazında kırılım şarttır; tek bir genel yüzde, hangi alanın sorunlu olduğunu gizler.

Unit test'ten farkları: sonuç geçti/kaldı değil yüzdedir, çıktı değişken olduğu için tek çalıştırma yetmez, %100 beklenmez.

### Ölçülen bir karşılaştırma

Bir alanın şemadaki tanımı daraltıldı — daha net, hangi durumların kapsam dışı olduğunu da sayan bir metin yazıldı:

| Tanım | İsabet |
|---|---|
| Geniş | **%83** |
| Dar ve açık sınırlı | %75 |

İnsan gözüne daha iyi görünen metin ölçümde daha kötü sonuç verdi; eski tanım korundu.

Eval'in asıl işlevi budur: iyileşme hissi veren ama sistemi kötüleştiren değişiklikleri yakalamak.

### İki pratik kural

**Tek seferde tek değişken.** İlk denemede hem şema tanımı hem test seti etiketi aynı anda değiştirildi; ölçüm yorumlanamaz hale geldi ve deney tekrarlandı.

**Model tutarlı biçimde "yanlış" yapıyorsa önce etiketten şüphelenilmeli.** Üç çalıştırmada da aynı yanlışı veren model kararsız değildi; şemadaki tanıma uyuyordu. Hatalı olan tanımdı.

## Halüsinasyon örneği

Model, EF Core'da N+1 problemiyle ilgili bir soruya cevap verirken `Microsoft.EntityFrameworkCore.Profiler` paketini önerdi. NuGet'e sorulduğunda: **HTTP 404, böyle bir paket yok.** Gerçek paket adlarındaki örüntüyü (`.SqlServer`, `.Design`, `.Tools`) kullanarak yeni bir isim üretmişti.

Modelin verdiği her somut bilgi — paket adı, komut parametresi, API metodu — doğrulanmalıdır.

---

## Sağlayıcı bağımsızlığı

Proje ilk olarak GitHub Models ile kurulmuştu. O servis 30 Temmuz 2026'da kapatıldı ve Ollama'ya geçildi. Geçişte iş mantığında tek satır değişmedi; yalnızca sağlayıcı fabrikası güncellendi.

`IChatClient` soyutlamasının pratik değeri budur: dış bağımlılıklar kapanır, fiyatlandırma değişir, daha iyi model çıkar. Sağlayıcıyı bilen tek bir yer olması bu geçişleri önemsiz hale getirir.

## Lisans

MIT
