using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using VibeDeck.Api.Models;

namespace VibeDeck.Api.Services;

public interface IItunesSearchService
{
    Task<TrackCardDto> EnrichTrackAsync(TrackRecommendation recommendation, CancellationToken cancellationToken = default);
}

public sealed class ItunesSearchService : IItunesSearchService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ItunesSearchService> _logger;

    public ItunesSearchService(
        HttpClient httpClient,
        IMemoryCache cache,
        ILogger<ItunesSearchService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
    }

    public async Task<TrackCardDto> EnrichTrackAsync(
        TrackRecommendation recommendation,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"itunes:{recommendation.Artist}:{recommendation.Title}".ToLowerInvariant();
        if (_cache.TryGetValue(cacheKey, out TrackCardDto? cached) && cached is not null)
        {
            return cached with { VibeReason = recommendation.Reason };
        }

        var query = Uri.EscapeDataString($"{recommendation.Artist} {recommendation.Title}");
        var url = $"https://itunes.apple.com/search?term={query}&media=music&entity=song&limit=1";

        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);

            var results = doc.RootElement.GetProperty("results");
            if (results.GetArrayLength() > 0)
            {
                var item = results[0];
                var trackId = item.TryGetProperty("trackId", out var idEl)
                    ? idEl.GetInt64().ToString()
                    : Guid.NewGuid().ToString("N");

                var title = item.TryGetProperty("trackName", out var titleEl)
                    ? titleEl.GetString() ?? recommendation.Title
                    : recommendation.Title;

                var artist = item.TryGetProperty("artistName", out var artistEl)
                    ? artistEl.GetString() ?? recommendation.Artist
                    : recommendation.Artist;

                var album = item.TryGetProperty("collectionName", out var albumEl)
                    ? albumEl.GetString() ?? string.Empty
                    : string.Empty;

                var rawArtwork = item.TryGetProperty("artworkUrl100", out var artEl)
                    ? artEl.GetString() ?? string.Empty
                    : string.Empty;

                var artworkUrl = string.IsNullOrWhiteSpace(rawArtwork)
                    ? string.Empty
                    : rawArtwork.Replace("100x100bb", "600x600bb");

                var previewUrl = item.TryGetProperty("previewUrl", out var previewEl)
                    ? previewEl.GetString()
                    : null;

                var externalUrl = item.TryGetProperty("trackViewUrl", out var viewEl)
                    ? viewEl.GetString()
                    : null;

                int? durationMs = item.TryGetProperty("trackTimeMillis", out var durEl)
                    ? durEl.GetInt32()
                    : null;

                var card = new TrackCardDto(
                    trackId,
                    title,
                    artist,
                    album,
                    artworkUrl,
                    previewUrl,
                    externalUrl,
                    recommendation.Reason,
                    durationMs);

                _cache.Set(cacheKey, card, TimeSpan.FromHours(1));
                return card;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "iTunes Search lookup failed for {Artist} - {Title}", recommendation.Artist, recommendation.Title);
        }

        return new TrackCardDto(
            Guid.NewGuid().ToString("N"),
            recommendation.Title,
            recommendation.Artist,
            "Tekli",
            string.Empty,
            null,
            null,
            recommendation.Reason,
            null);
    }
}
