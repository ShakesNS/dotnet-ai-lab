# dotnet-ai-lab

.NET ile LLM (büyük dil modeli) uygulama geliştirmeyi adım adım öğrenmek için hazırlanmış örnek proje.

Altı adımın her biri bağımsız çalışan bir konsol uygulaması. Örnek senaryo olarak **restoran yorumu analizi ve müşteri asistanı** kullanılıyor.

Projenin konusu tek bir dönüşüm:

```
"45 dakika bekledik, garson bir kere bile uğramadı"
                    ↓
{ duygu: Olumsuz, kategori: Servis, puan: Kotu, acilMudahale: true }
```

Sol taraf kodla işlenemez, sağ taraf işlenebilir. Zor olan bu dönüşümü yapmak değil — **güvenilir biçimde** yapmak.

---

## Temel fikir

> LLM güvenilmez bir bileşendir. Mühendislik işi onu güvenilir kılmak değil, **yanlış yapabileceği alanı daraltmaktır.**

Her adım bu daraltmanın farklı bir yöntemi:

| Yöntem | Adım |
|---|---|
| Çıktının biçimini zorla | 2 — JSON schema |
| Türetebildiğini sorma | 2 — hesaplanan alan |
| Kesin işlemi koda yaptır | 3 — tool calling |
| Kesin bilgiyi önüne koy | 5 — RAG |
| Etrafını koruyucu katmanla sar | 4 — cache, timeout |
| Değişikliğin etkisini ölç | 6 — eval |

Listede "daha iyi prompt yaz" yok. Prompt ikna etmeye çalışır; tasarım hatayı imkânsız kılar.

---

## Ortam

