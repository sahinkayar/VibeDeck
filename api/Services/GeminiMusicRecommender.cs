using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using VibeDeck.Api.Models;

namespace VibeDeck.Api.Services;

public interface IGeminiMusicRecommender
{
    Task<(List<TrackRecommendation> Tracks, bool UsedFallback, string? FallbackReason)> RecommendAsync(
        string prompt,
        IReadOnlyCollection<string>? excludeTracks,
        CancellationToken cancellationToken = default);
}

public sealed class GeminiMusicRecommender : IGeminiMusicRecommender
{
    private const string ActiveModelCacheKey = "gemini:active_model";
    private static readonly TimeSpan ActiveModelCacheDuration = TimeSpan.FromHours(6);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GeminiMusicRecommender> _logger;

    public GeminiMusicRecommender(
        HttpClient httpClient,
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<GeminiMusicRecommender> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _cache = cache;
        _logger = logger;
    }

    public async Task<(List<TrackRecommendation> Tracks, bool UsedFallback, string? FallbackReason)> RecommendAsync(
        string prompt,
        IReadOnlyCollection<string>? excludeTracks,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogInformation("Gemini API key is not configured; using curated fallback recommendations.");
            return (GetFallbackRecommendations(prompt, excludeTracks), true, "Gemini API key tanımlı değil.");
        }

        var configuredModel = _configuration["Gemini:Model"] ?? Environment.GetEnvironmentVariable("GEMINI_MODEL");
        var cachedModel = _cache.Get<string>(ActiveModelCacheKey);
        var candidateModels = new List<string>();
        foreach (var m in new[] { cachedModel, configuredModel, "gemini-2.5-flash", "gemini-2.5-flash-lite", "gemini-2.0-flash" })
        {
            if (!string.IsNullOrWhiteSpace(m) &&
                !IsExcludedModel(m) &&
                !candidateModels.Contains(m, StringComparer.OrdinalIgnoreCase))
            {
                candidateModels.Add(m);
            }
        }

        var excludedText = excludeTracks is { Count: > 0 }
            ? $"Do NOT suggest any of these previously shown tracks: {string.Join(", ", excludeTracks)}."
            : string.Empty;

