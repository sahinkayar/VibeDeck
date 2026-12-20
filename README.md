# VibeDeck — AI Müzik Kartları

Kullanıcının ruh halini veya senaryosunu (prompt) alıp **Gemini AI** ile 4 şarkı seçen, **iTunes Search API** üzerinden gerçek kapak görselleri ve 30 saniyelik önizleme seslerini çeken ve bunları **desteden dağıtır gibi** animasyonlu kartlarla sunan müzik keşif uygulaması.

## Özellikler

- **Prompt Bazlı Keşif:** *"Gece arabada giderken dinlemelik synthwave"* gibi doğal dil promptları ve hazır vibe etiketleri.
- **Kart Dağıtma Animasyonu:** `framer-motion` ile sıralı (`stagger`) ve yaylı (`spring`) kart açılış / çıkış efektleri.
- **Gerçek Kapak & 30 sn Önizleme:** iTunes Search API ile `600x600bb` kapak görselleri, tek tıkla 30 saniyelik ses önizlemesi ve dış dinleme bağlantısı (`IMemoryCache` önbellekli).
- **Gemini AI + Akıllı Yedek:** `Gemini:ApiKey` / `GEMINI_API_KEY` üzerinden öneri üretir. Sabit model adları 404 dönerse `/v1beta/models` listesinden aktif bir `flash` modelini otomatik seçer; anahtar yoksa veya API hata verirse demo havuzuyla çalışmaya devam eder ve hata sebebini arayüzde gösterir.
- **Reroll & Paywall Sistemi:** `X-Client-Id` (veya IP) bazlı **3 ücretsiz reroll** hakkı. Hak bitince `402 Payment Required` döner ve Pro yükseltme modalı açılır.

## Teknoloji Yığını

| Katman | Teknolojiler |
| --- | --- |
| **Backend (`api/`)** | ASP.NET Core Web API (.NET 10), Docker, Gemini API, iTunes Search API, `IMemoryCache` |
| **Frontend (`web/`)** | React 19, TypeScript, Vite, Tailwind CSS v4, Framer Motion, Lucide React |
| **Deploy** | Render (Backend / Docker), Netlify (Frontend) |

## Proje Yapısı

```text
VibeDeck/
├── api/
│   ├── Controllers/DiscoverController.cs
│   ├── Models/DiscoverModels.cs
│   ├── Services/
│   │   ├── GeminiMusicRecommender.cs
│   │   ├── ItunesSearchService.cs
│   │   └── RerollQuotaService.cs
│   ├── Dockerfile
│   ├── Program.cs
│   ├── appsettings.json
│   └── VibeDeck.Api.csproj
└── web/
    ├── src/
    │   ├── components/
    │   │   ├── MusicCard.tsx
    │   │   └── PaywallModal.tsx
    │   ├── api.ts
    │   ├── App.tsx
    │   ├── types.ts
    │   └── vite-env.d.ts
    ├── netlify.toml
    ├── package.json
    └── vite.config.ts
```

## API Endpointleri

| Metot | Yol | Açıklama |
| --- | --- | --- |
| `GET` | `/health` | Render health check (`{ status: "ok" }`) |
| `GET` | `/api/discover/quota` | Kullanıcının kalan reroll hakkını ve Pro durumunu döner |
| `POST` | `/api/discover` | Prompt'a göre 4 şarkılık ilk desteyi döndürür |
| `POST` | `/api/discover/reroll` | Önceki şarkıları hariç tutarak yeni deste çeker (3 hak sonrası `402`) |
| `POST` | `/api/discover/upgrade` | Demo amaçlı Pro plana geçirir |
| `POST` | `/api/discover/reset-quota` | Demo amaçlı reroll hakkını 3'e sıfırlar |

## Local Kurulum

### 1. Backend (`http://localhost:5080`)

API key'ini GitHub'a gitmemesi için `.gitignore`'da bulunan `api/appsettings.Development.json` dosyasına ekle:

```json
{
  "Gemini": {
    "ApiKey": "BURAYA_GEMINI_API_KEY",
    "Model": "gemini-2.0-flash"
  }
}
```

Ardından API'yi başlat:

```powershell
dotnet run --project api\VibeDeck.Api.csproj
```

### 2. Frontend (`http://localhost:5173`)

```powershell
cd web
npm install
npm run dev
```

Localde `VITE_API_URL` tanımlı değilken `web/vite.config.ts` içindeki proxy `/api` isteklerini otomatik olarak `http://localhost:5080` adresine yönlendirir.

## Yayınlama (Render + Netlify)

### Render (Backend)
- **Root Directory:** `api`
- **Runtime:** `Docker`
- **Health Check Path:** `/health`
- **Environment Variables:**
  - `Gemini__ApiKey` = *(Google AI Studio API key)*
  - `CORS_ORIGINS` = `https://senin-siten.netlify.app` *(birden fazlaysa virgülle ayır)*

### Netlify (Frontend)
- **Base directory:** `web`
- **Build command:** `npm run build`
- **Publish directory:** `dist`
- **Environment Variables:**
  - `VITE_API_URL` = `https://vibedeck-18uw.onrender.com` *(sondaki `/` olmadan)*

## Notlar

- Reroll kotaları şu an `InMemoryRerollQuotaService` ile RAM'de tutulur; sunucu yeniden başladığında veya Render Free plan uyuyup uyandığında sayaçlar sıfırlanır. Kalıcı kullanıcı takibi için EF Core + PostgreSQL/SQLite ile değiştirilebilir.
