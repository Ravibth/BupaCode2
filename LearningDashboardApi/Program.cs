using System.Threading.RateLimiting;
using LearningDashboardApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddControllers();

// Rate limiting: fixed window, 100 requests per minute per client (disabled in Testing for integration tests)
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
        PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        {
            if (string.Equals(ctx.RequestServices.GetRequiredService<IWebHostEnvironment>().EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase))
                return RateLimitPartition.GetNoLimiter<string>("test");
            var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1)
            });
        }));
    options.OnRejected = async (ctx, _) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { error = "Too many requests. Please retry after a minute." });
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Learning Dashboard API",
        Version = "v1",
        Description = "Personalized learning dashboard: aggregated profile, CMS content, and course recommendations."
    });
});

builder.Services.AddSingleton<ILearnerProfileService, InMemoryLearnerProfileService>();
builder.Services.AddSingleton<ILearningEventsService, InMemoryLearningEventsService>();
builder.Services.AddSingleton<ICmsContentService, InMemoryCmsContentService>();
builder.Services.AddSingleton<ICourseCatalogService, InMemoryCourseCatalogService>();
builder.Services.AddSingleton<IRecommendationService, RecommendationService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors();
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Learning Dashboard API v1");
    options.RoutePrefix = "swagger";
});

app.MapControllers();

app.Run();

/// <summary>Entry point for integration tests (WebApplicationFactory).</summary>
public partial class Program { }
