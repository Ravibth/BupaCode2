using LearningDashboardApi.Models;
using LearningDashboardApi.Services;
using Xunit;

namespace LearningDashboardApi.Tests;

public class RecommendationServiceTests
{
    private readonly IRecommendationService _sut = new RecommendationService(new InMemoryCourseCatalogService());

    [Fact]
    public async Task GetRecommendationsAsync_ReturnsTop5_OrderedByScoreDescending()
    {
        var learner = new LearnerProfile
        {
            LearnerId = "L1",
            Name = "Test",
            Grade = "Grade 6",
            Segment = LearnerSegment.FREE,
            Region = "US",
            Interests = ["MATH"]
        };
        var events = new List<LearningEvent>();

        var result = await _sut.GetRecommendationsAsync(learner, events, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Count <= 5);
        for (var i = 1; i < result.Count; i++)
            Assert.True(result[i].Score <= result[i - 1].Score, "Scores should be descending.");
    }

    [Fact]
    public async Task GetRecommendationsAsync_BoostsScore_WhenLearnerSearchedForTag()
    {
        var learner = new LearnerProfile
        {
            LearnerId = "L1",
            Name = "Test",
            Grade = "Grade 6",
            Segment = LearnerSegment.FREE,
            Region = "US",
            Interests = []
        };
        var events = new List<LearningEvent>
        {
            new() { Type = "searched_topic", Tag = "MATH", OccurredAtUtc = DateTime.UtcNow }
        };

        var result = await _sut.GetRecommendationsAsync(learner, events, CancellationToken.None);

        var mathCourse = result.FirstOrDefault(r => r.Title.Contains("Algebra") || r.Title.Contains("Geometry"));
        Assert.NotNull(mathCourse);
        Assert.True(mathCourse.Score >= 1.12, "MATH course should have +0.12 for searched tag.");
        Assert.Contains(mathCourse.ReasonTags, t => t.StartsWith("searched:", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetRecommendationsAsync_BoostsScore_WhenLearnerViewedSimilarTaggedCourse()
    {
        var learner = new LearnerProfile
        {
            LearnerId = "L1",
            Name = "Test",
            Grade = "Grade 6",
            Segment = LearnerSegment.FREE,
            Region = "US",
            Interests = []
        };
        var events = new List<LearningEvent>
        {
            new() { Type = "viewed_course", CourseId = "C1", OccurredAtUtc = DateTime.UtcNow }
        };

        var result = await _sut.GetRecommendationsAsync(learner, events, CancellationToken.None);

        var mathCourse = result.FirstOrDefault(r => r.CourseId == "C2" || r.Title.Contains("Geometry"));
        Assert.NotNull(mathCourse);
        Assert.True(mathCourse.Score >= 1.10, "Same-tag course should have +0.10 for viewed.");
        Assert.Contains(mathCourse.ReasonTags, t => t.StartsWith("viewed:", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetRecommendationsAsync_PaidSegment_GetsPremiumBoostOnAdvancedCourses()
    {
        var learner = new LearnerProfile
        {
            LearnerId = "L1",
            Name = "Test",
            Grade = "Grade 6",
            Segment = LearnerSegment.PAID,
            Region = "US",
            Interests = []
        };
        var events = new List<LearningEvent>();

        var result = await _sut.GetRecommendationsAsync(learner, events, CancellationToken.None);

        var advancedCourse = result.FirstOrDefault(r => r.ReasonTags.Contains("premium_advanced"));
        Assert.NotNull(advancedCourse);
        Assert.True(advancedCourse.Score >= 1.05, "PAID + advanced should have +0.05.");
    }
}
