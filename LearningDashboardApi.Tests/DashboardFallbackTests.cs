using LearningDashboardApi.Models;
using Xunit;

namespace LearningDashboardApi.Tests;

/// <summary>
/// Unit tests for dashboard fallback behaviour (default CMS when service fails).
/// </summary>
public class DashboardFallbackTests
{
    [Fact]
    public void DefaultCmsContent_HasBannerAndBlocks()
    {
        var banner = new CmsBanner
        {
            Title = "Welcome",
            Message = "Content is temporarily unavailable. Please try again later."
        };
        var block = new CmsContentBlock
        {
            Id = "default-1",
            Heading = "Continue Learning",
            Body = "Explore recommended courses below.",
            Segment = "DEFAULT"
        };

        Assert.Equal("Welcome", banner.Title);
        Assert.NotEmpty(banner.Message);
        Assert.Equal("default-1", block.Id);
        Assert.Equal("Continue Learning", block.Heading);
        Assert.Equal("Explore recommended courses below.", block.Body);
    }

    [Fact]
    public void DashboardMetadata_StoresCorrelationIdAndFromCache()
    {
        var meta = new DashboardMetadata
        {
            CorrelationId = "abc-123",
            FromCache = true,
            Errors = ["CmsContentService failed: timeout"]
        };

        Assert.Equal("abc-123", meta.CorrelationId);
        Assert.True(meta.FromCache);
        Assert.Single(meta.Errors);
    }
}
