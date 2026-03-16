import { useState } from 'react'
import { fetchDashboard } from './api/dashboard'
import type { DashboardResponse } from './types/dashboard'
import './App.css'

function App() {
  const [learnerId, setLearnerId] = useState('L1')
  const [data, setData] = useState<DashboardResponse | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const load = async () => {
    setError(null)
    setLoading(true)
    try {
      const res = await fetchDashboard(learnerId)
      setData(res)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load dashboard')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="dashboard">
      <header className="header">
        <h1>Learning Dashboard</h1>
        <div className="controls">
          <label>
            Learner ID
            <input
              type="text"
              value={learnerId}
              onChange={(e) => setLearnerId(e.target.value)}
              placeholder="e.g. L1, L2"
            />
          </label>
          <button type="button" onClick={load} disabled={loading}>
            {loading ? 'Loading…' : 'Load dashboard'}
          </button>
        </div>
      </header>

      {error && (
        <div className="error" role="alert">
          {error}
        </div>
      )}

      {data && (
        <div className="content">
          <section className="meta">
            <span title="Correlation ID">Correlation: {data.metadata.correlationId}</span>
            {data.metadata.fromCache && <span className="badge">From cache</span>}
            {data.metadata.errors.length > 0 && (
              <ul className="meta-errors">
                {data.metadata.errors.map((err, i) => (
                  <li key={i}>{err}</li>
                ))}
              </ul>
            )}
          </section>

          {data.profile && (
            <section className="card profile">
              <h2>Profile</h2>
              <p><strong>{data.profile.name}</strong> · {data.profile.grade} · {data.profile.segment} · {data.profile.region}</p>
              {data.profile.interests.length > 0 && (
                <p>Interests: {data.profile.interests.join(', ')}</p>
              )}
            </section>
          )}

          {data.cms && (
            <section className="card cms">
              <h2>CMS</h2>
              {data.cms.banner && (
                <div className="banner">
                  <h3>{data.cms.banner.title}</h3>
                  <p>{data.cms.banner.message}</p>
                </div>
              )}
              <div className="blocks">
                {data.cms.blocks.map((b) => (
                  <div key={b.id} className="block">
                    <h4>{b.heading}</h4>
                    <p>{b.body}</p>
                  </div>
                ))}
              </div>
            </section>
          )}

          {data.recentEvents.length > 0 && (
            <section className="card events">
              <h2>Recent events</h2>
              <ul>
                {data.recentEvents.slice(0, 10).map((e, i) => (
                  <li key={i}>
                    {e.type}
                    {e.tag && ` · ${e.tag}`}
                    {e.courseId && ` · ${e.courseId}`}
                  </li>
                ))}
              </ul>
            </section>
          )}

          {data.recommendations.length > 0 && (
            <section className="card recommendations">
              <h2>Recommendations (top 5)</h2>
              <ol>
                {data.recommendations.map((r) => (
                  <li key={r.courseId}>
                    <strong>{r.title}</strong> — score {r.score}
                    {r.reasonTags.length > 0 && (
                      <span className="tags"> [{r.reasonTags.join(', ')}]</span>
                    )}
                  </li>
                ))}
              </ol>
            </section>
          )}
        </div>
      )}

      {!data && !loading && !error && (
        <p className="hint">Enter a learner ID and click “Load dashboard”. Try L1 or L2.</p>
      )}
    </div>
  )
}

export default App
