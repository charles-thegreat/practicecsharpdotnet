import { useEffect, useState } from 'react'
import { api, errorMessage, type RepairTimeReport } from '../api.ts'

interface Props {
  version: number
  onError: (message: string) => void
}

const RANGES = [30, 90, 365]

export function RepairTimeTable({ version, onError }: Props) {
  const [days, setDays] = useState(90)
  const [report, setReport] = useState<RepairTimeReport | null>(null)

  useEffect(() => {
    let ignore = false
    api
      .getRepairTime(days)
      .then((r) => !ignore && setReport(r))
      .catch((e) => !ignore && onError(errorMessage(e)))
    return () => {
      ignore = true
    }
  }, [days, version, onError])

  return (
    <section className="card">
      <div className="toolbar">
        <h2>Repair time by equipment</h2>
        <select aria-label="Period" value={days} onChange={(e) => setDays(Number(e.target.value))}>
          {RANGES.map((d) => (
            <option key={d} value={d}>
              Last {d} days
            </option>
          ))}
        </select>
      </div>
      <p className="muted">Average hours from when a problem is reported to when the work order is completed.</p>
      {!report ? (
        <p className="muted">Loading…</p>
      ) : (
        <>
          <p className="headline">
            {report.averageRepairHours === null ? '—' : `${report.averageRepairHours} h`}
            <span className="muted"> plant average</span>
          </p>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Asset</th>
                  <th>Equipment</th>
                  <th>Line</th>
                  <th className="num">Completed</th>
                  <th className="num">Avg repair (h)</th>
                </tr>
              </thead>
              <tbody>
                {report.byEquipment.map((r) => (
                  <tr key={r.equipmentId}>
                    <td className="mono">{r.assetTag}</td>
                    <td>{r.equipmentName}</td>
                    <td>{r.line}</td>
                    <td className="num">{r.completedCount}</td>
                    <td className="num">{r.averageRepairHours.toFixed(1)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  )
}
