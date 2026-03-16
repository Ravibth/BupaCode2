using LearningDashboardApi.Models;
using LearningDashboardApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LearningDashboardApi.Controllers;

/// <summary>
/// Stub endpoints for Learner Profile and Learning Events (simulated data inputs for the dashboard aggregator).
/// </summary>
[ApiController]
[Route("api/v1/learners")]
[Produces("application/json")]
public class LearnersController : ControllerBase
{
    private readonly ILearnerProfileService _learnerProfileService;
    private readonly ILearningEventsService _learningEventsService;

    public LearnersController(
        ILearnerProfileService learnerProfileService,
        ILearningEventsService learningEventsService)
    {
        _learnerProfileService = learnerProfileService;
        _learningEventsService = learningEventsService;
    }

    /// <summary>
    /// Get learner profile: grade, segment (FREE/PAID), interests, region.
    /// </summary>
    /// <param name="learnerId">Learner identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Learner profile.</response>
    /// <response code="404">Learner not found.</response>
    [HttpGet("{learnerId}")]
    [ProducesResponseType(typeof(LearnerProfile), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LearnerProfile>> GetLearner(
        string learnerId,
        CancellationToken cancellationToken)
    {
        var profile = await _learnerProfileService.GetLearnerAsync(learnerId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        return Ok(profile);
    }

    /// <summary>
    /// Get last N learning events for a learner (viewed course, completed quiz, searched topic).
    /// </summary>
    /// <param name="learnerId">Learner identifier.</param>
    /// <param name="take">Number of events to return (default 20).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">List of recent events.</response>
    [HttpGet("{learnerId}/events")]
    [ProducesResponseType(typeof(IReadOnlyList<LearningEvent>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LearningEvent>>> GetEvents(
        string learnerId,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        var events = await _learningEventsService.GetRecentEventsAsync(learnerId, take, cancellationToken);
        return Ok(events);
    }
}
