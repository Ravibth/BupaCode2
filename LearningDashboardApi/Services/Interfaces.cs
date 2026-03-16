using LearningDashboardApi.Models;

namespace LearningDashboardApi.Services;

public interface ILearnerProfileService
{
    Task<LearnerProfile?> GetLearnerAsync(string learnerId, CancellationToken cancellationToken);
}

public interface ILearningEventsService
{
    Task<IReadOnlyList<LearningEvent>> GetRecentEventsAsync(string learnerId, int take, CancellationToken cancellationToken);
}

public interface ICmsContentService
{
    Task<CmsDashboardResponse?> GetDashboardContentAsync(LearnerSegment segment, CancellationToken cancellationToken);
}

public interface ICourseCatalogService
{
    Task<IReadOnlyList<Course>> GetAllCoursesAsync(CancellationToken cancellationToken);
}

public interface IRecommendationService
{
    Task<IReadOnlyList<CourseRecommendation>> GetRecommendationsAsync(
        LearnerProfile learner,
        IReadOnlyList<LearningEvent> recentEvents,
        CancellationToken cancellationToken);
}

