using LearningDashboardApi.Models;
using LearningDashboardApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LearningDashboardApi.Controllers;

/// <summary>
/// Stub endpoint for CMS dashboard content (Sitecore-aligned simulation): banner + content blocks by segment.
/// </summary>
[ApiController]
[Route("api/v1/cms")]
[Produces("application/json")]
public class CmsController : ControllerBase
{
    private readonly ICmsContentService _cmsContentService;

    public CmsController(ICmsContentService cmsContentService)
    {
        _cmsContentService = cmsContentService;
    }

    /// <summary>
    /// Get dashboard content by segment: banner and content blocks (FREE or PAID).
    /// </summary>
    /// <param name="segment">Segment: FREE or PAID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Banner and content blocks for the segment.</response>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(CmsDashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CmsDashboardResponse>> GetDashboard(
        [FromQuery] string segment = "FREE",
        CancellationToken cancellationToken = default)
    {
        var segmentEnum = string.Equals(segment, "PAID", StringComparison.OrdinalIgnoreCase)
            ? LearnerSegment.PAID
            : LearnerSegment.FREE;

        var content = await _cmsContentService.GetDashboardContentAsync(segmentEnum, cancellationToken);
        if (content is null)
        {
            return Ok(new CmsDashboardResponse { Banner = null, Blocks = [] });
        }

        return Ok(content);
    }
}
