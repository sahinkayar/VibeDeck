using Microsoft.AspNetCore.Mvc;
using VibeDeck.Api.Models;
using VibeDeck.Api.Services;

namespace VibeDeck.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DiscoverController : ControllerBase
{
    private readonly IGeminiMusicRecommender _recommender;
    private readonly IItunesSearchService _itunes;
    private readonly IRerollQuotaService _quota;

    public DiscoverController(
        IGeminiMusicRecommender recommender,
        IItunesSearchService itunes,
        IRerollQuotaService quota)
    {
        _recommender = recommender;
        _itunes = itunes;
        _quota = quota;
    }

    [HttpGet("quota")]
    public ActionResult<QuotaStatusResponse> GetQuota()
    {
        var clientId = ResolveClientId();
        return Ok(_quota.GetStatus(clientId));
    }

    [HttpPost]
    public async Task<ActionResult<DiscoverResponse>> Discover(
        [FromBody] DiscoverRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return BadRequest(new { message = "Lütfen nasıl bir müzik istediğini yaz." });
        }

        var clientId = ResolveClientId();
        var quota = _quota.GetStatus(clientId);
        return await BuildDeckResponse(request, quota, cancellationToken);
    }

    [HttpPost("reroll")]
    public async Task<ActionResult<DiscoverResponse>> Reroll(
        [FromBody] DiscoverRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return BadRequest(new { message = "Lütfen nasıl bir müzik istediğini yaz." });
        }

        var clientId = ResolveClientId();
        var (allowed, quota) = _quota.TryConsumeReroll(clientId);

        if (!allowed)
        {
            return StatusCode(StatusCodes.Status402PaymentRequired, new
            {
                code = "REROLL_LIMIT_REACHED",
                message = "Ücretsiz 3 reroll hakkın doldu. Sınırsız keşif için Pro plana geç!",
                quota
            });
        }

        return await BuildDeckResponse(request, quota, cancellationToken);
    }

    [HttpPost("upgrade")]
    public ActionResult<QuotaStatusResponse> UpgradeToPro()
    {
        var clientId = ResolveClientId();
        return Ok(_quota.UpgradeToPro(clientId));
    }

    [HttpPost("reset-quota")]
    public ActionResult<QuotaStatusResponse> ResetQuota()
    {
        var clientId = ResolveClientId();
        return Ok(_quota.ResetQuota(clientId));
    }

    private async Task<ActionResult<DiscoverResponse>> BuildDeckResponse(
        DiscoverRequest request,
        QuotaStatusResponse quota,
        CancellationToken cancellationToken)
    {
        var (recommendations, usedFallback, fallbackReason) = await _recommender.RecommendAsync(
            request.Prompt.Trim(),
            request.ExcludeTracks,
            cancellationToken);

        var cards = await Task.WhenAll(
            recommendations.Select(r => _itunes.EnrichTrackAsync(r, cancellationToken)));

        return Ok(new DiscoverResponse(
            cards.ToList(),
            quota.RemainingRerolls,
            quota.MaxFreeRerolls,
            quota.IsPro,
            usedFallback,
            fallbackReason));
    }

    private string ResolveClientId()
    {
        if (Request.Headers.TryGetValue("X-Client-Id", out var headerValue) &&
            !string.IsNullOrWhiteSpace(headerValue))
        {
            return headerValue.ToString().Trim();
        }

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    }
}
