# Personalized Learning Dashboard

EdTech-style solution: backend aggregator API, React dashboard UI, with architecture notes, caching, rate limiting, and API versioning.

---

## Repository structure

- **LearningDashboardApi/** — .NET 9 Web API (aggregator, stubs, Swagger, rate limiting, CORS)
- **LearningDashboardApi/LearningDashboardApi.Tests/** — xUnit unit + integration tests
- **dashboard-ui/** — React 19 + TypeScript (Vite) SPA consuming the dashboard API

---

## Architecture notes

### High-level flow

```
┌─────────────┐     GET /api/v1/dashboard?learnerId=L1      ┌──────────────────────┐
│  React UI   │ ──────────────────────────────────────────► │  Dashboard (aggregator)│
│ dashboard-ui│ ◄────────────────────────────────────────── │  LearningDashboardApi │
└─────────────┘     JSON: profile, cms, events, recommendations, metadata  └──────────┬───────────┘
                                                                                      │
                     ┌──────────────────────────────────────────────────────────────┼─────────────────────────────────────────────────┐
                     │ (parallel)                                                    │ (parallel after profile+events)
                     ▼                                                               ▼
         ┌────────────────────┐  ┌────────────────────┐              ┌────────────────────┐  ┌────────────────────┐
         │ Learner Profile    │  │ Learning Events    │              │ CMS Content         │  │ Recommendations    │
         │ GET .../learners/  │  │ GET .../events     │              │ GET .../cms/       │  │ (in-process scoring)│
         │ {id}               │  │                    │              │ dashboard?segment=  │  │                    │
         └────────────────────┘  └────────────────────┘              └────────────────────┘  └────────────────────┘
```

- The **aggregator** calls profile and events in parallel (`Task.WhenAll`), then (when a learner exists) calls CMS and recommendations in parallel to reduce latency.
- **Stub endpoints** simulate Learner Profile, Learning Events, and CMS; they use in-memory data. In production these would be replaced by HTTP clients to real microservices or Sitecore.
- **Resilience**: CMS failure returns a default banner + content blocks; recommendation failure returns dashboard with content only; all partial failures are reported in `metadata.errors` and the API still returns HTTP 200.

### Caching strategy assumptions

- **What is cached**: The full aggregated dashboard response per `learnerId`.
- **Key**: `dashboard:{learnerId}` (e.g. `dashboard:L1`).
- **Storage**: In-process `IMemoryCache` (single-node). For multi-instance scale-out, a distributed cache (e.g. Redis) should replace this; the interface remains the same.
- **TTL**: 1 minute (`AbsoluteExpirationRelativeToNow`). Chosen as a balance between freshness and load; can be configured per environment.
- **Observability**: Each response includes `metadata.fromCache` so clients and support can see if the result was served from cache. `metadata.correlationId` is set (from header or generated) for tracing.

---

## Rate limiting and request throttling

- **Strategy**: Fixed-window rate limiting per client IP.
- **Implementation**: .NET built-in `RateLimiter` (`PartitionedRateLimiter`), applied globally after `UseCors()`.
- **Limits**: **100 requests per minute** per IP (configurable in `Program.cs`: `PermitLimit`, `Window`).
- **Response when exceeded**: HTTP **429 Too Many Requests** with a JSON body: `{ "error": "Too many requests. Please retry after a minute." }`.
- **Testing**: In environment name **Testing** (e.g. integration tests), rate limiting is disabled so tests do not hit 429.
- **Production**: For production, consider partitioning by API key or user ID instead of (or in addition to) IP, and tuning limits per endpoint if needed.

---

## API versioning and contract evolution

- **Current version**: All APIs are under **`/api/v1/`**:
  - `GET /api/v1/dashboard?learnerId={id}` — aggregator
  - `GET /api/v1/learners/{learnerId}` — profile stub
  - `GET /api/v1/learners/{learnerId}/events?take=20` — events stub
  - `GET /api/v1/cms/dashboard?segment=FREE|PAID` — CMS stub
- **Contract evolution**:
  - **Non-breaking**: Add optional fields to JSON; clients that ignore them remain valid. Avoid removing or renaming existing fields.
  - **Breaking**: Introduce a new version (e.g. `/api/v2/dashboard`) with the new contract; keep v1 supported for a deprecation period and document sunset in README or changelog.
  - **Headers**: `X-Correlation-Id` is optional; when present it is echoed in the response and in `metadata.correlationId` for observability.

---

## How to run

### Backend (API)

1. From repo root:
   ```bash
   cd LearningDashboardApi
   dotnet run
   ```
2. Swagger: **https://localhost:&lt;port&gt;/swagger** (port in `Properties/launchSettings.json`, e.g. 7168 for https).
3. Aggregator: `GET https://localhost:&lt;port&gt;/api/v1/dashboard?learnerId=L1`

### React UI

1. Ensure the API is running.
2. From repo root:
   ```bash
   cd dashboard-ui
   npm install
   npm run dev
   ```
3. Open **http://localhost:5173**. Use “Learner ID” (e.g. `L1`, `L2`) and “Load dashboard”.
4. If the API runs on a different host/port, set `VITE_API_URL` (e.g. `https://localhost:7168`) so the UI calls that base URL; otherwise the Vite proxy forwards `/api` to `https://localhost:5001` (edit `vite.config.ts` if your API port differs).

### Tests

1. Stop any running API process so the test project can build.
2. From repo root:
   ```bash
   dotnet test LearningDashboardApi/LearningDashboardApi.Tests/LearningDashboardApi.Tests.csproj
   ```
   Or build and test the solution:
   ```bash
   dotnet build LearningDashboard.sln
   dotnet test LearningDashboard.sln
   ```

- **Unit tests**: Recommendation scoring (searched tag, viewed tag, PAID advanced boost), default CMS/metadata shape.
- **Integration tests**: `GET /api/v1/dashboard` returns 200, aggregated shape, profile when learner exists, cache (second request `fromCache`), and partial success when learner not found.

---

## Deliverables checklist

| Item | Location |
|------|----------|
| Backend with `/api/dashboard` aggregator and stubs | `LearningDashboardApi`, routes under `/api/v1/` |
| React UI | `dashboard-ui/` |
| README with architecture, caching, rate limiting, versioning | This file |
| Unit tests | `LearningDashboardApi.Tests/*Unit*`, `RecommendationServiceTests`, `DashboardFallbackTests` |
| Integration test | `LearningDashboardApi.Tests/DashboardIntegrationTests.cs` |
| Parallel calls (Task.WhenAll) | `DashboardController`: profile+events, then CMS+recommendations |
| Rate limiting | `Program.cs` (fixed window, 100/min, doc above) |
| API versioning / contract notes | This README, “API versioning and contract evolution” |
