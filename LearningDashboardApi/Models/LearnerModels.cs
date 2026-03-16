using System.Text.Json.Serialization;

namespace LearningDashboardApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LearnerSegment
{
    FREE,
    PAID
}

public sealed class LearnerProfile
{
    public string LearnerId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public LearnerSegment Segment { get; set; }
    public string Region { get; set; } = string.Empty;
    public List<string> Interests { get; set; } = new();
}

public sealed class LearningEvent
{
    public string Type { get; set; } = string.Empty; // viewed_course, completed_quiz, searched_topic
    public string? CourseId { get; set; }
    public string? Tag { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class CmsBanner
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class CmsContentBlock
{
    public string Id { get; set; } = string.Empty;
    public string Heading { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Segment { get; set; } = string.Empty;
}

public sealed class CmsDashboardResponse
{
    public CmsBanner? Banner { get; set; }
    public List<CmsContentBlock> Blocks { get; set; } = new();
}

public sealed class Course
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public bool IsAdvanced { get; set; }
}

public sealed class CourseRecommendation
{
    public string CourseId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public double Score { get; set; }
    public List<string> ReasonTags { get; set; } = new();
}

/// <summary>
/// Observability and resilience metadata for the aggregated dashboard response.
/// </summary>
public sealed class DashboardMetadata
{
    /// <summary>Correlation ID for request tracing (from header or generated).</summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>True if the response was served from cache.</summary>
    public bool FromCache { get; set; }

    /// <summary>Errors from failed dependencies (partial success still returns HTTP 200).</summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Single aggregated dashboard response: learner profile, CMS content blocks, recommendations, and metadata.
/// </summary>
public sealed class DashboardResponse
{
    public LearnerProfile? Profile { get; set; }
    public List<LearningEvent> RecentEvents { get; set; } = new();
    /// <summary>Banner + content blocks (from CMS or default fallback if CMS fails).</summary>
    public CmsDashboardResponse? Cms { get; set; }
    public List<CourseRecommendation> Recommendations { get; set; } = new();
    public DashboardMetadata Metadata { get; set; } = new();
}

