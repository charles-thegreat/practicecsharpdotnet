import type { EquipmentSummary } from '../api.ts'

interface Props {
  equipment: EquipmentSummary[]
  onShowWorkOrders: (equipmentId: number) => void
}

export function EquipmentTable({ equipment, onShowWorkOrders }: Props) {
  return (
    <section className="card">
      <h2>Equipment</h2>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Asset</th>
              <th>Name</th>
              <th>Line</th>
              <th>Type</th>
              <th className="num">Open work orders</th>
              <th className="num">Downtime, last 90 days</th>
            </tr>
          </thead>
          <tbody>
            {equipment.map((e) => (
              <tr key={e.id} className={e.isActive ? '' : 'inactive'}>
                <td className="mono">{e.assetTag}</td>
                <td>
                  {e.name}
                  {!e.isActive && <span className="muted"> (retired)</span>}
                </td>
                <td>{e.line}</td>
                <td>{e.type}</td>
                <td className="num">
                  <button type="button" className="link" onClick={() => onShowWorkOrders(e.id)}>
                    {e.openWorkOrders}
                  </button>
                </td>
                <td className="num">{(e.downtimeMinutesLast90Days / 60).toFixed(1)} h</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}
