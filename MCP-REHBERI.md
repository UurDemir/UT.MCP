# MCP (Model Context Protocol) Rehberi

> .NET Developer'lar için Türkçe Kapsamlı Başvuru Kaynağı  
> Hazırlayan: Underground Trainings

---

## İçindekiler

1. [MCP Nedir?](#1-mcp-nedir)
2. [Neden MCP?](#2-neden-mcp)
3. [Temel Kavramlar](#3-temel-kavramlar)
4. [Mimari ve Akış](#4-mimari-ve-akış)
5. [Transport Türleri](#5-transport-türleri)
6. [NuGet Paket Seçim Rehberi](#6-nuget-paket-seçim-rehberi)
7. [Örnek Projeler](#7-örnek-projeler)
8. [Cursor ile Entegrasyon](#8-cursor-ile-entegrasyon)
9. [Gerçek Üretim Senaryoları](#9-gerçek-üretim-senaryoları)
10. [Sık Sorulan Sorular](#10-sık-sorulan-sorular)

---

## 1. MCP Nedir?

**Model Context Protocol (MCP)**, AI asistanlarının (Claude, GPT, vb.) dış dünyayla — veritabanları, API'ler, dosya sistemleri, servisler — güvenli ve standart bir şekilde iletişim kurmasını sağlayan **açık kaynaklı bir protokoldür**.

Anthropic tarafından 2024 yılında tanıtılmıştır ve Microsoft iş birliğiyle resmi bir .NET/C# SDK'ya kavuşmuştur.

### Basit Bir Benzetme

Düşünün ki her AI modelinin kendi özel "kablo" sistemi var. Her entegrasyon için ayrı ayrı kod yazmak gerekiyor. MCP ise bir **USB standardı** gibi çalışır: bir kez MCP uyumlu sunucu yazdınız mı, **her AI istemcisiyle çalışır**.

```
Eski Dünya:  Claude → özel Claude bağdaştırıcısı → Veritabanı
             GPT    → özel GPT bağdaştırıcısı    → Veritabanı

MCP Dünyası: Claude ──┐
             GPT    ──┤→ MCP Protokolü → MCP Server → Veritabanı
             Gemini ──┘
```

---

## 2. Neden MCP?

| Sorun (MCP Öncesi) | Çözüm (MCP ile) |
|--------------------|-----------------|
| Her AI için ayrı entegrasyon kodu | Bir kez yaz, her AI ile çalış |
| Vendor lock-in (sadece OpenAI araçları) | Vendor-agnostic standart protokol |
| Güvenlik belirsizliği | Açık protokol, denetlenebilir izinler |
| Tool tanımları tutarsız | JSON Schema ile standart tool tanımı |
| AI bağlamı sınırlı | Resources ile zengin bağlam sağlama |

### Gerçek Hayat Faydaları

- **Veritabanı Entegrasyonu**: AI asistanınız SQL bilmeden doğal dilde veri sorgulayabilir.
- **Log Analizi**: "Son 1 saatte production'da kaç hata oluştu?" sorusunun cevabı saniyeler içinde.
- **Belge İşleme**: CSV, PDF, Word dosyalarını AI'a okutun, analiz ettirin.
- **CI/CD Entegrasyonu**: AI pipeline durumunu sorgulamasın, tetiklesin.
- **Monitoring**: AI metrik eşiklerini izlesin, anomali tespit etsin.

---

## 3. Temel Kavramlar

MCP'nin 3 temel yapı taşı vardır:

### 3.1 Tools (Araçlar)

AI'ın **eylem gerçekleştirdiği** fonksiyonlardır. AI bunları çağırarak sonuç alır.

```csharp
[McpServerToolType]
public class OrderTools(AppDbContext db)
{
    [McpServerTool, Description("Siparişleri durum ve tarih aralığına göre filtreler.")]
    public async Task<string> GetOrders(
        [Description("Sipariş durumu: Pending, Shipped, Delivered")] string? status = null,
        [Description("Başlangıç tarihi YYYY-MM-DD")] string? dateFrom = null)
    {
        // AI bu fonksiyonu çağırır, sonucu bağlamına ekler
        var orders = await db.Orders.Where(...).ToListAsync();
        return FormatOrders(orders);
    }
}
```

**Gerçek Dünya Örnekleri:**
- `search_customers(query)` — CRM'den müşteri ara
- `get_build_status(branch)` — CI/CD pipeline durumu
- `send_slack_notification(channel, message)` — Slack mesajı gönder
- `query_database(sql)` — SQL sorgusu çalıştır

### 3.2 Resources (Kaynaklar)

AI'ın **okuyabileceği veri kaynaklarıdır**. URI şemasıyla erişilir. Dosyalar, veritabanı tabloları, API yanıtları olabilir.

```csharp
[McpServerResourceType]
public static class DatabaseResources
{
    [McpServerResource(UriTemplate = "db://schema/{tableName}")]
    [Description("Veritabanı tablo şemasını döner")]
    public static async Task<string> GetTableSchema(string tableName) 
        => await GetSchemaAsync(tableName);
}
```

**Gerçek Dünya Örnekleri:**
- `file:///var/logs/app.log` — Log dosyası
- `db://products/catalog` — Ürün kataloğu
- `git://repo/main/README.md` — Git deposundaki dosya
- `config://appsettings/production` — Uygulama konfigürasyonu

### 3.3 Prompts (Şablonlar)

AI'a önceden hazırlanmış **soru/görev şablonları** sunar. Ekip içinde standart sorgular tanımlamak için idealdir.

```csharp
[McpServerPromptType]
public static class AnalysisPrompts
{
    [McpServerPrompt, Description("Aylık satış analizi şablonu")]
    public static IEnumerable<PromptMessage> MonthlySalesAnalysis(
        [Description("Analiz edilecek ay (YYYY-MM)")] string month)
    {
        yield return new PromptMessage(Role.User,
            new TextContentBlock(
                $"{month} ayının satış verilerini getir, " +
                $"bir önceki ayla karşılaştır ve anomalileri vurgula."));
    }
}
```

---

## 4. Mimari ve Akış

```
┌─────────────────────────────────────────────────────────────────┐
│                         AI İstemcisi                            │
│              (Cursor / Claude Desktop / Özel Uygulama)          │
└──────────────────────────┬──────────────────────────────────────┘
                           │  MCP Protokolü (JSON-RPC 2.0)
          ┌────────────────┴──────────────────┐
          │                                   │
   stdio transport                    HTTP transport
   (yerel process)                    (uzak sunucu)
          │                                   │
┌─────────▼──────────┐           ┌────────────▼──────────────┐
│  01-DatabaseServer │           │   03-ExternalApiServer    │
│  02-LogAnalysis    │           │   (ASP.NET Core :3001)    │
│  (Console App)     │           │                           │
└─────────┬──────────┘           └────────────┬──────────────┘
          │                                   │
  ┌───────▼──────┐              ┌─────────────┴──────────┐
  │  EF Core DB  │              │  Open-Meteo API        │
  │  Log Files   │              │  CSV Dosyaları         │
  └──────────────┘              └────────────────────────┘
```

### İstek Akışı (Adım Adım)

1. Kullanıcı AI'a sorar: *"Bu ay en çok sipariş veren 5 müşteriyi listele"*
2. AI, MCP Server'dan kullanılabilir araçları sorgular (`tools/list`)
3. AI, hangi aracı çağıracağına karar verir: `get_top_customers`
4. AI, parametrelerle birlikte aracı çağırır (`tools/call`)
5. MCP Server aracı çalıştırır (EF Core sorgusu)
6. Sonuç AI'a döner
7. AI sonucu yorumlar ve kullanıcıya Türkçe yanıt üretir

---

## 5. Transport Türleri

### stdio (Standart Giriş/Çıkış)

Yerel makinede çalışan process ile iletişim kurar.

```
AI İstemcisi  ──stdin──>  MCP Server Process
              <──stdout── MCP Server Process
```

**Ne zaman kullanılır:**
- Yerel geliştirme ortamı
- Cursor/VS Code gibi IDE entegrasyonları
- Makine başına kurulum gerektiren araçlar (Git, SSH, dosya erişimi)

**Avantajları:** Kurulumu basit, ağ güvenlik sorunu yok, düşük gecikme  
**Dezavantajları:** Sadece yerel çalışır, paylaşılamaz

```json
// mcp.json — stdio örneği
{
  "mcpServers": {
    "database": {
      "command": "dotnet",
      "args": ["run", "--project", "C:/proje/01-DatabaseServer"]
    }
  }
}
```

### HTTP (Streamable HTTP / SSE)

ASP.NET Core ile barındırılan HTTP endpoint üzerinden iletişim.

```
AI İstemcisi  ──HTTP POST──>  MCP Server (ASP.NET Core)
              <──HTTP Response── 
```

**Ne zaman kullanılır:**
- Birden fazla kullanıcı aynı sunucuya erişecekse
- CI/CD pipeline entegrasyonları
- Bulut ortamında barındırma (Azure App Service, vb.)
- Ekip genelinde paylaşılan araçlar

**Avantajları:** Merkezi yönetim, ölçeklenebilir, HTTPS güvenliği  
**Dezavantajları:** Altyapı gerektirir, ağ gecikmesi

```json
// mcp.json — HTTP örneği
{
  "mcpServers": {
    "external-api": {
      "url": "http://localhost:3001/mcp"
    }
  }
}
```

---

## 6. NuGet Paket Seçim Rehberi

| Paket | Kullanım Senaryosu | Bağımlılıklar |
|-------|--------------------|---------------|
| `ModelContextProtocol.Core` | Sadece client veya düşük seviye server API | Minimal |
| `ModelContextProtocol` | **Çoğu proje için önerilen.** stdio server + client, DI, attribute-based tool discovery | Core'u içerir |
| `ModelContextProtocol.AspNetCore` | HTTP tabanlı server (ASP.NET Core) | ModelContextProtocol'ü içerir |

```bash
# stdio sunucu veya client için
dotnet add package ModelContextProtocol
dotnet add package Microsoft.Extensions.Hosting

# HTTP sunucu için
dotnet add package ModelContextProtocol.AspNetCore
```

---

## 7. Örnek Projeler

Bu repoda 3 gerçek hayat senaryolu örnek bulunmaktadır.

---

### 7.1 — 01-DatabaseServer

**Senaryo:** *"AI, EF Core üzerinden veritabanınızı sorgulayabilir."*  
**Transport:** stdio  
**Teknoloji:** EF Core InMemory, 15 müşteri + 15 ürün + 180 sipariş seed data

#### Nasıl Çalıştırılır?

```bash
cd 01-DatabaseServer
dotnet run
```

#### Cursor'da Kullanım (`mcp.json`)

```json
{
  "mcpServers": {
    "shop-database": {
      "command": "dotnet",
      "args": ["run", "--project", "E:/Projects/UndergroundTrainings/MCP/01-DatabaseServer"]
    }
  }
}
```

#### Yapabileceğiniz Sorular (AI'a)

```
"Bu ay en çok sipariş veren 5 müşteriyi listele"
"Stok miktarı 5'in altında olan ürünler hangileri?"
"Haziran 2024 satış raporunu getir"
"İstanbul'daki müşterilerin toplam siparişlerini göster"
"İptal edilen siparişlerin oranı nedir?"
"1042 numaralı müşterinin alışveriş geçmişini göster"
```

#### Araçlar

| Araç | Açıklama |
|------|----------|
| `search_customers` | İsim/email/şehir ile müşteri ara |
| `get_customer_detail` | Müşteri detayı ve sipariş özeti |
| `get_orders` | Durum/tarih/müşteri ile sipariş filtrele |
| `get_order_detail` | Sipariş detayı (ürünler, fiyatlar) |
| `get_sales_report` | Aylık gelir ve satış istatistiği |
| `get_top_products` | En çok satan ürünler |
| `get_low_stock_products` | Düşük stok uyarısı |

---

### 7.2 — 02-LogAnalysisServer

**Senaryo:** *"AI, production log dosyalarınızı analiz eder, hataları tespit eder."*  
**Transport:** stdio  
**Teknoloji:** Düz dosya okuma, regex tabanlı analiz, `SampleLogs/app-2024.log`

#### Nasıl Çalıştırılır?

```bash
cd 02-LogAnalysisServer
dotnet run
```

#### Cursor'da Kullanım (`mcp.json`)

```json
{
  "mcpServers": {
    "log-analyzer": {
      "command": "dotnet",
      "args": ["run", "--project", "E:/Projects/UndergroundTrainings/MCP/02-LogAnalysisServer"]
    }
  }
}
```

#### Yapabileceğiniz Sorular (AI'a)

```
"Son 1 saatte kaç hata oluştu?"
"Database connection hataları ne zaman gerçekleşti?"
"PaymentService exception'larını listele ve stack trace'leri göster"
"Hangi hata en çok tekrarlanıyor?"
"Saatlik hata dağılımını göster"
"UserId=1042'nin tüm aktivitesini göster"
"Hangi HTTP endpoint'i en yavaş yanıt veriyor?"
```

#### Araçlar

| Araç | Açıklama |
|------|----------|
| `get_recent_logs` | Son N satır log (seviye filtresi ile) |
| `search_logs` | Regex/metin arama + tarih filtresi |
| `get_error_summary` | Hata grupları ve tekrar sayıları |
| `get_stack_traces` | Stack trace blokları |
| `get_log_statistics` | Seviye dağılımı + saatlik istatistik |
| `get_http_performance_summary` | Endpoint bazında performans özeti |

---

### 7.3 — 03-ExternalApiServer

**Senaryo:** *"AI, dış REST API'leri çağırır ve CSV raporlarla çalışır."*  
**Transport:** HTTP (`http://localhost:3001/mcp`)  
**Teknoloji:** ASP.NET Core, Open-Meteo API (ücretsiz), CsvHelper

#### Nasıl Çalıştırılır?

```bash
cd 03-ExternalApiServer
dotnet run
# Sunucu http://localhost:3001 adresinde başlar
# MCP endpoint: http://localhost:3001/mcp
```

#### Cursor'da Kullanım (`mcp.json`)

```json
{
  "mcpServers": {
    "external-api": {
      "url": "http://localhost:3001/mcp"
    }
  }
}
```

#### Yapabileceğiniz Sorular (AI'a)

```
"İstanbul'un bugünkü hava durumunu getir"
"Ankara ve İzmir'in 5 günlük hava tahminini karşılaştır"
"Mühendislik departmanındaki çalışanları listele"
"Çalışanların departmana göre maaş istatistiklerini hesapla"
"İstanbul'daki aktif çalışanları filtrele ve yeni bir CSV olarak kaydet"
"Hangi şehirde en fazla çalışan var?"
```

#### Araçlar

| Araç | Açıklama |
|------|----------|
| `get_current_weather` | Anlık hava durumu (Open-Meteo API) |
| `get_weather_forecast` | 1-7 günlük hava tahmini |
| `read_csv_report` | CSV dosyasını oku ve özetle |
| `filter_csv` | CSV'yi sütun değerine göre filtrele |
| `get_csv_column_stats` | Sayısal sütun istatistikleri (gruplu) |
| `export_to_csv` | AI verisini CSV olarak kaydet |

---

## 8. Cursor ile Entegrasyon

Cursor IDE'de MCP sunucularını yapılandırmak için `mcp.json` dosyasını kullanırsınız.

### Dosya Konumu

```
Windows : %APPDATA%\Cursor\User\globalStorage\cursor.cursor\mcp.json
macOS   : ~/Library/Application Support/Cursor/User/mcp.json
Linux   : ~/.config/Cursor/User/mcp.json
```

> Cursor Ayarları → MCP → "Add new MCP Server" ile de yapılandırabilirsiniz.

> **Not:** Bu proje .NET 10 ile oluşturulmuştur. Solution dosyası `.slnx` uzantısıyla kaydedilmiştir (`UndergroundTrainings.MCP.slnx`). `dotnet build UndergroundTrainings.MCP.slnx` ile tüm projeleri derleyebilirsiniz.

### Tüm Projeleri Ekleyin

```json
{
  "mcpServers": {
    "shop-database": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/MCP/01-DatabaseServer"
      ]
    },
    "log-analyzer": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/MCP/02-LogAnalysisServer"
      ]
    },
    "external-api": {
      "url": "http://localhost:3001/mcp"
    }
  }
}
```

> **Not:** `external-api` için önce `dotnet run` ile `03-ExternalApiServer`'ı başlatmanız gerekir.

### Doğrulama

Cursor'da `Ctrl+Shift+P → MCP: List Tools` ile sunucuların araçlarını görebilirsiniz.

---

## 9. Gerçek Üretim Senaryoları

### ERP / CRM Entegrasyonu

```
Soru : "Bu çeyrekte en fazla gelir sağlayan 10 müşteri kimler?"
Akış : AI → MCP Server → ERP veritabanı → SQL sorgusu → Sonuç
```

### CI/CD Pipeline İzleme

```
Soru : "main branch'indeki son 5 commit'in build durumu nedir?"
Akış : AI → MCP Server → GitHub/Azure DevOps API → Build sonuçları
```

### Monitoring ve Alerting

```
Soru : "Son 1 saatte 500 hata oranı yüzde kaç? Normal mi?"
Akış : AI → MCP Server → Datadog/Prometheus API → Metrik analizi
```

### İç Bilgi Tabanı

```
Soru : "Onboarding süreci için hangi belgeler var?"
Akış : AI → MCP Server → SharePoint/Confluence API → Doküman listesi
```

### Finans ve Muhasebe

```
Soru : "Ocak ayındaki gider kategorilerini grupla ve grafik için veri hazırla"
Akış : AI → MCP Server → ERP sistemi → CSV dışa aktarma
```

---

## 10. Sık Sorulan Sorular

**S: MCP sadece Claude ile mi çalışır?**  
C: Hayır. MCP protokolü vendor-agnostic'tir. Claude, GPT-4, Gemini, Llama ve MCP destekleyen her model/istemciyle çalışır.

**S: Tool'lar async olabilir mi?**  
C: Evet. `Task<string>` döndüren async metodlar tam olarak desteklenir. Veritabanı veya HTTP çağrıları içeren tool'lar her zaman async olmalıdır.

**S: Tool'lara Dependency Injection kullanabilir miyim?**  
C: Evet. `[McpServerToolType]` ile işaretlenmiş sınıflar DI container'dan resolve edilir. Constructor injection çalışır (bkz: `CustomerTools(AppDbContext db)`).

**S: Tool parametre sayısı sınırlı mı?**  
C: Protokol sınırı yok, ancak AI'ın parametreleri doğru yorumlayabilmesi için çok sayıda parametre yerine iyi tanımlanmış `Description` attribute'ları kullanmak önerilir.

**S: stdio ile HTTP arasında performans farkı var mı?**  
C: Yerel stdio çağrıları HTTP'den daha hızlıdır. Ancak ekip genelinde paylaşılan araçlar için HTTP doğru seçimdir.

**S: MCP Server'ı üretim ortamında nasıl güvence altına alırım?**  
C: HTTP transport için HTTPS, authentication middleware ve `AllowedHosts` yapılandırması kullanın. stdio transport doğası gereği yereldir ve daha güvenlidir.

**S: Araçların döndürdüğü değer tipi ne olmalı?**  
C: `string` en yaygın tiptir. SDK ayrıca `IEnumerable<ContentBlock>` (resim, dosya, vb.) döndürmeyi destekler.

---

## Kaynaklar

- [Resmi MCP C# SDK Dokümantasyonu](https://csharp.sdk.modelcontextprotocol.io)
- [GitHub: modelcontextprotocol/csharp-sdk](https://github.com/modelcontextprotocol/csharp-sdk)
- [MCP Protokol Spesifikasyonu](https://modelcontextprotocol.io)
- [Microsoft .NET Blog — Build a MCP server in C#](https://devblogs.microsoft.com/dotnet/build-a-model-context-protocol-mcp-server-in-csharp/)
- [NuGet: ModelContextProtocol](https://www.nuget.org/packages/ModelContextProtocol)
- [Open-Meteo API](https://open-meteo.com) (hava durumu verisi, ücretsiz)

---

*Underground Trainings — MCP .NET Eğitim Serisi*
