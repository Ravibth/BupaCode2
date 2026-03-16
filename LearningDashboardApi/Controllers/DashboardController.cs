using LearningDashboardApi.Models;
using LearningDashboardApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LearningDashboardApi.Controllers;

/// <summary>
/// Aggregates learner profile, CMS content, and personalized course recommendations for the dashboard.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Route("api/v1/dashboard")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly ILearnerProfileService _learnerProfileService;
    private readonly ILearningEventsService _learningEventsService;
    private readonly ICmsContentService _cmsContentService;
    private readonly IRecommendationService _recommendationService;
    private readonly IMemoryCache _cache;

    public DashboardController(
        ILearnerProfileService learnerProfileService,
        ILearningEventsService learningEventsService,
        ICmsContentService cmsContentService,
        IRecommendationService recommendationService,
        IMemoryCache cache)
    {
        _learnerProfileService = learnerProfileService;
        _learningEventsService = learningEventsService;
        _cmsContentService = cmsContentService;
        _recommendationService = recommendationService;
        _cache = cache;
    }

    /// <summary>
    /// Returns the personalized dashboard for a learner: profile, CMS content, recent events, and top 5 course recommendations.
    /// </summary>
    /// <param name="learnerId">The learner identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Aggregated dashboard with metadata (correlationId, fromCache, errors).</returns>
    /// <response code="200">Dashboard data (may be partial if some dependencies failed).</response>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardResponse>> GetDashboard(
        [FromQuery] string learnerId,
        CancellationToken cancellationToken)
    {
        var correlationId = Request.Headers.TryGetValue("X-Correlation-Id", out var existing)
            && !string.IsNullOrWhiteSpace(existing.ToString())
            ? existing.ToString()
            : Guid.NewGuid().ToString("N");

        Response.Headers["X-Correlation-Id"] = correlationId;

        var cacheKey = $"dashboard:{learnerId}";
        if (_cache.TryGetValue<DashboardResponse>(cacheKey, out var cachedResponse) && cachedResponse is not null)
        {
            cachedResponse.Metadata.CorrelationId = correlationId;
            cachedResponse.Metadata.FromCache = true;
            return Ok(cachedResponse);
        }

        var metadata = new DashboardMetadata
        {
            CorrelationId = correlationId,
            FromCache = false
        };

        LearnerProfile? learner = null;
        List<LearningEvent> events = [];
        CmsDashboardResponse? cms = null;
        List<CourseRecommendation> recommendations = [];

        // Phase 1: fetch profile and events in parallel to reduce latency
        var profileTask = _learnerProfileService.GetLearnerAsync(learnerId, cancellationToken);
        var eventsTask = _learningEventsService.GetRecentEventsAsync(learnerId, 20, cancellationToken);
        await Task.WhenAll(profileTask, eventsTask);

        try
        {
            learner = await profileTask;
            if (learner is null)
            {
                metadata.Errors.Add("Learner profile not found.");
            }
        }
        catch (Exception ex)
        {
            metadata.Errors.Add($"LearnerProfileService failed: {ex.Message}");
        }

        try
        {
            var recent = await eventsTask;
            events = recent.ToList();
        }
        catch (Exception ex)
        {
            metadata.Errors.Add($"LearningEventsService failed: {ex.Message}");
        }

        if (learner is not null)
        {
            // Phase 2: fetch CMS and recommendations in parallel
            var cmsTask = _cmsContentService.GetDashboardContentAsync(learner.Segment, cancellationToken);
            var recsTask = _recommendationService.GetRecommendationsAsync(learner, events, cancellationToken);
            await Task.WhenAll(cmsTask, recsTask);

            try
            {
                cms = await cmsTask;
                if (cms is null)
                {
                    cms = GetDefaultCmsContent();
                }
            }
            catch (Exception ex)
            {
                metadata.Errors.Add($"CmsContentService failed: {ex.Message}");
                cms = GetDefaultCmsContent();
            }

            try
            {
                var recs = await recsTask;
                recommendations = recs.ToList();
            }
            catch (Exception ex)
            {
                metadata.Errors.Add($"RecommendationService failed: {ex.Message}");
            }
        }

        var response = new DashboardResponse
        {
            Profile = learner,
            RecentEvents = events,
            Cms = cms,
            Recommendations = recommendations,
            Metadata = metadata
        };

        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
        };
        _cache.Set(cacheKey, response, cacheOptions);

        return Ok(response);
    }

    /// <summary>
    /// Fallback CMS content when the CMS service fails (resilience rule: do not fail entire request).
    /// </summary>
    private static CmsDashboardResponse GetDefaultCmsContent()
    {
        return new CmsDashboardResponse
        {
            Banner = new CmsBanner
            {
                Title = "Welcome",
                Message = "Content is temporarily unavailable. Please try again later."
            },
            Blocks =
            [
                new CmsContentBlock
                {
                    Id = "default-1",
                    Heading = "Continue Learning",
                    Body = "Explore recommended courses below.",
                    Segment = "DEFAULT"
                }
            ]
        };
    }
}