- .NET 10
- [Ollama](https://ollama.com) — lokal çalışır, ücretsiz, API anahtarı gerekmez
  - Sohbet modeli: `qwen3.5:9b`
  - Embedding modeli: `bge-m3`
- `Microsoft.Extensions.AI` + `OllamaSharp`

Sağlayıcıyı bilen tek yer [`ChatClientFactory.cs`](src/AiLab.Shared/ChatClientFactory.cs). Projenin geri kalanı yalnızca `IChatClient` arayüzünü görür.

## Kurulum

```powershell
winget install Ollama.Ollama
ollama pull qwen3.5:9b
ollama pull bge-m3

dotnet run --project src\AiLab.ChatBasics
```

Bulut sağlayıcıya geçmek için kodda değişiklik gerekmez:

```powershell
dotnet user-secrets set "Provider" "openai" --project src\AiLab.ChatBasics
dotnet user-secrets set "OpenAI:ApiKey" "<key>" --project src\AiLab.ChatBasics
```

## Proje yapısı

```
src/
├── AiLab.Shared/            Sağlayıcı fabrikası, ortak ayarlar
├── AiLab.ChatBasics/        Adım 1
├── AiLab.StructuredOutput/  Adım 2
├── AiLab.ToolCalling/       Adım 3
├── AiLab.Resilience/        Adım 4
├── AiLab.Rag/               Adım 5
└── AiLab.Evals/             Adım 6
```

| # | Proje | Konu |
|---|---|---|
| 1 | `AiLab.ChatBasics` | Temel çağrı, streaming, token ve süre ölçümü, `ChatOptions` |
| 2 | `AiLab.StructuredOutput` | JSON schema ile tip güvenli çıktı, doğrulama, retry |
| 3 | `AiLab.ToolCalling` | Modele C# metodu çağırtma |
| 4 | `AiLab.Resilience` | Cache, timeout, özel ara katman |
| 5 | `AiLab.Rag` | Embedding + vektör arama ile kendi verini kullandırma |
| 6 | `AiLab.Evals` | Cevap kalitesini ölçme, tutarlılık, A/B karşılaştırma |

---

## LLM hakkında bilinmesi gerekenler

1. **LLM, bir sonraki token'ı tahmin eden bir fonksiyondur.** Streaming bu yüzden vardır.
2. **Her şey token ile ölçülür.** Türkçe metin, İngilizceye göre yaklaşık 1,5-2 kat fazla token tüketir.
3. **Model dondurulmuştur, öğrenmez.** Kendi verinizi kullandırmak için modeli eğitmezsiniz; veriyi istek anında gönderirsiniz.
4. **API stateless'tır.** Konuşma geçmişini uygulama tutar ve her istekte tamamını gönderir. Uzun konuşma = artan maliyet.
5. **Aynı girdi aynı çıktıyı vermez.** Bu yüzden `Assert.Equal` ile test edilmez, eval ile ölçülür.
6. **Halüsinasyon bir hata değil, normal çalışma biçimidir.** Model bilmediği yerde susmaz, doldurur.

---

# Adım adım: ne yapıldı, ne ölçüldü

## Adım 1 — Temel çağrı

Modele bağlanmak, cevabı streaming almak, token ve süre ölçmek.

### Düşünme modunun maliyeti

`qwen3.5` bir *thinking* modeli. Düşünme token'ları üretilir ama kullanıcıya gösterilmez; yine de süre ve para harcar.

| | Think açık | Think kapalı |
|---|---|---|
| İlk token | 32.904 ms | **142 ms** |
| Toplam süre | 38.110 ms | 4.922 ms |
| Output token | 2.158 | 243 |

Ollama'nın `think` parametresi yalnızca kendi API'sinde çalışır; OpenAI uyumlu `/v1` endpoint'i bu alanı sessizce yok sayar. Bu yüzden `OllamaSharp` kullanılıyor.

### Halüsinasyon örneği

Model, EF Core'da N+1 problemiyle ilgili bir soruya cevap verirken `Microsoft.EntityFrameworkCore.Profiler` paketini önerdi. NuGet'e sorulduğunda: **HTTP 404, böyle bir paket yok.** Gerçek paket adlarındaki örüntüyü (`.SqlServer`, `.Design`, `.Tools`) kullanıp yeni bir isim uydurmuştu.

Modelin verdiği her somut bilgi — paket adı, komut parametresi, API metodu — doğrulanmalıdır.

> **Not:** Proje ilk olarak GitHub Models ile kurulmuştu. O servis 30 Temmuz 2026'da kapatıldı ve Ollama'ya geçildi. Geçişte iş mantığında tek satır değişmedi, yalnızca `ChatClientFactory`. `IChatClient` soyutlamasının varlık sebebi tam olarak budur.

---

## Adım 2 — Structured output

Modele bir C# sınıfı verilir, cevap doğrudan o tip olarak alınır. Arka planda tipten JSON schema üretilir ve modele dayatılır.

### Şemanın hangi kısmı zorlanıyor?

JSON schema'nın her kuralı aynı ölçüde uygulanmaz:

| Şemadaki kural | Zorlanıyor mu? |
|---|---|
| Alan adları | ✅ |
| Tipler (`integer`, `boolean`) | ✅ |
| `enum` seçenekleri | ✅ |
| `required` listesi | ✅ |
| `minimum` / `maximum` | ❌ |

Sebep: tip ve seçenek kontrolü üretim sırasında yapılabilir, sayı aralığı kontrolü ise sayı tamamlandıktan sonra gerekir — o noktada geri dönüş yoktur.

**Pratik sonuç:** Kısıtlı bir değer kümesi istiyorsanız `int` + `[Range]` yerine `enum` kullanın.

### `required` olmadan alanlar sessizce kayboluyor

`required` belirtilmeyen alanları model yazmayabilir. Yazmadığında C# varsayılan değeri atar:

| Alan tipi | Gelmezse | Sonuç |
|---|---|---|
| `enum` | `0` | Tanımsız değer, doğrulama yakalar |
| `bool` | `false` | **Sessizce "hayır" olur** |

İkincisi tehlikeli: modelin hiç cevaplamadığı bir soruyu "hayır demiş" sanırsınız.

| | `required` yok | `required` var |
|---|---|---|
| Başarılı analiz | 2/4 | **4/4** |
| Toplam model çağrısı | 9 | **5** |

### Açıklamalar `[Description]` ile yazılır

XML yorumu (`///`) JSON schema'ya dahil **edilmez**, model onu hiç görmez. Modelin bilmesi gereken her kural `[Description]` attribute'una yazılmalıdır.

Ayrıca enum'lar şemaya **metin** olarak gider. Bu yüzden açıklama, sayılardan değil seçenek isimlerinden bahsetmelidir.

### Modele yapamadığı şeyi sorma

`Puan` alanı modelden isteniyordu ve 4/4 yanlış geliyordu: aynı cevapta `"duygu": "Olumsuz"` derken `"puan": "Mukemmel"` yazıyordu.

Denenip işe yaramayanlar: açıklamayı düzeltmek, enum isimlerini değiştirmek.

Çözüm, alanı şemadan tamamen çıkarmak oldu. `Puan` artık `Duygu` ve `AcilMudahale` üzerinden kodda hesaplanıyor — ikisi de doğru geliyor.

Sonuç: şemada 5 yerine 4 alan, daha kısa cevaplar, doğrulama kodunun bir bölümü gereksizleşti. Ortalama puan sabit 4,0 yerine gerçekçi 2,2 çıkmaya başladı.

### Doğrulama ve retry

Şema biçimi garanti eder, **değeri** etmez. Modelden geleni dışarıdan gelen kullanıcı girdisi gibi doğrulamak gerekir.

Geçersiz cevapta modele hatası söylenip tekrar deneniyor (*self-correction*): modelin kendi yanlış cevabı ve düzeltme talebi konuşma geçmişine eklenip istek tekrarlanıyor.

Başarısızlık gizlenmiyor, raporlanıyor. Geçersiz kaydı sessizce atmak bozuk veriden daha tehlikelidir — elenen kayıtlar rastgele değildir, genelde en zor örneklerdir.

---

## Adım 3 — Tool calling

Modele C# metotları tanıtılır. **Model kodu çalıştırmaz**; "şu metodu şu argümanlarla çağır" der, çağıran uygulamadır. `UseFunctionInvocation()` bu döngüyü yönetir.

Aynı üç soru önce araçsız, sonra araçlarla soruldu:

| | Araçsız | Araçlarla |
|---|---|---|
| Doğru cevap | 0/3 | **3/3** |
| Uydurma | 2 kez | 0 |

Araçsızken model, stoğu sıfır olan ürüne "mevcut" dedi ve menüde olmayan bir ürünü fiyatıyla birlikte uydurdu — üstelik "menüyü kontrol ediyorum" diye yazarak.

Araçlarla, hangi metodun çağrılacağına ve hangi argümanın verileceğine model kendi karar verdi. Ayrı bir "niyet anlama" katmanı yazmak gerekmedi.

### Çok kiracılı sistemlerde güvenlik

Kiracı kimliği **metot parametresi değil, sınıf alanı** olmalıdır:

```csharp
internal sealed class RestoranAraclari(int restoranId)
{
    private readonly int _restoranId = restoranId;    // model göremez

    public string StokKontrol(string urunAdi) { ... } // model yalnızca bunu görür
}
```

Model parametreleri görür, sınıf alanlarını görmez. Kiracı filtresi parametre olarak verilirse, model bir gün başkasının verisini ister.

Genel kural: okuyan metotları rahat verin, yazan metotları (silme, iptal, ödeme) vermeyin ya da onay adımı koyun.

---

## Adım 4 — Dayanıklılık

`IChatClient` bir pipeline'dır. ASP.NET middleware veya `HttpClient`'ın `DelegatingHandler`'ı ile aynı fikir:

```
Soru → [Ölçüm] → [Cache] → Model
```

`DelegatingChatClient`'tan türeterek kendi katmanınızı yazabilirsiniz.

### Cache

Aynı soru üç kez soruldu:

| | Süre | Kaynak |
|---|---|---|
| 1. soru | 3180 ms | Model |
| 2. soru | 10 ms | Cache |
| 3. soru | 0 ms | Cache |

Modele gerçekte **bir kez** gidildi. Üretimde `MemoryDistributedCache` yerine Redis kullanılır.

Cache anahtarı tüm istektir — tek kelime değişirse cache miss olur. Sabit ve tekrarlayan sorularda işe yarar; kullanıcıya özel veya zamana bağlı cevaplarda kullanılmamalıdır.

### Timeout

`CancellationToken` ile sınır konur. LLM çağrıları saniyeler sürebilir ve takılabilir; kullanıcıyı ve bağlantı havuzunu süresiz bekletmemek gerekir.

**Çıkarım:** LLM için ayrı bir mühendislik dünyası öğrenmek gerekmiyor. Logging, retry, cache, metrik, circuit breaker — hepsi bilinen .NET desenleriyle ekleniyor.

---

## Adım 5 — RAG

Dokümanın tamamı değil, soruyla ilgili parçaları prompt'a konur.

```
soru → vektöre çevir → en yakın parçaları bul → prompt'a koy → cevapla
```

**Embedding**, metni sayı listesine çeviren ayrı bir modeldir. Anlamca yakın metinler sayıca da yakın olur:

```
Referans: "glutensiz menü seçenekleri"

0,643  "çölyak hastası için uygun yemek"    ← ortak kelime yok, ilgili
0,588  "buğdaysız tarifler"                 ← ortak kelime yok, ilgili
0,428  "wifi şifresi nedir"                 ← alakasız
0,392  "otopark ücreti ne kadar"            ← alakasız
```

`LIKE '%gluten%'` ilk iki satırı asla bulamazdı. Arama kelimeden anlama taşınır.

[`VektorDeposu`](src/AiLab.Rag/VektorDeposu.cs) bellekte çalışır; üretimde karşılığı PostgreSQL + pgvector'dür:

```sql
SELECT metin FROM parcalar ORDER BY vektor <-> @soruVektoru LIMIT 3;
```

### Embedding modeli seçimi belirleyicidir

Türkçe bir bilgi tabanında aynı soru, iki farklı modelle:

| Model | Doğru parçanın sırası | Skoru |
|---|---|---|
| `qwen3-embedding:0.6b` | 4. / 8 | 0,226 |
| `bge-m3` | **1. / 8** | **0,646** |

Denenip **işe yaramayan** müdahaleler: soruya görev talimatı öneki eklemek, metinleri ASCII yerine düzgün Türkçe yazmak. İkisi de skorları değiştirdi ama sıralamayı düzeltmedi.

RAG kalitesi önce embedding modeline bağlıdır ve prompt ayarıyla telafi edilmez. Modeli kendi dilinizde ve kendi verinizle test edin.

### Zayıf halka model değil, arama

Yanlış parça getirildiğinde model doğru cevap veremez. Bu durumda doğru davranış uydurmak değil, bilmediğini söylemektir. System prompt'a eklenen şu satır bunu sağladı:

> Verilen bilgilerde cevap yoksa "Bu konuda bilgim yok" de, tahmin etme.

Nitekim arama başarısız olduğu bir denemede model uydurmadı, bilmediğini söyledi. Aynı soruya RAG'siz hâlde verdiği cevap ise yanlıştı ve kendinden emindi.

---

## Adım 6 — Eval

8 örnekli bir test seti, her biri 3 kez çalıştırılıyor (24 çalıştırma). Beklenen cevaplar önceden yazılır, isabet alan bazında ölçülür.

```
Duygu          : 24/24  = %100
Kategori       : 22/24  =  %92
Acil mudahale  : 20/24  =  %83
Başarısız      :  0/24
Tutarlılık     : 3 çalıştırmada tüm örnekler aynı duygu sonucunu verdi
```

Alan bazında kırılım şarttır. "Genel başarı %92" denseydi `Duygu`'nun kusursuz, sorunun başka alanlarda olduğu görülemezdi.

Unit test'ten farkı: sonuç geçti/kaldı değil yüzdedir, tek çalıştırma yetmez (çıktı değişkendir), %100 beklenmez.

### Ölçülen bir karşılaştırma

`AcilMudahale` alanının şemadaki tanımı daraltıldı — daha net, hangi durumların acil *olmadığını* da sayan bir metin yazıldı:

| Tanım | İsabet |
|---|---|
| Geniş: "hijyen, müşteriyi kaybetme riski, yönetim ilgisizliği" | **%83** |
| Dar: "sadece şu üç durum... fiyat/bekleme acil değildir" | %75 |

İnsan gözüne daha iyi görünen metin ölçümde daha kötü çıktı. Eski tanım korundu.

**Eval'in asıl işi budur:** iyileşme hissi veren ama sistemi kötüleştiren değişiklikleri yakalamak.

### İki pratik kural

**Tek seferde tek değişken.** İlk denemede hem şema tanımı hem test seti etiketi aynı anda değiştirildi; ölçüm yorumlanamaz hale geldi ve deney tekrarlandı.

**Model tutarlı biçimde "yanlış" yapıyorsa önce kendi etiketinden şüphelen.** Fiyat şikayetine üç çalıştırmada da "acil" diyen model kararsız değildi; şemadaki tanıma uyuyordu. Hatalı olan tanımdı.

---

## Lisans

MIT
