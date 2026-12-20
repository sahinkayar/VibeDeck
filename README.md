# VibeDeck — AI Music Cards

An AI-powered music discovery app that takes a mood or scenario prompt, asks **Gemini AI** to curate 4 matching songs, enriches them with high-resolution album artwork and 30-second audio previews via the **iTunes Search API**, and deals them onto the screen with card-dealing animations.

## Live Demo
https://vibedecker.netlify.app/

#ScreenShots
<img width="1920" height="872" alt="Ekran görüntüsü 2026-12-20 191604" src="https://github.com/user-attachments/assets/181ef8e2-0607-4f08-98f5-88847978334a" />


## Features

- **Prompt-Based Discovery:** Natural-language mood/activity prompts (plus quick-pick vibe chips).
- **Card-Dealing Animations:** Staggered spring animations powered by `framer-motion` when dealing and rerolling decks.
- **Real Artwork & 30s Previews:** Fetches `600x600bb` album covers, 30-second audio preview clips, and external listening links from the iTunes Search API (cached via `IMemoryCache`).
- **Gemini AI with Smart Fallback:** Uses `Gemini:ApiKey` / `GEMINI_API_KEY`. If the configured model names return `404`, it dynamically queries `/v1beta/models` for an active `flash` model. If no key is set or the API fails, it falls back to a curated demo pool and surfaces the exact error reason in the UI.
- **Reroll & Paywall Flow:** Tracks **3 free rerolls** per client (`X-Client-Id` header or IP). Returns `402 Payment Required` when exhausted and opens a Pro upgrade modal (demo).

## Tech Stack

| Layer | Technologies |
| --- | --- |
| **Backend (`api/`)** | ASP.NET Core Web API (.NET 10), Docker, Gemini API, iTunes Search API, `IMemoryCache` |
| **Frontend (`web/`)** | React 19, TypeScript, Vite, Tailwind CSS v4, Framer Motion, Lucide React |
| **Deployment** | Render (Backend / Docker), Netlify (Frontend) |

## Project Structure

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

## API Endpoints

| Method | Path | Description |
| --- | --- | --- |
| `GET` | `/health` | Render health check (`{ status: "ok" }`) |
| `GET` | `/api/discover/quota` | Returns remaining reroll quota and Pro status |
| `POST` | `/api/discover` | Deals an initial 4-card deck for a prompt |
| `POST` | `/api/discover/reroll` | Deals a fresh deck excluding previous tracks (`402` after 3 free rerolls) |
| `POST` | `/api/discover/upgrade` | Upgrades the client to Pro (demo) |
| `POST` | `/api/discover/reset-quota` | Resets the client's reroll quota back to 3 (demo) |

## Local Setup

### 1. Backend (`http://localhost:5080`)

Add your Gemini API key to `api/appsettings.Development.json` (gitignored so it never gets committed):

```json
{
  "Gemini": {
    "ApiKey": "YOUR_GEMINI_API_KEY",
    "Model": "gemini-2.0-flash"
  }
}
```

Then start the API:

```powershell
dotnet run --project api\VibeDeck.Api.csproj
```

### 2. Frontend (`http://localhost:5173`)

```powershell
cd web
npm install
npm run dev
```

When `VITE_API_URL` is unset locally, `web/vite.config.ts` proxies `/api` requests directly to `http://localhost:5080`.

## Deployment (Render + Netlify)

### Render (Backend)
- **Root Directory:** `api`
- **Runtime:** `Docker`
- **Health Check Path:** `/health`
- **Environment Variables:**
  - `Gemini__ApiKey` = *(your Google AI Studio API key)*
  - `CORS_ORIGINS` = `https://your-site.netlify.app` *(comma-separated for multiple origins)*

### Netlify (Frontend)
- **Base directory:** `web`
- **Build command:** `npm run build`
- **Publish directory:** `dist`
- **Environment Variables:**
  - `VITE_API_URL` = `https://vibedeck-18uw.onrender.com` *(without trailing `/`)*

## Notes

- Reroll quotas are currently stored in memory via `InMemoryRerollQuotaService`, so counters reset on server restart (or when a Render Free instance wakes from sleep). Swap it with EF Core + PostgreSQL/SQLite for persistent user accounts.
