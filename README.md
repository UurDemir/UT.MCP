# UT.MCP — Model Context Protocol with .NET

> **Underground Trainings** | MCP .NET Training Series

---

## Table of Contents / İçindekiler

- [English](#english)
  - [About](#about)
  - [Projects](#projects)
  - [Architecture](#architecture)
  - [Getting Started](#getting-started)
  - [Cursor Integration](#cursor-integration)
  - [Tech Stack](#tech-stack)
- [Türkçe](#türkçe)
  - [Hakkında](#hakkında)
  - [Projeler](#projeler)
  - [Mimari](#mimari)
  - [Başlarken](#başlarken)
  - [Cursor Entegrasyonu](#cursor-entegrasyonu)
  - [Teknoloji Yığını](#teknoloji-yığını)

---

# English

## About

This repository is a hands-on training series that teaches how to build **Model Context Protocol (MCP) servers** using **.NET 10 and C#**. MCP is an open-source protocol introduced by Anthropic that allows AI assistants (Claude, GPT, Gemini, etc.) to interact with external data sources — databases, APIs, log files — in a safe, standardised way.

Think of MCP as the **USB standard for AI**: write a compliant server once, and every MCP-capable AI client can use it.

```
Without MCP:  Claude → custom adapter → Database
              GPT    → custom adapter → Database

With MCP:     Claude ──┐
              GPT    ──┤──► MCP Protocol ──► MCP Server ──► Database
              Gemini ──┘
```

The three example projects in this repository cover:

| # | Project | Transport | Scenario |
|---|---------|-----------|----------|
| 1 | `01-DatabaseMCP` | stdio | AI queries an EF Core in-memory database |
| 2 | `02-LogAnalysisServer` | stdio | AI analyses production log files |
| 3 | `03-ExternalApiServer` | HTTP | AI calls a REST API and processes CSV reports |

---

## Projects

### 01-DatabaseMCP

**Scenario:** *The AI can query a shop database using natural language.*

- **Transport:** stdio (local process)
- **Technology:** EF Core InMemory, pre-seeded with 15 customers, 15 products, 180 orders

**Available Tools:**

| Tool | Description |
|------|-------------|
| `search_customers` | Search customers by name / email / city |
| `get_customer_detail` | Customer profile and order summary |
| `get_orders` | Filter orders by status / date / customer |
| `get_order_detail` | Full order with products and prices |
| `get_sales_report` | Monthly revenue and sales statistics |
| `get_top_products` | Best-selling products ranking |
| `get_low_stock_products` | Low stock alert |

**Sample questions to ask the AI:**

```
"List the top 5 customers by order count this month."
"Which products have stock below 5 units?"
"Show the sales report for June 2024."
"What is the total order value for customers in Istanbul?"
"What percentage of orders were cancelled?"
```

---

### 02-LogAnalysisServer

**Scenario:** *The AI analyses production log files and identifies errors.*

- **Transport:** stdio (local process)
- **Technology:** Plain file I/O, regex-based parsing, `SampleLogs/app-2024.log`

**Available Tools:**

| Tool | Description |
|------|-------------|
| `get_recent_logs` | Last N log lines with optional level filter |
| `search_logs` | Full-text / regex search with date filter |
| `get_error_summary` | Error groups and occurrence counts |
| `get_stack_traces` | Extracted stack trace blocks |
| `get_log_statistics` | Level distribution and hourly stats |
| `get_http_performance_summary` | Per-endpoint response time summary |

**Sample questions to ask the AI:**

```
"How many errors occurred in the last hour?"
"List all database connection errors and their timestamps."
"Which error message appears most frequently?"
"Show the hourly error distribution."
"What is the slowest HTTP endpoint?"
```

---

### 03-ExternalApiServer

**Scenario:** *The AI calls an external REST API and works with CSV data.*

- **Transport:** HTTP — `http://localhost:3001/mcp`
- **Technology:** ASP.NET Core, Open-Meteo API (free, no key required), CsvHelper

**Available Tools:**

| Tool | Description |
|------|-------------|
| `get_current_weather` | Current weather via Open-Meteo API |
| `get_weather_forecast` | 1–7 day weather forecast |
| `read_csv_report` | Read and summarise a CSV file |
| `filter_csv` | Filter CSV rows by column value |
| `get_csv_column_stats` | Numeric column statistics (grouped) |
| `export_to_csv` | Export AI-generated data to a CSV file |

**Sample questions to ask the AI:**

```
"What is the current weather in Istanbul?"
"Compare the 5-day forecast for Ankara and Izmir."
"List all employees in the Engineering department."
"Calculate salary statistics grouped by department."
"Which city has the most employees?"
```

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                         AI Client                               │
│              (Cursor / Claude Desktop / Custom App)             │
└──────────────────────────┬──────────────────────────────────────┘
                           │  MCP Protocol (JSON-RPC 2.0)
          ┌────────────────┴──────────────────┐
          │                                   │
   stdio transport                    HTTP transport
   (local process)                    (remote server)
          │                                   │
┌─────────▼──────────┐           ┌────────────▼──────────────┐
│  01-DatabaseMCP    │           │   03-ExternalApiServer    │
│  02-LogAnalysis    │           │   (ASP.NET Core :3001)    │
│  (Console App)     │           │                           │
└─────────┬──────────┘           └────────────┬──────────────┘
          │                                   │
  ┌───────▼──────┐              ┌─────────────┴──────────┐
  │  EF Core DB  │              │  Open-Meteo API        │
  │  Log Files   │              │  CSV Files             │
  └──────────────┘              └────────────────────────┘
```

### Request Flow

1. User asks the AI: *"List the top 5 customers by orders this month."*
2. AI queries the MCP server for available tools (`tools/list`)
3. AI decides which tool to call: `get_top_customers`
4. AI invokes the tool with parameters (`tools/call`)
5. MCP server executes the tool (EF Core query)
6. Result is returned to the AI
7. AI interprets the result and produces a natural-language response

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Cursor IDE](https://www.cursor.com) (or any MCP-compatible client)

### Clone & Build

```bash
git clone https://github.com/UndergroundTrainings/UT.MCP.git
cd UT.MCP
dotnet build UT.MCP.slnx
```

### Run Individual Servers

```bash
# stdio servers — started automatically by the MCP client
cd 01-DatabaseMCP && dotnet run
cd 02-LogAnalysisServer && dotnet run

# HTTP server — must be running before the client connects
cd 03-ExternalApiServer && dotnet run
# Listening at http://localhost:3001
# MCP endpoint: http://localhost:3001/mcp
```

---

## Cursor Integration

Configure MCP servers in Cursor via `mcp.json`.

**File location:**

| OS | Path |
|----|------|
| Windows | `%APPDATA%\Cursor\User\globalStorage\cursor.cursor\mcp.json` |
| macOS | `~/Library/Application Support/Cursor/User/mcp.json` |
| Linux | `~/.config/Cursor/User/mcp.json` |

> You can also navigate to **Cursor Settings → MCP → Add new MCP Server**.

**Full configuration (all three servers):**

```json
{
  "mcpServers": {
    "shop-database": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/UT.MCP/01-DatabaseMCP"
      ]
    },
    "log-analyzer": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/UT.MCP/02-LogAnalysisServer"
      ]
    },
    "external-api": {
      "url": "http://localhost:3001/mcp"
    }
  }
}
```

> **Note:** For `external-api`, start `03-ExternalApiServer` with `dotnet run` before connecting.

**Verify:** In Cursor press `Ctrl+Shift+P` → `MCP: List Tools` to confirm the servers are connected and their tools are visible.

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Runtime | .NET 10 |
| MCP (stdio) | `ModelContextProtocol` 1.4.0 |
| MCP (HTTP) | `ModelContextProtocol.AspNetCore` 1.4.0 |
| Database ORM | EF Core 10 (InMemory) |
| Web host | ASP.NET Core |
| CSV processing | CsvHelper 33 |
| External data | Open-Meteo API (free, no key) |
| Host / DI | `Microsoft.Extensions.Hosting` |

---

---

# Türkçe

## Hakkında

Bu depo, **.NET 10 ve C#** kullanarak **Model Context Protocol (MCP) sunucuları** oluşturmayı öğreten uygulamalı bir eğitim serisidir. MCP, Anthropic tarafından tanıtılan açık kaynaklı bir protokoldür; AI asistanlarının (Claude, GPT, Gemini, vb.) veritabanları, API'ler ve log dosyaları gibi dış kaynaklarla güvenli ve standart bir şekilde iletişim kurmasını sağlar.

MCP'yi AI için bir **USB standardı** olarak düşünebilirsiniz: uyumlu bir sunucu bir kez yazıldığında, MCP desteği olan her AI istemcisi tarafından kullanılabilir.

```
MCP Öncesi:  Claude → özel bağdaştırıcı → Veritabanı
             GPT    → özel bağdaştırıcı → Veritabanı

MCP ile:     Claude ──┐
             GPT    ──┤──► MCP Protokolü ──► MCP Sunucu ──► Veritabanı
             Gemini ──┘
```

Bu depodaki üç örnek proje şunları kapsar:

| # | Proje | Transport | Senaryo |
|---|-------|-----------|---------|
| 1 | `01-DatabaseMCP` | stdio | AI, EF Core in-memory veritabanını sorgular |
| 2 | `02-LogAnalysisServer` | stdio | AI, production log dosyalarını analiz eder |
| 3 | `03-ExternalApiServer` | HTTP | AI, REST API çağırır ve CSV raporlarla çalışır |

---

## Projeler

### 01-DatabaseMCP

**Senaryo:** *AI, bir mağaza veritabanını doğal dil ile sorgulayabilir.*

- **Transport:** stdio (yerel process)
- **Teknoloji:** EF Core InMemory, 15 müşteri + 15 ürün + 180 sipariş ile hazır veri

**Mevcut Araçlar:**

| Araç | Açıklama |
|------|----------|
| `search_customers` | İsim / e-posta / şehir ile müşteri ara |
| `get_customer_detail` | Müşteri profili ve sipariş özeti |
| `get_orders` | Durum / tarih / müşteri ile sipariş filtrele |
| `get_order_detail` | Ürünler ve fiyatlarla tam sipariş detayı |
| `get_sales_report` | Aylık gelir ve satış istatistikleri |
| `get_top_products` | En çok satan ürünler sıralaması |
| `get_low_stock_products` | Düşük stok uyarısı |

**AI'a sorulabilecek örnek sorular:**

```
"Bu ay en çok sipariş veren 5 müşteriyi listele."
"Stok miktarı 5'in altında olan ürünler hangileri?"
"Haziran 2024 satış raporunu getir."
"İstanbul'daki müşterilerin toplam sipariş tutarı nedir?"
"İptal edilen siparişlerin oranı nedir?"
```

---

### 02-LogAnalysisServer

**Senaryo:** *AI, production log dosyalarını analiz eder ve hataları tespit eder.*

- **Transport:** stdio (yerel process)
- **Teknoloji:** Düz dosya okuma, regex tabanlı analiz, `SampleLogs/app-2024.log`

**Mevcut Araçlar:**

| Araç | Açıklama |
|------|----------|
| `get_recent_logs` | Son N satır log, isteğe bağlı seviye filtresi |
| `search_logs` | Tam metin / regex arama + tarih filtresi |
| `get_error_summary` | Hata grupları ve tekrar sayıları |
| `get_stack_traces` | Çıkarılan stack trace blokları |
| `get_log_statistics` | Seviye dağılımı ve saatlik istatistik |
| `get_http_performance_summary` | Endpoint bazında yanıt süresi özeti |

**AI'a sorulabilecek örnek sorular:**

```
"Son 1 saatte kaç hata oluştu?"
"Tüm veritabanı bağlantı hatalarını ve zaman damgalarını listele."
"En sık tekrarlanan hata mesajı hangisi?"
"Saatlik hata dağılımını göster."
"En yavaş HTTP endpoint hangisi?"
```

---

### 03-ExternalApiServer

**Senaryo:** *AI, harici bir REST API çağırır ve CSV verileriyle çalışır.*

- **Transport:** HTTP — `http://localhost:3001/mcp`
- **Teknoloji:** ASP.NET Core, Open-Meteo API (ücretsiz, anahtar gerekmez), CsvHelper

**Mevcut Araçlar:**

| Araç | Açıklama |
|------|----------|
| `get_current_weather` | Open-Meteo API üzerinden anlık hava durumu |
| `get_weather_forecast` | 1–7 günlük hava tahmini |
| `read_csv_report` | CSV dosyasını oku ve özetle |
| `filter_csv` | CSV satırlarını sütun değerine göre filtrele |
| `get_csv_column_stats` | Sayısal sütun istatistikleri (gruplu) |
| `export_to_csv` | AI verisini CSV dosyasına aktar |

**AI'a sorulabilecek örnek sorular:**

```
"İstanbul'un anlık hava durumunu getir."
"Ankara ve İzmir'in 5 günlük hava tahminini karşılaştır."
"Mühendislik departmanındaki tüm çalışanları listele."
"Departmana göre maaş istatistiklerini hesapla."
"En fazla çalışanı olan şehir hangisi?"
```

---

## Mimari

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
│  01-DatabaseMCP    │           │   03-ExternalApiServer    │
│  02-LogAnalysis    │           │   (ASP.NET Core :3001)    │
│  (Console App)     │           │                           │
└─────────┬──────────┘           └────────────┬──────────────┘
          │                                   │
  ┌───────▼──────┐              ┌─────────────┴──────────┐
  │  EF Core DB  │              │  Open-Meteo API        │
  │  Log Dosyaları│             │  CSV Dosyaları         │
  └──────────────┘              └────────────────────────┘
```

### İstek Akışı

1. Kullanıcı AI'a sorar: *"Bu ay en çok sipariş veren 5 müşteriyi listele."*
2. AI, MCP sunucusundan kullanılabilir araçları sorgular (`tools/list`)
3. AI hangi aracı çağıracağına karar verir: `get_top_customers`
4. AI, parametrelerle aracı çağırır (`tools/call`)
5. MCP sunucu aracı çalıştırır (EF Core sorgusu)
6. Sonuç AI'a döner
7. AI sonucu yorumlar ve doğal dilde yanıt üretir

---

## Başlarken

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Cursor IDE](https://www.cursor.com) (veya MCP destekli herhangi bir istemci)

### Klonla ve Derle

```bash
git clone https://github.com/UndergroundTrainings/UT.MCP.git
cd UT.MCP
dotnet build UT.MCP.slnx
```

### Sunucuları Ayrı Ayrı Çalıştır

```bash
# stdio sunucular — MCP istemcisi tarafından otomatik başlatılır
cd 01-DatabaseMCP && dotnet run
cd 02-LogAnalysisServer && dotnet run

# HTTP sunucu — istemci bağlanmadan önce çalışıyor olmalı
cd 03-ExternalApiServer && dotnet run
# http://localhost:3001 adresinde dinler
# MCP endpoint: http://localhost:3001/mcp
```

---

## Cursor Entegrasyonu

MCP sunucularını Cursor'da `mcp.json` dosyası ile yapılandırın.

**Dosya konumu:**

| İşletim Sistemi | Yol |
|-----------------|-----|
| Windows | `%APPDATA%\Cursor\User\globalStorage\cursor.cursor\mcp.json` |
| macOS | `~/Library/Application Support/Cursor/User/mcp.json` |
| Linux | `~/.config/Cursor/User/mcp.json` |

> **Cursor Ayarları → MCP → "Add new MCP Server"** üzerinden de yapılandırabilirsiniz.

**Tam yapılandırma (üç sunucu birden):**

```json
{
  "mcpServers": {
    "shop-database": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/UT.MCP/01-DatabaseMCP"
      ]
    },
    "log-analyzer": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:/Projects/UndergroundTrainings/UT.MCP/02-LogAnalysisServer"
      ]
    },
    "external-api": {
      "url": "http://localhost:3001/mcp"
    }
  }
}
```

> **Not:** `external-api` için `03-ExternalApiServer`'ı önce `dotnet run` ile başlatmanız gerekir.

**Doğrulama:** Cursor'da `Ctrl+Shift+P` → `MCP: List Tools` ile sunucuların bağlandığını ve araçların görünür olduğunu doğrulayın.

---

## Teknoloji Yığını

| Katman | Teknoloji |
|--------|-----------|
| Çalışma Zamanı | .NET 10 |
| MCP (stdio) | `ModelContextProtocol` 1.4.0 |
| MCP (HTTP) | `ModelContextProtocol.AspNetCore` 1.4.0 |
| Veritabanı ORM | EF Core 10 (InMemory) |
| Web sunucu | ASP.NET Core |
| CSV işleme | CsvHelper 33 |
| Harici veri | Open-Meteo API (ücretsiz, anahtar gerekmez) |
| Host / DI | `Microsoft.Extensions.Hosting` |

---

*Underground Trainings — MCP .NET Eğitim Serisi*
