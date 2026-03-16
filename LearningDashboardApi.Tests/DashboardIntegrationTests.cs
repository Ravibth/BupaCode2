using System.Net;
using System.Net.Http.Json;
using LearningDashboardApi.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LearningDashboardApi.Tests;

public class DashboardIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DashboardIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
        }).CreateClient();
    }

    [Fact]
    public async Task GetDashboard_Returns200_WithAggregatedShape()
    {
        var response = await _client.GetAsync("/api/v1/dashboard?learnerId=L1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(body);
        Assert.NotNull(body.Metadata);
        Assert.False(string.IsNullOrEmpty(body.Metadata.CorrelationId));
        Assert.NotNull(body.RecentEvents);
        Assert.NotNull(body.Recommendations);
    }

    [Fact]
    public async Task GetDashboard_IncludesProfile_WhenLearnerExists()
    {
        var response = await _client.GetAsync("/api/v1/dashboard?learnerId=L1");
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(body?.Profile);
        Assert.Equal("L1", body.Profile.LearnerId);
        Assert.True(body.Profile.Segment is LearnerSegment.FREE or LearnerSegment.PAID);
    }

    [Fact]
    public async Task GetDashboard_ReturnsMetadata_WithFromCacheAndCorrelationId()
    {
        await _client.GetAsync("/api/v1/dashboard?learnerId=L2");
        var response = await _client.GetAsync("/api/v1/dashboard?learnerId=L2");

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(body?.Metadata);
        Assert.False(string.IsNullOrEmpty(body.Metadata.CorrelationId));
        Assert.True(body.Metadata.FromCache, "Second request for same learner should be from cache.");
    }

    [Fact]
    public async Task GetDashboard_Returns200_WithPartialData_WhenLearnerNotFound()
    {
        var response = await _client.GetAsync("/api/v1/dashboard?learnerId=NonExistent");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(body);
        Assert.Null(body.Profile);
        Assert.True(body.Metadata.Errors.Count > 0);
    }
}