        var systemInstruction =
            "You are a music curator. Return exactly 4 real, well-known or fitting songs matching the user's mood, activity, or genre prompt. " +
            "Respond ONLY with a valid JSON array of objects, each having keys: \"artist\", \"title\", \"reason\" (a short 4-8 word Turkish phrase explaining why it fits). " +
            excludedText;

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[]
                    {
                        new { text = $"{systemInstruction}\n\nUser prompt: {prompt}" }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 1.0,
                responseMimeType = "application/json"
            }
        };

        string? lastError = null;

        foreach (var model in candidateModels)
        {
            var (tracks, error, isNotFound) = await TryCallModelAsync(model, apiKey, payload, cancellationToken);
            if (tracks is { Count: > 0 })
            {
                _cache.Set(ActiveModelCacheKey, model, ActiveModelCacheDuration);
                return (tracks, false, null);
            }

            if (isNotFound && string.Equals(model, cachedModel, StringComparison.OrdinalIgnoreCase))
            {
                _cache.Remove(ActiveModelCacheKey);
            }

            lastError = error;
            if (!isNotFound)
            {
                break;
            }
        }

        // If all static model names returned 404, query available models for this API key dynamically.
        var discoveredModel = await DiscoverAvailableFlashModelAsync(apiKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(discoveredModel) &&
            !candidateModels.Contains(discoveredModel, StringComparer.OrdinalIgnoreCase))
        {
            var (tracks, error, _) = await TryCallModelAsync(discoveredModel, apiKey, payload, cancellationToken);
            if (tracks is { Count: > 0 })
            {
                _cache.Set(ActiveModelCacheKey, discoveredModel, ActiveModelCacheDuration);
                return (tracks, false, null);
            }

            lastError = error;
        }

        return (GetFallbackRecommendations(prompt, excludeTracks), true, lastError ?? "Gemini API yanıt vermedi.");
    }

    private async Task<(List<TrackRecommendation>? Tracks, string? Error, bool IsNotFound)> TryCallModelAsync(
        string model,
        string apiKey,
        object payload,
        CancellationToken cancellationToken)
    {
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(endpoint, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                var shortMessage = ExtractGoogleError(body) ?? $"HTTP {(int)response.StatusCode}";
                _logger.LogWarning("Gemini model {Model} failed ({Status}): {Message}", model, (int)response.StatusCode, shortMessage);
                return (null, $"{model}: {shortMessage}", response.StatusCode == HttpStatusCode.NotFound);
            }

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            var rawText = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (!string.IsNullOrWhiteSpace(rawText))
            {
                var cleaned = rawText.Trim();
                if (cleaned.StartsWith("```", StringComparison.Ordinal))
                {
                    var firstNewline = cleaned.IndexOf('\n');
                    var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
                    if (firstNewline > 0 && lastFence > firstNewline)
                    {
                        cleaned = cleaned[(firstNewline + 1)..lastFence].Trim();
                    }
                }

                var parsed = JsonSerializer.Deserialize<List<TrackRecommendation>>(cleaned, JsonOptions);
                if (parsed is { Count: > 0 })
                {
                    return (parsed.Take(4).ToList(), null, false);
                }
            }

            return (null, $"{model}: Boş veya geçersiz JSON yanıtı.", false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini API call threw for model {Model}", model);
            return (null, $"{model}: {ex.Message}", false);
        }
    }

    private async Task<string?> DiscoverAvailableFlashModelAsync(string apiKey, CancellationToken cancellationToken)
    {
        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models?key={Uri.EscapeDataString(apiKey)}";
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            if (!doc.RootElement.TryGetProperty("models", out var models))
            {
                return null;
            }

            string? stableFlashModel = null;
            string? previewFlashModel = null;
            string? firstGenerateModel = null;
            foreach (var modelEl in models.EnumerateArray())
            {
                if (!modelEl.TryGetProperty("supportedGenerationMethods", out var methods))
                {
                    continue;
                }

                var supportsGenerate = methods.EnumerateArray()
                    .Any(m => string.Equals(m.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase));

                if (!supportsGenerate)
                {
                    continue;
                }

                var fullName = modelEl.GetProperty("name").GetString();
                if (string.IsNullOrWhiteSpace(fullName))
                {
                    continue;
                }

                var shortName = fullName.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                    ? fullName["models/".Length..]
                    : fullName;

                if (IsExcludedModel(shortName))
                {
                    continue;
                }

                firstGenerateModel ??= shortName;
                if (shortName.Contains("flash", StringComparison.OrdinalIgnoreCase))
                {
                    var isPreview = shortName.Contains("preview", StringComparison.OrdinalIgnoreCase) ||
                                    shortName.Contains("exp", StringComparison.OrdinalIgnoreCase);

                    if (!isPreview && stableFlashModel is null)
                    {
                        stableFlashModel = shortName;
                    }
                    else if (isPreview && previewFlashModel is null)
                    {
                        previewFlashModel = shortName;
                    }
                }
            }

            return stableFlashModel ?? previewFlashModel ?? firstGenerateModel;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsExcludedModel(string modelName)
    {
        string[] excludedTokens = ["tts", "image", "audio", "embedding", "robotics", "computer-use", "live", "transcribe"];
        return excludedTokens.Any(token => modelName.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ExtractGoogleError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString();
            }
        }
        catch
        {
            /* ignore */
        }

        return null;
    }

    private static List<TrackRecommendation> GetFallbackRecommendations(
        string prompt,
        IReadOnlyCollection<string>? excludeTracks)
    {
        var pool = SelectPoolByPrompt(prompt);
        var excluded = excludeTracks is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(excludeTracks, StringComparer.OrdinalIgnoreCase);

        var filtered = pool
            .Where(t => !excluded.Contains($"{t.Artist} - {t.Title}"))
            .ToList();

        if (filtered.Count < 4)
        {
            filtered = pool.OrderBy(_ => Random.Shared.Next()).ToList();
        }
        else
        {
            filtered = filtered.OrderBy(_ => Random.Shared.Next()).ToList();
        }

        return filtered.Take(4).ToList();
    }

    private static List<TrackRecommendation> SelectPoolByPrompt(string prompt)
    {
        var lower = prompt.ToLowerInvariant();

        if (lower.Contains("gece") || lower.Contains("araba") || lower.Contains("synth") || lower.Contains("night"))
        {
            return
            [
                new("The Weeknd", "Blinding Lights", "Gece sürüşü için yüksek tempolu synth"),
                new("Kavinsky", "Nightcall", "Karanlık asfalt ve neon atmosferi"),
                new("Daft Punk", "Instant Crush", "Melankolik ve akıcı gece ritmi"),
                new("Tame Impala", "The Less I Know The Better", "Hipnotik bas hattı ve akıcı groove"),
                new("M83", "Midnight City", "Şehir ışıklarına yakışan epik synth"),
                new("Cigarettes After Sex", "Apocalypse", "Sakin ve derin gece ruhu"),
                new("Depeche Mode", "Enjoy the Silence", "Zamansız elektronik gece klasiği"),
                new("Arctic Monkeys", "Do I Wanna Know?", "Ağır ve karizmatik gece temposu")
            ];
        }

        if (lower.Contains("spor") || lower.Contains("gym") || lower.Contains("koş") || lower.Contains("enerji") || lower.Contains("rap"))
        {
            return
            [
                new("Eminem", "Till I Collapse", "Antrenmanda limiti zorlayan enerji"),
                new("Kanye West", "POWER", "Yüksek özgüven ve sert ritim"),
                new("Travis Scott", "SICKO MODE", "Patlayıcı beat geçişleri ve tempo"),
                new("Ceza", "Holocaust", "Nefessiz flow ve yüksek adrenalin"),
                new("Ezhel", "Geceler", "Sert baslar ve akıcı Türkçe rap"),
                new("Linkin Park", "Faint", "Hızlı tempo ve yüksek patlama"),
                new("Drake", "Nonstop", "Ağır bas ile odaklanmayı korur"),
                new("Motive", "10MG", "Modern trap enerjisi ve sert kick")
            ];
        }

        return
        [
            new("Duman", "Senden Daha Güzel", "Sıcak gitarlar ve zamansız enerji"),
            new("Mor ve Ötesi", "Bir Derdim Var", "Derin sözler ve güçlü atmosfer"),
            new("Madrigal", "Seni Dert Etmeler", "Modern indie ve akıcı melodi"),
            new("Büyük Ev Ablukada", "Güneş Yerinde", "Özgün synth ve rahatlatıcı ritim"),
            new("Tame Impala", "Borderline", "Yumuşak groove ve renkli prodüksiyon"),
            new("Billie Eilish", "BIRDS OF A FEATHER", "Hafif, sıcak ve akılda kalıcı"),
            new("Gorillaz", "Feel Good Inc.", "Efsanevi bas ve farklı karakter"),
            new("Coldplay", "Viva La Vida", "Yükselten ve geniş hissettiren melodi")
        ];
    }
}
