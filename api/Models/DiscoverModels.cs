namespace VibeDeck.Api.Models;

public sealed record DiscoverRequest(
    string Prompt,
    List<string>? ExcludeTracks = null
);

public sealed record TrackRecommendation(
    string Artist,
    string Title,
    string Reason
);

public sealed record TrackCardDto(
    string Id,
    string Title,
    string Artist,
    string Album,
    string ArtworkUrl,
    string? PreviewUrl,
    string? ExternalUrl,
    string VibeReason,
    int? DurationMs
);

public sealed record QuotaStatusResponse(
    int RemainingRerolls,
    int MaxFreeRerolls,
    bool IsPro
);

public sealed record DiscoverResponse(
    List<TrackCardDto> Cards,
    int RemainingRerolls,
    int MaxFreeRerolls,
    bool IsPro,
    bool UsedFallback,
    string? FallbackReason = null
);
