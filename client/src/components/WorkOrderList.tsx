import { useEffect, useState } from 'react'
import {
  api,
  errorMessage,
  formatDate,
  formatDateTime,
  PRIORITIES,
  statusLabel,
  STATUSES,
  type EquipmentSummary,
  type PagedResult,
  type Priority,
  type Status,
  type TechnicianSummary,
  type WorkOrderFilters,
  type WorkOrderListItem,
} from '../api.ts'

interface Props {
  equipment: EquipmentSummary[]
  technicians: TechnicianSummary[]
  selectedId: number | null
  presetEquipmentId?: number
  version: number
  onSelect: (id: number) => void
  onError: (message: string) => void
}

const PAGE_SIZE = 20
const UNASSIGNED = 'unassigned'

export function WorkOrderList({ equipment, technicians, selectedId, presetEquipmentId, version, onSelect, onError }: Props) {
  const [status, setStatus] = useState<Status | ''>('')
  const [priority, setPriority] = useState<Priority | ''>('')
  const [equipmentId, setEquipmentId] = useState(presetEquipmentId ? String(presetEquipmentId) : '')
  const [technician, setTechnician] = useState('')
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<PagedResult<WorkOrderListItem> | null>(null)

  useEffect(() => {
    const filters: WorkOrderFilters = {
      status: status || undefined,
      priority: priority || undefined,
      equipmentId: equipmentId ? Number(equipmentId) : undefined,
      technicianId: technician && technician !== UNASSIGNED ? Number(technician) : undefined,
      unassigned: technician === UNASSIGNED,
      page,
      pageSize: PAGE_SIZE,
    }

    let ignore = false
    api
      .listWorkOrders(filters)
      .then((r) => !ignore && setResult(r))
      .catch((e) => !ignore && onError(errorMessage(e)))
    return () => {
      ignore = true
    }
  }, [status, priority, equipmentId, technician, page, version, onError])

  // Any filter change starts again from page 1.
  function filterSetter<T>(set: (value: T) => void) {
    return (value: T) => {
      set(value)
      setPage(1)
    }
  }

  return (
    <section className="card">
      <div className="toolbar">
        <h2>Work orders</h2>
        <div className="filters">
          <select aria-label="Status" value={status} onChange={(e) => filterSetter(setStatus)(e.target.value as Status | '')}>
            <option value="">All statuses</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {statusLabel(s)}
              </option>
            ))}
          </select>
          <select aria-label="Priority" value={priority} onChange={(e) => filterSetter(setPriority)(e.target.value as Priority | '')}>
            <option value="">All priorities</option>
            {PRIORITIES.map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>
          <select aria-label="Technician" value={technician} onChange={(e) => filterSetter(setTechnician)(e.target.value)}>
            <option value="">All technicians</option>
            <option value={UNASSIGNED}>Unassigned</option>
            {technicians.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
                {t.isActive ? '' : ' (inactive)'}
              </option>
            ))}
          </select>
          <select aria-label="Equipment" value={equipmentId} onChange={(e) => filterSetter(setEquipmentId)(e.target.value)}>
            <option value="">All equipment</option>
            {equipment.map((e) => (
              <option key={e.id} value={e.id}>
                {e.assetTag} · {e.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {!result ? (
        <p className="muted">Loading…</p>
      ) : result.items.length === 0 ? (
        <p className="muted">No work orders match these filters.</p>
      ) : (
        <div className="table-wrap">
          <table className="clickable">
            <thead>
              <tr>
                <th>#</th>
                <th>Work order</th>
                <th>Equipment</th>
                <th>Priority</th>
                <th>Status</th>
                <th>Technician</th>
                <th>Reported</th>
                <th>Due</th>
              </tr>
            </thead>
            <tbody>
              {result.items.map((w) => (
                <tr key={w.id} className={w.id === selectedId ? 'selected' : ''} onClick={() => onSelect(w.id)}>
                  <td className="muted">{w.id}</td>
                  <td>{w.title}</td>
                  <td>
                    <span className="mono">{w.assetTag}</span> <span className="muted">{w.line}</span>
                  </td>
                  <td>
                    <span className={`chip priority-${w.priority}`}>{w.priority}</span>
                  </td>
                  <td>
                    <span className={`badge status-${w.status}`}>{statusLabel(w.status)}</span>
                  </td>
                  <td>{w.technicianName ?? <span className="muted">Unassigned</span>}</td>
                  <td className="nowrap">{formatDateTime(w.reportedAt)}</td>
                  <td className={`nowrap ${w.isOverdue ? 'overdue' : ''}`}>{formatDate(w.dueDate)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {result && result.totalCount > 0 && (
        <div className="pager">
          <button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>
            ← Previous
          </button>
          <span className="muted">
            Page {result.page} of {result.totalPages} · {result.totalCount.toLocaleString()} work orders
          </span>
          <button type="button" disabled={page >= result.totalPages} onClick={() => setPage(page + 1)}>
            Next →
          </button>
        </div>
      )}
    </section>
  )
}
