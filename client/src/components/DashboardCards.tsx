import { useEffect, useState } from 'react'
import { api, errorMessage, type Dashboard } from '../api.ts'

interface Props {
  version: number
  onError: (message: string) => void
}

export function DashboardCards({ version, onError }: Props) {
  const [dashboard, setDashboard] = useState<Dashboard | null>(null)

  useEffect(() => {
    let ignore = false
    api
      .getDashboard()
      .then((d) => !ignore && setDashboard(d))
      .catch((e) => !ignore && onError(errorMessage(e)))
    return () => {
      ignore = true
    }
  }, [version, onError])

  if (!dashboard) return <section className="cards muted">Loading dashboard…</section>

  const cards: [string, number, string?][] = [
    ['Open', dashboard.open],
    ['In progress', dashboard.inProgress],
    ['On hold', dashboard.onHold],
    ['Overdue', dashboard.overdue, 'warn'],
    ['Unassigned', dashboard.unassigned],
    ['Completed (7 days)', dashboard.completedLast7Days],
  ]

  return (
    <section className="cards">
      {cards.map(([label, value, tone]) => (
        <div key={label} className={`stat ${tone ?? ''}`}>
          <div className="stat-value">{value.toLocaleString()}</div>
          <div className="stat-label">{label}</div>
        </div>
      ))}
      <div className="stat wide">
        <div className="stat-label">Open by priority</div>
        <div className="chips">
          {dashboard.openByPriority.map((p) => (
            <span key={p.key} className={`chip priority-${p.key}`}>
              {p.key} {p.count}
            </span>
          ))}
        </div>
      </div>
    </section>
  )
}
