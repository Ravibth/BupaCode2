using LearningDashboardApi.Models;

namespace LearningDashboardApi.Services;

public sealed class InMemoryLearnerProfileService : ILearnerProfileService
{
    private static readonly List<LearnerProfile> Learners =
    [
        new()
        {
            LearnerId = "L1",
            Name = "Alice",
            Grade = "Grade 6",
            Segment = LearnerSegment.PAID,
            Region = "US",
            Interests = ["MATH", "SCIENCE"]
        },
        new()
        {
            LearnerId = "L2",
            Name = "Bob",
            Grade = "Grade 8",
            Segment = LearnerSegment.FREE,
            Region = "IN",
            Interests = ["CODING"]
        }
    ];

    public Task<LearnerProfile?> GetLearnerAsync(string learnerId, CancellationToken cancellationToken)
    {
        var learner = Learners.FirstOrDefault(l => l.LearnerId.Equals(learnerId, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(learner);
    }
}

public sealed class InMemoryLearningEventsService : ILearningEventsService
{
    private static readonly List<LearningEvent> Events =
    [
        new()
        {
            Type = "viewed_course",
            CourseId = "C1",
            OccurredAtUtc = DateTime.UtcNow.AddDays(-1)
        },
        new()
        {
            Type = "searched_topic",
            Tag = "MATH",
            OccurredAtUtc = DateTime.UtcNow.AddHours(-6)
        },
        new()
        {
            Type = "viewed_course",
            CourseId = "C3",
            OccurredAtUtc = DateTime.UtcNow.AddHours(-3)
        },
        new()
        {
            Type = "searched_topic",
            Tag = "CODING",
            OccurredAtUtc = DateTime.UtcNow.AddHours(-2)
        }
    ];

    public Task<IReadOnlyList<LearningEvent>> GetRecentEventsAsync(string learnerId, int take, CancellationToken cancellationToken)
    {
        // For demo purposes we ignore learnerId and return the same set
        var recent = Events
            .OrderByDescending(e => e.OccurredAtUtc)
            .Take(take)
            .ToList();

        return Task.FromResult<IReadOnlyList<LearningEvent>>(recent);
    }
}

public sealed class InMemoryCmsContentService : ICmsContentService
{
    private static readonly CmsDashboardResponse FreeContent = new()
    {
        Banner = new CmsBanner
        {
            Title = "Welcome Free Learner",
            Message = "Upgrade to unlock premium practice sets."
        },
        Blocks =
        [
            new CmsContentBlock
            {
                Id = "free-1",
                Heading = "Start with basics",
                Body = "Recommended foundational courses to build strong concepts.",
                Segment = "FREE"
            }
        ]
    };

    private static readonly CmsDashboardResponse PaidContent = new()
    {
        Banner = new CmsBanner
        {
            Title = "Welcome Back, Premium Learner",
            Message = "Continue your journey with advanced practice modules."
        },
        Blocks =
        [
            new CmsContentBlock
            {
                Id = "paid-1",
                Heading = "Premium Picks",
                Body = "Handpicked advanced courses just for you.",
                Segment = "PAID"
            }
        ]
    };

    public Task<CmsDashboardResponse?> GetDashboardContentAsync(LearnerSegment segment, CancellationToken cancellationToken)
    {
        var response = segment == LearnerSegment.PAID ? PaidContent : FreeContent;
        return Task.FromResult<CmsDashboardResponse?>(response);
    }
}

public sealed class InMemoryCourseCatalogService : ICourseCatalogService
{
    private static readonly List<Course> Courses =
    [
        new()
        {
            Id = "C1",
            Title = "Algebra Basics",
            Tags = ["MATH"],
            IsAdvanced = false
        },
        new()
        {
            Id = "C2",
            Title = "Advanced Geometry",
            Tags = ["MATH"],
            IsAdvanced = true
        },
        new()
        {
            Id = "C3",
            Title = "Introduction to Physics",
            Tags = ["SCIENCE"],
            IsAdvanced = false
        },
        new()
        {
            Id = "C4",
            Title = "Full Stack Coding Bootcamp",
            Tags = ["CODING"],
            IsAdvanced = true
        },
        new()
        {
            Id = "C5",
            Title = "Data Structures in C#",
            Tags = ["CODING"],
            IsAdvanced = true
        },
        new()
        {
            Id = "C6",
            Title = "Science Experiments at Home",
            Tags = ["SCIENCE"],
            IsAdvanced = false
        }
    ];

    public Task<IReadOnlyList<Course>> GetAllCoursesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Course>>(Courses);
    }
}

public sealed class RecommendationService : IRecommendationService
{
    private readonly ICourseCatalogService _catalogService;

    public RecommendationService(ICourseCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public async Task<IReadOnlyList<CourseRecommendation>> GetRecommendationsAsync(
        LearnerProfile learner,
        IReadOnlyList<LearningEvent> recentEvents,
        CancellationToken cancellationToken)
    {
        var courses = await _catalogService.GetAllCoursesAsync(cancellationToken);

        var searchTags = recentEvents
            .Where(e => e.Type == "searched_topic" && !string.IsNullOrWhiteSpace(e.Tag))
            .Select(e => e.Tag!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var viewedCourseIds = recentEvents
            .Where(e => e.Type == "viewed_course" && !string.IsNullOrWhiteSpace(e.CourseId))
            .Select(e => e.CourseId!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var viewedTags = courses
            .Where(c => viewedCourseIds.Contains(c.Id))
            .SelectMany(c => c.Tags)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        const double baseScore = 1.0;
        const double searchedTagBoost = 0.12;
        const double viewedTagBoost = 0.10;
        const double paidAdvancedBoost = 0.05;

        var recommendations = new List<CourseRecommendation>();

        foreach (var course in courses)
        {
            double score = baseScore;
            var reasonTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (course.Tags.Any(t => searchTags.Contains(t)))
            {
                score += searchedTagBoost;
                foreach (var tag in course.Tags.Where(t => searchTags.Contains(t)))
                {
                    reasonTags.Add($"searched:{tag}");
                }
            }

            if (course.Tags.Any(t => viewedTags.Contains(t)))
            {
                score += viewedTagBoost;
                foreach (var tag in course.Tags.Where(t => viewedTags.Contains(t)))
                {
                    reasonTags.Add($"viewed:{tag}");
                }
            }

            if (learner.Segment == LearnerSegment.PAID && course.IsAdvanced)
            {
                score += paidAdvancedBoost;
                reasonTags.Add("premium_advanced");
            }

            recommendations.Add(new CourseRecommendation
            {
                CourseId = course.Id,
                Title = course.Title,
                Score = Math.Round(score, 2),
                ReasonTags = reasonTags.ToList()
            });
        }

        return recommendations
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Title)
            .Take(5)
            .ToList();
    }
}

